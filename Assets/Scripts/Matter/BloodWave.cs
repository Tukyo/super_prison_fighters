using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Draws drops that fly close together as one body of liquid, and the rest one by one. It's only how they look: every one of them is a
/// drop like any other, and lands by itself.
/// </summary>
public class BloodWave
{
    // For the blood shader, from dark to bright
    public const float Rim = 0f;
    public const float Dark = 0.2f;
    public const float Middle = 0.62f;
    public const float Light = 1f;
    public const float Shine = 1.35f;

    private const int Reach = 3; // Pixels around a drop that fill up
    private static readonly int[] Around = { 1, 2, 3, 4, 3, 2, 1 }; // Less the farther away, up to Reach to both sides
    private const int Thick = 19; // From here on it's one body. A pixel on its own gives its own place 16
    private const int Thin = 60;
    private const int Border = 4; // Pixels at the edge of the level that are left out

    private readonly LevelPixels level;
    private readonly int[] amounts; // How much blood is around each pixel
    private readonly List<Vector2Int> places = new(); // In the level
    private readonly List<float> shades = new();
    private RectInt area; // Everything that isn't 0
    private BloodKind kind;

    public BloodWave(LevelPixels newLevel)
    {
        level = newLevel;
        amounts = new int[level.Count];
    }

    public void Clear()
    {
        for (int y = area.yMin; y < area.yMax; y++) System.Array.Clear(amounts, y * level.width + area.xMin, area.width);

        area = default;
        places.Clear();
        shades.Clear();
    }

    // One pixel of blood, from the middle of the world
    public void Add(Vector2Int pixel, float shade, BloodKind newKind)
    {
        Vector2Int place = pixel - level.origin;
        bool isOutside = place.x < Border || place.y < Border || place.x >= level.width - Border || place.y >= level.height - Border;
        if (isOutside) return;

        kind = newKind;
        places.Add(place);
        shades.Add(shade);
        for (int y = 0; y < Around.Length; y++)
        {
            int row = (place.y + y - Reach) * level.width + place.x - Reach;
            for (int x = 0; x < Around.Length; x++) amounts[row + x] += Around[x] * Around[y];
        }

        RectInt around = new(place - Vector2Int.one * Reach, Vector2Int.one * (Reach * 2 + 1));
        if (area.width == 0) area = around;
        else area.SetMinMax(Vector2Int.Min(area.min, around.min), Vector2Int.Max(area.max, around.max));
    }

    public void Draw(PixelMesh mesh)
    {
        for (int i = 0; i < places.Count; i++)
        {
            Vector2Int place = places[i];
            if (!IsBody(place.y * level.width + place.x)) AddRun(mesh, place.x, place.y, 1, shades[i]);
        }

        for (int y = area.yMin; y < area.yMax; y++) DrawRow(mesh, y);
    }

    // Pixels next to each other with the same shade are one block
    private void DrawRow(PixelMesh mesh, int y)
    {
        const float none = -1f;

        int start = area.xMin;
        float last = none;
        for (int x = area.xMin; x <= area.xMax; x++)
        {
            int cell = y * level.width + x;
            float shade = x < area.xMax && IsBody(cell) ? GetShade(x, y, cell) : none;
            if (shade == last) continue;

            if (last != none) AddRun(mesh, start, y, x - start, last);
            start = x;
            last = shade;
        }
    }

    private void AddRun(PixelMesh mesh, int x, int y, int width, float shade)
    {
        mesh.AddBlock(level.origin + new Vector2Int(x, y), new Vector2Int(width, 1), default, BloodManager.GetShade(shade, kind));
    }

    private bool IsBody(int cell) { return amounts[cell] >= Thick && !level.solid[cell]; }

    // Bright on top, dark at its edges and underneath
    private float GetShade(int x, int y, int cell)
    {
        int row = level.width;
        bool isTop = !IsBody(cell + row);
        if (isTop && (x * 5 + y * 3) % 7 < 3) return Shine;
        if (!IsBody(cell + row * 2)) return Light;

        bool isInside = IsBody(cell - 1) && IsBody(cell + 1) && (IsBody(cell - row) || level.solid[cell - row]);
        if (!isInside) return Rim;

        bool isUnderside = amounts[cell + row * 2] - amounts[cell - row * 2] > Thick && !level.solid[cell - row * 2];
        return isUnderside || amounts[cell] < Thin ? Dark : Middle;
    }
}
