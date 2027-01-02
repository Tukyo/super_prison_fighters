using UnityEngine;

// One look of a thing
[System.Serializable]
public struct CellVariant
{
    public string label;
    [Min(0)] public int price; // Cigarettes. For the first one it's the price of the thing itself, and the others cost this on top of that
    public ArenaPieceData piece;
}

/// <summary>
/// One thing for a cell, and every look it can have. The first one comes with it.
/// </summary>
[CreateAssetMenu(fileName = "CellItemData", menuName = "Scriptable Objects/Cell/CellItemData")]
public class CellItemData : ScriptableObject
{
    public string label; // It's in the save file, so changing it loses what was bought
    public CellVariant[] variants;
}
