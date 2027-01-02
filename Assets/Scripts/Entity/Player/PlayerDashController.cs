using UnityEngine;

/// <summary>
/// How a dash looks, and the afterimages of sprint attacks. The dash itself is part of the movement, see PlayerController.
/// </summary>
public class PlayerDashController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerPoseConfig config;
    [SerializeField] private PixelBody pixelBody;
    [SerializeField] private SwingTrail trail; // The sprint attacks use it too, and update it

    [Header("Settings")]
    [SerializeField] private int imageSpacing = 17; // Pixels from one afterimage to the next
    [SerializeField] private float imageLife = 0.26f; // Seconds
    [SerializeField] private int burstDust = 22;
    [SerializeField] private float dustSpeed = 150f; // Pixels per second

    private const float LungeSpeed = 7f; // Sprint attacks leave afterimages while they're faster than this
    private const float FeetHeight = -22f; // Pixels from the body's centre

    private PixelAfterimages images;
    private PlayerCardController cards;
    private float bloodFallsAt; // The trail of this dash, all of it together
    private Vector2 lastImage; // Where, in pixels
    private float amount;
    private bool wasDashing;
    private bool isLeavingDouble; // Instead of a trail, in this dash
    private bool wasLunging;
    private float side = 1f; // Where the last one went

    public void Initialize()
    {
        cards = GetComponentInParent<PlayerCardController>();
        images ??= new PixelAfterimages(pixelBody, imageLife);
        amount = 0f;
        wasDashing = false;
        wasLunging = false;
    }

    void OnDestroy() { images?.Remove(); }

    // Before he's posed
    public void UpdateLook(PlayerMoveState state, Vector2 aim, PlayerPoseController poseController)
    {
        images.Update();
        bool isDashing = state.IsDashing() && state.playerState != PlayerState.Dead;
        if (isDashing && !wasDashing) Begin(state);
        else if (isDashing) LeaveBehind(state);
        wasDashing = isDashing;

        bool isLunging = state.melee.isSprintAttack && !state.melee.isCharging && Mathf.Abs(state.velocity.x) > LungeSpeed && state.playerState != PlayerState.Dead;
        if (isLunging && !wasLunging) lastImage = GetPlace();
        else if (isLunging) TryLeaveImage();
        wasLunging = isLunging;

        float blendTime = isDashing ? config.dashBlendIn : config.dashBlendOut;
        amount = Mathf.MoveTowards(amount, isDashing ? 1f : 0f, Time.deltaTime / blendTime);
        if (amount <= 0f) return;

        bool isForward = side * aim.x >= 0f; // Always, until it's over and he turns back to his aim
        BodyPose pose = isForward ? config.dashForward : config.dashBackward;
        float shown = Mathf.SmoothStep(0f, 1f, amount);
        poseController.AddLayer(new PoseLayer { pose = pose, body = shown, arms = shown, frontLeg = shown, backLeg = shown });
    }

    private void Begin(PlayerMoveState state)
    {
        side = Mathf.Sign(state.dashExitSpeed);
        lastImage = GetPlace();
        bloodFallsAt = Time.time + cards.GetConfig().leaky.hangTime * cards.Count(CardID.Leaky);
        bool canDouble = cards.GetSynergyCount(SynergyID.Body_Double) > 0;
        isLeavingDouble = canDouble && BloodManager.Instance.GetHanging().TryAddDouble(pixelBody, cards.GetComponent<PlayerNetworkController>());
        if (IsLeaky() && !isLeavingDouble) LeaveBlood();
        trail.Kick(GetFeet(), -side, state.IsGrounded() ? burstDust : burstDust / 2, dustSpeed);
    }

    private void LeaveBehind(PlayerMoveState state)
    {
        bool hasLeft = IsLeaky() && !isLeavingDouble ? TryLeaveBlood() : TryLeaveImage();
        if (hasLeft && state.IsGrounded()) trail.Kick(GetFeet(), -side, 3, dustSpeed * 0.5f);
    }

    private bool TryLeaveImage()
    {
        if (Vector2.Distance(GetPlace(), lastImage) < imageSpacing) return false;

        lastImage = GetPlace();
        images.Add();
        return true;
    }

    private bool IsLeaky() { return cards.Count(CardID.Leaky) > 0; }
    private void LeaveBlood() { BloodManager.Instance.GetHanging().Add(pixelBody, cards.GetComponent<PlayerNetworkController>(), bloodFallsAt); }

    private bool TryLeaveBlood()
    {
        if (Vector2.Distance(GetPlace(), lastImage) < imageSpacing) return false;

        lastImage = GetPlace();
        LeaveBlood();
        return true;
    }

    private Vector2 GetPlace() { return pixelBody.transform.position / PixelScale.UnitsPerPixel; }
    private Vector2 GetFeet() { return (Vector2)pixelBody.transform.position + Vector2.up * (FeetHeight * PixelScale.UnitsPerPixel); }
}
