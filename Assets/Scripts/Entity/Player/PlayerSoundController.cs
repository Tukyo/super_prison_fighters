using UnityEngine;

/// <summary>
/// Steps, jumps, landings, slides and vaults. Every machine works them out from the movement it shows, so nothing extra is sent.
/// </summary>
public class PlayerSoundController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerSoundConfig config;

    private const float FeetBelow = 22.5f; // Pixels from the body's centre
    private const float WallReach = 24f; // Pixels from the body's centre
    private const float StepWidth = 5f; // Pixels each foot is from the middle when it lands

    private PlayerMoveState lastMove;
    private bool hasMoved; // Knows what he did before
    private bool wasFrontUp;
    private bool wasBackUp;
    private AudioSource slide; // Null when he isn't sliding
    private SoundID slideID = SoundID.None;
    private float slideLoudness;

    public void Initialize() { hasMoved = false; }

    // The one who left, or the game that closes
    void OnDisable()
    {
        if (AudioManager.Instance != null) StopSlide();
    }

    public void UpdateSounds(PlayerMoveState move, float runPhase, int wallSide)
    {
        bool isFrontUp = Mathf.Cos(runPhase) > 0f; // Coming forward, as in the pose
        bool isBackUp = !isFrontUp;

        if (hasMoved && move.playerState != PlayerState.Dead && lastMove.playerState != PlayerState.Dead)
        {
            if (IsStepping(move))
            {
                if (wasFrontUp && !isFrontUp && !move.HasLost(BodyLoss.Front_Leg)) Step(move, 1f);
                if (wasBackUp && !isBackUp && !move.HasLost(BodyLoss.Back_Leg)) Step(move, 1f);
            }

            SoundChange(move, wallSide);
        }

        UpdateSlide(move, wallSide);

        wasFrontUp = isFrontUp;
        wasBackUp = isBackUp;
        lastMove = move;
        hasMoved = true;
    }

    private static bool IsStepping(PlayerMoveState move)
    {
        bool isMoving = Mathf.Abs(move.velocity.x) > 0.1f;
        return isMoving && !move.IsDashing() && (move.playerState == PlayerState.Jogging || move.playerState == PlayerState.Sprinting || move.playerState == PlayerState.Crouching);
    }

    private void SoundChange(PlayerMoveState move, int wallSide)
    {
        if (move.playerState == lastMove.playerState) return;

        bool isJump = move.playerState == PlayerState.Jumping && (lastMove.IsGrounded() || lastMove.playerState == PlayerState.Wall_Sliding);
        if (isJump) Jump(move, wallSide);
        else if (move.playerState == PlayerState.Climbing) Vault(move);
        else if (move.IsGrounded() && !lastMove.IsGrounded() && lastMove.playerState != PlayerState.Climbing) Land(move);
    }

    #region SOUNDS
    private void Step(PlayerMoveState move, float share)
    {
        bool isCrouched = move.playerState == PlayerState.Crouching;
        float loudness = isCrouched ? config.crouching : move.playerState == PlayerState.Sprinting ? config.sprinting : config.jogging;
        StepOnGround(move, isCrouched, loudness * share);
        MatterManager.Instance.Rattle(GetFeet(move), StepWidth);
    }

    // What lies on the ground is heard on top of it
    private void StepOnGround(PlayerMoveState move, bool isWalk, float loudness)
    {
        bool isGore = IsOnGore(move);
        PlayStep(FindGround(move), isWalk, isGore ? loudness * config.underGore : loudness);
        if (isGore) PlayStep(config.gore, isWalk, loudness);
    }

    private void PlayStep(MovementSoundData ground, bool isWalk, float loudness)
    {
        if (ground != null) AudioManager.Instance.PlayAt(isWalk ? ground.walk : ground.run, transform.position, loudness);
    }

    private void Jump(PlayerMoveState move, int wallSide)
    {
        bool isOffWall = lastMove.playerState == PlayerState.Wall_Sliding;
        if (isOffWall) PlayStep(config.FindSounds(lastMove.position, Vector2.right * wallSide, WallReach), false, config.jumping);
        else StepOnGround(lastMove, false, config.jumping);
    }

    private void Vault(PlayerMoveState move)
    {
        Vector2 top = move.ledge + new Vector2(move.ledgeSide * 4f, 2f) * PixelScale.UnitsPerPixel;
        bool isGore = config.IsGore(top, StepWidth);
        MovementSoundData ground = config.FindSounds(top, Vector2.down, 8f);
        if (ground != null) AudioManager.Instance.PlayAt(ground.vault, transform.position, isGore ? config.vaulting * config.underGore : config.vaulting);
        if (isGore) AudioManager.Instance.PlayAt(config.gore.vault, transform.position, config.vaulting);
    }

    private void Land(PlayerMoveState move)
    {
        float speed = -lastMove.velocity.y;
        float loudness = Mathf.InverseLerp(config.landingSpeeds.Min, config.landingSpeeds.Max, speed);
        if (loudness <= 0f) return;

        MatterManager.Instance.Rattle(GetFeet(move), StepWidth);
        if (!move.HasLost(BodyLoss.Front_Leg)) StepOnGround(move, false, loudness);
        if (!move.HasLost(BodyLoss.Back_Leg)) StepOnGround(move, false, loudness);
    }
    #endregion

    #region SLIDING
    // One loop that follows him, over the ground or down a wall
    private void UpdateSlide(PlayerMoveState move, int wallSide)
    {
        float speed = 0f;
        SoundID wanted = SoundID.None;
        if (move.playerState == PlayerState.Sliding) wanted = GetSlide(IsOnGore(move) ? config.gore : FindGround(move));
        if (move.playerState == PlayerState.Wall_Sliding && wallSide != 0) wanted = GetSlide(config.FindSounds(move.position, Vector2.right * wallSide, WallReach));
        if (wanted != SoundID.None) speed = move.playerState == PlayerState.Sliding ? Mathf.Abs(move.velocity.x) : Mathf.Abs(move.velocity.y);
        if (speed < config.slidingSpeeds.Min) wanted = SoundID.None;

        if (wanted != slideID)
        {
            StopSlide();
            slideID = wanted;
            slide = AudioManager.Instance.StartLoop(wanted, transform.position);
        }

        if (slide == null) return;

        float share = Mathf.InverseLerp(config.slidingSpeeds.Min, config.slidingSpeeds.Max, speed);
        slideLoudness = Mathf.MoveTowards(slideLoudness, Mathf.Lerp(0.35f, 1f, share), Time.deltaTime / config.slideFadeTime);
        AudioManager.Instance.SetLoop(slide, transform.position, slideLoudness, Mathf.Lerp(config.slidePitch.Min, config.slidePitch.Max, share));
    }

    private static SoundID GetSlide(MovementSoundData ground) { return ground != null ? ground.slide : SoundID.None; }

    private void StopSlide()
    {
        if (slide != null) AudioManager.Instance.StopOne(slide, config.slideFadeTime);
        slide = null;
        slideID = SoundID.None;
        slideLoudness = 0f;
    }
    #endregion

    #region GROUND
    private static Vector2 GetFeet(PlayerMoveState move) { return move.position + Vector2.down * (FeetBelow * PixelScale.UnitsPerPixel); }

    private bool IsOnGore(PlayerMoveState move) { return config.IsGore(GetFeet(move), StepWidth); }
    private MovementSoundData FindGround(PlayerMoveState move) { return config.FindSounds(move.position, Vector2.down, FeetBelow + 6f); }
    #endregion
}
