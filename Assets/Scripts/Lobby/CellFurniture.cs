using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Everything someone put in his cell, drawn in its place. Its position is the left end of the floor.
/// </summary>
public class CellFurniture : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private CellRegistry registry;
    [SerializeField] private ArenaPiece piecePrefab;

    [Header("Settings")]
    [SerializeField] private bool isInBlock; // A cell of the lobby, which isn't as wide

    private const int FrontOrder = 10; // Added to what's in front of the blurred room
    private const int RoomLayer = 0;
    private const int FrontLayer = 5; // The picture of the blurred room leaves it out

    private readonly Dictionary<CellSlot, ArenaPiece> pieces = new();
    private bool hasFront;
    private CellSlot front;

    public void Show(CellLook look)
    {
        for (int i = 0; i < CellLook.SlotCount; i++)
        {
            CellSlot slot = (CellSlot)i;
            ArenaPieceData data = registry.GetPiece(look, slot);
            if (data != null) Place(slot, data, look);
            else if (pieces.TryGetValue(slot, out ArenaPiece unused)) unused.gameObject.SetActive(false);
        }
    }

    // Everything that belongs together stays sharp while the rest of the room is blurred
    public void BringToFront(CellSlot slot)
    {
        hasFront = true;
        front = registry.Get(slot).partOf;
    }

    public void PutBack() { hasFront = false; }

    private void Place(CellSlot slot, ArenaPieceData data, CellLook look)
    {
        if (!pieces.TryGetValue(slot, out ArenaPiece piece))
        {
            piece = Instantiate(piecePrefab, transform);
            piece.name = slot.ToString();
            pieces.Add(slot, piece);
        }

        CellSlotData slotData = registry.Get(slot);
        Vector2Int place = isInBlock ? slotData.blockPlace : slotData.roomPlace;
        place -= Vector2Int.FloorToInt(Vector2.Scale(slotData.pivot, data.size));
        if (slotData.isOnTop) place.y += registry.GetPiece(look, slotData.partOf).size.y;

        piece.transform.localPosition = (Vector2)place * PixelScale.UnitsPerPixel;
        piece.gameObject.SetActive(true);
        piece.Set(data, Vector2Int.zero, false);

        bool isInFront = hasFront && slotData.partOf == front;
        piece.gameObject.layer = isInFront ? FrontLayer : RoomLayer;
        if (isInFront) piece.GetComponent<MeshRenderer>().sortingOrder += FrontOrder;
    }
}
