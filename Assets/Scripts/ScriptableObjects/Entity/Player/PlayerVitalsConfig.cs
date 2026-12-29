using UnityEngine;

[CreateAssetMenu(fileName = "PlayerVitalsConfig", menuName = "Scriptable Objects/Entity/Player/PlayerVitalsConfig")]
public class PlayerVitalsConfig : ScriptableObject
{
    [Header("Exertion")]
    public float exertionBuildTime = 6f; // Seconds of sprinting to be fully spent
    [Range(0f, 1f)] public float jogExertion = 0.25f; // Where jogging settles, from either side
    public float exertionRecoveryTime = 7f; // Seconds of rest to recover from fully spent
    [Range(0f, 1f)] public float jumpExertion = 0.08f; // Added by each jump

    [Header("Breathing")]
    public float restedBreathDuration = 2f; // Seconds for a full breath
    public float spentBreathDuration = 0.65f;
}
