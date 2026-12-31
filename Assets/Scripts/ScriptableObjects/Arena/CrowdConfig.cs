using UnityEngine;

/// <summary>
/// One layer of the crowd. It always plays, and its loudness follows how excited everyone is.
/// </summary>
[System.Serializable]
public struct CrowdLayer
{
    public SoundID sound;
    public FloatRange excitement; // From where it can be heard to where it's at its loudest
    [Range(0f, 1f)] public float quietest;
}

/// <summary>
/// The sound of the prisoners who watch. Excitement goes from 0, when they hold their breath, to 1, when they go crazy.
/// </summary>
[CreateAssetMenu(fileName = "CrowdConfig", menuName = "Scriptable Objects/Arena/CrowdConfig")]
public class CrowdConfig : ScriptableObject
{
    public CrowdLayer[] layers =
    {
        new() { sound = SoundID.Crowd_Idle, excitement = new FloatRange(0f, 0.2f), quietest = 0.25f },
        new() { sound = SoundID.Crowd_Chant, excitement = new FloatRange(0.2f, 0.7f) },
        new() { sound = SoundID.Crowd_Riot, excitement = new FloatRange(0.7f, 1f) }
    };

    [Header("Excitement")]
    [Range(0f, 1f)] public float calm = 0.2f; // Nothing is going on, or a round has just started
    [Range(0f, 1f)] public float cleaning = 0f; // While the rays come down
    [Range(0f, 1f)] public float mostBeforeLastTwo = 0.7f; // It builds up to this with everyone who dies
    [Range(0f, 1f)] public float afterFight = 0.5f; // One is left
    [Range(0f, 1f)] public float matchWon = 1f;
    public float duelTime = 40f; // Seconds until they go crazy when there were only two from the start

    [Header("Someone Dies")]
    [Range(0f, 1f)] public float surge = 1f; // They get at least this excited
    public float surgeTime = 1.2f; // Seconds before it starts to fade

    [Header("Feel")]
    public float riseTime = 0.5f; // Seconds from nothing to everything
    public float fallTime = 4f;
    public float hushTime = 0.7f; // The same, when the rays shut them up
}
