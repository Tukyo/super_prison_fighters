using UnityEngine;
using UnityEngine.InputSystem;

public enum PlayerState
{
    Idle,
    Jogging,
    Sprinting,
    Jumping,
    Falling,
    Wall_Sliding,
    Crouching,
    Sliding,
    Hanging,
    Climbing,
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
    [SerializeField] private PlayerSoundController soundController;
    [SerializeField] private PlayerVoiceController voiceController;
    [SerializeField] private PlayerNameController nameController;
    [SerializeField] private PlayerMeleeController meleeController;
    [SerializeField] private PlayerArrivalController arrivalController;
    [SerializeField] private PlayerDashController dashController;
    [SerializeField] private PlayerToolController toolController;

    private Rigidbody2D body;
    private BoxCollider2D bodyCollider;
    private HealthController healthController;
    private PlayerNetworkController networkController;
    private PlayerCardController cards;
    private Vector2 bodySize;
    private Vector2 spawnPosition;

    private InputAction moveAction;
    private InputAction jumpAction;
    private InputAction crouchAction;
    private InputAction sprintAction;
    private InputAction dashAction;
    private float moveInput;
    private float climbInput;
    private bool isJumpHeld;
    private bool isCrouchHeld;
    private bool isSprintHeld;
    private bool isJumpPressed; // Kept until the next tick takes it
    private bool isDashPressed;

    private PlayerMoveState move;
    private Vector2 aim;
    private int wallSide; // -1 left, 1 right, 0 none
    private int handsNeeded; // By the weapon
    private float weaponSpeed = 1f; // How fast he still runs with it
    private PrisonerLook look;
    private bool wasDead;
    private bool wasGlowing;
    private Color pulseColor;
    private float pulseTime;
    private float pulseStrength;
    private float pulseEnds;
    private bool hasMetalBones;
    private PixelColors metalBones;
    private float crashSide; // Server only. The way he flew into a wall in this tick, 0 if he didn't

    public static event System.Action OnAnyoneDied; // On every machine, when it's seen

    private Vector2 shownOffset; // Hides a correction by sliding the picture over to the right place

    public bool IsDead() { return move.playerState == PlayerState.Dead; }
    public PlayerMoveState GetMoveState() { return move; }
    public Vector2 GetAim() { return aim; }
    public void SetAim(Vector2 newAim) { aim = newAim; }
    public void SetHandsNeeded(int hands) { handsNeeded = hands; }
    public void SetWeaponSpeed(float share) { weaponSpeed = share; }
    public PrisonerLook GetLook() { return look; }
    public void SetLosses(BodyLoss losses) { move.losses = losses; }
    private bool CanHang() { return move.CountHands() > handsNeeded; }
    public Vector2 GetShownOffset() { return shownOffset; }
    public PixelBody GetPixelBody() { return pixelBody; }

    // The cards can be known before the body is ready
    public void SetMetalBones(bool isMetal, PixelColors metal)
    {
        hasMetalBones = isMetal;
        metalBones = metal;
        if (body != null) pixelBody.SetMetalBones(isMetal, metal);
    }

    public PlayerPoseController GetPoseController() { return poseController; }
    public Vector2 GetShoulderOffset()
    {
        int height = move.isCrouched ? lookConfig.crouchShoulderHeight : lookConfig.shoulderHeight;
        return Vector2.up * (height * PixelScale.UnitsPerPixel);
    }

    // Called when the network spawns this player, which can be before Start
    public void Initialize(Vector2 position, PrisonerLook newLook, bool isSimulated)
    {
        body = GetComponent<Rigidbody2D>();
        bodyCollider = GetComponent<BoxCollider2D>();
        healthController = GetComponent<HealthController>();
        networkController = GetComponent<PlayerNetworkController>();
        cards = GetComponent<PlayerCardController>();
        bodySize = bodyCollider.size;
        spawnPosition = position;
        body.interpolation = isSimulated ? RigidbodyInterpolation2D.Interpolate : RigidbodyInterpolation2D.None;

        healthController.OnDied += HandleDied;
        healthController.OnRespawned += HandleRespawned;

        moveAction = InputManager.Get("Player/Move");
        jumpAction = InputManager.Get("Player/Jump");
        crouchAction = InputManager.Get("Player/Crouch");
        sprintAction = InputManager.Get("Player/Sprint");
        dashAction = InputManager.Get("Player/Dash");
        shownOffset = Vector2.zero;

        aim = Vector2.right;
        moveInput = 0f;
        climbInput = 0f;
        isJumpHeld = false;
        isCrouchHeld = false;
        isSprintHeld = false;
        isJumpPressed = false;
        isDashPressed = false;
        ResetMovement();
        pixelBody.Initialize(lookConfig);
        pixelBody.SetMetalBones(hasMetalBones, metalBones);
        SetLook(newLook);
        poseController.Initialize(lookConfig.shoulderHeight);
        vitalsController.Initialize();
        soundController.Initialize();
        voiceController.Initialize();
        nameController.Initialize();
        meleeController.Initialize();
        dashController.Initialize();
        toolController.Initialize();
    }

    public void SetLook(PrisonerLook newLook)
    {
        look = newLook;
        pixelBody.Dress(look);
    }

    public PlayerLookConfig GetLookConfig() { return lookConfig; }
    public PlayerMovementConfig GetMovementConfig() { return config; }

    void OnDestroy()
    {
        if (healthController == null) return; // Never spawned

        healthController.OnDied -= HandleDied;
        healthController.OnRespawned -= HandleRespawned;
    }

    #region INPUT
    public void ReadInput()
    {
        moveInput = moveAction.ReadValue<Vector2>().x;
        climbInput = moveAction.ReadValue<Vector2>().y;
        isJumpHeld = jumpAction.IsPressed();
        isCrouchHeld = crouchAction.IsPressed();
        isSprintHeld = sprintAction.IsPressed();
        if (jumpAction.WasPressedThisFrame()) isJumpPressed = true;
        if (dashAction.WasPressedThisFrame()) isDashPressed = true;
    }

    public PlayerInputState TakeInput(int tick)
    {
        PlayerInputState input = new()
        {
            tick = tick,
            move = moveInput,
            climb = climbInput,
            isJumpPressed = isJumpPressed,
            isJumpHeld = isJumpHeld,
            isCrouchHeld = isCrouchHeld,
            isSprintHeld = isSprintHeld,
            isDashPressed = isDashPressed,
            aim = aim
        };

        isJumpPressed = false;
        isDashPressed = false;
        return input;
    }
    #endregion

    #region LIFE
    private void HandleDied() { move.playerState = PlayerState.Dead; }

    // Not in this round. He didn't die, so nobody hears or cheers
    public void StayOut()
    {
        move.playerState = PlayerState.Dead;
        wasDead = true;
        voiceController.Initialize();
        pixelBody.SetVisible(false);
    }

    public void SetSpawnPosition(Vector2 position) { spawnPosition = position; }
    public void Arrive() { move.arriveTimer = arrivalController.GetTotalTime(); } // Server only
    public bool IsArriving() { return move.arriveTimer > 0f; }
    public void Vanish() { move.leaveTimer = Time.fixedDeltaTime; } // Server only
    public bool IsHeld() { return IsArriving() || move.IsLeaving(); } // Nothing he presses counts

    private void HandleRespawned() { ResetMovement(); }

    private void ResetMovement()
    {
        move = new PlayerMoveState
        {
            position = spawnPosition,
            playerState = PlayerState.Falling,
            weapon = move.weapon // Up to the weapon controller
        };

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

    // Server only. Shoves him, but he keeps full control
    public void TakeHit(Vector2 shove, bool isFoldedOver)
    {
        move.push = shove.x;
        move.velocity.y += Mathf.Max(0f, shove.y);
        move.flinch.timer = config.flinchTime;
        move.flinch.count++;
        move.flinch.isFoldedOver = isFoldedOver;
        move.flinch.isPushedRight = shove.x >= 0f;
    }

    // Server only. Off his feet, and barely steering for a moment
    public void TakeLaunch(Vector2 velocity, float time, float freeze)
    {
        if (IsDead()) return;

        move.velocity = velocity;
        move.push = 0f;
        move.launchTimer = time;
        move.freezeTimer = freeze;
        move.dashTimer = 0f;
        move.isCrouched = false;
        move.playerState = PlayerState.Jumping;
        move.hasJumped = false;
        move.coyoteTimer = 0f;
        move.melee.Stop();
    }

    // Server only
    public bool TryTakeCrash(out float side)
    {
        side = crashSide;
        crashSide = 0f;
        return side != 0f;
    }

    // Server only. Any hit does that
    public void BreakCharge()
    {
        if (move.melee.isCharging) move.melee.Stop();
    }

    // Nothing he presses counts while he's in the middle of a sprint attack
    private PlayerInputState Hold(PlayerInputState input)
    {
        input.move = 0f;
        input.climb = 0f;
        input.isJumpPressed = false;
        input.isJumpHeld = true; // Otherwise he falls sooner
        input.isCrouchHeld = false;
        input.isSprintHeld = false;
        input.isDashPressed = false;
        return input;
    }

    #region MOVEMENT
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
        move.aim = GetFacingAim(input.aim);
        move.aimDistance = input.aimDistance;
        if (IsDead()) return;

        float deltaTime = Time.fixedDeltaTime;
        if (move.IsLeaving()) move.leaveTimer += deltaTime;
        if (move.freezeTimer > 0f)
        {
            move.freezeTimer -= deltaTime;
            return;
        }

        move.arriveTimer = Mathf.Max(0f, move.arriveTimer - deltaTime);
        if (move.melee.isLocked) input = Hold(input);
        Vector2 position = move.position;
        PlayerState lastState = move.playerState;
        if (input.isJumpPressed) move.jumpBufferTimer = config.jumpBufferTime;
        if (input.isDashPressed) move.dashBufferTimer = config.dashBufferTime;

        if (move.IsOnLedge())
        {
            position = move.playerState == PlayerState.Hanging ? Hang(input, position, deltaTime) : Climb(input, deltaTime);
            FinishTick(position, lastState, deltaTime);
            return;
        }

        UpdateWallSide(position);
        UpdateSkating(position);
        if (move.dashBufferTimer > 0f) TryDash(input);
        UpdateCrouch(input, position);
        UpdateRun(input, deltaTime);

        TryJump(position);

        float startSpeed = move.velocity.y;
        UpdateGravity(input, deltaTime);
        float fallDistance = (startSpeed + move.velocity.y) * 0.5f * deltaTime;

        float moveDistance = StopUnderLedge(input, position, move.velocity.x * deltaTime);
        float runSpeed = move.IsDashing() ? GetDashExit().x : move.velocity.x; // A kick off a wall doesn't get the speed of a dash
        position = MoveHorizontally(position, moveDistance);
        RememberWall(runSpeed);
        position = MoveByPush(position, deltaTime);
        position = MoveVertically(position, fallDistance, out bool isLanded);

        UpdateState(input, isLanded);
        TryGrabLedge(input, position);
        FinishTick(position, lastState, deltaTime);
    }

    private void FinishTick(Vector2 position, PlayerState lastState, float deltaTime)
    {
        bool isGhosting = IsGhosting();
        UpdateTimers(deltaTime);
        if (isGhosting && !move.IsDashing() && IsInsideLevel(position)) move.dashTimer = deltaTime; // Not before he's out of the wall
        vitalsController.Simulate(ref move, lastState, cards.GetStat(StatID.Stamina_Cost, 1f), deltaTime);
        move.runPhase = Mathf.Repeat(move.runPhase + poseController.GetPhaseStep(move, move.velocity.x, deltaTime), Mathf.PI * 2f);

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

    private float GetSprintSpeed() { return cards.GetStat(StatID.Run_Speed, config.sprintSpeed) * GetRush() * weaponSpeed; }
    private float GetJogSpeed() { return cards.GetStat(StatID.Run_Speed, config.jogSpeed) * GetRush() * weaponSpeed; }
    private float GetRush()
    {
        float rush = 1f + cards.GetStat(StatID.Adrenaline, 0f) * move.adrenaline / PlayerMoveState.AdrenalineSteps;
        return rush * (1f + cards.GetStat(StatID.Skating, 0f) * move.skating / PlayerMoveState.SkatingSteps);
    }

    // By the floor under him, which is the same on every machine. In the air he keeps what he had
    private void UpdateSkating(Vector2 position)
    {
        const float reach = 7f; // Pixels to either side

        if (!move.IsGrounded()) return;

        move.skating = 0;
        if (cards.Count(CardID.Blood_Skates) == 0) return;

        Vector2 feet = position + Vector2.down * (bodySize.y * 0.5f);
        float soaked = MatterManager.Instance.GetGroundBlood(feet, reach);
        move.skating = (byte)Mathf.CeilToInt(Mathf.Clamp01(soaked) * PlayerMoveState.SkatingSteps); // Any blood at all already helps
    }

    // What he points at
    public Vector2 GetAimPoint() { return move.position + GetShoulderOffset() + move.aim * move.aimDistance; }

    // How much harder he hits for how fast he is. 1 without the card
    public float GetMomentum() { return 1f + cards.GetStat(StatID.Momentum, 0f) * move.velocity.magnitude / config.sprintSpeed; }

    // Server only. In steps, so a client isn't corrected with every drop he loses
    public void SetAdrenaline(float health)
    {
        float lost = Mathf.InverseLerp(100f, cards.GetConfig().adrenaline.fullAtHealth, health);
        move.adrenaline = (byte)Mathf.FloorToInt(lost * PlayerMoveState.AdrenalineSteps);
    }
    private float GetDashTime() { return cards.GetStat(StatID.Dash_Time, config.dashTime); }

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
        bool wantsCrouch = (input.isCrouchHeld || move.HasNoLegs()) && move.IsGrounded();
        if (wantsCrouch == move.isCrouched) return;

        if (!wantsCrouch)
        {
            move.isCrouched = !HasRoomToStand(position);
            return;
        }

        bool isFast = move.HasBothLegs() && Mathf.Abs(move.velocity.x) >= GetSprintSpeed() * config.slideStartShare;
        move.isCrouched = true;
        move.playerState = isFast ? PlayerState.Sliding : PlayerState.Crouching;
    }

    /// <summary>
    /// Straight to the side, on the ground or in the air: the way he's going, or looking when he stands still. It ends whatever swing he is in.
    /// </summary>
    private void TryDash(PlayerInputState input)
    {
        bool isWaiting = move.dashCooldownTimer > 0f && move.dashCount >= cards.GetStat(StatID.Dashes, 1f);
        bool isBusy = move.IsDashing() || move.launchTimer > 0f;
        if (isWaiting || isBusy || move.isSpent || move.HasNoLegs()) return;

        move.dashWay = FindDashWay(input);
        float side = move.dashWay.x < 0f ? -1f : 1f;
        move.dashTimer = GetDashTime();
        move.dashCooldownTimer = cards.GetStat(StatID.Dash_Cooldown, config.dashCooldown);
        move.dashCount++;
        if (networkController.IsServer && cards.Count(CardID.Leaky) > 0) networkController.GetDamageController().Spend(cards.GetConfig().leaky.cost);
        move.dashBufferTimer = 0f;
        vitalsController.TireFromDash(ref move, cards.GetStat(StatID.Dash_Cost, 1f) * cards.GetStat(StatID.Stamina_Cost, 1f));
        move.dashExitSpeed = side * Mathf.Max(GetSprintSpeed(), Vector2.Dot(move.velocity, move.dashWay)); // Never slower than he was
        move.wallJumpLockTimer = 0f;
        move.melee.Stop();
        if (move.IsGrounded() && move.dashWay.y > 0f) LeaveFloor();
        if (!move.IsGrounded()) move.velocity.y = 0f;
        ApplyDashSpeed();
    }

    private void LeaveFloor()
    {
        move.playerState = PlayerState.Jumping;
        move.hasJumped = true;
        move.coyoteTimer = 0f;
    }

    // With the Free Dash synergy it goes where he points. On the floor only if that's clearly up
    private Vector2 FindDashWay(PlayerInputState input)
    {
        const float flattest = 0.25f; // About 15 degrees

        bool isFree = cards.GetSynergyCount(SynergyID.Free_Dash) > 0;
        bool isFlat = move.IsGrounded() && input.aim.y < flattest;
        if (isFree && !isFlat && input.aim != Vector2.zero) return input.aim.normalized;

        float way = !isFree && Mathf.Abs(input.move) > 0.01f ? input.move : input.aim.x;
        return way < 0f ? Vector2.left : Vector2.right;
    }

    private Vector2 GetDashExit() { return move.dashWay * Mathf.Abs(move.dashExitSpeed); }

    private void ApplyDashSpeed()
    {
        Vector2 velocity = move.dashWay * GetDashSpeed();
        move.velocity.x = velocity.x;
        if (move.dashWay.y != 0f) move.velocity.y = velocity.y;
    }

    // A burst that eases into the speed he leaves with
    private float GetDashSpeed()
    {
        float exit = Mathf.Abs(move.dashExitSpeed);
        float share = 1f - move.dashTimer / GetDashTime();
        return Mathf.Lerp(Mathf.Max(config.dashSpeed, exit), exit, share * share);
    }

    private void UpdateDash(float deltaTime)
    {
        move.dashCooldownTimer -= deltaTime;
        if (move.dashCooldownTimer <= 0f) move.dashCount = 0;
        if (!move.IsDashing()) move.dashBufferTimer -= deltaTime; // One pressed meanwhile comes right after
        if (!move.IsDashing()) return;

        move.dashTimer -= deltaTime;
        bool isStoppedByWall = move.velocity.x == 0f;
        if (move.IsDashing()) return;

        if (!isStoppedByWall) move.velocity.x = GetDashExit().x;
        if (move.dashWay.y != 0f && move.velocity.y != 0f) move.velocity.y = GetDashExit().y; // 0 is the ceiling or the floor
    }

    private void UpdateRun(PlayerInputState input, float deltaTime)
    {
        if (move.IsDashing())
        {
            ApplyDashSpeed();
            return;
        }

        if (move.wallJumpLockTimer > 0f) return;

        if (move.launchTimer > 0f)
        {
            float steering = config.airAcceleration * config.launchSteering * Mathf.Abs(input.move);
            move.velocity.x = Mathf.MoveTowards(move.velocity.x, input.move * GetJogSpeed(), steering * deltaTime);
            return;
        }

        if (move.isCrouched && move.playerState == PlayerState.Sliding)
        {
            move.velocity.x = Mathf.MoveTowards(move.velocity.x, 0f, cards.GetStat(StatID.Slide_Friction, config.slideFriction) * deltaTime);
            return;
        }

        bool isTooFast = input.move * move.velocity.x > 0f && Mathf.Abs(move.velocity.x) > GetSprintSpeed();
        bool isSprinting = CanSprint(input) && !move.isCrouched;
        if (isTooFast && (!move.IsGrounded() || isSprinting))
        {
            move.velocity.x = Mathf.MoveTowards(move.velocity.x, Mathf.Sign(move.velocity.x) * GetSprintSpeed(), config.excessFade * deltaTime);
            return;
        }

        bool isSteering = Mathf.Abs(input.move) > 0.01f;
        float acceleration = isSteering ? config.airAcceleration : config.airDeceleration;

        if (move.IsGrounded())
        {
            acceleration = isSteering ? config.groundAcceleration : cards.GetStat(StatID.Ground_Grip, config.groundDeceleration);
        }

        move.velocity.x = Mathf.MoveTowards(move.velocity.x, input.move * GetTopSpeed(input), acceleration * deltaTime);
    }

    // In a sprint attack or a dash he faces where he's going, wherever he aims
    private Vector2 GetFacingAim(Vector2 wanted)
    {
        if (move.melee.isSprintAttack) return move.melee.isRight ? Vector2.right : Vector2.left;
        if (move.IsDashing()) return move.dashExitSpeed > 0f ? Vector2.right : Vector2.left;
        return wanted;
    }

    private bool CanSprint(PlayerInputState input) { return input.isSprintHeld && !move.isSpent && !move.melee.isSprintStopped && move.HasBothLegs(); }

    private float GetTopSpeed(PlayerInputState input)
    {
        if (move.HasNoLegs()) return config.noLegsSpeed;
        if (move.isCrouched) return config.crouchSpeed;
        if (CanSprint(input)) return GetSprintSpeed();

        // Letting go of sprint in the air doesn't slow him down until he lands
        bool isKeepingSpeed = !move.IsGrounded() && input.move * move.velocity.x > 0f;
        return isKeepingSpeed ? Mathf.Clamp(Mathf.Abs(move.velocity.x), GetJogSpeed(), GetSprintSpeed()) : GetJogSpeed();
    }

    private void UpdateGravity(PlayerInputState input, float deltaTime)
    {
        if (move.IsDashing() && !move.IsGrounded())
        {
            if (move.dashWay.y == 0f) move.velocity.y = 0f;
            return;
        }

        float gravity = config.GetGravity();
        if (move.velocity.y < 0f) gravity *= config.fallGravityMultiplier;
        if (move.velocity.y > 0f && !input.isJumpHeld) gravity *= config.releaseGravityMultiplier;

        float maxFallSpeed = move.playerState == PlayerState.Wall_Sliding ? config.wallSlideSpeed : config.maxFallSpeed;
        move.velocity.y = Mathf.Max(move.velocity.y - gravity * deltaTime, -maxFallSpeed);
    }

    private float GetJumpSpeed() { return config.GetJumpSpeed(cards.GetStat(StatID.Jump_Height, config.jumpHeight)); }

    private void TryJump(Vector2 position)
    {
        if (move.jumpBufferTimer <= 0f || move.HasNoLegs() || move.IsDashing()) return;
        if (move.isCrouched && !HasRoomToStand(position)) return;

        if (move.coyoteTimer > 0f)
        {
            move.velocity.y = GetJumpSpeed();
        }
        else if (wallSide != 0)
        {
            move.velocity = new Vector2(-wallSide * config.wallJumpSpeed.x, config.wallJumpSpeed.y);
            move.wallJumpLockTimer = config.wallJumpLockTime;
        }
        else if (move.airJumpCount < cards.GetStat(StatID.Air_Jumps, 0f) && move.launchTimer <= 0f)
        {
            move.velocity.y = GetJumpSpeed();
            move.airJumpCount++;
        }
        else
        {
            return;
        }

        move.isCrouched = false;
        move.hasJumped = true;
        move.jumpBufferTimer = 0f;
        move.coyoteTimer = 0f;
    }

    private void UpdateState(PlayerInputState input, bool isLanded)
    {
        if (isLanded)
        {
            move.hasJumped = false;
            move.airJumpCount = 0;
            move.coyoteTimer = config.coyoteTime;
            if (move.isCrouched)
            {
                bool isSliding = move.playerState == PlayerState.Sliding && Mathf.Abs(move.velocity.x) > config.crouchSpeed;
                move.playerState = isSliding ? PlayerState.Sliding : PlayerState.Crouching;
                return;
            }

            move.playerState = GetRunState();
            return;
        }

        bool isPushingWall = wallSide != 0 && input.move * wallSide > 0.01f;

        if (move.velocity.y > 0f) move.playerState = PlayerState.Jumping;
        else if (isPushingWall) move.playerState = PlayerState.Wall_Sliding;
        else move.playerState = PlayerState.Falling;
    }

    private PlayerState GetRunState()
    {
        float speed = Mathf.Abs(move.velocity.x);
        if (speed <= 0.01f) return PlayerState.Idle;

        return speed > GetJogSpeed() + 0.1f ? PlayerState.Sprinting : PlayerState.Jogging;
    }

    private void UpdateTimers(float deltaTime)
    {
        if (!move.IsGrounded()) move.coyoteTimer -= deltaTime;
        if (!move.IsDashing()) move.jumpBufferTimer -= deltaTime; // A jump pressed meanwhile comes right after
        move.wallJumpLockTimer -= deltaTime;
        move.ledgeCooldownTimer -= deltaTime;
        move.launchTimer = move.IsGrounded() ? 0f : move.launchTimer - deltaTime;
        UpdateDash(deltaTime);
        move.wallSpeedTimer -= deltaTime;
        if (move.wallSpeedTimer <= 0f) move.wallSpeed = 0f;
        move.flinch.timer = Mathf.Max(0f, move.flinch.timer - deltaTime);
    }
    #endregion

    #region LEDGES
    private const float LedgeInput = 0.4f; // How far a stick has to lean to count

    private void TryGrabLedge(PlayerInputState input, Vector2 position)
    {
        bool isBusy = IsGhosting() || move.IsGrounded() || move.melee.isLocked || move.launchTimer > 0f || move.isCrouched || input.isCrouchHeld || input.climb < -LedgeInput;
        bool isWaiting = move.ledgeCooldownTimer > 0f || move.wallJumpLockTimer > 0f;
        if (isBusy || isWaiting) return;

        if (Mathf.Abs(input.move) >= LedgeInput)
        {
            TryGrabSide(input, position, input.move < 0f ? -1 : 1);
            return;
        }

        // With no direction held, falling past a ledge after a jump is enough. Walking off one isn't
        if (!move.hasJumped || move.velocity.y > 0f || TryGrabSide(input, position, 1)) return;
        TryGrabSide(input, position, -1);
    }

    private bool TryGrabSide(PlayerInputState input, Vector2 position, int side)
    {
        if (!FindLedge(position, side, out Vector2 ledge)) return false;
        if (WillJumpClear(input, position, ledge.y)) return false;

        move.ledge = ledge;
        move.ledgeSide = side;
        if (move.CountHands() == 0 || !CanHang() && !HasRoomToClimb(position)) return false;

        move.playerState = CanHang() ? PlayerState.Hanging : PlayerState.Climbing;
        move.velocity = Vector2.zero;
        move.dashTimer = 0f;
        move.jumpBufferTimer = 0f;
        move.hasLetGo = false;
        move.airJumpCount = 0;
        move.hangTime = 0f;
        move.climbProgress = 0f;
        move.climbStart = position;
        return true;
    }

    private bool WillJumpClear(PlayerInputState input, Vector2 position, float ledgeHeight)
    {
        return position.y - bodySize.y * 0.5f + GetRiseLeft(input) > ledgeHeight;
    }

    private float GetRiseLeft(PlayerInputState input)
    {
        if (move.velocity.y <= 0f) return 0f;

        float gravity = config.GetGravity() * (input.isJumpHeld ? 1f : config.releaseGravityMultiplier);
        return move.velocity.y * move.velocity.y / (2f * gravity);
    }

    /// <summary>
    /// A jump toward a platform from too close would carry him underneath it, to bump his head. This holds him at its edge until he is
    /// high enough to grab it. Returns how far to move sideways this tick.
    /// </summary>
    private float StopUnderLedge(PlayerInputState input, Vector2 position, float distance)
    {
        if (move.playerState != PlayerState.Jumping || input.isCrouchHeld || Mathf.Abs(input.move) < 0.3f) return distance;
        if (move.ledgeCooldownTimer > 0f || move.wallJumpLockTimer > 0f) return distance;

        int side = input.move < 0f ? -1 : 1;
        float pixel = PixelScale.UnitsPerPixel;
        float halfWidth = bodySize.x * 0.5f;
        float head = position.y + bodySize.y * 0.5f;
        float reach = GetRiseLeft(input) + config.ledgeReach * pixel;

        float probeX = position.x + side * (halfWidth + pixel) + distance;
        RaycastHit2D underside = Physics2D.Raycast(new Vector2(probeX, head), Vector2.up, reach, config.solidLayers);
        if (underside.collider == null || underside.distance <= 0f) return distance;

        // Its edge has to be ahead of him, or only just behind his leading side
        float allowedOverlap = config.ledgeSideReach * pixel;
        Vector2 edgeStart = new(position.x + side * (halfWidth - allowedOverlap), underside.point.y + pixel);
        RaycastHit2D edge = Physics2D.Raycast(edgeStart, Vector2.right * side, allowedOverlap + Mathf.Abs(distance) + pixel * 2f, config.solidLayers);
        if (edge.collider == null || edge.distance <= 0f) return distance;

        RaycastHit2D top = Physics2D.Raycast(new Vector2(edge.point.x + side * pixel, head + reach), Vector2.down, reach, config.solidLayers);
        if (top.collider == null || top.distance <= 0f) return distance; // Too high to grab

        float waitX = edge.point.x - side * (halfWidth + config.skinWidth);
        float toWait = (waitX - position.x) * side;
        return side * Mathf.Clamp(toWait, -config.hangPullSpeed * Time.fixedDeltaTime, Mathf.Abs(distance));
    }

    // Looks for something solid beside the body with open space on top of it
    private bool FindLedge(Vector2 position, int side, out Vector2 ledge)
    {
        ledge = Vector2.zero;
        float pixel = PixelScale.UnitsPerPixel;
        float highest = position.y + bodySize.y * 0.5f + config.ledgeReach * pixel;
        float lowest = position.y + config.ledgeGrabHeight * pixel;
        float sideReach = bodySize.x * 0.5f + config.ledgeSideReach * pixel;
        float probeX = position.x + side * sideReach;

        RaycastHit2D top = Physics2D.Raycast(new Vector2(probeX, highest), Vector2.down, highest - lowest, config.solidLayers);
        if (top.collider == null || top.distance <= 0f) return false; // Nothing there, or a wall going further up

        RaycastHit2D face = Physics2D.Raycast(new Vector2(position.x, top.point.y - pixel), Vector2.right * side, sideReach + pixel, config.solidLayers);
        if (face.collider == null || face.distance <= 0f) return false;

        ledge = new Vector2(face.point.x, top.point.y);
        Vector2 standing = GetClimbEnd(ledge, side);
        return HasRoomToStand(standing) || HasRoomToCrouch(standing);
    }

    private Vector2 GetClimbEnd(Vector2 ledge, int side)
    {
        return ledge + new Vector2(side * (bodySize.x * 0.5f + config.skinWidth), bodySize.y * 0.5f + config.skinWidth * 0.5f);
    }

    private bool HasRoomToClimb(Vector2 position)
    {
        float height = GetClimbEnd(move.ledge, move.ledgeSide).y - position.y;
        SweepDistance(position, Vector2.up, Mathf.Max(0f, height), config.solidLayers, out bool isBlocked);
        return !isBlocked;
    }

    private Vector2 Hang(PlayerInputState input, Vector2 position, float deltaTime)
    {
        move.velocity = Vector2.zero;
        float toward = input.move * move.ledgeSide;
        bool isAway = toward < -LedgeInput;
        bool isJump = move.jumpBufferTimer > 0f;
        if (toward < LedgeInput) move.hasLetGo = true;
        move.hangTime += deltaTime;

        if (isAway && isJump)
        {
            LeaveLedge(PlayerState.Jumping);
            move.velocity = new Vector2(-move.ledgeSide * config.wallJumpSpeed.x, config.wallJumpSpeed.y);
            move.wallJumpLockTimer = config.wallJumpLockTime;
            move.jumpBufferTimer = 0f;
            move.hasJumped = true;
            return position;
        }

        if (isAway || input.isCrouchHeld || input.climb < -LedgeInput || !CanHang())
        {
            LeaveLedge(PlayerState.Falling);
            return position;
        }

        bool isPushingUp = toward > LedgeInput && (move.hasLetGo || move.hangTime >= config.autoClimbDelay);
        if ((isJump || isPushingUp || input.climb > LedgeInput) && HasRoomToClimb(position))
        {
            move.playerState = PlayerState.Climbing;
            move.jumpBufferTimer = 0f;
            move.climbProgress = 0f;
            move.climbStart = position;
            return position;
        }

        // Pulls him in under the ledge
        Vector2 target = new(move.ledge.x - move.ledgeSide * (bodySize.x * 0.5f + config.skinWidth), move.ledge.y - config.hangHeight * PixelScale.UnitsPerPixel);
        Vector2 step = Vector2.MoveTowards(position, target, config.hangPullSpeed * deltaTime) - position;
        position = MoveHorizontally(position, step.x);
        return MoveVertically(position, step.y, out _);
    }

    // Straight up beside the ledge, then over it, so the body never cuts through the corner
    private Vector2 Climb(PlayerInputState input, float deltaTime)
    {
        const float upShare = 0.65f;
        move.velocity = Vector2.zero;

        Vector2 end = GetClimbEnd(move.ledge, move.ledgeSide);
        if (input.move * move.ledgeSide < -0.3f && move.climbProgress < upShare)
        {
            LeaveLedge(PlayerState.Falling);
            return move.position;
        }

        float fullHeight = (config.hangHeight * PixelScale.UnitsPerPixel) + bodySize.y * 0.5f;
        float duration = config.climbTime * Mathf.Clamp((end.y - move.climbStart.y) / fullHeight, 0.45f, 1f);
        move.climbProgress = Mathf.Min(1f, move.climbProgress + deltaTime / duration);

        float up = Mathf.SmoothStep(0f, 1f, move.climbProgress / upShare);
        float over = Mathf.SmoothStep(0f, 1f, (move.climbProgress - upShare) / (1f - upShare));
        Vector2 position = new(Mathf.Lerp(move.climbStart.x, end.x, over), Mathf.Lerp(move.climbStart.y, end.y, up));
        if (move.climbProgress < 1f) return position;

        bool isHolding = input.move * move.ledgeSide > 0.3f;
        move.isCrouched = !HasRoomToStand(end);
        move.playerState = move.isCrouched ? PlayerState.Crouching : isHolding ? PlayerState.Jogging : PlayerState.Idle;
        move.hasJumped = false;
        move.velocity.x = isHolding && !move.isCrouched ? move.ledgeSide * config.climbExitSpeed : 0f;
        move.coyoteTimer = config.coyoteTime;
        return end;
    }

    private void LeaveLedge(PlayerState newState)
    {
        move.playerState = newState;
        move.ledgeCooldownTimer = config.ledgeCooldown;
        move.hasJumped = false;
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

    private bool HasRoomToStand(Vector2 position) { return IsShapeFree(position, false); }
    private bool HasRoomToCrouch(Vector2 position) { return IsShapeFree(position, true); }

    private bool IsShapeFree(Vector2 position, bool isCrouched)
    {
        Vector2 checkSize = GetShapeSize(isCrouched) - Vector2.one * (config.skinWidth * 2f);
        return Physics2D.OverlapBox(position + GetShapeOffset(isCrouched), checkSize, 0f, config.solidLayers) == null;
    }

    #region GHOST
    private bool IsGhosting() { return move.IsDashing() && cards.GetSynergyCount(SynergyID.Real_Ghost) > 0; }

    private bool IsInsideLevel(Vector2 position)
    {
        Vector2 size = GetShapeSize(move.isCrouched) - Vector2.one * (config.skinWidth * 2f);
        return Physics2D.OverlapBox(position + GetShapeOffset(move.isCrouched), size, 0f, config.solidLayers) != null;
    }

    // Through anything, but never out of the arena
    private bool CanPass(Vector2 position)
    {
        const int border = 48; // Pixels, for the outer walls and half of him

        if (!IsGhosting()) return false;

        LevelPixels level = LevelManager.GetPixels();
        Vector2 cell = position / PixelScale.UnitsPerPixel - level.origin;
        return cell.x > border && cell.y > border + 10 && cell.x < level.width - border && cell.y < level.height - border - 10;
    }
    #endregion

    private Vector2 MoveHorizontally(Vector2 position, float distance)
    {
        if (CanPass(position + Vector2.right * distance)) return position + Vector2.right * distance;

        Vector2 direction = distance < 0f ? Vector2.left : Vector2.right;
        float allowedDistance = SweepDistance(position, direction, Mathf.Abs(distance), config.solidLayers, out bool isBlocked);

        bool isCrash = isBlocked && move.launchTimer > 0f && Mathf.Abs(move.velocity.x) >= config.crashSpeed;
        if (isCrash && networkController.IsServer) crashSide = direction.x;
        if (isBlocked) move.velocity.x = 0f;
        return position + direction * allowedDistance;
    }

    // The most speed a wall took from him lately, so holding on against it doesn't overwrite it
    private void RememberWall(float runSpeed)
    {
        bool isStopped = move.velocity.x == 0f && Mathf.Abs(runSpeed) > Mathf.Abs(move.wallSpeed);
        if (!isStopped) return;

        move.wallSpeed = runSpeed;
        move.wallSpeedTimer = config.wallMemoryTime;
    }

    private Vector2 MoveByPush(Vector2 position, float deltaTime)
    {
        if (move.push == 0f) return position;

        Vector2 direction = move.push < 0f ? Vector2.left : Vector2.right;
        float allowedDistance = SweepDistance(position, direction, Mathf.Abs(move.push) * deltaTime, config.solidLayers, out bool isBlocked);
        move.push = isBlocked ? 0f : Mathf.MoveTowards(move.push, 0f, config.pushFriction * deltaTime);
        return position + direction * allowedDistance;
    }

    private Vector2 MoveVertically(Vector2 position, float distance, out bool isLanded)
    {
        isLanded = false;
        bool isPassing = CanPass(position + Vector2.up * distance) && (move.dashWay.y != 0f || IsInsideLevel(position));
        if (isPassing) return position + Vector2.up * distance;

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
    // His whole body lights up for a moment, twice
    public void Pulse(Color color, float time, float strength)
    {
        pulseStrength = strength;
        pulseColor = color;
        pulseTime = time;
        pulseEnds = Time.time + time;
    }

    private void ShowPulse()
    {
        bool isOnRow = networkController.GetDamageController().IsOnDeathRow() && !IsDead(); // Glows red as long as it lasts
        bool isPulsing = Time.time < pulseEnds && !IsDead();
        if (!isOnRow && !isPulsing && !wasGlowing) return;

        wasGlowing = isOnRow || isPulsing;
        Color color = isPulsing ? pulseColor : cards.GetConfig().deathRow.color;
        float flash = isOnRow ? 0.35f + 0.2f * Mathf.Sin(Time.time * 14f) : 0f;
        if (isPulsing) flash = pulseStrength * Mathf.Abs(Mathf.Sin((pulseEnds - Time.time) / pulseTime * Mathf.PI * 2f));
        pixelBody.SetArrival(1f, flash, color);
        if (wasGlowing) LightManager.Instance.AddGlow(pixelBody.transform.position, 70, color * flash * 2f);
    }

    public void UpdateLook(float correctionSmoothing)
    {
        shownOffset *= Mathf.Exp(-correctionSmoothing * Time.deltaTime);
        Vector2 shownAim = GetFacingAim(aim);
        pixelBody.transform.localPosition = shownOffset;
        vitalsController.UpdateVitals(move);
        meleeController.UpdateLook(move, shownAim, poseController);
        dashController.UpdateLook(move, shownAim, poseController);
        toolController.AddPose(move, shownAim, poseController);
        poseController.UpdatePose(move, shownAim, wallSide, vitalsController);
        toolController.ShowInHand(move, poseController);
        meleeController.ShowWallTouch(poseController);
        soundController.UpdateSounds(move, poseController.GetRunPhase(), wallSide);
        voiceController.UpdateVoice(move, look, pixelBody);
        pixelBody.SetVisible(!IsDead());
        arrivalController.UpdateLook(move, networkController.IsPlayedHere());
        ShowPulse();
        nameController.UpdateName(pixelBody.transform.position, GetShapeSize(move.isCrouched).y / PixelScale.UnitsPerPixel, !IsDead() && !arrivalController.IsAppearing(move) && !move.IsLeaving());
        if (IsDead() && !wasDead) OnAnyoneDied?.Invoke();
        wasDead = IsDead();
        bodyCollider.enabled = !IsDead();
    }
    #endregion
}
