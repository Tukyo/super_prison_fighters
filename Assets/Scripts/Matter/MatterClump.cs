using System.Collections.Generic;
using Unity.Mathematics;
using Unity.Netcode;
using UnityEngine;

// One pixel of matter before it's part of a clump. Only pixels of the same group can hang together
public struct MatterPixel
{
    public int group;
    public Vector2Int cell;
    public byte color; // See MatterColors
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
    public byte[] colors;
    public ushort[] blood;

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

        bool isBloody = serializer.IsWriter && IsBloody();
        serializer.SerializeValue(ref isBloody);
        if (isBloody) serializer.SerializeValue(ref blood);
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
    public static List<List<int>> Divide(List<MatterPixel> pixels, MatterRegistry materials, uint seed)
    {
        Dictionary<int3, int> free = new();
        for (int i = 0; i < pixels.Count; i++) free[GetKey(pixels[i], 0, 0)] = i;

        List<List<int>> clumps = new();
        for (int i = 0; i < pixels.Count; i++)
        {
            if (!free.Remove(GetKey(pixels[i], 0, 0))) continue;

            SurfaceID material = MatterColors.GetMaterial(pixels[i].color);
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

    private static int3 GetKey(MatterPixel pixel, int stepX, int stepY) { return new int3(pixel.group, pixel.cell.x + stepX, pixel.cell.y + stepY); }
}

/// <summary>
/// Matter keeps the color it had on the body: a shade of a PixelRamp, or for jumpsuits, a shade of that player's own.
/// </summary>
public static class MatterColors
{
    public const int Count = 256;

    private const int FirstJumpsuit = 64; // Below it are the shades PixelBody uses
    private const int Shades = 4;

    public static byte Get(byte bodyShade, int lookIndex, PlayerLookConfig look)
    {
        int shade = bodyShade - 1;
        if (shade / Shades != (int)PixelRamp.Jumpsuit) return bodyShade;

        int jumpsuit = lookIndex == PlayerLookConfig.DummyIndex ? look.jumpsuits.Length : lookIndex % look.jumpsuits.Length;
        return (byte)(FirstJumpsuit + jumpsuit * Shades + shade % Shades);
    }

    public static SurfaceID GetMaterial(int color)
    {
        return color >= FirstJumpsuit ? SurfaceID.Cloth : PixelBody.GetMaterial((PixelRamp)((color - 1) / Shades));
    }

    public static Texture2D CreatePalette(PlayerLookConfig look)
    {
        Texture2D palette = new(Count, 1, TextureFormat.RGBA32, false);
        for (int i = 0; i < look.ramps.Length; i++) SetRamp(palette, 1 + i * Shades, look.ramps[i]);
        for (int i = 0; i < look.jumpsuits.Length; i++) SetRamp(palette, FirstJumpsuit + i * Shades, look.jumpsuits[i]);
        SetRamp(palette, FirstJumpsuit + look.jumpsuits.Length * Shades, look.dummyJumpsuit);
        palette.Apply(false);
        return palette;
    }

    private static void SetRamp(Texture2D palette, int first, PixelColors colors)
    {
        palette.SetPixel(first, 0, colors.dark);
        palette.SetPixel(first + 1, 0, colors.mid);
        palette.SetPixel(first + 2, 0, colors.light);
        palette.SetPixel(first + 3, 0, colors.bright);
    }
}
