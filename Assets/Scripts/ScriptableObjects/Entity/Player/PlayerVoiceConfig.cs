using UnityEngine;

/// <summary>
/// Who sounds like what, and how often anyone makes a sound at all.
/// </summary>
[CreateAssetMenu(fileName = "PlayerVoiceConfig", menuName = "Scriptable Objects/Entity/Player/PlayerVoiceConfig")]
public class PlayerVoiceConfig : ScriptableObject
{
    public VoiceData[] voices; // His look decides which one is his, so it's the same for everyone

    [Header("How Often")]
    [Range(0f, 1f)] public float hurtLightChance = 0.25f;
    [Range(0f, 1f)] public float hurtHeavyChance = 0.5f;
    [Range(0f, 1f)] public float deathChance = 0.75f;
    // Seconds since his last sound. Dying never waits
    public float hurtLightPause = 2.5f;
    public float hurtHeavyPause = 1.2f;

    [Header("What Is Heavy")]
    public float heavyPush = 6f; // Speed a blunt hit shoves him with
    public int heavyWound = 4; // Pixels across, for cuts and bullets

    [Header("Cut Off")]
    public float cutOffTime = 0.04f; // Seconds it takes to stop when his head comes off, or something bigger comes out
}
