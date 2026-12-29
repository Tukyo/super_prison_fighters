using UnityEngine;
using UnityEngine.InputSystem;

public enum PlayerState
{
    Idle,
    Running,
    Jumping,
    Falling,
    Wall_Sliding,
    Crouching,
    Sliding,
    Dead
}

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(BoxCollider2D))]
[RequireComponent(typeof(HealthController))]
public class PlayerController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerMovementConfig config;
    [SerializeField] private PlayerLookConfig lookConfig;
    [SerializeField] private PixelBody pixelBody;
    [SerializeField] private PlayerPoseController poseController;
    [SerializeField] private PlayerVitalsController vitalsController;

    [Header("Dummy")]
    [SerializeField] private bool isDummy = false; // Stands still and takes no input

    private Rigidbody2D body;
    private BoxCollider2D bodyCollider;
    private HealthController healthController;
    private Vector2 bodySize;
    private Vector2 spawnPosition;

    private InputAction moveAction;
    private InputAction jumpAction;
    private InputAction crouchAction;
    private float moveInput;
    private bool isJumpHeld;
    private bool isCrouchHeld;
    private bool isJumpPressed; // Kept until the next tick takes it

    private PlayerMoveState move;
    private Vector2 aim;
    private int wallSide; // -1 left, 1 right, 0 none

    private Vector2 shownOffset; // Hides a correction by sliding the picture over to the right place

    public bool IsDummy() { return isDummy; }
    public bool IsDead() { return move.playerState == PlayerState.Dead; }
    public PlayerMoveState GetMoveState() { return move; }
    public Vector2 GetAim() { return aim; }
    public void SetAim(Vector2 newAim) { aim = newAim; }
    public Vector2 GetShownOffset() { return shownOffset; }
    public Vector2 GetBodyPosition() { return body.position; }
    public Collider2D GetBodyCollider() { return bodyCollider; }
    public PixelBody GetPixelBody() { return pixelBody; }
    public PlayerPoseController GetPoseController() { return poseController; }
    public Vector2 GetShoulderOffset()
    {
        int height = move.isCrouched ? lookConfig.crouchShoulderHeight : lookConfig.shoulderHeight;
        return Vector2.up * (height * PixelScale.UnitsPerPixel);
    }

    // Called when the network spawns this player, which can be before Start
    public void Initialize(Vector2 position, int playerIndex, bool isSimulated)
    {
        body = GetComponent<Rigidbody2D>();
        bodyCollider = GetComponent<BoxCollider2D>();
        healthController = GetComponent<HealthController>();
        bodySize = bodyCollider.size;
        spawnPosition = position;
        body.interpolation = isSimulated ? RigidbodyInterpolation2D.Interpolate : RigidbodyInterpolation2D.None;

        healthController.OnDamaged += AddVelocity;
        healthController.OnDied += HandleDied;
        healthController.OnRespawned += HandleRespawned;

        moveAction = InputManager.Get("Player/Move");
        jumpAction = InputManager.Get("Player/Jump");
        crouchAction = InputManager.Get("Player/Crouch");
        shownOffset = Vector2.zero;

        aim = Vector2.right;
        moveInput = 0f;
        isJumpHeld = false;
        isCrouchHeld = false;
        isJumpPressed = false;
        ResetMovement();
        pixelBody.Initialize(lookConfig, isDummy ? lookConfig.dummyJumpsuit : lookConfig.GetJumpsuit(playerIndex));
        poseController.Initialize(lookConfig.shoulderHeight);
        vitalsController.Initialize();
    }

    void OnDestroy()
    {
        if (healthController == null) return; // Never spawned

        healthController.OnDamaged -= AddVelocity;
        healthController.OnDied -= HandleDied;
        healthController.OnRespawned -= HandleRespawned;
    }

    #region INPUT
    public void ReadInput()
    {
        if (isDummy) return;

        moveInput = moveAction.ReadValue<Vector2>().x;
        isJumpHeld = jumpAction.IsPressed();
        isCrouchHeld = crouchAction.IsPressed();
        if (jumpAction.WasPressedThisFrame()) isJumpPressed = true;
    }

    public PlayerInputState TakeInput(int tick)
    {
        PlayerInputState input = new()
        {
            tick = tick,
            move = moveInput,
            isJumpPressed = isJumpPressed,
            isJumpHeld = isJumpHeld,
            isCrouchHeld = isCrouchHeld,
            aim = aim
        };

        isJumpPressed = false;
        return input;
    }
    #endregion

    #region LIFE
    private void HandleDied() { move.playerState = PlayerState.Dead; }

    private void HandleRespawned() { ResetMovement(); }

    private void ResetMovement()
    {
        int shotCount = move.weapon.shotCount;
        move = new PlayerMoveState
        {
            position = spawnPosition,
            playerState = PlayerState.Falling
        };
        move.weapon.shotCount = shotCount; // Never repeats a spread

        Teleport(spawnPosition);
        wallSide = 0;
    }

    private void Teleport(Vector2 position)
    {
        body.position = position;
        transform.position = position;
        shownOffset = Vector2.zero;
    }
    #endregion

    #region MOVEMENT
    public void AddVelocity(Vector2 added) { move.velocity += added; }
    public void SetMoveState(PlayerMoveState newState) { move = newState; }

    // Moves the body to the corrected position at once, and leaves the picture where it was to slide over
    public void AbsorbCorrection(float maxDistance)
    {
        Vector2 shownPosition = (Vector2)transform.position + shownOffset;

        Teleport(move.position);

        Vector2 error = shownPosition - move.position;
        if (error.magnitude <= maxDistance) shownOffset = error;
    }

    /// <summary>
    /// Runs one tick. The result depends only on the move state and the input, so the server and a predicting client get the same answer.
    /// </summary>
    public void Simulate(PlayerInputState input)
    {
        move.aim = input.aim;
        if (IsDead()) return;

        float deltaTime = Time.fixedDeltaTime;
        Vector2 position = move.position;
        if (input.isJumpPressed) move.jumpBufferTimer = config.jumpBufferTime;

        UpdateWallSide(position);
        UpdateCrouch(input, position);
        UpdateRun(input, deltaTime);

        TryJump(position);

        float startSpeed = move.velocity.y;
        UpdateGravity(input, deltaTime);
        float fallDistance = (startSpeed + move.velocity.y) * 0.5f * deltaTime;

        position = MoveHorizontally(position, move.velocity.x * deltaTime);
        position = MoveVertically(position, fallDistance, out bool isLanded);

        UpdateState(input, isLanded);
        UpdateTimers(deltaTime);

        move.position = position;
        body.MovePosition(position);
        SetBodyShape(move.isCrouched);
    }

    // Shows a state that was simulated somewhere else
    public void Show(PlayerMoveState shown)
    {
        move = shown;
        aim = shown.aim;
        transform.position = shown.position;
        SetBodyShape(shown.isCrouched);
        if (shown.playerState == PlayerState.Wall_Sliding) UpdateWallSide(shown.position); // Isn't sent, but the pose needs it
    }

    private void UpdateWallSide(Vector2 position)
    {
        SweepDistance(position, Vector2.left, config.wallCheckDistance, config.wallLayers, out bool isWallLeft);
        SweepDistance(position, Vector2.right, config.wallCheckDistance, config.wallLayers, out bool isWallRight);

        wallSide = 0;
        if (isWallLeft) wallSide = -1;
        if (isWallRight) wallSide = 1;
    }

    private void UpdateCrouch(PlayerInputState input, Vector2 position)
    {
        bool wantsCrouch = input.isCrouchHeld && move.IsGrounded();
        if (wantsCrouch == move.isCrouched) return;

        if (!wantsCrouch)
        {
            move.isCrouched = !HasRoomToStand(position);
            return;
        }

        bool isFast = Mathf.Abs(move.velocity.x) >= config.runSpeed * config.slideStartShare;
        move.isCrouched = true;
        move.playerState = isFast ? PlayerState.Sliding : PlayerState.Crouching;
    }

    private void UpdateRun(PlayerInputState input, float deltaTime)
    {
        if (move.wallJumpLockTimer > 0f) return;

        if (move.isCrouched && move.playerState == PlayerState.Sliding)
        {
            move.velocity.x = Mathf.MoveTowards(move.velocity.x, 0f, config.slideFriction * deltaTime);
            return;
        }

        bool isSteering = Mathf.Abs(input.move) > 0.01f;
        float acceleration = isSteering ? config.airAcceleration : config.airDeceleration;

        if (move.IsGrounded())
        {
            acceleration = isSteering ? config.groundAcceleration : config.groundDeceleration;
        }

        move.velocity.x = Mathf.MoveTowards(move.velocity.x, input.move * (move.isCrouched ? config.crouchSpeed : config.runSpeed), acceleration * deltaTime);
    }

    private void UpdateGravity(PlayerInputState input, float deltaTime)
    {
        float gravity = config.GetGravity();
        if (move.velocity.y < 0f) gravity *= config.fallGravityMultiplier;
        if (move.velocity.y > 0f && !input.isJumpHeld) gravity *= config.releaseGravityMultiplier;

        float maxFallSpeed = move.playerState == PlayerState.Wall_Sliding ? config.wallSlideSpeed : config.maxFallSpeed;
        move.velocity.y = Mathf.Max(move.velocity.y - gravity * deltaTime, -maxFallSpeed);
    }

    private void TryJump(Vector2 position)
    {
        if (move.jumpBufferTimer <= 0f) return;
        if (move.isCrouched && !HasRoomToStand(position)) return;

        if (move.coyoteTimer > 0f)
        {
            move.velocity.y = config.GetJumpSpeed();
        }
        else if (wallSide != 0)
        {
            move.velocity = new Vector2(-wallSide * config.wallJumpSpeed.x, config.wallJumpSpeed.y);
            move.wallJumpLockTimer = config.wallJumpLockTime;
        }
        else
        {
            return;
        }

        move.isCrouched = false;
        move.jumpBufferTimer = 0f;
        move.coyoteTimer = 0f;
    }

    private void UpdateState(PlayerInputState input, bool isLanded)
    {
        if (isLanded)
        {
            move.coyoteTimer = config.coyoteTime;
            if (move.isCrouched)
            {
                bool isSliding = move.playerState == PlayerState.Sliding && Mathf.Abs(move.velocity.x) > config.crouchSpeed;
                move.playerState = isSliding ? PlayerState.Sliding : PlayerState.Crouching;
                return;
            }

            move.playerState = Mathf.Abs(move.velocity.x) > 0.01f ? PlayerState.Running : PlayerState.Idle;
            return;
        }

        bool isPushingWall = wallSide != 0 && input.move * wallSide > 0.01f;

        if (move.velocity.y > 0f) move.playerState = PlayerState.Jumping;
        else if (isPushingWall) move.playerState = PlayerState.Wall_Sliding;
        else move.playerState = PlayerState.Falling;
    }

    private void UpdateTimers(float deltaTime)
    {
        if (!move.IsGrounded()) move.coyoteTimer -= deltaTime;
        move.jumpBufferTimer -= deltaTime;
        move.wallJumpLockTimer -= deltaTime;
    }
    #endregion

    #region COLLISION
    // Crouching lowers the top of the body and leaves the feet where they are
    private Vector2 GetShapeSize(bool isCrouched)
    {
        return isCrouched ? new Vector2(bodySize.x, config.crouchHeight * PixelScale.UnitsPerPixel) : bodySize;
    }

    private Vector2 GetShapeOffset(bool isCrouched) { return Vector2.down * ((bodySize.y - GetShapeSize(isCrouched).y) * 0.5f); }

    public void SetBodyShape(bool isCrouched)
    {
        Vector2 size = GetShapeSize(isCrouched);
        if (bodyCollider.size == size) return;

        bodyCollider.size = size;
        bodyCollider.offset = GetShapeOffset(isCrouched);
    }

    private bool HasRoomToStand(Vector2 position)
    {
        Vector2 checkSize = bodySize - Vector2.one * (config.skinWidth * 2f);
        return Physics2D.OverlapBox(position, checkSize, 0f, config.solidLayers) == null;
    }

    private Vector2 MoveHorizontally(Vector2 position, float distance)
    {
        Vector2 direction = distance < 0f ? Vector2.left : Vector2.right;
        float allowedDistance = SweepDistance(position, direction, Mathf.Abs(distance), config.solidLayers, out bool isBlocked);

        if (isBlocked) move.velocity.x = 0f;
        return position + direction * allowedDistance;
    }

    private Vector2 MoveVertically(Vector2 position, float distance, out bool isLanded)
    {
        Vector2 direction = distance > 0f ? Vector2.up : Vector2.down;
        float allowedDistance = SweepDistance(position, direction, Mathf.Abs(distance), config.solidLayers, out bool isBlocked);

        isLanded = isBlocked && distance <= 0f;
        if (isBlocked) move.velocity.y = 0f;
        return position + direction * allowedDistance;
    }

    // Casts a box one skin smaller than the body, so touching a surface never counts as being inside it
    private float SweepDistance(Vector2 position, Vector2 direction, float distance, LayerMask layers, out bool isBlocked)
    {
        float skin = config.skinWidth;
        Vector2 castSize = GetShapeSize(move.isCrouched) - Vector2.one * (skin * 2f);
        RaycastHit2D hit = Physics2D.BoxCast(position + GetShapeOffset(move.isCrouched), castSize, 0f, direction, distance + skin, layers);

        isBlocked = hit.collider != null;
        if (!isBlocked) return distance;

        return hit.distance - skin; // Negative when a corner was clipped, which pushes the body back out
    }
    #endregion

    #region LOOK
    public void UpdateLook(float correctionSmoothing)
    {
        shownOffset *= Mathf.Exp(-correctionSmoothing * Time.deltaTime);
        pixelBody.transform.localPosition = shownOffset;
        vitalsController.UpdateVitals(move.playerState);
        poseController.UpdatePose(move, aim, wallSide, vitalsController);
        pixelBody.SetVisible(!IsDead());
        bodyCollider.enabled = !IsDead();
    }
    #endregion
}
