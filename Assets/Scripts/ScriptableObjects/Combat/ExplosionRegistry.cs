using System.Collections.Generic;
using UnityEngine;

// Assets keep these as numbers, so new ones go at the end
public enum ExplosionID : byte
{
    Grenade,
    RPG,
    Rocket_Bounce,
    Blood_Rocket
}

[CreateAssetMenu(fileName = "ExplosionRegistry", menuName = "Scriptable Objects/Combat/ExplosionRegistry")]
public class ExplosionRegistry : ScriptableObject
{
    [System.Serializable]
    public struct Entry
    {
        public ExplosionID id;
        public ExplosionData data;
    }

    public List<Entry> entries = new();

    private Dictionary<ExplosionID, ExplosionData> lookup;

    void OnEnable()
    {
        lookup = null;
    }

    public ExplosionData Get(ExplosionID id)
    {
        if (lookup == null) BuildLookup();

        if (!lookup.TryGetValue(id, out ExplosionData data))
        {
            Debug.LogError("Explosion Data not found for ID: " + id);
            return null;
        }

        return data;
    }

    private void BuildLookup()
    {
        lookup = new Dictionary<ExplosionID, ExplosionData>();

        foreach (Entry entry in entries)
        {
            if (entry.data == null)
            {
                Debug.LogError("Explosion Data null for ID: " + entry.id);
                continue;
            }

            if (lookup.ContainsKey(entry.id))
            {
                Debug.LogError("Explosion Data Duplicate ID: " + entry.id);
                continue;
            }

            lookup.Add(entry.id, entry.data);
        }
    }
}
