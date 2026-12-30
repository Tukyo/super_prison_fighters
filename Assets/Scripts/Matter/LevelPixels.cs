using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The level as whole pixels: which are solid, the loose matter lying in the open ones, and the blood in both. The same on every machine.
/// </summary>
public class LevelPixels
{
    public readonly Vector2Int origin; // The bottom left pixel, counted from the middle of the world
    public readonly int width;
    public readonly int height;
    public readonly bool[] solid;
    public readonly bool[] backdrop; // Something right behind the open pixels that takes blood, like the title's wall. Empty in the arena
    public readonly uint[] matter; // MatterColors, 0 when empty
    public readonly uint[] blood; // Milliliters

    public int Count { get { return solid.Length; } }

    public LevelPixels(LayerMask layers)
    {
        List<Collider2D> blocks = new();
        Bounds bounds = default;
        foreach (Surface surface in Object.FindObjectsByType<Surface>(FindObjectsSortMode.None))
        {
            bool isPart = (layers & (1 << surface.gameObject.layer)) != 0;
            if (!isPart || !surface.TryGetComponent(out Collider2D block)) continue;

            if (blocks.Count == 0) bounds = block.bounds;
            bounds.Encapsulate(block.bounds);
            blocks.Add(block);
        }

        origin = Vector2Int.FloorToInt(bounds.min / PixelScale.UnitsPerPixel);
        Vector2Int size = Vector2Int.CeilToInt(bounds.max / PixelScale.UnitsPerPixel) - origin;
        width = Mathf.Max(1, size.x);
        height = Mathf.Max(1, size.y);
        solid = new bool[width * height];
        backdrop = new bool[solid.Length];
        matter = new uint[solid.Length];
        blood = new uint[solid.Length];
        foreach (Collider2D block in blocks) MarkSolid(block);
    }

    private void MarkSolid(Collider2D block)
    {
        Vector2Int from = Vector2Int.FloorToInt(block.bounds.min / PixelScale.UnitsPerPixel) - origin;
        Vector2Int to = Vector2Int.CeilToInt(block.bounds.max / PixelScale.UnitsPerPixel) - origin;

        for (int y = from.y; y < to.y; y++)
        {
            for (int x = from.x; x < to.x; x++)
            {
                Vector2 middle = new Vector2(origin.x + x + 0.5f, origin.y + y + 0.5f) * PixelScale.UnitsPerPixel;
                if (block.OverlapPoint(middle)) solid[y * width + x] = true;
            }
        }
    }

    // From a pixel counted from the middle of the world
    public bool TryGetCell(int x, int y, out int cell)
    {
        int cellX = x - origin.x;
        int cellY = y - origin.y;
        cell = cellY * width + cellX;
        return cellX >= 0 && cellX < width && cellY >= 0 && cellY < height;
    }

    #region PACKING
    /// <summary>
    /// A number for every pixel, as stretches of equal ones: how many, then which number. For someone who joins late.
    /// </summary>
    public static byte[] Pack(uint[] numbers)
    {
        List<byte> packed = new();
        for (int first = 0; first < numbers.Length;)
        {
            int next = first + 1;
            while (next < numbers.Length && numbers[next] == numbers[first]) next++;

            PackNumber((uint)(next - first), packed);
            PackNumber(numbers[first], packed);
            first = next;
        }

        return packed.ToArray();
    }

    public static void Unpack(byte[] packed, uint[] numbers)
    {
        int read = 0;
        int cell = 0;
        while (read < packed.Length)
        {
            uint count = UnpackNumber(packed, ref read);
            uint number = UnpackNumber(packed, ref read);
            for (uint i = 0; i < count; i++, cell++) numbers[cell] = number;
        }
    }

    // Small numbers take one byte, bigger ones more
    private static void PackNumber(uint number, List<byte> packed)
    {
        while (number >= 128)
        {
            packed.Add((byte)(number % 128 + 128));
            number /= 128;
        }

        packed.Add((byte)number);
    }

    private static uint UnpackNumber(byte[] packed, ref int read)
    {
        uint number = 0;
        uint scale = 1;
        while (packed[read] >= 128)
        {
            number += (uint)(packed[read] - 128) * scale;
            scale *= 128;
            read++;
        }

        number += packed[read] * scale;
        read++;
        return number;
    }
    #endregion
}
