using UnityEngine;

[CreateAssetMenu(fileName = "PlayerVitalsConfig", menuName = "Scriptable Objects/Entity/Player/PlayerVitalsConfig")]
public class PlayerVitalsConfig : ScriptableObject
{
    [Header("Exertion")]
    public float exertionBuildTime = 6f; // Seconds of sprinting to be fully spent
    public float exertionRecoveryTime = 7f; // Seconds of rest to recover from fully spent
    [Range(0f, 1f)] public float jogRecovery = 0.5f; // How much of that he recovers while jogging
    [Range(0f, 1f)] public float jumpExertion = 0.08f; // Added by each jump out of a sprint or a slide
    [Range(0f, 1f)] public float dashExertion = 0.2f; // Added by each dash. Once spent, he can't
    [Range(0f, 1f)] public float caughtBreath = 0.75f; // Once fully spent, he can sprint again when it's down to this

    [Header("Breathing")]
    public float restedBreathDuration = 2f; // Seconds for a full breath
    public float spentBreathDuration = 0.65f;
}
