using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;

// A MatterData in whole numbers, so every machine gets the same flight
public readonly struct MatterMotion
{
    public readonly int gravity; // Everything per tick, in MatterGrid.Steps
    public readonly int fallSpeed;
    public readonly int drag; // Parts of 256
    public readonly int bounciness;
    public readonly int slide;
    public readonly int turnTicks;

    public MatterMotion(MatterData data)
    {
        gravity = Mathf.Max(1, Mathf.RoundToInt(MatterGrid.ToSteps(data.gravity) * Time.fixedDeltaTime));
        fallSpeed = Mathf.Max(MatterGrid.Steps / 2, Mathf.RoundToInt(MatterGrid.ToSteps(data.fallSpeed)));
        drag = Mathf.RoundToInt(data.drag * 256f);
        bounciness = Mathf.RoundToInt(data.bounciness * 256f);
        slide = Mathf.RoundToInt(data.slide * 256f);
        turnTicks = data.turnTicks;
    }
}

// Where a clump is at the end of one tick
public struct ClumpStep
{
    public short x;
    public short y;
    public byte turn;
}

/// <summary>
/// All matter lying in the level, one color per pixel. Nothing is ever taken out without being put somewhere else.
/// </summary>
public class MatterGrid
{
    public const int Steps = 256; // Positions and speeds count in this many steps per pixel

    private const int MostTicks = 500;

    private readonly LevelPixels level;
    private readonly ushort[] held; // The level's
    private readonly ushort[] blood;

    public static float ToSteps(float unitsPerSecond) { return unitsPerSecond * Time.fixedDeltaTime / PixelScale.UnitsPerPixel * Steps; }
    public int Get(int cell) { return held[cell]; }
    public byte[] Pack() { return LevelPixels.Pack(held); }
    public void Unpack(byte[] packed) { LevelPixels.Unpack(packed, held); }
    public void Clear() { System.Array.Clear(held, 0, held.Length); }

    public MatterGrid(LevelPixels newLevel)
    {
        level = newLevel;
        held = level.matter;
        blood = level.blood;
    }

    #region FLYING
    /// <summary>
    /// Follows a clump until it lies still and leaves it there. Returns where it was after each tick, and the pixels it ended up in.
    /// </summary>
    public List<ClumpStep> Drop(ClumpData clump, MatterMotion motion, List<int> cells)
    {
        List<ClumpStep> path = new();
        int x = clump.x;
        int y = clump.y;
        int turn = 0;
        MoveToFree(clump, ref x, ref y);

        int partX = Steps / 2;
        int partY = Steps / 2;
        int velocityX = clump.velocityX;
        int velocityY = clump.velocityY;
        int turnWay = (clump.seed & 1) == 0 ? 1 : 3;
        int restTicks = 0;

        for (int tick = 0; tick < MostTicks && restTicks < 3; tick++)
        {
            velocityY = math.max(velocityY - motion.gravity, -motion.fallSpeed);
            velocityX -= velocityX * motion.drag / 256;

            bool isTurning = motion.turnTicks > 0 && (tick + clump.seed) % motion.turnTicks == 0;
            if (isTurning && restTicks == 0 && Fits(clump, x, y, turn + turnWay)) turn = (turn + turnWay) & 3;

            partX += velocityX;
            partY += velocityY;
            int moveX = partX >> 8; // Divided by Steps, always rounded down
            int moveY = partY >> 8;
            partX &= Steps - 1;
            partY &= Steps - 1;

            Move(clump, motion, turn, moveX, moveY, ref x, ref y, ref velocityX, ref velocityY);

            // Falling too slowly to reach the next pixel in one tick still counts as lying there
            bool isLying = velocityY <= 0 && velocityY > -motion.gravity * 3 && !Fits(clump, x, y - 1, turn);
            if (isLying) velocityY = 0;
            if (isLying) velocityX = velocityX * motion.slide / 256;
            restTicks = isLying && math.abs(velocityX) < Steps ? restTicks + 1 : 0;
            path.Add(new ClumpStep { x = (short)x, y = (short)y, turn = (byte)turn });
        }

        Slump(clump, turn, ref x, ref y, path);
        Lay(clump, x, y, turn, cells);
        return path;
    }

    // One pixel at a time, so nothing is skipped
    private void Move(ClumpData clump, MatterMotion motion, int turn, int moveX, int moveY, ref int x, ref int y, ref int velocityX, ref int velocityY)
    {
        bool isBlockedX = false;
        bool isBlockedY = false;
        int count = math.max(math.abs(moveX), math.abs(moveY));

        for (int i = 1; i <= count; i++)
        {
            int stepX = moveX * i / count - moveX * (i - 1) / count;
            int stepY = moveY * i / count - moveY * (i - 1) / count;

            if (stepX != 0 && !isBlockedX)
            {
                if (Fits(clump, x + stepX, y, turn)) x += stepX;
                else isBlockedX = true;
            }

            if (stepY != 0 && !isBlockedY)
            {
                if (Fits(clump, x, y + stepY, turn)) y += stepY;
                else isBlockedY = true;
            }
        }

        if (isBlockedX) velocityX = -velocityX * motion.bounciness / 256;
        if (!isBlockedY) return;

        if (velocityY < 0) velocityX = velocityX * motion.slide / 256;
        velocityY = -velocityY * motion.bounciness / 256;
        if (math.abs(velocityY) < motion.gravity * 3) velocityY = 0;
    }

    // Slides off anything steep, so matter makes heaps and not towers
    private void Slump(ClumpData clump, int turn, ref int x, ref int y, List<ClumpStep> path)
    {
        int side = (clump.seed & 2) == 0 ? 1 : -1;

        while (true)
        {
            if (Fits(clump, x, y - 1, turn)) y--;
            else if (Fits(clump, x + side, y - 1, turn)) x += side;
            else if (Fits(clump, x - side, y - 1, turn)) x -= side;
            else return;

            path.Add(new ClumpStep { x = (short)x, y = (short)y, turn = (byte)turn });
        }
    }

    // What is torn off inside a wall or a heap starts at the nearest open spot, above if it can
    private void MoveToFree(ClumpData clump, ref int x, ref int y)
    {
        int farthest = math.max(level.width, level.height) * 2;
        for (int radius = 0; radius <= farthest; radius++)
        {
            for (int up = radius; up >= -radius; up--)
            {
                int step = math.abs(up) == radius ? 1 : radius * 2;
                for (int across = -radius; across <= radius; across += step)
                {
                    if (!Fits(clump, x + across, y + up, 0)) continue;

                    x += across;
                    y += up;
                    return;
                }
            }
        }
    }

    private bool Fits(ClumpData clump, int x, int y, int turn)
    {
        for (int i = 0; i < clump.colors.Length; i++)
        {
            Vector2Int offset = clump.GetOffset(i, turn);
            if (!level.TryGetCell(x + offset.x, y + offset.y, out int cell)) return false;
            if (level.solid[cell] || held[cell] != 0) return false;
        }

        return true;
    }

    private void Lay(ClumpData clump, int x, int y, int turn, List<int> cells)
    {
        for (int i = 0; i < clump.colors.Length; i++)
        {
            Vector2Int offset = clump.GetOffset(i, turn);
            if (!level.TryGetCell(x + offset.x, y + offset.y, out int cell)) continue;

            held[cell] = clump.colors[i];
            blood[cell] = clump.blood[i];
            cells.Add(cell);
        }
    }
    #endregion

    #region SHOT AROUND
    /// <summary>
    /// Whether anything lies within some pixels of a straight path.
    /// </summary>
    public bool HasAny(Vector2Int from, Vector2Int to, int radius)
    {
        List<int> found = new();
        Find(from, to, radius, found, true);
        return found.Count > 0;
    }

    /// <summary>
    /// Takes out everything near a straight path, for it to fly off again. What lay on top of it drops down. Changed gets every pixel that
    /// isn't what it was.
    /// </summary>
    public List<MatterPixel> TakeOut(Vector2Int from, Vector2Int to, int radius, List<int> changed)
    {
        List<int> found = new();
        Find(from, to, radius, found, false);

        List<MatterPixel> taken = new();
        foreach (int cell in found)
        {
            Vector2Int pixel = new(cell % level.width + level.origin.x, cell / level.width + level.origin.y);
            taken.Add(new MatterPixel { cell = pixel, color = (byte)held[cell], blood = blood[cell] });
            held[cell] = 0;
            blood[cell] = 0;
            changed.Add(cell);
        }

        foreach (int cell in found) DropColumn(cell, changed);
        return taken;
    }

    private void Find(Vector2Int from, Vector2Int to, int radius, List<int> found, bool isOneEnough)
    {
        HashSet<int> seen = new();
        Vector2Int way = to - from;
        int count = math.max(1, math.max(math.abs(way.x), math.abs(way.y)));

        for (int i = 0; i <= count; i++)
        {
            int middleX = from.x + way.x * i / count;
            int middleY = from.y + way.y * i / count;

            for (int up = -radius; up <= radius; up++)
            {
                for (int across = -radius; across <= radius; across++)
                {
                    if (up * up + across * across > radius * radius + 1) continue;
                    if (!level.TryGetCell(middleX + across, middleY + up, out int cell) || held[cell] == 0 || !seen.Add(cell)) continue;

                    found.Add(cell);
                    if (isOneEnough) return;
                }
            }
        }
    }

    private void DropColumn(int emptied, List<int> changed)
    {
        int bottom = emptied;
        while (bottom >= level.width && held[bottom - level.width] == 0 && !level.solid[bottom - level.width]) bottom -= level.width;

        for (int cell = bottom; cell < held.Length && !level.solid[cell]; cell += level.width)
        {
            if (held[cell] == 0) continue;

            if (cell != bottom)
            {
                held[bottom] = held[cell];
                blood[bottom] = blood[cell];
                held[cell] = 0;
                blood[cell] = 0;
                changed.Add(cell);
                changed.Add(bottom);
            }

            bottom += level.width;
        }
    }
    #endregion
}
