using UnityEngine;
using UnityEngine.InputSystem;

public enum PlayerState
{
    Idle,
    Running,
    Jumping,
    Falling,
    Wall_Sliding,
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
    [SerializeField] private MeshRenderer bodyRenderer;

    [Header("Dummy")]
    [SerializeField] private bool isDummy = false; // Stands still and takes no input

    private Rigidbody2D body;
    private BoxCollider2D bodyCollider;
    private HealthController healthController;
    private Material material;
    private Vector2 bodySize;
    private Vector2 spawnPosition;

    private InputAction moveAction;
    private InputAction jumpAction;
    private float moveInput;
    private bool isJumpHeld;
    private bool isJumpPressed; // Kept until the next tick takes it

    private PlayerMoveState move;
    private Vector2 aim;
    private int wallSide; // -1 left, 1 right, 0 none

    private float stride;
    private Vector2 shownOffset; // Hides a correction by sliding the picture over to the right place

    private static readonly int FacingID = Shader.PropertyToID("_Facing");
    private static readonly int StrideID = Shader.PropertyToID("_Stride");
    private static readonly int AirborneID = Shader.PropertyToID("_Airborne");
    private static readonly int BodyColorID = Shader.PropertyToID("_BodyColor");
    private static readonly int ShadeColorID = Shader.PropertyToID("_ShadeColor");
    private static readonly int VisorColorID = Shader.PropertyToID("_VisorColor");

    public bool IsDummy() { return isDummy; }
    public bool IsDead() { return move.playerState == PlayerState.Dead; }
    public PlayerMoveState GetMoveState() { return move; }
    public Vector2 GetAim() { return aim; }
    public void SetAim(Vector2 newAim) { aim = newAim; }
    public Vector2 GetShownOffset() { return shownOffset; }
    public Vector2 GetBodyPosition() { return body.position; }
    public Collider2D GetBodyCollider() { return bodyCollider; }

    // Called when the network spawns this player, which can be before Start
    public void Initialize(Vector2 position, int playerIndex, bool isSimulated)
    {
        body = GetComponent<Rigidbody2D>();
        bodyCollider = GetComponent<BoxCollider2D>();
        healthController = GetComponent<HealthController>();
        material = bodyRenderer.material;
        bodySize = bodyCollider.size;
        spawnPosition = position;
        body.interpolation = isSimulated ? RigidbodyInterpolation2D.Interpolate : RigidbodyInterpolation2D.None;

        healthController.OnDamaged += AddVelocity;
        healthController.OnDied += HandleDied;
        healthController.OnRespawned += HandleRespawned;

        moveAction = InputManager.Get("Player/Move");
        jumpAction = InputManager.Get("Player/Jump");
        shownOffset = Vector2.zero;

        aim = Vector2.right;
        stride = 0f;
        moveInput = 0f;
        isJumpHeld = false;
        isJumpPressed = false;
        ResetMovement();
        if (!isDummy) SetColors(lookConfig.Get(playerIndex));
    }

    void OnDestroy()
    {
        if (healthController == null) return; // Never spawned

        healthController.OnDamaged -= AddVelocity;
        healthController.OnDied -= HandleDied;
        healthController.OnRespawned -= HandleRespawned;

        Destroy(material);
    }

    #region INPUT
    public void ReadInput()
    {
        if (isDummy) return;

        moveInput = moveAction.ReadValue<Vector2>().x;
        isJumpHeld = jumpAction.IsPressed();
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
        UpdateRun(input, deltaTime);

        TryJump();

        float startSpeed = move.velocity.y;
        UpdateGravity(input, deltaTime);
        float fallDistance = (startSpeed + move.velocity.y) * 0.5f * deltaTime;

        position = MoveHorizontally(position, move.velocity.x * deltaTime);
        position = MoveVertically(position, fallDistance, out bool isLanded);

        UpdateState(input, isLanded);
        UpdateTimers(deltaTime);

        move.position = position;
        body.MovePosition(position);
    }

    // Shows a state that was simulated somewhere else
    public void Show(PlayerMoveState shown)
    {
        move = shown;
        aim = shown.aim;
        transform.position = shown.position;
    }

    private bool IsGrounded() { return move.playerState == PlayerState.Idle || move.playerState == PlayerState.Running; }

    private void UpdateWallSide(Vector2 position)
    {
        SweepDistance(position, Vector2.left, config.wallCheckDistance, config.wallLayers, out bool isWallLeft);
        SweepDistance(position, Vector2.right, config.wallCheckDistance, config.wallLayers, out bool isWallRight);

        wallSide = 0;
        if (isWallLeft) wallSide = -1;
        if (isWallRight) wallSide = 1;
    }

    private void UpdateRun(PlayerInputState input, float deltaTime)
    {
        if (move.wallJumpLockTimer > 0f) return;

        bool isSteering = Mathf.Abs(input.move) > 0.01f;
        float acceleration = isSteering ? config.airAcceleration : config.airDeceleration;

        if (IsGrounded())
        {
            acceleration = isSteering ? config.groundAcceleration : config.groundDeceleration;
        }

        move.velocity.x = Mathf.MoveTowards(move.velocity.x, input.move * config.runSpeed, acceleration * deltaTime);
    }

    private void UpdateGravity(PlayerInputState input, float deltaTime)
    {
        float gravity = config.GetGravity();
        if (move.velocity.y < 0f) gravity *= config.fallGravityMultiplier;
        if (move.velocity.y > 0f && !input.isJumpHeld) gravity *= config.releaseGravityMultiplier;

        float maxFallSpeed = move.playerState == PlayerState.Wall_Sliding ? config.wallSlideSpeed : config.maxFallSpeed;
        move.velocity.y = Mathf.Max(move.velocity.y - gravity * deltaTime, -maxFallSpeed);
    }

    private void TryJump()
    {
        if (move.jumpBufferTimer <= 0f) return;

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

        move.jumpBufferTimer = 0f;
        move.coyoteTimer = 0f;
    }

    private void UpdateState(PlayerInputState input, bool isLanded)
    {
        if (isLanded)
        {
            move.coyoteTimer = config.coyoteTime;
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
        if (!IsGrounded()) move.coyoteTimer -= deltaTime;
        move.jumpBufferTimer -= deltaTime;
        move.wallJumpLockTimer -= deltaTime;
    }
    #endregion

    #region COLLISION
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
        Vector2 castSize = bodySize - Vector2.one * (skin * 2f);
        RaycastHit2D hit = Physics2D.BoxCast(position, castSize, 0f, direction, distance + skin, layers);

        isBlocked = hit.collider != null;
        if (!isBlocked) return distance;

        return hit.distance - skin; // Negative when a corner was clipped, which pushes the body back out
    }
    #endregion

    #region LOOK
    private void SetColors(PlayerLookConfig.PlayerColors colors)
    {
        material.SetColor(BodyColorID, colors.body);
        material.SetColor(ShadeColorID, colors.shade);
        material.SetColor(VisorColorID, colors.visor);
    }

    public void UpdateLook(float correctionSmoothing)
    {
        shownOffset *= Mathf.Exp(-correctionSmoothing * Time.deltaTime);
        bodyRenderer.transform.localPosition = shownOffset;

        float facing = aim.x < 0f ? -1f : 1f;
        if (move.playerState == PlayerState.Running) stride += move.velocity.x * facing * Time.deltaTime;

        bodyCollider.enabled = !IsDead();
        bodyRenderer.enabled = !IsDead();
        material.SetFloat(FacingID, facing);
        material.SetFloat(StrideID, move.playerState == PlayerState.Idle ? 0f : stride);
        material.SetFloat(AirborneID, IsGrounded() ? 0f : 1f);
    }
    #endregion
}
