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
    Head
}

public enum ItemPartShown
{
    Always,
    With_Magazine,
    While_Open // With the slide back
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

// Every part in its place, in the numbers of a body's palette
public class ItemDrawing
{
    public readonly byte[] pixels = new byte[PixelBody.CanvasWidth * PixelBody.CanvasHeight];
    public RectInt bounds;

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

    [System.NonSerialized] private ItemDrawing[] drawings; // By open and magazine

    void OnEnable() { drawings = null; }
    void OnValidate() { drawings = null; }

    // The same one every time, until its state changes
    public ItemDrawing GetDrawing(bool isOpen, bool hasMagazine)
    {
        drawings ??= new ItemDrawing[4];
        int index = (isOpen ? 1 : 0) + (hasMagazine ? 2 : 0);
        return drawings[index] ??= Draw(isOpen, hasMagazine);
    }

    // The rows of the canvas a part is on. Empty if it has no such part
    public RectInt GetArea(ItemPartID id)
    {
        foreach (ItemPart part in parts)
        {
            if (part.id == id) return part.area;
        }

        return new RectInt();
    }

    private ItemDrawing Draw(bool isOpen, bool hasMagazine)
    {
        ItemDrawing drawing = new();
        foreach (ItemPart part in parts)
        {
            if (part.shown == ItemPartShown.With_Magazine && !hasMagazine) continue;
            if (part.shown == ItemPartShown.While_Open && !isOpen) continue;

            AddPart(drawing, part, isOpen ? part.openShift : Vector2Int.zero);
        }

        FindBounds(drawing);
        return drawing;
    }

    private static void AddPart(ItemDrawing drawing, ItemPart part, Vector2Int shift)
    {
        for (int i = 0; i < part.pixels.Length; i++)
        {
            if (part.pixels[i] == 0) continue;

            int x = part.area.x + shift.x + i % part.area.width;
            int y = part.area.y + shift.y + i / part.area.width;
            drawing.pixels[y * PixelBody.CanvasWidth + x] = (byte)(PixelBody.FirstItemShade + part.pixels[i] - 1);
        }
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
