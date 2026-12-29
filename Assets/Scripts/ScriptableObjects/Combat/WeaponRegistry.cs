using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "WeaponRegistry", menuName = "Scriptable Objects/Combat/WeaponRegistry")]
public class WeaponRegistry : ScriptableObject
{
    [System.Serializable]
    public struct Entry
    {
        public WeaponID id;
        public WeaponData data;
    }

    public List<Entry> entries = new();

    private Dictionary<WeaponID, WeaponData> lookup;

    void OnEnable()
    {
        lookup = null;
    }

    public WeaponData Get(WeaponID id)
    {
        if (lookup == null) BuildLookup();

        if (!lookup.TryGetValue(id, out WeaponData data))
        {
            Debug.LogError("Weapon Data not found for ID: " + id);
            return null;
        }

        return data;
    }

    private void BuildLookup()
    {
        lookup = new Dictionary<WeaponID, WeaponData>();

        foreach (Entry entry in entries)
        {
            if (entry.data == null)
            {
                Debug.LogError("Weapon Data null for ID: " + entry.id);
                continue;
            }

            if (lookup.ContainsKey(entry.id))
            {
                Debug.LogError("Weapon Data Duplicate ID: " + entry.id);
                continue;
            }

            lookup.Add(entry.id, entry.data);
        }
    }
}
