using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;

/// <summary>
/// How far a blast has to travel to each pixel around it: through the open, around corners, and slower through loose matter. It gets a
/// little way into the level, but never out on the other side. All in whole numbers, so it's the same on every machine.
/// </summary>
public class BlastMap
{
    public const int Steps = 5; // Distances count in this many steps per pixel

    private const int Diagonal = 7; // In steps
    private const int Thick = 3; // Times as far through matter and into the level
    private const int Never = int.MaxValue;
    private const int WaitingCount = Diagonal * Thick + 1; // One more than the longest way from a pixel to the next

    public readonly Vector2Int start; // The pixel it goes off in, from the middle of the world
    public readonly int reach; // Pixels
    public readonly int width;

    private readonly LevelPixels level;
    private readonly bool isSlowedByMatter;
    private readonly int[] distances;
    private readonly int left; // Where its area begins, in pixels of the level
    private readonly int bottom;
    private static readonly List<int>[] waiting = CreateWaiting(); // By distance, over and over. Shared, because only one spreads at a time

    public RectInt GetArea() { return new RectInt(start.x - reach, start.y - reach, width, width); }

    // What has to look the same later on can't depend on the matter lying there now
    public BlastMap(LevelPixels newLevel, Vector2Int place, int newReach, bool newIsSlowedByMatter)
    {
        level = newLevel;
        isSlowedByMatter = newIsSlowedByMatter;
        reach = newReach;
        width = reach * 2 + 1;
        start = FindOpen(place);
        left = start.x - reach - level.origin.x;
        bottom = start.y - reach - level.origin.y;
        distances = new int[width * width];
        System.Array.Fill(distances, Never);
        Spread();
    }

    // Something that hits a wall can go off inside of it
    private Vector2Int FindOpen(Vector2Int place)
    {
        for (int radius = 0; radius <= reach; radius++)
        {
            for (int y = radius; y >= -radius; y--)
            {
                int step = math.abs(y) == radius ? 1 : radius * 2;
                for (int x = -radius; x <= radius; x += step)
                {
                    if (level.TryGetCell(place.x + x, place.y + y, out int cell) && !level.solid[cell]) return place + new Vector2Int(x, y);
                }
            }
        }

        return place;
    }

    // Always goes on from the closest pixels, so the first way to one is the shortest
    private void Spread()
    {
        foreach (List<int> left in waiting) left.Clear();

        int middle = reach * width + reach;
        distances[middle] = 0;
        waiting[0].Add(middle);

        for (int distance = 0; distance <= reach * Steps; distance++)
        {
            int turn = distance % WaitingCount;
            List<int> ready = waiting[turn];
            for (int i = 0; i < ready.Count; i++)
            {
                if (distances[ready[i]] == distance) SpreadFrom(ready[i], distance, turn);
            }

            ready.Clear();
        }
    }

    private static List<int>[] CreateWaiting()
    {
        List<int>[] lists = new List<int>[WaitingCount];
        for (int i = 0; i < lists.Length; i++) lists[i] = new List<int>();
        return lists;
    }

    // Runs for every pixel of every blast, so it works out places in the level by itself
    private void SpreadFrom(int index, int distance, int turn)
    {
        int y = index / width;
        int x = index - y * width;
        int levelWidth = level.width;
        int levelHeight = level.height;
        bool[] solid = level.solid;
        uint[] matter = level.matter;
        int cellX = left + x;
        int cellY = bottom + y;
        bool isOnLevel = cellX >= 0 && cellX < levelWidth && cellY >= 0 && cellY < levelHeight;
        bool isInside = isOnLevel && solid[cellY * levelWidth + cellX];

        // Only there can a pixel next to it be missing
        bool isAtAreaEdge = x == 0 || y == 0 || x == width - 1 || y == width - 1;
        bool isAtLevelEdge = cellX <= 0 || cellY <= 0 || cellX >= levelWidth - 1 || cellY >= levelHeight - 1;
        bool isAtEdge = isAtAreaEdge || isAtLevelEdge;

        for (int stepY = -1; stepY <= 1; stepY++)
        {
            int cellRow = (cellY + stepY) * levelWidth + cellX;
            int nextRow = index + stepY * width;
            for (int stepX = -1; stepX <= 1; stepX++)
            {
                if (isAtEdge)
                {
                    int nextX = x + stepX;
                    int nextY = y + stepY;
                    if (nextX < 0 || nextY < 0 || nextX >= width || nextY >= width) continue;
                    if (cellX + stepX < 0 || cellX + stepX >= levelWidth || cellY + stepY < 0 || cellY + stepY >= levelHeight) continue;
                }

                int cell = cellRow + stepX;
                if (isInside && !solid[cell]) continue;

                int next = nextRow + stepX;
                int way = stepX != 0 && stepY != 0 ? Diagonal : Steps;
                if (solid[cell] || isSlowedByMatter && matter[cell] != 0) way *= Thick;
                if (distance + way >= distances[next]) continue;

                distances[next] = distance + way;
                int nextTurn = turn + way;
                waiting[nextTurn < WaitingCount ? nextTurn : nextTurn - WaitingCount].Add(next);
            }
        }
    }

    // In steps. False if it never gets there
    public bool TryGetSteps(Vector2Int pixel, out int steps)
    {
        steps = Never;
        Vector2Int place = pixel - start + Vector2Int.one * reach;
        bool isIn = place.x >= 0 && place.y >= 0 && place.x < width && place.y < width;
        if (isIn) steps = distances[place.y * width + place.x];
        return steps < reach * Steps;
    }

    // How much of its strength is left there, from 0 to 1
    public float GetShare(Vector2Int pixel) { return TryGetSteps(pixel, out int steps) ? 1f - steps / (float)(reach * Steps) : 0f; }

    /// <summary>
    /// The speed it gives to something there.
    /// </summary>
    public Vector2 GetPush(Vector2 place, float share, float weight, ExplosionData data)
    {
        Vector2 away = place / PixelScale.UnitsPerPixel - start;
        Vector2 way = away.magnitude < 1f ? Vector2.up : away.normalized;
        return (way + Vector2.up * data.lift) * (data.push * share / Mathf.Sqrt(weight));
    }

    // For shaders, in pixels from the bottom left. The level and whatever it never gets to are far away
    public float[] ReadOpen()
    {
        const float farAway = 10000f;

        float[] pixels = new float[distances.Length];
        for (int i = 0; i < pixels.Length; i++)
        {
            bool isOpen = level.TryGetCell(start.x + i % width - reach, start.y + i / width - reach, out int cell) && !level.solid[cell];
            pixels[i] = isOpen && distances[i] != Never ? distances[i] / (float)Steps : farAway;
        }

        return pixels;
    }

    // From where it goes off to the middle of the open space around it. Floors and walls push the fire away from them
    public Vector2 GetLean(int radius)
    {
        Vector2 sum = Vector2.zero;
        int count = 0;
        for (int y = -radius; y <= radius; y++)
        {
            for (int x = -radius; x <= radius; x++)
            {
                if (x * x + y * y > radius * radius) continue;
                if (!level.TryGetCell(start.x + x, start.y + y, out int cell) || level.solid[cell]) continue;
                if (!TryGetSteps(start + new Vector2Int(x, y), out _)) continue;

                sum += new Vector2(x, y);
                count++;
            }
        }

        return count > 0 ? sum / count : Vector2.zero;
    }
}
