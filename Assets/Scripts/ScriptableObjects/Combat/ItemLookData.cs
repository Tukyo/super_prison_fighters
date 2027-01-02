using System.Collections.Generic;
using UnityEngine;

// What a part is, so other things can find it. A laser sight goes on the frame, a camo can leave the grip alone
public enum ItemPartID
{
    Frame,
    Slide,
    Barrel,
    Magazine,
    Handle,
    Blade,
    Head,
    Stock,
    Fore_End, // Where the front hand holds a long gun
    Lever, // Of a grenade
    Light,
    Scope
}

public enum ItemPartShown
{
    Always,
    With_Magazine,
    While_Open, // With the slide back
    While_Closed // Gone once it's fired, like the rocket in an RPG
}

/// <summary>
/// One part of something he can hold. A pixel is 0 when empty, otherwise 1 + color * 4 + shade, with the item's own colors.
/// </summary>
[System.Serializable]
public struct ItemPart
{
    public ItemPartID id;
    public ItemPartShown shown;
    public Vector2Int openShift; // Pixels it moves while open
    public RectInt area; // On the weapon's canvas, from the bottom left
    [HideInInspector] public byte[] pixels; // Row by row from the bottom
}

// What is painted in one go, such as the wood of a bat on its handle and its head
[System.Serializable]
public struct PaintZone
{
    [System.Serializable]
    public struct Cover
    {
        public ItemPartID part;
        public int color; // Of the item's own colors. Every pixel of the part in that color gets painted
    }

    public string label;
    public Cover[] covers;
    public PaintData[] paints; // What it can have. A new one goes at the end, because weapons remember their place in here
}

// Every part in its place, in the numbers of a body's palette
public class ItemDrawing
{
    public readonly byte[] pixels = new byte[PixelBody.CanvasWidth * PixelBody.CanvasHeight];
    public RectInt bounds;

    // The average place of its pixels, on the canvas
    public Vector2 GetBalance()
    {
        Vector2 sum = Vector2.zero;
        int count = 0;
        for (int i = 0; i < pixels.Length; i++)
        {
            if (pixels[i] == 0) continue;

            sum += new Vector2(i % PixelBody.CanvasWidth + 0.5f, i / PixelBody.CanvasWidth + 0.5f);
            count++;
        }

        return sum / count;
    }

    // Pixels from the body's centre, like its joints
    public Vector2 GetMiddle() { return bounds.center - PixelBody.CanvasCenter; }
}

/// <summary>
/// How something he can hold looks. Later parts lie over earlier ones.
/// </summary>
[CreateAssetMenu(fileName = "ItemLookData", menuName = "Scriptable Objects/Combat/ItemLookData")]
public class ItemLookData : ScriptableObject
{
    [Header("Drawing")]
    public ItemPart[] parts;
    public PixelColors[] colors; // Up to 8
    public PaintZone[] zones;

    [System.NonSerialized] private Dictionary<uint, ItemDrawing[]> drawings; // By paint, then by open and magazine

    void OnEnable() { drawings = null; }
    void OnValidate() { drawings = null; }

    // The same one every time, until its state changes
    public ItemDrawing GetDrawing(bool isOpen, bool hasMagazine, uint paint)
    {
        drawings ??= new Dictionary<uint, ItemDrawing[]>();
        if (!drawings.TryGetValue(paint, out ItemDrawing[] painted))
        {
            painted = new ItemDrawing[4];
            drawings.Add(paint, painted);
        }

        int index = (isOpen ? 1 : 0) + (hasMagazine ? 2 : 0);
        return painted[index] ??= Draw(isOpen, hasMagazine, paint);
    }

    public ItemDrawing GetShape() { return GetDrawing(false, true, 0); } // Plain, at rest

    /// <summary>
    /// A small picture of one zone with a paint on it, and as much of the rest as fits around it.
    /// </summary>
    public void PaintPicture(uint paint, int zone, Color32[] picture, Vector2Int size, Color32 background)
    {
        ItemDrawing drawing = GetDrawing(false, true, paint);
        Vector2Int corner = Vector2Int.RoundToInt(FindZoneMiddle(zone) - (Vector2)size * 0.5f);
        for (int i = 0; i < picture.Length; i++)
        {
            Vector2Int cell = corner + new Vector2Int(i % size.x, i / size.x);
            bool isOnCanvas = cell.x >= 0 && cell.y >= 0 && cell.x < PixelBody.CanvasWidth && cell.y < PixelBody.CanvasHeight;
            byte shade = isOnCanvas ? drawing.pixels[cell.y * PixelBody.CanvasWidth + cell.x] : (byte)0;
            picture[i] = shade == 0 ? background : GetColor(shade - PixelBody.FirstItemShade, paint, cell);
        }
    }

    // Every pixel of it, from its bottom left corner at rest, for whatever draws it without a body
    public void ListPixels(bool isOpen, bool hasMagazine, uint paint, List<Vector2Int> cells, List<Color32> shown)
    {
        cells.Clear();
        shown.Clear();
        ItemDrawing drawing = GetDrawing(isOpen, hasMagazine, paint);
        Vector2Int corner = GetShape().bounds.min;
        for (int i = 0; i < drawing.pixels.Length; i++)
        {
            if (drawing.pixels[i] == 0) continue;

            Vector2Int cell = new(i % PixelBody.CanvasWidth, i / PixelBody.CanvasWidth);
            cells.Add(cell - corner);
            shown.Add(GetColor(drawing.pixels[i] - PixelBody.FirstItemShade, paint, cell));
        }
    }

    private Vector2 FindZoneMiddle(int zone)
    {
        Vector2 min = Vector2.positiveInfinity;
        Vector2 max = Vector2.negativeInfinity;
        foreach (ItemPart part in parts)
        {
            for (int i = 0; i < part.pixels.Length; i++)
            {
                if (part.pixels[i] == 0 || !IsCovered(zone, part.id, (part.pixels[i] - 1) / PixelBody.ShadesPerRamp)) continue;

                Vector2 cell = part.area.position + new Vector2(i % part.area.width, i / part.area.width);
                min = Vector2.Min(min, cell);
                max = Vector2.Max(max, cell + Vector2.one);
            }
        }

        return (min + max) * 0.5f;
    }

    private bool IsCovered(int zone, ItemPartID part, int color) { return System.Array.Exists(zones[zone].covers, cover => cover.part == part && cover.color == color); }

    private Color32 GetColor(int number, uint paint, Vector2Int cell)
    {
        int ramp = number / PixelBody.ShadesPerRamp;
        int shade = number % PixelBody.ShadesPerRamp;
        if (ramp < colors.Length) return colors[ramp].Get(shade);

        PaintData painted = GetPaint(paint, (ramp - colors.Length) / 2);
        bool isAccent = (ramp - colors.Length) % 2 == 1;
        Color color = (isAccent ? painted.accent : painted.color).Get(shade);
        return painted.finish == PaintFinish.Holographic ? color * FoilPicture.Get(cell) : color;
    }

    // Null when that zone is plain
    public PaintData GetPaint(uint paint, int zone)
    {
        int number = WeaponPaint.Get(paint, zone);
        return number == 0 || number > zones[zone].paints.Length ? null : zones[zone].paints[number - 1];
    }

    // Painted zones come after the item's own colors, each with the paint's color and then its accent
    public int GetPaintedColor(int zone, bool isAccent) { return colors.Length + zone * 2 + (isAccent ? 1 : 0); }

    // The rows of the canvas a part is on. Empty if it has no such part
    public RectInt GetArea(ItemPartID id)
    {
        foreach (ItemPart part in parts)
        {
            if (part.id == id) return part.area;
        }

        return new RectInt();
    }

    private ItemDrawing Draw(bool isOpen, bool hasMagazine, uint paint)
    {
        ItemDrawing drawing = new();
        foreach (ItemPart part in parts)
        {
            if (part.shown == ItemPartShown.With_Magazine && !hasMagazine) continue;
            if (part.shown == ItemPartShown.While_Open && !isOpen) continue;
            if (part.shown == ItemPartShown.While_Closed && isOpen) continue;

            AddPart(drawing, part, isOpen ? part.openShift : Vector2Int.zero, paint);
        }

        FindBounds(drawing);
        return drawing;
    }

    private void AddPart(ItemDrawing drawing, ItemPart part, Vector2Int shift, uint paint)
    {
        for (int i = 0; i < part.pixels.Length; i++)
        {
            if (part.pixels[i] == 0) continue;

            int x = part.area.x + shift.x + i % part.area.width;
            int y = part.area.y + shift.y + i / part.area.width;
            drawing.pixels[y * PixelBody.CanvasWidth + x] = (byte)(PixelBody.FirstItemShade + PaintPixel(part, i, paint));
        }
    }

    // Keeps its shade, so a painted part is as round or as flat as a plain one
    private int PaintPixel(ItemPart part, int pixel, uint paint)
    {
        int number = part.pixels[pixel] - 1;
        int color = number / PixelBody.ShadesPerRamp;
        for (int i = 0; i < zones.Length; i++)
        {
            PaintData painted = GetPaint(paint, i);
            if (painted == null || !IsCovered(i, part.id, color)) continue;

            bool isAccent = painted.IsAccent(pixel % part.area.width, pixel / part.area.width);
            return GetPaintedColor(i, isAccent) * PixelBody.ShadesPerRamp + number % PixelBody.ShadesPerRamp;
        }

        return number;
    }

    private static void FindBounds(ItemDrawing drawing)
    {
        Vector2Int min = new(PixelBody.CanvasWidth, PixelBody.CanvasHeight);
        Vector2Int max = Vector2Int.zero;
        for (int i = 0; i < drawing.pixels.Length; i++)
        {
            if (drawing.pixels[i] == 0) continue;

            Vector2Int cell = new(i % PixelBody.CanvasWidth, i / PixelBody.CanvasWidth);
            min = Vector2Int.Min(min, cell);
            max = Vector2Int.Max(max, cell + Vector2Int.one);
        }

        drawing.bounds = new RectInt(min, max - min);
    }
}
