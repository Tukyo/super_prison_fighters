using System.Collections.Generic;
using Unity.Mathematics;
using Unity.Netcode;
using UnityEngine;

// One pixel of matter before it's part of a clump. Only pixels of the same group can hang together, and a group below 0 always does
public struct MatterPixel
{
    public int group;
    public Vector2Int cell;
    public uint color; // See MatterColors
    public ushort blood; // Milliliters it soaked up
}

// A few pixels that fly and land as one. Every machine follows it to the same spot
public struct ClumpData : INetworkSerializable
{
    public const int Reach = 7; // Pixels a clump can stretch from its first one

    public short x; // Its first pixel, counted from the middle of the world
    public short y;
    public short velocityX; // MatterGrid.Steps per tick
    public short velocityY;
    public byte seed;
    public byte[] offsets; // From the first pixel, four bits each way
    public uint[] colors;
    public ushort[] blood;
    public bool isHot; // Glows for a moment. Only for show

    private const byte Bloody = 1; // What it says about itself, when it's sent
    private const byte Hot = 2;

    public void SetOffset(int index, int offsetX, int offsetY) { offsets[index] = (byte)((offsetX + 8) * 16 + offsetY + 8); }

    // Turned that many quarters
    public readonly Vector2Int GetOffset(int index, int turn)
    {
        int offsetX = offsets[index] / 16 - 8;
        int offsetY = offsets[index] % 16 - 8;
        return Turn(new Vector2Int(offsetX, offsetY), turn);
    }

    public static Vector2Int Turn(Vector2Int offset, int turn)
    {
        switch (turn & 3)
        {
            case 1: return new Vector2Int(-offset.y, offset.x);
            case 2: return new Vector2Int(-offset.x, -offset.y);
            case 3: return new Vector2Int(offset.y, -offset.x);
            default: return offset;
        }
    }

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref x);
        serializer.SerializeValue(ref y);
        serializer.SerializeValue(ref velocityX);
        serializer.SerializeValue(ref velocityY);
        serializer.SerializeValue(ref seed);
        serializer.SerializeValue(ref offsets);
        serializer.SerializeValue(ref colors);

        byte flags = (byte)((serializer.IsWriter && IsBloody() ? Bloody : 0) | (isHot ? Hot : 0));
        serializer.SerializeValue(ref flags);
        isHot = (flags & Hot) != 0;
        if ((flags & Bloody) != 0) serializer.SerializeValue(ref blood);
        else if (serializer.IsReader) blood = new ushort[colors.Length];
    }

    private readonly bool IsBloody()
    {
        foreach (ushort amount in blood)
        {
            if (amount > 0) return true;
        }

        return false;
    }

    /// <summary>
    /// Splits loose pixels into clumps of one material that touch each other. Returns which pixels each clump gets.
    /// </summary>
    public static List<List<int>> Divide(List<MatterPixel> pixels, MaterialRegistry materials, uint seed)
    {
        Dictionary<int3, int> free = new();
        for (int i = 0; i < pixels.Count; i++) free[GetKey(pixels[i], 0, 0)] = i;

        List<List<int>> clumps = TakeWholeGroups(pixels, free);
        for (int i = 0; i < pixels.Count; i++)
        {
            if (!free.Remove(GetKey(pixels[i], 0, 0))) continue;

            MaterialID material = MatterColors.GetMaterial(pixels[i].color);
            IntRange sizes = materials.Get(material).clumpSize;
            int size = sizes.Min + (int)(math.hash(new uint2(seed, (uint)i)) % (uint)(sizes.Max - sizes.Min + 1));
            List<int> clump = new() { i };

            for (int next = 0; next < clump.Count; next++)
            {
                for (int side = 0; side < 4 && clump.Count < size; side++)
                {
                    Vector2Int step = Turn(Vector2Int.right, side);
                    int3 key = GetKey(pixels[clump[next]], step.x, step.y);
                    if (!free.TryGetValue(key, out int neighbor)) continue;
                    if (MatterColors.GetMaterial(pixels[neighbor].color) != material) continue;

                    Vector2Int away = pixels[neighbor].cell - pixels[i].cell;
                    if (math.abs(away.x) > Reach || math.abs(away.y) > Reach) continue;

                    free.Remove(key);
                    clump.Add(neighbor);
                }
            }

            clumps.Add(clump);
        }

        return clumps;
    }

    // Hats and masks, starting from the pixel closest to their middle
    private static List<List<int>> TakeWholeGroups(List<MatterPixel> pixels, Dictionary<int3, int> free)
    {
        List<List<int>> clumps = new();
        for (int group = -1; group >= -2; group--)
        {
            List<int> members = new();
            Vector2 middle = Vector2.zero;
            for (int i = 0; i < pixels.Count; i++)
            {
                if (pixels[i].group != group) continue;

                members.Add(i);
                middle += pixels[i].cell;
            }

            if (members.Count == 0) continue;

            middle /= members.Count;
            members.Sort((a, b) => (pixels[a].cell - middle).sqrMagnitude.CompareTo((pixels[b].cell - middle).sqrMagnitude));
            Vector2Int first = pixels[members[0]].cell;
            members.RemoveAll(i => math.abs(pixels[i].cell.x - first.x) > Reach || math.abs(pixels[i].cell.y - first.y) > Reach);
            foreach (int i in members) free.Remove(GetKey(pixels[i], 0, 0));
            clumps.Add(members);
        }

        return clumps;
    }

    private static int3 GetKey(MatterPixel pixel, int stepX, int stepY) { return new int3(pixel.group, pixel.cell.x + stepX, pixel.cell.y + stepY); }
}

/// <summary>
/// Matter keeps the color it had on the body, together with what it's made of. 0 is no matter at all.
/// </summary>
public static class MatterColors
{
    public static uint Pack(Color32 color, MaterialID material) { return color.r | (uint)color.g << 8 | (uint)color.b << 16 | (uint)(material + 1) << 24; }
    public static MaterialID GetMaterial(uint color) { return (MaterialID)(color >> 24) - 1; }
    public static Color32 GetColor(uint color) { return new Color32((byte)color, (byte)(color >> 8), (byte)(color >> 16), (byte)(color >> 24)); }
}
