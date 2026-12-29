using UnityEngine;

[CreateAssetMenu(fileName = "MatterRegistry", menuName = "Scriptable Objects/Matter/MatterRegistry")]
public class MatterRegistry : ScriptableObject
{
    [System.Serializable]
    public struct Entry
    {
        public SurfaceID id;
        public MatterData data;
    }

    [SerializeField] private Entry[] entries;

    public MatterData Get(SurfaceID id)
    {
        foreach (Entry entry in entries)
        {
            if (entry.id == id) return entry.data;
        }

        Debug.LogError($"Matter '{id}' is not in the registry.");
        return null;
    }
}
