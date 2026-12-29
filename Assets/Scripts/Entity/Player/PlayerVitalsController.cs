using UnityEngine;

/// <summary>
/// How hard the body is working. Only for show so far, so every machine works it out from the movement it sees.
/// </summary>
public class PlayerVitalsController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerVitalsConfig config;

    private float exertion; // 0 rested, 1 spent
    private float breathPhase; // Counts breaths
    private PlayerState lastState;

    public float GetExertion() { return exertion; }
    public float GetBreathPhase() { return breathPhase; }

    public void Initialize()
    {
        exertion = 0f;
        breathPhase = 0f;
        lastState = PlayerState.Idle;
    }

    public void UpdateVitals(PlayerState state)
    {
        if (state == PlayerState.Dead)
        {
            Initialize();
            return;
        }

        UpdateExertion(state);

        float breathDuration = Mathf.Lerp(config.restedBreathDuration, config.spentBreathDuration, exertion);
        breathPhase += Time.deltaTime / breathDuration;
    }

    private void UpdateExertion(PlayerState state)
    {
        bool isExerting = state == PlayerState.Sprinting || state == PlayerState.Wall_Sliding || state == PlayerState.Sliding || state == PlayerState.Climbing;
        bool isResting = state == PlayerState.Idle || state == PlayerState.Crouching;

        if (isExerting) exertion += Time.deltaTime / config.exertionBuildTime;
        if (isResting) exertion -= Time.deltaTime / config.exertionRecoveryTime;
        if (state == PlayerState.Jogging) MoveToJogExertion();
        if (state == PlayerState.Jumping && lastState != PlayerState.Jumping) exertion += config.jumpExertion;

        exertion = Mathf.Clamp01(exertion);
        lastState = state;
    }

    private void MoveToJogExertion()
    {
        float time = exertion > config.jogExertion ? config.exertionRecoveryTime : config.exertionBuildTime;
        exertion = Mathf.MoveTowards(exertion, config.jogExertion, Time.deltaTime / time);
    }
}
