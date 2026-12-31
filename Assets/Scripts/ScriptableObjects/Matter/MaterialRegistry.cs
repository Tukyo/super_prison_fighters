using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "MaterialRegistry", menuName = "Scriptable Objects/Matter/MaterialRegistry")]
public class MaterialRegistry : ScriptableObject
{
    [System.Serializable]
    public struct Entry
    {
        public MaterialID id;
        public MaterialData data;
    }

    public List<Entry> entries = new();

    private Dictionary<MaterialID, MaterialData> lookup;

    void OnEnable()
    {
        lookup = null;
    }

    public MaterialData Get(MaterialID id)
    {
        if (lookup == null) BuildLookup();

        if (!lookup.TryGetValue(id, out MaterialData data))
        {
            Debug.LogError("Material Data not found for ID: " + id);
            return null;
        }

        return data;
    }

    private void BuildLookup()
    {
        lookup = new Dictionary<MaterialID, MaterialData>();

        foreach (Entry entry in entries)
        {
            if (entry.data == null)
            {
                Debug.LogError("Material Data null for ID: " + entry.id);
                continue;
            }

            if (lookup.ContainsKey(entry.id))
            {
                Debug.LogError("Material Data Duplicate ID: " + entry.id);
                continue;
            }

            lookup.Add(entry.id, entry.data);
        }
    }
}
