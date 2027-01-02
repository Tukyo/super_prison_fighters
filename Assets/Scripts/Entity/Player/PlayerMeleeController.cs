using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Punches and kicks. The swing is part of the tick, like moving, so it can be predicted and replayed. Only the server decides what it hits.
/// </summary>
[RequireComponent(typeof(PlayerController))]
[RequireComponent(typeof(PlayerNetworkController))]
[RequireComponent(typeof(PlayerWeaponController))]
public class PlayerMeleeController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private MeleeData kick; // Works with anything in his hands
    [SerializeField] private MeleeData throwing; // Only the arm; what he throws does the hitting
    [SerializeField] private PlayerPoseConfig poseConfig;
    [SerializeField] private ImpactEffect impactPrefab;
    [SerializeField] private MaterialRegistry materials;

    private const float LongestTime = 10f; // Seconds it keeps counting after a swing
    private const float HipHeight = -2f; // Pixels from the body's centre
    private const float CrouchHipHeight = -12f;
    private const float FrontHandTurn = 23f; // Degrees that keep a fist level at the end of a straight arm
    private const float BackHandTurn = 18f;
    private const float LayerSpeed = 9f; // How fast his fists come up, in parts per second

    private PlayerController playerController;
    private PlayerNetworkController networkController;
    private PlayerWeaponController weaponController;
    private PlayerSprintAttack sprintAttack;
    private PlayerCardController cards;
    private InputAction kickAction;
    private bool isKickPressed; // Kept until the next tick takes it

    // On the server, and on the machine of whoever is playing him
    private readonly HashSet<Object> struck = new(); // By this swing, so it hits everything once
    private readonly HashSet<PlayerNetworkController> cutByDash = new();
    private readonly Vector2[] clawsNow = new Vector2[3];
    private readonly Vector2[] clawsBefore = new Vector2[3];
    private bool wasSlashing;
    private readonly HashSet<PlayerNetworkController> bowledOver = new(); // In this slide
    private int struckCount;
    private bool hasHitSomething;

    // Runs smoothly between ticks
    private float shownTime;
    private int shownCount;
    private bool isSwingSoundDue;
    private float shownExtended; // How far the swing is: 0 is the windup, 1 all the way out
    private float lastExtended;
    private float stoppedAt; // Where a wall stopped it
    private bool hasTouchedWall;
    private float shownFlinch;
    private int shownFlinchCount;
    private float woundFlinch; // Seconds left of one from a bullet or a blade. Every machine shows its own
    private float woundFlinchStrength;
    private bool isWoundFromLeft;
    private float guardAmount;
    private float flyingAmount;
    private float flyingTime;
    private float flyingSide;
    private float standAmount; // 1 when his legs have nothing else to do

    public void Initialize()
    {
        playerController = GetComponent<PlayerController>();
        networkController = GetComponent<PlayerNetworkController>();
        weaponController = GetComponent<PlayerWeaponController>();
        sprintAttack = GetComponent<PlayerSprintAttack>();
        cards = GetComponent<PlayerCardController>();
        sprintAttack.Initialize();
        kickAction = InputManager.Get("Player/Kick");
        isKickPressed = false;
        struck.Clear();
        struckCount = 0;
        shownCount = 0;
        isSwingSoundDue = false;
        stoppedAt = 1f;
        hasTouchedWall = false;
        shownFlinch = 0f;
        shownFlinchCount = 0;
        woundFlinch = 0f;
        guardAmount = 0f;
        flyingAmount = 0f;
        flyingTime = 0f;
        standAmount = 1f;
    }

    #region INPUT
    public void ReadInput()
    {
        if (kickAction.WasPressedThisFrame()) isKickPressed = true;
    }

    public void AddInput(ref PlayerInputState input)
    {
        input.isKickPressed = isKickPressed;
        input.isKickHeld = kickAction.IsPressed();
        isKickPressed = false;
    }
    #endregion

    #region SWINGING
    // Null for a punch when what he holds isn't for hitting
    private MeleeData GetData(MeleeMove move)
    {
        if (move == MeleeMove.Kick) return kick;
        if (move == MeleeMove.Throw) return throwing;
        if (move == MeleeMove.Punch && HasClaws()) return cards.GetSynergies().claws.melee;
        return move == MeleeMove.Punch ? weaponController.GetMelee() : null;
    }

    private bool HasClaws() { return cards.GetSynergyCount(SynergyID.Claws) > 0 && !weaponController.HasWeapon(); }

    private SprintAttackData GetSprintData(MeleeMove move)
    {
        MeleeData data = GetData(move);
        return data == null ? null : data.sprintAttack;
    }

    private HitForce GetForce(MeleeData data)
    {
        HitForce force = HitForce.Normal;
        if (data.isPunch) force.power = cards.GetStat(StatID.Punch_Power, 1f);
        if (data == kick) force.push = cards.GetStat(StatID.Kick_Push, 1f);
        force.power *= playerController.GetMomentum();
        force.isEndless = cards.Count(CardID.Blood_Moon) > 0;
        force.attacker = networkController;
        return force;
    }

    public void Simulate(PlayerInputState input)
    {
        PlayerMoveState state = playerController.GetMoveState();
        if (state.playerState == PlayerState.Dead || state.IsOnLedge())
        {
            state.melee.Stop();
            playerController.SetMoveState(state);
            return;
        }

        if (state.freezeTimer > 0f) return;

        if (state.melee.isSprintAttack)
        {
            SprintAttackData sprintData = GetSprintData(state.melee.move);
            if (sprintData == null) state.melee.Stop(); // What he holds changed in the middle of it
            else sprintAttack.Simulate(ref state, sprintData, input);

            playerController.SetMoveState(state);
            return;
        }

        if (!state.IsDashing()) state.melee.nextMoveTimer -= Time.fixedDeltaTime; // Comes right after the dash
        if (state.melee.nextMoveTimer <= 0f) state.melee.nextMove = MeleeMove.None;
        if (input.isTriggerPressed) Remember(ref state.melee, MeleeMove.Punch);
        if (input.isKickPressed) Remember(ref state.melee, MeleeMove.Kick);

        MeleeData current = GetData(state.melee.move);
        if (current != null)
        {
            float speed = state.CountLimbs(current.limb) == 1 ? current.oneLimbSpeed : 1f;
            if (current.isPunch) speed = cards.GetStat(StatID.Punch_Speed, speed);
            if (current == kick) speed = cards.GetStat(StatID.Kick_Speed, speed);
            state.melee.time = Mathf.Min(state.melee.time + Time.fixedDeltaTime * speed, LongestTime);
        }

        bool isSwinging = current != null && state.melee.time < current.duration;
        if (!isSwinging)
        {
            state.melee.isSprintStopped = false;
            StartNext(ref state, input.aim);
        }
        else if (current.isKickingOff && !state.melee.hasKickedOff && current.IsStriking(state.melee.time)) TryKickOff(ref state, current, input.aim);

        playerController.SetMoveState(state);
    }

    private void Remember(ref MeleeState melee, MeleeMove move)
    {
        MeleeData data = GetData(move);
        if (data == null) return;

        melee.nextMove = move;
        melee.nextMoveTimer = data.bufferTime;
    }

    private void StartNext(ref PlayerMoveState state, Vector2 aim)
    {
        if (state.melee.nextMove == MeleeMove.None || state.IsDashing()) return;

        MeleeMove move = state.melee.nextMove;
        state.melee.nextMove = MeleeMove.None;
        if (!sprintAttack.TryStart(ref state, move, GetSprintData(move), aim)) Begin(ref state, move);
    }

    public void Begin(ref PlayerMoveState state, MeleeMove move)
    {
        MeleeData data = GetData(move);
        if (data == null) return;

        bool hasFront = state.HasLimb(data.limb, true);
        bool hasBack = state.HasLimb(data.limb, false);
        if (!hasFront && !hasBack) return;

        // A weapon stays in the same hand. Bare limbs take turns
        bool isWithWeapon = move != MeleeMove.Kick && weaponController.HasWeapon();
        state.melee.isBackLimb = isWithWeapon ? !hasFront : hasFront && hasBack ? state.melee.isBackNext : hasBack;
        if (!isWithWeapon) state.melee.isBackNext = !state.melee.isBackLimb;
        state.melee.move = move;
        state.melee.time = 0f;
        state.melee.hasKickedOff = false;
        state.melee.isSprintStopped = false;
        state.melee.isSprintAttack = false;
        state.melee.isCharging = false;
        state.melee.isLocked = false;
        state.melee.hasHit = false;
        state.melee.count++;
    }

    /// <summary>
    /// Turns his speed around and adds a bit. He may have run into the wall a moment ago, so it goes by the speed he had then.
    /// </summary>
    private void TryKickOff(ref PlayerMoveState state, MeleeData data, Vector2 aim)
    {
        PlayerMovementConfig movement = playerController.GetMovementConfig();
        Vector2 direction = data.LimitAim(aim);
        RaycastHit2D wall = Physics2D.Raycast(GetStart(state, data), direction, data.reach * PixelScale.UnitsPerPixel, movement.wallLayers);
        if (wall.collider == null) return;

        float side = direction.x < 0f ? -1f : 1f;
        float incoming = Mathf.Max(0f, state.velocity.x * side, state.wallSpeed * side);
        state.velocity.x = -side * (incoming + data.wallBoost);
        state.velocity.y = Mathf.Max(state.velocity.y, data.wallLift);
        state.playerState = PlayerState.Jumping;
        state.hasJumped = true;
        state.wallJumpLockTimer = movement.wallJumpLockTime;
        state.wallSpeed = 0f;
        state.melee.hasKickedOff = true;
    }

    private Vector2 GetStart(PlayerMoveState state, MeleeData data)
    {
        if (data.limb == MeleeLimb.Hands) return state.position + playerController.GetShoulderOffset();
        return state.position + Vector2.up * ((state.isCrouched ? CrouchHipHeight : HipHeight) * PixelScale.UnitsPerPixel);
    }
    #endregion

    #region HITTING
    /// <summary>
    /// After each tick. The rewind is how far in the past he was seeing everyone else. Only the server's does anything. A client
    /// tries it on what is on his screen, just to hear his own hits right away.
    /// </summary>
    public void Strike(Vector2 aim, float rewindTicks, bool isReal)
    {
        PlayerMoveState state = playerController.GetMoveState();
        MeleeData data = GetData(state.melee.move);
        if (data != null && state.melee.isSprintAttack)
        {
            sprintAttack.Strike(data.sprintAttack, data.attack, GetForce(data), rewindTicks, isReal);
            return;
        }

        if (data == null || !data.IsStriking(state.melee.time)) return;

        if (struckCount != state.melee.count)
        {
            struckCount = state.melee.count;
            struck.Clear();
            hasHitSomething = false;
        }

        AttackData attack = data.attack;
        Vector2 start = GetStart(state, data);
        Vector2 direction = data.GetStrikeWay(aim, state.melee.time);
        if (isReal && data == kick) KickWhatLies(state, aim);
        float reach = data.reach * PixelScale.UnitsPerPixel;

        RaycastHit2D wall = Physics2D.Raycast(start, direction, reach, attack.solidLayers);
        Surface surface = null;
        if (wall.collider != null)
        {
            if (!wall.collider.TryGetComponent(out DroppedObject dropped)) reach = wall.distance;
            else if (isReal && struck.Add(dropped)) dropped.Hit(wall.point, direction);

            // What he holds makes its sound where it's seen hitting the wall, see ShowWallTouch
            bool isWithWeapon = state.melee.move == MeleeMove.Punch && weaponController.HasWeapon();
            if (dropped != null || !isWithWeapon) wall.collider.TryGetComponent(out surface);
        }

        StrikePlayers(attack, GetForce(data), start, direction, reach, rewindTicks, isReal);
        StrikePieces(attack, start, direction, reach, isReal);
        if (isReal && struck.Add(MatterManager.Instance)) MatterManager.Instance.Knock(start, start + direction * reach, direction, false);

        // Once, and not when someone was in between
        if (surface == null || hasHitSomething) return;

        hasHitSomething = true;
        SoundHit(attack, surface.GetID(), wall.point, isReal);
    }

    // Three claws, three cuts next to each other
    private void CutTwiceMore(PlayerNetworkController target, PixelPose pose, BodySegment segment, Vector2Int cell, Vector2 direction, AttackData attack, HitForce force)
    {
        int distance = cards.GetSynergies().claws.cutDistance;
        PixelBody body = target.GetPlayerController().GetPixelBody();
        for (int side = -1; side <= 1; side += 2)
        {
            if (target.GetPlayerController().IsDead() || !body.TryFindNearest(segment, cell + Vector2Int.up * (side * distance), out BodySegment part, out Vector2Int place)) return;
            target.GetDamageController().HitBody(pose, part, place, direction, attack, force);
        }
    }

    // Small things at his feet hop away. With the Field Goal card, anything flies off toward where he aims
    private void KickWhatLies(PlayerMoveState state, Vector2 aim)
    {
        if (TryKickRocket(state, aim)) return;

        DroppedObject found = DroppedObject.FindAtFeet(state.position, weaponController.GetHandling().pickUpReach * PixelScale.UnitsPerPixel);
        float speed = cards.GetStat(StatID.Kick_Launch, 0f) * weaponController.GetHandling().throwSpeed;
        if (found == null || speed <= 0f && !found.IsSmall() || !struck.Add(found)) return;

        if (speed <= 0f)
        {
            found.Hit(found.transform.position, aim.x < 0f ? Vector2.left : Vector2.right);
            return;
        }

        Vector2 way = new Vector2(aim.x, Mathf.Max(aim.y, 0.05f)).normalized;
        found.KickAway(networkController, way * speed + Vector2.up * weaponController.GetThrowLift(), playerController.GetMomentum());
    }

    // Back to where it came from, or wherever he aims
    private bool TryKickRocket(PlayerMoveState state, Vector2 aim)
    {
        if (cards.GetSynergyCount(SynergyID.Rocket_Kick) == 0) return false;

        Rocket rocket = Rocket.FindNear(state.position, cards.GetSynergies().rocketKick.reach * PixelScale.UnitsPerPixel);
        if (rocket == null || !struck.Add(rocket)) return false;

        float speed = cards.GetStat(StatID.Kick_Launch, 0f) * weaponController.GetHandling().throwSpeed;
        rocket.KickAway(networkController, aim * speed, 1f);
        return true;
    }

    public void SoundHit(AttackData attack, MaterialID surface, Vector2 place, bool isReal)
    {
        if (attack.hitSounds == null) return; // Has none yet

        SoundID sound = attack.hitSounds.Get(surface);
        AudioManager.Instance.PlayAt(sound, place, 1f);
        if (isReal) networkController.ShareHit(sound, place);
    }

    private void StrikePlayers(AttackData attack, HitForce force, Vector2 start, Vector2 direction, float reach, float rewindTicks, bool isReal)
    {
        foreach (PlayerNetworkController target in PlayerNetworkController.All)
        {
            if (target == networkController || struck.Contains(target)) continue;
            if (!target.TryGetPastBody(rewindTicks, out Vector2 center, out PixelPose pose)) continue;

            PixelBody body = target.GetPlayerController().GetPixelBody();
            if (!body.TryHitPixel(pose, start - center, direction, reach, attack.size.y, out float distance, out BodySegment segment, out Vector2Int cell)) continue;

            struck.Add(target);
            hasHitSomething = true;
            SoundHit(attack, body.GetOutside(segment, cell), start + direction * distance, isReal);
            if (!isReal || !target.GetDamageController().HitBody(pose, segment, cell, direction, attack, force)) continue;

            if (playerController.GetMoveState().melee.move == MeleeMove.Punch && HasClaws()) CutTwiceMore(target, pose, segment, cell, direction, attack, force);

            bool isStuck = playerController.GetMoveState().melee.move == MeleeMove.Punch && target.GetCardController().Count(CardID.Thick_Skin) > 0;
            if (isStuck) weaponController.LoseIn(target, segment, cell, direction);
        }
    }

    /// <summary>
    /// Server only, after each tick. The Razor Dash card cuts everyone he dashes through, once.
    /// </summary>
    public void StrikeDash(float rewindTicks)
    {
        PlayerMoveState state = playerController.GetMoveState();
        int copies = cards.Count(CardID.Razor_Dash);
        if (!state.IsDashing() || copies == 0)
        {
            cutByDash.Clear();
            return;
        }

        CardConfig config = cards.GetConfig();
        Vector2 way = state.dashWay;
        float reach = config.razorDash.reach * PixelScale.UnitsPerPixel;
        HitForce force = new() { power = copies, depth = 1f, push = 1f, isEndless = cards.Count(CardID.Blood_Moon) > 0, attacker = networkController };
        foreach (PlayerNetworkController target in PlayerNetworkController.All)
        {
            if (target == networkController || cutByDash.Contains(target) || !target.TryGetPastBody(rewindTicks, out Vector2 center, out PixelPose pose)) continue;

            PixelBody body = target.GetPlayerController().GetPixelBody();
            Vector2 start = state.position + Vector2.up * (4f * PixelScale.UnitsPerPixel) - way * reach;
            if (!body.TryHitPixel(pose, start - center, way, reach * 2f, config.razorDash.attack.size.y, out float distance, out BodySegment segment, out Vector2Int cell)) continue;

            cutByDash.Add(target);
            SoundHit(config.razorDash.attack, body.GetOutside(segment, cell), start + way * distance, true);
            target.GetDamageController().HitBody(pose, segment, cell, way, config.razorDash.attack, force);
            if (cards.GetSynergyCount(SynergyID.Drinking_Dash) > 0) DrinkFrom(target, start + way * distance, way);
        }
    }

    /// <summary>
    /// Server only, after each tick. With the Cannonball synergy he bowls people over when he slides fast, and gets faster.
    /// </summary>
    public void StrikeSlide()
    {
        const float width = 0.75f; // Units
        const float height = 1.1f;

        PlayerMoveState state = playerController.GetMoveState();
        CannonballSettings settings = cards.GetSynergies().cannonball;
        bool isFast = state.playerState == PlayerState.Sliding && Mathf.Abs(state.velocity.x) >= settings.speed;
        if (!isFast || cards.GetSynergyCount(SynergyID.Cannonball) == 0)
        {
            bowledOver.Clear();
            return;
        }

        Vector2 way = state.velocity.x < 0f ? Vector2.left : Vector2.right;
        foreach (PlayerNetworkController target in PlayerNetworkController.All)
        {
            if (target == networkController || bowledOver.Contains(target) || !target.TryGetPastBody(0f, out Vector2 center, out PixelPose pose)) continue;

            Vector2 away = center - state.position;
            if (Mathf.Abs(away.x) > width || Mathf.Abs(away.y) > height) continue;

            bowledOver.Add(target);
            Vector2 launch = new(state.velocity.x * 1.25f, settings.lift);
            HitForce force = GetForce(kick);
            force.launch = launch;
            if (target.GetPlayerController().GetPixelBody().TryFindNearest(BodySegment.Shin_Front, new Vector2Int(16, 11), out BodySegment segment, out Vector2Int cell)) target.GetDamageController().HitBody(pose, segment, cell, way, kick.attack, force);
            target.GetPlayerController().TakeLaunch(launch, 0.9f, 0f);
            state = playerController.GetMoveState();
            state.velocity.x *= settings.gain;
            playerController.SetMoveState(state);
        }
    }

    // Server only. What he cut floats in the air, and then it's sucked into him
    private void DrinkFrom(PlayerNetworkController target, Vector2 place, Vector2 way)
    {
        DrinkingDashSettings settings = cards.GetSynergies().drinkingDash;
        BloodManager.Instance.AddStream(place, way, networkController, settings.drops, settings.volume, BloodManager.GetKind(target));
    }

    // Backward, because one can fall apart
    private void StrikePieces(AttackData attack, Vector2 start, Vector2 direction, float reach, bool isReal)
    {
        for (int i = SeveredPiece.All.Count - 1; i >= 0; i--)
        {
            SeveredPiece piece = SeveredPiece.All[i];
            if (struck.Contains(piece)) continue;
            if (!piece.TryHitPixel(start, direction, reach, attack.size.y, out float distance, out BodySegment segment, out Vector2Int cell)) continue;

            struck.Add(piece);
            hasHitSomething = true;
            SoundHit(attack, piece.GetPixelBody().GetOutside(segment, cell), start + direction * distance, isReal);
            if (isReal) piece.Hit(segment, cell, start + direction * distance, direction, attack, HitForce.Normal);
        }
    }
    #endregion

    #region LOOK
    /// <summary>
    /// Lays the guard, the swing and getting hit over whatever pose he is in, in that order.
    /// </summary>
    public void UpdateLook(PlayerMoveState state, Vector2 aim, PlayerPoseController poseController)
    {
        UpdateClocks(state);
        bool isStanding = state.playerState == PlayerState.Idle;
        standAmount = Mathf.MoveTowards(standAmount, isStanding ? 1f : 0f, Time.deltaTime * LayerSpeed);

        MeleeData data = GetData(state.melee.move);
        SprintAttackData sprintData = data == null ? null : data.sprintAttack;
        sprintAttack.UpdateLook(state, sprintData, data == null ? SoundID.None : data.look.swingSound, poseController);
        if (!state.melee.isSprintAttack)
        {
            AddGuard(state, poseController);
            AddSwing(state, aim, poseController);
        }

        ShowScratches(state, data);

        AddFlinch(state, aim, poseController);
        AddFlying(state, aim, poseController);
    }

    // From where the claws were drawn in the last frame. Also for the running attack
    private void ShowScratches(PlayerMoveState state, MeleeData data)
    {
        PixelBody body = playerController.GetPixelBody();
        bool isClawing = HasClaws() && state.melee.move == MeleeMove.Punch && data != null;
        bool isSlashing = isClawing && (state.melee.isSprintAttack ? !state.melee.isCharging && data.sprintAttack.IsStriking(state.melee.time) : shownTime >= data.windupEnd && shownTime < data.strikeEnd + 0.02f);
        int first = state.melee.isBackLimb ? 3 : 0;
        for (int i = 0; i < clawsNow.Length; i++) clawsNow[i] = body.GetClawTip(first + i);

        Color32 color = new(222, 232, 255, 255);
        bool isRunning = state.melee.isSprintAttack;
        if (isSlashing && !wasSlashing && !isRunning) sprintAttack.GetTrail().AddSlash((Vector2)body.transform.position + playerController.GetPoseController().GetDrawnShoulder(), data.LimitAim(state.aim), color);
        if (isSlashing && wasSlashing && isRunning) sprintAttack.GetTrail().AddScratches(clawsBefore, clawsNow, color);
        clawsNow.CopyTo(clawsBefore, 0);
        wasSlashing = isSlashing;
    }

    // Off his feet, until he lands
    private void AddFlying(PlayerMoveState state, Vector2 aim, PlayerPoseController poseController)
    {
        bool isFlying = state.launchTimer > 0f;
        flyingTime = isFlying ? flyingTime + Time.deltaTime : 0f;
        flyingAmount = Mathf.MoveTowards(flyingAmount, isFlying ? 1f : 0f, Time.deltaTime * (isFlying ? 20f : 7f));
        if (flyingAmount <= 0f) return;

        if (isFlying) flyingSide = state.velocity.x * aim.x > 0f ? -1f : 1f; // Backward if he was hit from the front
        float turn = flyingSide * (poseConfig.flyingTurn + poseConfig.flyingSpin * flyingTime);
        poseController.AddLayer(new PoseLayer { pose = poseConfig.flying, body = flyingAmount, arms = flyingAmount, frontLeg = flyingAmount, backLeg = flyingAmount, turn = turn });
    }

    private void UpdateClocks(PlayerMoveState state)
    {
        float tick = Time.fixedDeltaTime;
        bool isNewSwing = shownCount != state.melee.count;
        shownTime = isNewSwing ? state.melee.time : Mathf.Clamp(shownTime + Time.deltaTime, state.melee.time - tick, state.melee.time + tick);
        shownCount = state.melee.count;
        SoundSwing(state, isNewSwing);
        if (isNewSwing)
        {
            shownExtended = 0f;
            stoppedAt = 1f;
            hasTouchedWall = false;
        }

        bool isNewFlinch = shownFlinchCount != state.flinch.count;
        shownFlinch = isNewFlinch ? state.flinch.timer : Mathf.Clamp(shownFlinch - Time.deltaTime, state.flinch.timer - tick, state.flinch.timer + tick);
        shownFlinchCount = state.flinch.count;
        woundFlinch = Mathf.Max(0f, woundFlinch - Time.deltaTime);
    }

    // Only once he's halfway back from the last one, or an automatic gun would keep him shaking
    public void FlinchFromWound(int size, bool isFromLeft)
    {
        float time = playerController.GetMovementConfig().flinchTime;
        float strength = Mathf.Clamp01(size / (float)poseConfig.fullFlinchWound);
        if (woundFlinch > time * 0.5f && strength <= woundFlinchStrength) return;

        woundFlinch = time;
        woundFlinchStrength = strength;
        isWoundFromLeft = isFromLeft;
    }

    // Every machine makes it from what it shows. Someone who joins in the middle of one doesn't hear it
    private void SoundSwing(PlayerMoveState state, bool isNewSwing)
    {
        MeleeData data = GetData(state.melee.move);
        bool isSwinging = data != null && !state.melee.isSprintAttack;
        if (isNewSwing) isSwingSoundDue = isSwinging && state.melee.time < data.strikeStart;
        if (!isSwinging) isSwingSoundDue = false;
        if (!isSwingSoundDue || shownTime < data.look.swingSoundDelay) return;

        isSwingSoundDue = false;
        AudioManager.Instance.PlayAt(data.look.swingSound, transform.position, 1f);
    }

    // His fists stay up for a moment after a punch
    private void AddGuard(PlayerMoveState state, PlayerPoseController poseController)
    {
        MeleeData punch = GetData(MeleeMove.Punch);
        bool isPunching = punch != null && state.melee.move == MeleeMove.Punch && state.melee.time < punch.duration + poseConfig.guardTime;
        bool isFree = state.playerState == PlayerState.Idle || state.playerState == PlayerState.Crouching;
        guardAmount = Mathf.MoveTowards(guardAmount, isPunching && isFree ? 1f : 0f, Time.deltaTime * LayerSpeed);
        if (guardAmount == 0f) return;

        float amount = Mathf.SmoothStep(0f, 1f, guardAmount);
        poseController.AddLayer(new PoseLayer { pose = poseConfig.guard, body = amount * standAmount, arms = amount, frontLeg = amount * standAmount, backLeg = amount * standAmount, isMovingItem = true, itemAngle = weaponController.GetGuardAngle() });
    }

    private void AddSwing(PlayerMoveState state, Vector2 aim, PlayerPoseController poseController)
    {
        MeleeData data = GetData(state.melee.move);
        if (data == null || shownTime >= data.duration) return;

        float angle = data.GetAngle(aim);
        float extended = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(data.windupEnd, data.strikeStart, shownTime));
        extended = Mathf.Min(extended, stoppedAt);
        lastExtended = shownExtended;
        shownExtended = extended;
        float amount = Mathf.SmoothStep(0f, 1f, shownTime / data.windupEnd);
        if (shownTime > data.strikeEnd) amount = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(data.strikeEnd, data.duration, shownTime));

        MeleePose strike = data.look.GetStrike(angle);
        bool isKick = data.limb == MeleeLimb.Legs;
        if (isKick) strike.activeLeg.thigh += angle;
        else strike.activeArm.upperArm += angle;

        MeleePose shown = MeleeLookData.Blend(data.look.windup, strike, extended);
        if (isKick && !state.IsGrounded()) shown.otherLeg = data.look.otherLegInAir;
        float itemAngle = Mathf.LerpAngle(data.look.windupAngle, data.look.strikeAngle, extended);
        bool isSwinging = !isKick && shownTime >= data.windupEnd && shownTime < data.strikeEnd;
        AddMeleePose(shown, isKick, state, amount, extended, itemAngle, isSwinging ? SwingState.Stopping : SwingState.None, poseController);
    }

    /// <summary>
    /// After his pose is known. The first time a swing touches the level it stops there, and something flies off. Everyone makes their own.
    /// </summary>
    public void ShowWallTouch(PlayerPoseController poseController)
    {
        if (hasTouchedWall || !poseController.TryGetWallTouch(out WallTouch touch)) return;

        MeleeState melee = playerController.GetMoveState().melee;
        MeleeData data = GetData(melee.move);
        bool isTooEarly = touch.isPushed && !melee.isSprintAttack && shownExtended < 0.5f; // He may still swing clear of it
        if (data == null || data == throwing || isTooEarly) return; // A throw is only the arm, whatever he holds by now

        hasTouchedWall = true;
        stoppedAt = Mathf.Lerp(lastExtended, shownExtended, touch.isPushed ? 1f : touch.share);
        if (touch.wall == null || !touch.wall.TryGetComponent(out Surface surface)) return;

        Instantiate(impactPrefab).Play(materials.Get(surface.GetID()).impact, data.look.impactStrength, touch.point, touch.normal, touch.way);
        if (data.attack.hitSounds != null) AudioManager.Instance.PlayAt(data.attack.hitSounds.Get(surface.GetID()), touch.point, 1f);
    }

    private void AddMeleePose(MeleePose shown, bool isKick, PlayerMoveState state, float amount, float extended, float itemAngle, SwingState swing, PlayerPoseController poseController)
    {
        bool isBack = state.melee.isBackLimb;
        bool isBackLeg = isKick && isBack;
        float otherLeg = state.isCrouched ? 0f : amount;
        float activeLegs = isKick ? amount : amount * standAmount;
        float otherLegs = isKick ? otherLeg : amount * standAmount;
        float fist = isKick ? 0f : extended * amount;

        poseController.AddLayer(new PoseLayer
        {
            pose = new BodyPose
            {
                lean = shown.lean,
                frontLeg = isBackLeg ? shown.otherLeg : shown.activeLeg,
                backLeg = isBackLeg ? shown.activeLeg : shown.otherLeg,
                frontArm = isBack ? shown.otherArm : shown.activeArm,
                backArm = isBack ? shown.activeArm : shown.otherArm,
                frontShift = isBack ? shown.otherShift : shown.activeShift,
                backShift = isBack ? shown.activeShift : shown.otherShift
            },
            body = amount,
            arms = amount,
            frontLeg = isBackLeg ? otherLegs : activeLegs,
            backLeg = isBackLeg ? activeLegs : otherLegs,
            frontHandTurn = isBack ? 0f : FrontHandTurn * fist,
            backHandTurn = isBack ? BackHandTurn * fist : 0f,
            frontSole = isKick && !isBack ? amount : 0f,
            backSole = isBackLeg ? amount : 0f,
            isMovingItem = !isKick,
            itemAngle = itemAngle,
            swing = swing
        });
    }

    private float GetFlinchAmount(float timeLeft)
    {
        const float hitShare = 0.2f; // Of the time, until he's thrown back all the way

        if (timeLeft <= 0f) return 0f;

        float passed = 1f - timeLeft / playerController.GetMovementConfig().flinchTime;
        return passed < hitShare ? passed / hitShare : 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(hitShare, 1f, passed));
    }

    // Only for show. It never stops him from doing anything
    private void AddFlinch(PlayerMoveState state, Vector2 aim, PlayerPoseController poseController)
    {
        float blunt = GetFlinchAmount(shownFlinch);
        float wounded = GetFlinchAmount(woundFlinch) * woundFlinchStrength;
        float amount = Mathf.Max(blunt, wounded);
        if (amount <= 0f) return;

        bool isBlunt = blunt >= wounded;
        BodyPose pose = isBlunt && state.flinch.isFoldedOver ? poseConfig.foldOver : poseConfig.snapBack;
        bool isPushedRight = isBlunt ? state.flinch.isPushedRight : isWoundFromLeft;
        bool isFromBehind = isPushedRight == aim.x >= 0f;
        if (isFromBehind)
        {
            pose.lean = -pose.lean;
            pose.headShift = -pose.headShift;
        }

        poseController.AddLayer(new PoseLayer { pose = pose, body = amount, arms = amount, frontLeg = amount * standAmount, backLeg = amount * standAmount });
    }
    #endregion
}
