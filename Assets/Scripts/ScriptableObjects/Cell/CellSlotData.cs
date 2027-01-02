using UnityEngine;

// Every place in a cell that something can go
public enum CellSlot
{
    Ceiling,
    Pipe,
    Window_Frame,
    Window_View,
    Big_Wall,
    Small_Wall,
    Shelf,
    On_The_Shelf,
    Writing,
    Mirror,
    Sink,
    Toilet,
    Paper,
    Corner,
    On_The_Corner,
    Bed_Frame,
    Blanket,
    Pillow,
    On_The_Bed,
    Under_The_Bed,
    Floor
}

/// <summary>
/// One place in a cell: where it is, and everything that can go there. A new item only has to be added to the list.
/// </summary>
[CreateAssetMenu(fileName = "CellSlotData", menuName = "Scriptable Objects/Cell/CellSlotData")]
public class CellSlotData : ScriptableObject
{
    public string label;
    public bool isRequired; // Never empty. Everyone starts with the first look of the first item
    public CellItemData[] items;

    [Header("Belonging Together")]
    public CellSlot partOf; // What it's in, on or under. Itself when it's on its own
    public bool needsIt; // Only shows, and can only be picked, with something there
    public bool isOnTop; // Stands on it, however high that is

    [Header("Place")]
    // Pixels from the left end of the floor
    public Vector2Int roomPlace; // In your cell
    public Vector2Int blockPlace; // In a cell of the lobby, which isn't as wide
    public Vector2 pivot; // Which point of the drawing goes there, 0 to 1

    [Header("Photos")]
    public Vector2 photoPivot = new(0.5f, 0.5f); // Which part of it shows when it's too big, 0 to 1
}
