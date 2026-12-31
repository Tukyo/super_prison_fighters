using UnityEngine;

/// <summary>
/// How hard the body is working. It's part of the tick, like moving, because someone who is spent can't sprint.
/// </summary>
public class PlayerVitalsController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerVitalsConfig config;

    private float exertion; // As it's shown
    private float breathPhase; // Counts breaths

    public float GetExertion() { return exertion; }
    public float GetBreathPhase() { return breathPhase; }

    public void Initialize()
    {
        exertion = 0f;
        breathPhase = 0f;
    }

    /// <summary>
    /// One tick, after he moved. It only depends on the state before and after.
    /// </summary>
    public void Simulate(ref PlayerMoveState move, PlayerState lastState, float cost, float deltaTime)
    {
        PlayerState state = move.playerState;
        bool isResting = state == PlayerState.Idle || state == PlayerState.Crouching;
        bool isJumping = state == PlayerState.Jumping && IsRunning(lastState);

        // In the air, on walls and on ledges nothing changes
        if (IsRunning(state)) move.exertion += deltaTime / config.exertionBuildTime * cost;
        if (isResting) move.exertion -= deltaTime / config.exertionRecoveryTime;
        if (state == PlayerState.Jogging) move.exertion -= deltaTime / config.exertionRecoveryTime * config.jogRecovery;
        if (isJumping) move.exertion += config.jumpExertion * cost;

        move.exertion = Mathf.Clamp01(move.exertion);
        if (move.exertion >= 1f) move.isSpent = true;
        if (move.exertion <= config.caughtBreath) move.isSpent = false;
    }

    // The tick that follows notices if that was too much
    public void TireFromDash(ref PlayerMoveState move, float cost) { move.exertion += config.dashExertion * cost; }

    private static bool IsRunning(PlayerState state) { return state == PlayerState.Sprinting || state == PlayerState.Sliding; }

    public void UpdateVitals(PlayerMoveState move)
    {
        if (move.playerState == PlayerState.Dead)
        {
            Initialize();
            return;
        }

        exertion = move.exertion;
        float breathDuration = Mathf.Lerp(config.restedBreathDuration, config.spentBreathDuration, exertion);
        breathPhase += Time.deltaTime / breathDuration;
    }
}
