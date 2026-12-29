using UnityEngine;

[CreateAssetMenu(fileName = "SurfaceRegistry", menuName = "Scriptable Objects/Combat/SurfaceRegistry")]
public class SurfaceRegistry : ScriptableObject
{
    [System.Serializable]
    public struct Entry
    {
        public SurfaceID id;
        public SurfaceData data;
    }

    [SerializeField] private Entry[] entries;

    public SurfaceData Get(SurfaceID id)
    {
        foreach (Entry entry in entries)
        {
            if (entry.id == id) return entry.data;
        }

        Debug.LogError($"Surface '{id}' is not in the registry.");
        return null;
    }
}
