using UnityEngine;

/// <summary>
/// Every piece a prisoner can wear. A look stores a piece's number within its slot, so new ones go after the old ones.
/// </summary>
[CreateAssetMenu(fileName = "BodyPartRegistry", menuName = "Scriptable Objects/Entity/Body/BodyPartRegistry")]
public class BodyPartRegistry : ScriptableObject
{
    [SerializeField] private BodyPartData[] entries;

    public int Count(LookSlot slot)
    {
        int count = 0;
        foreach (BodyPartData entry in entries)
        {
            if (entry.slot == slot) count++;
        }

        return count;
    }

    // Counts from 1. Null for 0, which is wearing nothing there
    public BodyPartData Get(LookSlot slot, int number)
    {
        foreach (BodyPartData entry in entries)
        {
            if (entry.slot != slot) continue;

            number--;
            if (number == 0) return entry;
        }

        return null;
    }
}
