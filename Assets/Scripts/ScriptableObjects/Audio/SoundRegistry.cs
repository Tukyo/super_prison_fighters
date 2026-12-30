using System.Collections.Generic;
using UnityEngine;

public enum SoundID
{
    None = -1, // Doesn't have one yet
    Splash = 0,
    Main_Menu_Theme,
    Pistol_Shot,
    Pistol_Empty,
    Pistol_Reload_Start,
    Pistol_Reload_End,
    Shell_Hard,
    Shell_Soft,
    Step_Stone_Run,
    Step_Stone_Walk,
    Step_Metal_Run,
    Step_Metal_Walk,
    Step_Gore,
    Vault_Stone,
    Vault_Gore,
    Body_Fall_Stone,
    Body_Fall_Metal,
    Arm_Swing,
    Leg_Swing,
    Arm_Hit_Cloth,
    Arm_Hit_Flesh,
    Arm_Hit_Stone,
    Arm_Hit_Metal,
    Leg_Hit_Cloth,
    Leg_Hit_Flesh,
    Leg_Hit_Stone,
    Leg_Hit_Metal,
    Hatch_Warning,
    Hatch_Open,
    Hatch_Close,
    Hatch_Dispense
}

[CreateAssetMenu(fileName = "SoundRegistry", menuName = "Scriptable Objects/Audio/SoundRegistry")]
public class SoundRegistry : ScriptableObject
{
    [System.Serializable]
    public struct Entry
    {
        public SoundID id;
        public SoundData data;
    }

    public List<Entry> entries = new();

    private Dictionary<SoundID, SoundData> lookup;

    void OnEnable()
    {
        lookup = null;
    }

    public SoundData Get(SoundID id)
    {
        if (lookup == null) BuildLookup();

        if (!lookup.TryGetValue(id, out SoundData data))
        {
            Debug.LogError("Sound Data not found for ID: " + id);
            return null;
        }

        return data;
    }

    private void BuildLookup()
    {
        lookup = new Dictionary<SoundID, SoundData>();

        foreach (Entry entry in entries)
        {
            if (entry.data == null)
            {
                Debug.LogError("Sound Data null for ID: " + entry.id);
                continue;
            }

            if (lookup.ContainsKey(entry.id))
            {
                Debug.LogError("Sound Data Duplicate ID: " + entry.id);
                continue;
            }

            lookup.Add(entry.id, entry.data);
        }
    }
}
