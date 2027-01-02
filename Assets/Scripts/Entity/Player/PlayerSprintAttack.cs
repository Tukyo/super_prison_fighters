using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Charging into someone. Like all swings it's part of the tick, and only the server decides who gets hit.
/// </summary>
[RequireComponent(typeof(PlayerController))]
[RequireComponent(typeof(PlayerNetworkController))]
public class PlayerSprintAttack : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SwingTrail trail;
    public SwingTrail GetTrail() { return trail; }

    private const float BlendIn = 0.08f; // Seconds
    private const float BlendOut = 0.16f;

    private PlayerController playerController;
    private PlayerNetworkController networkController;
    private PlayerMeleeController meleeController;
    private PlayerCardController cards;
    private readonly HashSet<Object> struck = new();
    private int struckCount;

    // Runs smoothly between ticks
    private float shownTime;
    private bool wasCharging;
    private bool wasFull;
    private float amount;
    private SprintPose shown;
    private bool hasLegs; // His legs are part of it
    private bool isStriking;
    private bool wasGrounded;
    private bool isGleamShown;
    private bool isSwingSoundDue;

    public void Initialize()
    {
        playerController = GetComponent<PlayerController>();
        networkController = GetComponent<PlayerNetworkController>();
        meleeController = GetComponent<PlayerMeleeController>();
        cards = GetComponent<PlayerCardController>();
        trail.Initialize();
        struck.Clear();
        struckCount = 0;
        wasCharging = false;
        wasFull = false;
        amount = 0f;
        isGleamShown = false;
        isSwingSoundDue = false;
    }

    #region SWINGING
    // Only out of a sprint, toward where he's running
    public bool TryStart(ref PlayerMoveState state, MeleeMove move, SprintAttackData data, Vector2 aim)
    {
        bool isAhead = aim.x * state.velocity.x > 0f;
        if (data == null || state.playerState != PlayerState.Sprinting || !isAhead || state.isSpent) return false;

        state.melee.move = move;
        state.melee.time = 0f;
        state.melee.charge = 0f;
        state.melee.isSprintAttack = true;
        state.melee.isCharging = true;
        state.melee.isLocked = false;
        state.melee.hasHit = false;
        state.melee.hasKickedOff = false;
        state.melee.isRight = state.velocity.x > 0f;
        state.melee.count++;
        return true;
    }

    public void Simulate(ref PlayerMoveState state, SprintAttackData data, PlayerInputState input)
    {
        float deltaTime = Time.fixedDeltaTime;
        bool isFilling = state.melee.isCharging && state.melee.time < data.chargeTime; // How long he can hold it stays the same
        state.melee.time += isFilling ? cards.GetStat(StatID.Charge_Speed, deltaTime) : deltaTime;
        if (state.melee.isCharging) Charge(ref state, data, input, deltaTime);
        else Go(ref state, data, deltaTime);
    }

    private void Charge(ref PlayerMoveState state, SprintAttackData data, PlayerInputState input, float deltaTime)
    {
        state.melee.charge = data.GetCharge(state.melee.time);
        state.exertion = Mathf.Min(1f, state.exertion + data.chargeExertion * GetCost() * deltaTime);

        bool isHeld = state.melee.move == MeleeMove.Kick ? input.isKickHeld : input.isTriggerHeld;
        bool canHold = state.exertion < 1f && state.melee.time < data.chargeTime + data.holdTime;
        bool isRunning = Mathf.Abs(state.velocity.x) > 1f && state.velocity.x > 0f == state.melee.isRight;
        if (isHeld && canHold && isRunning) return;

        if (data.IsReady(state.melee.time)) LetGo(ref state, data);
        else AttackNormally(ref state);
    }

    private float GetCost() { return cards.GetStat(StatID.Charge_Cost, 1f) * cards.GetStat(StatID.Stamina_Cost, 1f); }

    // He didn't hold it long enough
    private void AttackNormally(ref PlayerMoveState state)
    {
        MeleeMove move = state.melee.move;
        state.melee.Stop();
        meleeController.Begin(ref state, move);
        state.melee.isSprintStopped = true;
    }

    private void LetGo(ref PlayerMoveState state, SprintAttackData data)
    {
        state.melee.isCharging = false;
        state.melee.isLocked = true;
        state.melee.time = 0f;
        state.exertion = Mathf.Min(1f, state.exertion + data.releaseExertion * GetCost());
        state.isCrouched = false;
        state.velocity.x = GetSide(state) * SprintAttackData.Pick(data.lunge, state.melee.charge);

        float lift = SprintAttackData.Pick(data.lift, state.melee.charge);
        if (lift <= 0f) return;

        state.velocity.y = lift;
        state.playerState = PlayerState.Jumping;
        state.hasJumped = false; // So he doesn't grab a ledge
        state.coyoteTimer = 0f;
    }

    private void Go(ref PlayerMoveState state, SprintAttackData data, float deltaTime)
    {
        bool isGoing = state.melee.time < data.lungeTime && (!state.melee.hasHit || data.isPassingThrough);
        if (isGoing) state.velocity.x = GetSide(state) * SprintAttackData.Pick(data.lunge, state.melee.charge);
        else if (state.IsGrounded()) state.velocity.x = Mathf.MoveTowards(state.velocity.x, 0f, data.friction * deltaTime);

        if (state.melee.time >= GetDuration(data, state.melee)) state.melee.Stop();
    }

    private static float GetSide(PlayerMoveState state) { return state.melee.isRight ? 1f : -1f; }

    private static float GetDuration(SprintAttackData data, MeleeState melee)
    {
        if (!melee.hasHit) return data.duration + data.missTime;
        return data.HasHitPoses() ? melee.hitTime + data.hitPoses[^1].time : data.duration;
    }
    #endregion

    #region HITTING
    public void Strike(SprintAttackData data, AttackData sounds, HitForce force, float rewindTicks, bool isReal)
    {
        PlayerMoveState state = playerController.GetMoveState();
        if (state.melee.isCharging || state.freezeTimer > 0f || !data.IsStriking(state.melee.time)) return;

        if (struckCount != state.melee.count)
        {
            struckCount = state.melee.count;
            struck.Clear();
        }

        Vector2 way = Vector2.right * GetSide(state);
        foreach (int height in data.heights)
        {
            Vector2 start = state.position + Vector2.up * (height * PixelScale.UnitsPerPixel);
            float reach = data.reach * PixelScale.UnitsPerPixel;
            RaycastHit2D wall = Physics2D.Raycast(start, way, reach, playerController.GetMovementConfig().solidLayers);
            if (wall.collider != null) reach = wall.distance;

            StrikeAlong(data, sounds, force, start, way, reach, rewindTicks, isReal);
            if (isReal) MatterManager.Instance.Knock(start, start + way * reach, way, false);
        }
    }

    private void StrikeAlong(SprintAttackData data, AttackData sounds, HitForce force, Vector2 start, Vector2 way, float reach, float rewindTicks, bool isReal)
    {
        foreach (PlayerNetworkController target in PlayerNetworkController.All)
        {
            if (target == networkController || struck.Contains(target)) continue;
            if (!target.TryGetPastBody(rewindTicks, out Vector2 center, out PixelPose pose)) continue;

            PixelBody body = target.GetPlayerController().GetPixelBody();
            if (!body.TryHitPixel(pose, start - center, way, reach, data.attack.size.y, out float distance, out BodySegment segment, out Vector2Int cell)) continue;

            struck.Add(target);
            float charge = playerController.GetMoveState().melee.charge;
            float freeze = SprintAttackData.Pick(data.freezeTime, charge);
            Connect(data, freeze);
            meleeController.SoundHit(sounds, body.GetOutside(segment, cell), start + way * distance, isReal);
            if (isReal) Launch(target, data, force, pose, segment, cell, way, charge, freeze);
        }

        if (!isReal) return;

        for (int i = SeveredPiece.All.Count - 1; i >= 0; i--)
        {
            SeveredPiece piece = SeveredPiece.All[i];
            if (struck.Contains(piece) || !piece.TryHitPixel(start, way, reach, data.attack.size.y, out float distance, out BodySegment segment, out Vector2Int cell)) continue;

            struck.Add(piece);
            piece.Hit(segment, cell, start + way * distance, way, data.attack, HitForce.Normal);
        }
    }

    // His side of it
    private void Connect(SprintAttackData data, float freeze)
    {
        PlayerMoveState state = playerController.GetMoveState();
        if (!state.melee.hasHit) state.melee.hitTime = state.melee.time;
        state.melee.hasHit = true;
        state.freezeTimer = freeze;
        if (!data.isPassingThrough) state.velocity = new Vector2(-GetSide(state) * data.recoil.x, data.recoil.y > 0f ? data.recoil.y : state.velocity.y);
        playerController.SetMoveState(state);
    }

    private static void Launch(PlayerNetworkController target, SprintAttackData data, HitForce force, PixelPose pose, BodySegment segment, Vector2Int cell, Vector2 way, float charge, float freeze)
    {
        float angle = data.launchAngle * Mathf.Deg2Rad;
        Vector2 launch = new Vector2(way.x * Mathf.Cos(angle), Mathf.Sin(angle)) * (SprintAttackData.Pick(data.launchSpeed, charge) * force.push);
        force.power *= SprintAttackData.Pick(data.power, charge);
        force.launch = launch;
        if (target.GetDamageController().HitBody(pose, segment, cell, way, data.attack, force)) target.GetPlayerController().TakeLaunch(launch, data.launchTime, freeze);
    }
    #endregion

    #region LOOK
    public void UpdateLook(PlayerMoveState state, SprintAttackData data, SoundID swingSound, PlayerPoseController poseController)
    {
        bool isActive = data != null && state.melee.isSprintAttack;
        trail.UpdateLook();
        if (!isActive)
        {
            wasCharging = false;
            wasFull = false;
            isSwingSoundDue = false;
            isStriking = false;
            if (isGleamShown) HideGleam();
            amount = Mathf.MoveTowards(amount, 0f, Time.deltaTime / BlendOut);
            if (amount > 0f) AddLayer(poseController);
            return;
        }

        bool isCharging = state.melee.isCharging;
        float tick = Time.fixedDeltaTime;
        bool isNew = isCharging != wasCharging;
        shownTime = isNew ? state.melee.time : Mathf.Clamp(shownTime + (state.freezeTimer > 0f ? 0f : Time.deltaTime), state.melee.time - tick, state.melee.time + tick);
        if (isNew && !isCharging) Release(state);
        if (isSwingSoundDue && shownTime >= data.swingSoundDelay) SoundSwing(swingSound);
        wasCharging = isCharging;

        float left = GetDuration(data, state.melee) - shownTime;
        amount = Mathf.MoveTowards(amount, !isCharging && left < BlendOut ? 0f : 1f, Time.deltaTime / (isCharging ? BlendIn : left < BlendOut ? BlendOut : 0.03f));
        shown = isCharging ? GetChargePose(state, data) : GetGoingPose(state, data);
        hasLegs = !isCharging;
        isStriking = !isCharging && state.melee.move == MeleeMove.Punch && data.IsStriking(shownTime);
        AddLayer(poseController);
        if (data.isGleaming && (!isCharging || data.IsReady(shownTime))) ShowGleam(data, isCharging);

        if (isCharging) ShowFull(state, poseController);
        else if (shownTime < data.strikeEnd) DrawTrail(data, poseController);
        if (!isCharging && state.IsGrounded() && !wasGrounded) trail.Puff(GetFeet(), 8, 60f);
        wasGrounded = state.IsGrounded();
    }

    private SprintPose GetGoingPose(PlayerMoveState state, SprintAttackData data)
    {
        if (!state.melee.hasHit || !data.HasHitPoses()) return SprintAttackData.GetPose(data.poses, shownTime);
        return SprintAttackData.GetPose(data.hitPoses, Mathf.Max(0f, shownTime - state.melee.hitTime));
    }

    // Shakes more the closer it is to full
    private SprintPose GetChargePose(PlayerMoveState state, SprintAttackData data)
    {
        SprintPose pose = data.charge;
        float shake = state.melee.charge * state.melee.charge;
        int side = (int)(Time.time * 40f) % 2 == 0 ? 1 : -1;
        if (shake > 0.35f) pose.pose.frontShift += side;
        if (shake > 0.9f) pose.pose.headShift += side;
        pose.itemAngle += Mathf.Sin(Time.time * 70f) * 4f * shake;
        return pose;
    }

    // Runs down to the tip once letting go would count and twinkles there once it's full. Letting go lights up the whole blade
    private void ShowGleam(SprintAttackData data, bool isCharging)
    {
        const float glintReach = 2.5f; // Pixels
        const float bladeReach = 100f; // All of it
        const float star = 4f;
        const float fullStar = 7f;
        const float gleamTime = 0.3f;

        isGleamShown = true;
        PixelBody body = playerController.GetPixelBody();
        if (!isCharging)
        {
            body.SetGleam(0f, bladeReach, 1f - Mathf.Clamp01(shownTime / gleamTime), 0f);
            return;
        }

        float charge = data.GetCharge(shownTime);
        float twinkle = 0.75f + 0.25f * Mathf.Sin(Time.time * 30f);
        body.SetGleam(charge, glintReach, 1f, charge < 1f ? star : fullStar * twinkle);
    }

    private void HideGleam()
    {
        isGleamShown = false;
        playerController.GetPixelBody().SetGleam(0f, 1f, 0f, 0f);
    }

    private void ShowFull(PlayerMoveState state, PlayerPoseController poseController)
    {
        bool isFull = state.melee.charge >= 1f;
        if (isFull && !wasFull) trail.Flash(GetTip(poseController, state.melee.move == MeleeMove.Kick));
        wasFull = isFull;
    }

    private void Release(PlayerMoveState state)
    {
        isSwingSoundDue = true;
        trail.Puff(GetFeet(), 6 + (int)(state.melee.charge * 12f), 40f + state.melee.charge * 60f);
        trail.StartStreak();
    }

    private void SoundSwing(SoundID swingSound)
    {
        isSwingSoundDue = false;
        AudioManager.Instance.PlayAt(swingSound, transform.position, 1f);
    }

    private Vector2 GetFeet() { return (Vector2)transform.position + Vector2.down * (22f * PixelScale.UnitsPerPixel); }

    private Vector2 GetTip(PlayerPoseController poseController, bool isOnFeet)
    {
        if (isOnFeet) return GetFeet();
        return (Vector2)playerController.GetPixelBody().transform.position + poseController.GetReachPoint(1f);
    }

    private void DrawTrail(SprintAttackData data, PlayerPoseController poseController)
    {
        Vector2 center = playerController.GetPixelBody().transform.position;
        Vector2 tip = data.isTrailOnFeet ? center + poseController.GetSole() : center + poseController.GetReachPoint(1f);
        Vector2 root = data.isTrailOnFeet ? tip + Vector2.up * (8f * PixelScale.UnitsPerPixel) : center + poseController.GetReachPoint(0.45f);
        trail.AddStreak(root, tip, data.trailColor);
    }

    private void AddLayer(PlayerPoseController poseController)
    {
        float legs = hasLegs ? amount : 0f;
        poseController.AddLayer(new PoseLayer { pose = shown.pose, body = amount, arms = amount, frontLeg = legs, backLeg = legs, isMovingItem = true, itemAngle = shown.itemAngle, turn = shown.turn, sink = shown.sink, isTurnedAround = shown.isTurnedAround, swing = isStriking ? SwingState.Sliding : SwingState.None, frontSole = legs, backSole = legs });
    }
    #endregion
}
