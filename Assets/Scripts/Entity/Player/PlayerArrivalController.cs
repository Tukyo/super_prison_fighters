using UnityEngine;

/// <summary>
/// Shows someone appearing out of nowhere. The time is part of his state, so everyone sees it at once.
/// </summary>
public class PlayerArrivalController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private ArrivalConfig config;
    [SerializeField] private PixelBody pixelBody;

    private bool isShowing;
    private bool hasFlashed;
    private bool wasLeaving;

    public float GetTotalTime() { return config.GetTotalTime(); }

    // Not all of him is there yet
    public bool IsAppearing(PlayerMoveState move) { return move.arriveTimer > config.flashTime; }

    public void UpdateLook(PlayerMoveState move, bool isMine)
    {
        if (move.IsLeaving())
        {
            wasLeaving = true;
            pixelBody.SetArrival(Mathf.Clamp01(1f - move.leaveTimer / config.vanishTime), 0f, config.color);
            return;
        }

        if (wasLeaving) pixelBody.SetArrival(1f, 0f, config.color);
        wasLeaving = false;

        bool isArriving = move.arriveTimer > 0f && move.playerState != PlayerState.Dead;
        if (!isArriving && !isShowing) return;

        if (isArriving && !isShowing) AudioManager.Instance.Play(config.sound); // Only one at once, see its SoundData
        isShowing = isArriving;
        if (!isArriving)
        {
            hasFlashed = false;
            pixelBody.SetArrival(1f, 0f, config.color);
            return;
        }

        if (IsAppearing(move))
        {
            pixelBody.SetArrival(1f - (move.arriveTimer - config.flashTime) / config.appearTime, 0f, config.color);
            return;
        }

        pixelBody.SetArrival(1f, isMine ? GetFlash(1f - move.arriveTimer / config.flashTime) : 0f, config.color);
        if (!isMine || hasFlashed) return;

        hasFlashed = true;
        LightManager.Instance.AddFlash(transform.position);
    }

    // Bright at first, then weaker each time
    private float GetFlash(float share)
    {
        float pulse = 0.5f + 0.5f * Mathf.Cos(share * config.flashes * Mathf.PI * 2f);
        return pulse * (1f - share);
    }
}
