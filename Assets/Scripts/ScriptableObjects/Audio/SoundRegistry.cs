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
    Hatch_Dispense,
    Blade_Swing,
    Blade_Hit_Cloth,
    Blade_Hit_Flesh,
    Blade_Hit_Stone,
    Blade_Hit_Metal,
    Blunt_Swing,
    Blunt_Hit_Cloth,
    Blunt_Hit_Flesh,
    Blunt_Hit_Stone,
    Blunt_Hit_Metal,
    Voice_Male_Hurt_Light,
    Voice_Male_Hurt_Heavy,
    Voice_Male_Death,
    Blade_Drop,
    Blunt_Drop,
    Melt_Ray,
    Materialize,
    Ambience_Cell_Block,
    Crowd_Idle,
    Crowd_Chant,
    Crowd_Riot,
    Projectile_Hit_Body,
    Projectile_Hit_Metal,
    Projectile_Hit_Stone,
    Projectile_Ricochet,
    Gate_Close,
    Gate_Open,
    Chalk_Loop,
    Chalk_Hit,
    Chalk_Erase,
    Board_Drop,
    Board_Rise,
    Title_Slam,
    Title_Collapse,
    Plate_Hover,
    Plate_Click,
    Card_Throw,
    Card_Hover_Loop,
    Small_Gun_Drop,
    Magazine_Drop,
    Shotgun_Shot,
    Shotgun_Pump,
    Shotgun_Reload_Start,
    Shotgun_Reload_End,
    AK_Shot,
    AK_Reload_Start,
    AK_Reload_End,
    SMG_Shot,
    SMG_Reload_Start,
    SMG_Reload_End,
    Explosion_Grenade,
    Sniper_Shot,
    Sniper_Bolt,
    Sniper_Reload_Start,
    Sniper_Reload_End,
    Minigun_Shot,
    Minigun_Spin_Loop,
    Explosion_RPG,
    Grenade_Pin,
    Grenade_Drop,
    RPG_Shot,
    RPG_Fly_Loop,
    RPG_Reload,
    Fluid_Flow_Loop,
    Fluid_Splash_Large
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
