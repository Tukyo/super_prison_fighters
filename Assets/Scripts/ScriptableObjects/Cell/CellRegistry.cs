using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Every place in a cell, and what shows there.
/// </summary>
[CreateAssetMenu(fileName = "CellRegistry", menuName = "Scriptable Objects/Cell/CellRegistry")]
public class CellRegistry : ScriptableObject
{
    [System.Serializable]
    public struct Entry
    {
        public CellSlot id;
        public CellSlotData data;
    }

    public List<Entry> entries = new();

    private Dictionary<CellSlot, CellSlotData> lookup;

    void OnEnable()
    {
        lookup = null;
    }

    public CellSlotData Get(CellSlot id)
    {
        if (lookup == null) BuildLookup();

        if (!lookup.TryGetValue(id, out CellSlotData data))
        {
            Debug.LogError("Cell Slot Data not found for ID: " + id);
            return null;
        }

        return data;
    }

    private void BuildLookup()
    {
        lookup = new Dictionary<CellSlot, CellSlotData>();

        foreach (Entry entry in entries)
        {
            if (entry.data == null)
            {
                Debug.LogError("Cell Slot Data null for ID: " + entry.id);
                continue;
            }

            if (lookup.ContainsKey(entry.id))
            {
                Debug.LogError("Cell Slot Data Duplicate ID: " + entry.id);
                continue;
            }

            lookup.Add(entry.id, entry.data);
        }
    }

    // What everyone starts with
    public CellLook CreateFirstLook()
    {
        CellLook look = CellLook.CreateEmpty();
        for (int i = 0; i < CellLook.SlotCount; i++)
        {
            if (Get((CellSlot)i).isRequired) look.items[i] = 1;
        }

        return look;
    }

    // Another player's cell can come from another version of the game. What this one doesn't have stays as everyone starts
    public CellLook KeepWhatExists(CellLook sent)
    {
        CellLook look = CreateFirstLook();
        int count = Mathf.Min(CellLook.SlotCount, Mathf.Min(sent.items.Length, sent.variants.Length));
        for (int i = 0; i < count; i++)
        {
            CellItemData[] items = Get((CellSlot)i).items;
            int item = sent.items[i];
            if (item > items.Length) continue;

            bool hasVariant = item > 0 && sent.variants[i] < items[item - 1].variants.Length;
            look.Set((CellSlot)i, item, hasVariant ? sent.variants[i] : 0);
        }

        return look;
    }

    public bool IsPossible(CellLook look, CellSlot slot)
    {
        CellSlotData data = Get(slot);
        return !data.needsIt || look.items[(int)data.partOf] != 0;
    }

    // Nothing while the slot is empty, or what it needs isn't there
    public ArenaPieceData GetPiece(CellLook look, CellSlot slot)
    {
        int item = look.items[(int)slot];
        if (item == 0 || !IsPossible(look, slot)) return null;

        return Get(slot).items[item - 1].variants[look.variants[(int)slot]].piece;
    }
}
