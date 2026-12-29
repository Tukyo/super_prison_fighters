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
    [SerializeField] private MeshRenderer bodyRenderer;

    [Header("Dummy")]
    [SerializeField] private bool isDummy = false; // Stands still and takes no input

    [Header("State")]
    public PlayerState playerState = PlayerState.Falling;

    private Rigidbody2D body;
    private BoxCollider2D bodyCollider;
    private HealthController healthController;
    private Vector2 spawnPosition;
    private Material material;
    private Vector2 bodySize;

    private InputAction moveAction;
    private InputAction jumpAction;
    private float moveInput;
    private bool isJumpHeld;

    private Vector2 velocity;
    private int wallSide; // -1 left, 1 right, 0 none
    private float coyoteTimer;
    private float jumpBufferTimer;
    private float wallJumpLockTimer;

    private float facing;
    private float stride;

    private static readonly int FacingID = Shader.PropertyToID("_Facing");
    private static readonly int StrideID = Shader.PropertyToID("_Stride");
    private static readonly int AirborneID = Shader.PropertyToID("_Airborne");

    void Start()
    {
        body = GetComponent<Rigidbody2D>();
        bodyCollider = GetComponent<BoxCollider2D>();
        healthController = GetComponent<HealthController>();
        material = bodyRenderer.material;
        bodySize = bodyCollider.size;
        spawnPosition = body.position;

        healthController.OnDamaged += AddVelocity;
        healthController.OnDied += HandleDied;
        healthController.OnRespawned += HandleRespawned;

        moveAction = InputManager.Get("Player/Move");
        jumpAction = InputManager.Get("Player/Jump");

        ResetMovement();
        facing = 1f;
        stride = 0f;
    }

    void Update()
    {
        if (!isDummy) ReadInput();

        UpdateLook();
    }

    void FixedUpdate()
    {
        if (playerState == PlayerState.Dead) return;

        float deltaTime = Time.fixedDeltaTime;
        Vector2 position = body.position;

        UpdateWallSide(position);
        UpdateRun(deltaTime);

        TryJump();

        float startSpeed = velocity.y;
        UpdateGravity(deltaTime);
        float fallDistance = (startSpeed + velocity.y) * 0.5f * deltaTime;

        position = MoveHorizontally(position, velocity.x * deltaTime);
        position = MoveVertically(position, fallDistance, out bool isLanded);

        UpdateState(isLanded);
        UpdateTimers(deltaTime);

        body.MovePosition(position);
    }

    void OnDestroy()
    {
        healthController.OnDamaged -= AddVelocity;
        healthController.OnDied -= HandleDied;
        healthController.OnRespawned -= HandleRespawned;

        Destroy(material);
    }

    #region LIFE
    private void HandleDied()
    {
        playerState = PlayerState.Dead;
        bodyCollider.enabled = false;
        bodyRenderer.enabled = false;
    }

    private void HandleRespawned()
    {
        body.position = spawnPosition;
        transform.position = spawnPosition;
        bodyCollider.enabled = true;
        bodyRenderer.enabled = true;
        ResetMovement();
    }
    #endregion

    #region MOVEMENT
    public void AddVelocity(Vector2 added) { velocity += added; }
    public void SetFacing(float newFacing) { facing = newFacing; }

    private void ReadInput()
    {
        moveInput = moveAction.ReadValue<Vector2>().x;
        isJumpHeld = jumpAction.IsPressed();
        if (jumpAction.WasPressedThisFrame()) jumpBufferTimer = config.jumpBufferTime;
    }

    private void ResetMovement()
    {
        playerState = PlayerState.Falling;
        velocity = Vector2.zero;
        wallSide = 0;
        coyoteTimer = 0f;
        jumpBufferTimer = 0f;
        wallJumpLockTimer = 0f;
    }

    private bool IsGrounded() { return playerState == PlayerState.Idle || playerState == PlayerState.Running; }

    private void UpdateWallSide(Vector2 position)
    {
        SweepDistance(position, Vector2.left, config.wallCheckDistance, config.wallLayers, out bool isWallLeft);
        SweepDistance(position, Vector2.right, config.wallCheckDistance, config.wallLayers, out bool isWallRight);

        wallSide = 0;
        if (isWallLeft) wallSide = -1;
        if (isWallRight) wallSide = 1;
    }

    private void UpdateRun(float deltaTime)
    {
        if (wallJumpLockTimer > 0f) return;

        bool isSteering = Mathf.Abs(moveInput) > 0.01f;
        float acceleration = isSteering ? config.airAcceleration : config.airDeceleration;

        if (IsGrounded())
        {
            acceleration = isSteering ? config.groundAcceleration : config.groundDeceleration;
        }

        velocity.x = Mathf.MoveTowards(velocity.x, moveInput * config.runSpeed, acceleration * deltaTime);
    }

    private void UpdateGravity(float deltaTime)
    {
        float gravity = config.GetGravity();
        if (velocity.y < 0f) gravity *= config.fallGravityMultiplier;
        if (velocity.y > 0f && !isJumpHeld) gravity *= config.releaseGravityMultiplier;

        float maxFallSpeed = playerState == PlayerState.Wall_Sliding ? config.wallSlideSpeed : config.maxFallSpeed;
        velocity.y = Mathf.Max(velocity.y - gravity * deltaTime, -maxFallSpeed);
    }

    private void TryJump()
    {
        if (jumpBufferTimer <= 0f) return;

        if (coyoteTimer > 0f)
        {
            velocity.y = config.GetJumpSpeed();
        }
        else if (wallSide != 0)
        {
            velocity = new Vector2(-wallSide * config.wallJumpSpeed.x, config.wallJumpSpeed.y);
            wallJumpLockTimer = config.wallJumpLockTime;
        }
        else
        {
            return;
        }

        jumpBufferTimer = 0f;
        coyoteTimer = 0f;
    }

    private void UpdateState(bool isLanded)
    {
        if (isLanded)
        {
            coyoteTimer = config.coyoteTime;
            playerState = Mathf.Abs(velocity.x) > 0.01f ? PlayerState.Running : PlayerState.Idle;
            return;
        }

        bool isPushingWall = wallSide != 0 && moveInput * wallSide > 0.01f;

        if (velocity.y > 0f) playerState = PlayerState.Jumping;
        else if (isPushingWall) playerState = PlayerState.Wall_Sliding;
        else playerState = PlayerState.Falling;
    }

    private void UpdateTimers(float deltaTime)
    {
        if (!IsGrounded()) coyoteTimer -= deltaTime;
        jumpBufferTimer -= deltaTime;
        wallJumpLockTimer -= deltaTime;
    }
    #endregion

    #region COLLISION
    private Vector2 MoveHorizontally(Vector2 position, float distance)
    {
        Vector2 direction = distance < 0f ? Vector2.left : Vector2.right;
        float allowedDistance = SweepDistance(position, direction, Mathf.Abs(distance), config.solidLayers, out bool isBlocked);

        if (isBlocked) velocity.x = 0f;
        return position + direction * allowedDistance;
    }

    private Vector2 MoveVertically(Vector2 position, float distance, out bool isLanded)
    {
        Vector2 direction = distance > 0f ? Vector2.up : Vector2.down;
        float allowedDistance = SweepDistance(position, direction, Mathf.Abs(distance), config.solidLayers, out bool isBlocked);

        isLanded = isBlocked && distance <= 0f;
        if (isBlocked) velocity.y = 0f;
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
    private void UpdateLook()
    {
        if (playerState == PlayerState.Running) stride += velocity.x * facing * Time.deltaTime;

        material.SetFloat(FacingID, facing);
        material.SetFloat(StrideID, playerState == PlayerState.Idle ? 0f : stride);
        material.SetFloat(AirborneID, IsGrounded() ? 0f : 1f);
    }
    #endregion
}
