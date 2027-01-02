using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;

// A MaterialData in whole numbers, so every machine gets the same flight
public readonly struct MatterMotion
{
    private const int Parts = 1000;

    public readonly int gravity; // Per tick, in MatterGrid.Steps
    public readonly int bounciness; // Parts of 256
    public readonly int rubbing; // The same. Of the speed it hits something with, what it loses along it. See Flight.Bounce
    public readonly int slide;
    public readonly int turnTicks;
    public readonly bool isLyingDown;
    public readonly int flowReach;
    public readonly int blastShare; // Parts of 256. Of the speed a blast gives to water, what it gives to this
    private readonly int weight; // In Parts, like the next two
    private readonly int bloodWeight;
    private readonly int airResistance;
    private readonly int bloodCapacity;

    public MatterMotion(MaterialData data, MatterConfig config, int newBloodCapacity)
    {
        gravity = Mathf.Max(1, Mathf.RoundToInt(MatterGrid.ToSteps(config.gravity) * Time.fixedDeltaTime));
        bounciness = Mathf.RoundToInt(data.bounciness * 256f);
        rubbing = Mathf.RoundToInt(data.friction * (1f + data.bounciness) * 256f);
        slide = Mathf.RoundToInt(data.slide * 256f);
        turnTicks = data.turnTicks;
        isLyingDown = data.isLyingDown;
        flowReach = Mathf.Max(1, data.flowReach);
        blastShare = Mathf.RoundToInt(256f / Mathf.Sqrt(data.weight));
        weight = Mathf.Max(1, Mathf.RoundToInt(data.weight * Parts));
        bloodWeight = Mathf.RoundToInt(config.bloodWeight * Parts);
        airResistance = Mathf.Max(1, Mathf.RoundToInt(data.airResistance * Parts));
        bloodCapacity = newBloodCapacity;
    }

    /// <summary>
    /// The speed at which air would take all of it within one tick. It's higher for heavy things, so for anything soaked with blood too.
    /// </summary>
    public int GetAirLimit(ClumpData clump)
    {
        long held = 0;
        foreach (ushort amount in clump.blood) held += math.min(BloodAmount.GetVolume(amount), bloodCapacity);

        long total = weight + bloodWeight * held / (bloodCapacity * clump.blood.Length);
        int stepsPerUnit = Mathf.RoundToInt(MatterGrid.Steps / PixelScale.UnitsPerPixel);
        return (int)math.min(int.MaxValue, stepsPerUnit * total / airResistance);
    }
}

// Where a clump is at the end of one tick
public struct ClumpStep
{
    public short x;
    public short y;
    public byte turn;
}

// Something a clump ran into on its way
public struct ClumpImpact
{
    public short tick;
    public float speed; // MatterGrid.Steps per tick
    public MaterialID surface;
}

/// <summary>
/// All matter lying in the level, one color per pixel. Nothing is ever taken out without being put somewhere else.
/// </summary>
public class MatterGrid
{
    public const int Steps = 256; // Positions and speeds count in this many steps per pixel

    private const int MostTicks = 500;
    private const int MostPixels = 256; // In one clump, as many places as its offsets can tell apart

    private readonly LevelPixels level;
    private readonly uint[] held; // The level's
    private readonly uint[] blood;

    // Squares of the level that may have something in them. It only saves time
    private const int TileSize = 16;
    private readonly bool[] tiles;
    private readonly int tilesWide;

    // How deep some pixels are buried: nothing is free closer than that. It only saves time, the result is the same without it
    private struct Buried
    {
        public int x;
        public int y;
        public int depth;
    }

    private const int MostBuried = 32;
    private readonly List<Buried> buried = new();
    private int nextBuried;

    // Of the clump that's flying right now
    private readonly int[][] turnedX = { new int[MostPixels], new int[MostPixels], new int[MostPixels], new int[MostPixels] };
    private readonly int[][] turnedY = { new int[MostPixels], new int[MostPixels], new int[MostPixels], new int[MostPixels] };
    private readonly List<ClumpStep> path = new();
    private int pixelCount;

    public static float ToSteps(float unitsPerSecond) { return unitsPerSecond * Time.fixedDeltaTime / PixelScale.UnitsPerPixel * Steps; }
    public uint Get(int cell) { return held[cell]; }
    public byte[] Pack() { return LevelPixels.Pack(held); }
    public void Unpack(byte[] packed)
    {
        buried.Clear();
        LevelPixels.Unpack(packed, held);
        MarkAllTiles();
    }

    public void Clear()
    {
        buried.Clear();
        System.Array.Clear(held, 0, held.Length);
        System.Array.Clear(tiles, 0, tiles.Length);
    }

    public MatterGrid(LevelPixels newLevel)
    {
        level = newLevel;
        held = level.matter;
        blood = level.blood;
        tilesWide = (level.width + TileSize - 1) / TileSize;
        tiles = new bool[tilesWide * ((level.height + TileSize - 1) / TileSize)];
        MarkAllTiles();
    }

    private void MarkTile(int cell) { tiles[cell / level.width / TileSize * tilesWide + cell % level.width / TileSize] = true; }

    private void MarkAllTiles()
    {
        System.Array.Clear(tiles, 0, tiles.Length);
        for (int cell = 0; cell < held.Length; cell++)
        {
            if (held[cell] != 0) MarkTile(cell);
        }
    }

    #region FLYING
    /// <summary>
    /// Follows a clump until it lies still and leaves it there. Returns where it was after each tick, the pixels it ended up in, and what
    /// it hit. Impacts can be null when nobody listens.
    /// </summary>
    public ClumpStep[] Drop(ClumpData clump, MatterMotion motion, List<int> cells, List<ClumpImpact> impacts)
    {
        ReadShape(clump);
        path.Clear();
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
        int airLimit = motion.GetAirLimit(clump);

        for (int tick = 0; tick < MostTicks && restTicks < 3; tick++)
        {
            velocityY -= motion.gravity;
            SlowByAir(airLimit, ref velocityX, ref velocityY);

            bool isTurning = motion.turnTicks > 0 && (tick + clump.seed) % motion.turnTicks == 0;
            if (isTurning && restTicks == 0 && Fits(x, y, turn + turnWay)) turn = (turn + turnWay) & 3;

            partX += velocityX;
            partY += velocityY;
            int moveX = partX >> 8; // Divided by Steps, always rounded down
            int moveY = partY >> 8;
            partX &= Steps - 1;
            partY &= Steps - 1;

            int startX = velocityX;
            int startY = velocityY;
            Move(motion, turn, moveX, moveY, ref x, ref y, ref velocityX, ref velocityY, out bool isBlockedX, out bool isBlockedY);
            if (impacts != null && (isBlockedX || isBlockedY)) impacts.Add(DescribeImpact(clump, x, y, turn, tick, isBlockedX ? startX : 0, isBlockedY ? startY : 0));

            // Falling too slowly to reach the next pixel in one tick still counts as lying there
            bool isLying = velocityY <= 0 && velocityY > -motion.gravity * 3 && !Fits(x, y - 1, turn);
            if (isLying) velocityY = 0;
            if (isLying) velocityX = velocityX * motion.slide / 256;
            restTicks = isLying && math.abs(velocityX) < Steps ? restTicks + 1 : 0;
            path.Add(new ClumpStep { x = (short)x, y = (short)y, turn = (byte)turn });
        }

        Slump(clump, motion, turn, motion.flowReach, ref x, ref y);
        if (motion.isLyingDown)
        {
            FallOver(clump, ref x, ref y, ref turn);
            Slump(clump, motion, turn, GetWidth(clump, turn), ref x, ref y);
        }

        Lay(clump, x, y, turn, cells);
        return path.ToArray();
    }

    // Twice as fast is slowed down four times as much, both ways alike. That's also what ends up holding it when it falls
    private static void SlowByAir(int airLimit, ref int velocityX, ref int velocityY)
    {
        int longer = math.max(math.abs(velocityX), math.abs(velocityY));
        int shorter = math.min(math.abs(velocityX), math.abs(velocityY));
        long speed = math.min(longer + shorter * 3 / 8, airLimit / 2); // Close enough to the real length, in whole numbers
        velocityX -= (int)(velocityX * speed / airLimit);
        velocityY -= (int)(velocityY * speed / airLimit);
    }

    // One pixel at a time, so nothing is skipped
    private void Move(MatterMotion motion, int turn, int moveX, int moveY, ref int x, ref int y, ref int velocityX, ref int velocityY, out bool isBlockedX, out bool isBlockedY)
    {
        isBlockedX = false;
        isBlockedY = false;
        int count = math.max(math.abs(moveX), math.abs(moveY));

        for (int i = 1; i <= count; i++)
        {
            int stepX = moveX * i / count - moveX * (i - 1) / count;
            int stepY = moveY * i / count - moveY * (i - 1) / count;

            if (stepX != 0 && !isBlockedX)
            {
                if (Fits(x + stepX, y, turn)) x += stepX;
                else isBlockedX = true;
            }

            if (stepY != 0 && !isBlockedY)
            {
                if (Fits(x, y + stepY, turn)) y += stepY;
                else isBlockedY = true;
            }
        }

        int hitX = isBlockedX ? velocityX : 0;
        int hitY = isBlockedY ? velocityY : 0;
        if (isBlockedX) velocityX = -velocityX * motion.bounciness / 256;
        if (isBlockedY) velocityY = -velocityY * motion.bounciness / 256;
        if (isBlockedX && !isBlockedY) velocityY = Rub(velocityY, hitX, motion);
        if (isBlockedY && !isBlockedX) velocityX = Rub(velocityX, hitY, motion);
        if (!isBlockedY) return;

        if (math.abs(velocityY) < motion.gravity * 3) velocityY = 0;
    }

    private static int Rub(int along, int into, MatterMotion motion)
    {
        int lost = math.min(math.abs(along), math.abs(into) * motion.rubbing / 256);
        return along > 0 ? along - lost : along + lost;
    }

    private ClumpImpact DescribeImpact(ClumpData clump, int x, int y, int turn, int tick, int speedX, int speedY)
    {
        Vector2Int way = math.abs(speedY) >= math.abs(speedX) ? new Vector2Int(0, speedY > 0 ? 1 : -1) : new Vector2Int(speedX > 0 ? 1 : -1, 0);
        MaterialID surface = MaterialID.Stone; // Everything the level is built of is hard
        for (int i = 0; i < clump.colors.Length; i++)
        {
            Vector2Int offset = clump.GetOffset(i, turn);
            if (!level.TryGetCell(x + offset.x + way.x, y + offset.y + way.y, out int cell) || held[cell] == 0) continue;

            surface = MatterColors.GetMaterial(held[cell]);
            break;
        }

        return new ClumpImpact { tick = (short)tick, speed = math.max(math.abs(speedX), math.abs(speedY)), surface = surface };
    }

    // Slides off anything steep, so matter makes heaps and not towers. Something wide has to slide farther to get off
    private void Slump(ClumpData clump, MatterMotion motion, int turn, int reach, ref int x, ref int y)
    {
        int airLimit = motion.GetAirLimit(clump);
        int side = (clump.seed & 2) == 0 ? 1 : -1;
        int speed = Steps; // At least one pixel per tick, and faster the longer it falls
        int part = 0;

        while (true)
        {
            if (Fits(x, y - 1, turn))
            {
                int none = 0;
                speed += motion.gravity;
                SlowByAir(airLimit, ref none, ref speed);
                speed = math.max(Steps, speed);
                for (part += speed; part >= Steps && Fits(x, y - 1, turn); part -= Steps) y--;
            }
            else
            {
                if (FindWayDown(x, y, turn, side, reach, out int steps)) x += side * steps;
                else if (FindWayDown(x, y, turn, -side, reach, out steps)) x -= side * steps;
                else return;

                speed = Steps;
                part = 0;
            }

            path.Add(new ClumpStep { x = (short)x, y = (short)y, turn = (byte)turn });
        }
    }

    private bool FindWayDown(int x, int y, int turn, int side, int reach, out int steps)
    {
        for (steps = 1; steps <= reach; steps++)
        {
            if (Fits(x + side * steps, y - 1, turn)) return true;
            if (!Fits(x + side * steps, y, turn)) return false;
        }

        return false;
    }

    private static int GetWidth(ClumpData clump, int turn)
    {
        int left = 0;
        int right = 0;
        for (int i = 0; i < clump.colors.Length; i++)
        {
            int offset = clump.GetOffset(i, turn).x;
            left = math.min(left, offset);
            right = math.max(right, offset);
        }

        return right - left + 1;
    }

    // Onto its long side, if there's room next to it
    private void FallOver(ClumpData clump, ref int x, ref int y, ref int turn)
    {
        Vector2Int min = Vector2Int.zero;
        Vector2Int max = Vector2Int.zero;
        for (int i = 0; i < clump.colors.Length; i++)
        {
            Vector2Int offset = clump.GetOffset(i, turn);
            min = Vector2Int.Min(min, offset);
            max = Vector2Int.Max(max, offset);
        }

        if (max.y - min.y <= max.x - min.x) return;

        int way = (clump.seed & 4) == 0 ? 1 : 3;
        for (int side = 0; side < 2; side++)
        {
            int newTurn = (turn + (side == 0 ? way : way ^ 2)) & 3;
            for (int up = 0; up <= max.y - min.y; up++)
            {
                if (!Fits(x, y + up, newTurn)) continue;

                y += up;
                turn = newTurn;
                path.Add(new ClumpStep { x = (short)x, y = (short)y, turn = (byte)turn });
                return;
            }
        }
    }

    // What is torn off inside a wall or a heap starts at the nearest open spot, above if it can
    private void MoveToFree(ClumpData clump, ref int x, ref int y)
    {
        int farthest = math.max(level.width, level.height) * 2;
        int startX = x;
        int startY = y;
        bool isAnyOpen = false;
        for (int radius = GetLeastDepth(x, y); radius <= farthest; radius++)
        {
            for (int up = radius; up >= -radius; up--)
            {
                int step = math.abs(up) == radius ? 1 : radius * 2;
                for (int across = -radius; across <= radius; across += step)
                {
                    if (!IsOpen(startX + across, startY + up)) continue; // Its first pixel has to fit anyway
                    if (!isAnyOpen) RememberDepth(startX, startY, radius);

                    isAnyOpen = true;
                    if (!Fits(x + across, y + up, 0)) continue;

                    x += across;
                    y += up;
                    return;
                }
            }
        }
    }

    private bool IsOpen(int x, int y) { return level.TryGetCell(x, y, out int cell) && !level.solid[cell] && held[cell] == 0; }

    // A neighbor can only be as much closer to the open as it is away. More matter only buries everything deeper, but as soon as some is
    // taken out all of this is forgotten
    private int GetLeastDepth(int x, int y)
    {
        int least = 0;
        foreach (Buried other in buried) least = math.max(least, other.depth - math.max(math.abs(x - other.x), math.abs(y - other.y)));
        return least;
    }

    private void RememberDepth(int x, int y, int depth)
    {
        const int worthIt = 3;
        if (depth < worthIt) return;

        Buried found = new() { x = x, y = y, depth = depth };
        if (buried.Count < MostBuried) buried.Add(found);
        else buried[nextBuried] = found;
        nextBuried = (nextBuried + 1) % MostBuried;
    }

    // Asked for more often than anything else, so it only looks at numbers that are ready
    private bool Fits(int x, int y, int turn)
    {
        int[] offsetsX = turnedX[turn & 3];
        int[] offsetsY = turnedY[turn & 3];
        int startX = x - level.origin.x;
        int startY = y - level.origin.y;
        int width = level.width;
        int height = level.height;
        bool[] solid = level.solid;
        for (int i = 0; i < pixelCount; i++)
        {
            int cellX = startX + offsetsX[i];
            int cellY = startY + offsetsY[i];
            if (cellX < 0 || cellX >= width || cellY < 0 || cellY >= height) return false;

            int cell = cellY * width + cellX;
            if (solid[cell] || held[cell] != 0) return false;
        }

        return true;
    }

    // Where its pixels are, turned all four ways
    private void ReadShape(ClumpData clump)
    {
        pixelCount = clump.colors.Length;
        for (int turn = 0; turn < 4; turn++)
        {
            for (int i = 0; i < pixelCount; i++)
            {
                Vector2Int offset = clump.GetOffset(i, turn);
                turnedX[turn][i] = offset.x;
                turnedY[turn][i] = offset.y;
            }
        }
    }

    private void Lay(ClumpData clump, int x, int y, int turn, List<int> cells)
    {
        for (int i = 0; i < clump.colors.Length; i++)
        {
            Vector2Int offset = clump.GetOffset(i, turn);
            if (!level.TryGetCell(x + offset.x, y + offset.y, out int cell)) continue;

            held[cell] = clump.colors[i];
            MarkTile(cell);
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
        if (!HasTile(from, to, radius)) return false;

        List<int> found = new();
        Find(from, to, radius, found, true);
        return found.Count > 0;
    }

    private bool HasTile(Vector2Int from, Vector2Int to, int radius)
    {
        Vector2Int min = Vector2Int.Min(from, to) - level.origin - Vector2Int.one * radius;
        Vector2Int max = Vector2Int.Max(from, to) - level.origin + Vector2Int.one * radius;
        int right = math.min(level.width - 1, max.x) / TileSize;
        int top = math.min(level.height - 1, max.y) / TileSize;
        if (max.x < 0 || max.y < 0) return false;

        for (int y = math.max(0, min.y) / TileSize; y <= top; y++)
        {
            for (int x = math.max(0, min.x) / TileSize; x <= right; x++)
            {
                if (tiles[y * tilesWide + x]) return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Takes out everything near a straight path, for it to fly off again. What lay on top of it drops down. Changed gets every pixel that
    /// isn't what it was.
    /// </summary>
    public List<MatterPixel> TakeOut(Vector2Int from, Vector2Int to, int radius, List<int> changed)
    {
        List<int> found = new();
        Find(from, to, radius, found, false);
        return TakeCells(found, changed);
    }

    /// <summary>
    /// The same with everything a blast gets to.
    /// </summary>
    public List<MatterPixel> TakeBlasted(BlastMap map, List<int> changed)
    {
        List<int> found = new();
        RectInt area = map.GetArea();
        for (int y = area.yMin; y < area.yMax; y++)
        {
            for (int x = area.xMin; x < area.xMax; x++)
            {
                if (level.TryGetCell(x, y, out int cell) && held[cell] != 0 && map.TryGetSteps(new Vector2Int(x, y), out _)) found.Add(cell);
            }
        }

        return TakeCells(found, changed);
    }

    private List<MatterPixel> TakeCells(List<int> found, List<int> changed)
    {
        buried.Clear();
        List<MatterPixel> taken = new();
        foreach (int cell in found)
        {
            Vector2Int pixel = new(cell % level.width + level.origin.x, cell / level.width + level.origin.y);
            taken.Add(new MatterPixel { cell = pixel, color = held[cell], blood = (ushort)blood[cell] });
            held[cell] = 0;
            blood[cell] = 0;
            changed.Add(cell);
        }

        foreach (int cell in found) DropColumn(cell, changed);
        return taken;
    }

    /// <summary>
    /// Takes out everything in an area but one material. What lay on top of it drops down.
    /// </summary>
    public List<MatterPixel> TakeArea(RectInt area, MaterialID kept, List<int> changed)
    {
        buried.Clear();
        List<MatterPixel> taken = new();
        List<int> found = new();
        for (int y = area.yMin; y < area.yMax; y++)
        {
            for (int x = area.xMin; x < area.xMax; x++)
            {
                if (!level.TryGetCell(x, y, out int cell) || held[cell] == 0 || MatterColors.GetMaterial(held[cell]) == kept) continue;

                taken.Add(new MatterPixel { cell = new Vector2Int(x, y), color = held[cell] });
                held[cell] = 0;
                blood[cell] = 0;
                found.Add(cell);
                changed.Add(cell);
            }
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
                MarkTile(bottom);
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
