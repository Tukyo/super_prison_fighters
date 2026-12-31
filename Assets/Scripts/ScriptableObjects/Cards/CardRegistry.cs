using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "CardRegistry", menuName = "Scriptable Objects/Cards/CardRegistry")]
public class CardRegistry : ScriptableObject
{
    [System.Serializable]
    public struct Entry
    {
        public CardID id;
        public CardData data;
    }

    public List<Entry> entries = new();

    private Dictionary<CardID, CardData> lookup;

    void OnEnable()
    {
        lookup = null;
    }

    public CardData Get(CardID id)
    {
        if (lookup == null) BuildLookup();

        if (!lookup.TryGetValue(id, out CardData data))
        {
            Debug.LogError("Card Data not found for ID: " + id);
            return null;
        }

        return data;
    }

    private void BuildLookup()
    {
        lookup = new Dictionary<CardID, CardData>();

        foreach (Entry entry in entries)
        {
            if (entry.data == null)
            {
                Debug.LogError("Card Data null for ID: " + entry.id);
                continue;
            }

            if (lookup.ContainsKey(entry.id))
            {
                Debug.LogError("Card Data Duplicate ID: " + entry.id);
                continue;
            }

            lookup.Add(entry.id, entry.data);
        }
    }
}
