using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Bends the body's joints to match what the player is doing. Only for show, so every machine works it out from the movement it sees.
/// </summary>
public class PlayerPoseController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerPoseConfig config;
    [SerializeField] private PixelBody pixelBody;

    // Where the joints are in the drawing, in pixels from the body's centre
    private static readonly Vector2 HipCenter = new(0f, -2f);
    private static readonly LegJoints FrontLeg = new(new Vector2(0.9f, -2f), new Vector2(3.6f, -10.3f), new Vector2(2.6f, -19.3f));
    private static readonly LegJoints BackLeg = new(new Vector2(-1.2f, -2f), new Vector2(-2.6f, -10.7f), new Vector2(-5.4f, -19.3f));
    private static readonly Vector2 HeelFromAnkle = new(-2.2f, -3.2f);
    private static readonly Vector2 ToeFromAnkle = new(4.7f, -3.2f);
    private const float GroundHeight = -22.5f;
    private const float LandingDropSpeed = 200f; // Pixels per second, so touching down doesn't snap the body

    private static readonly ArmJoints FrontArm = new(new Vector2(-0.6f, 9.9f), new Vector2(3.2f, 4.7f), new Vector2(11f, 8.1f));
    private static readonly ArmJoints BackArm = new(new Vector2(1.8f, 10.1f), new Vector2(6.4f, 6.8f), new Vector2(12.2f, 8.7f));
    private static readonly Vector2 FistFromWrist = new(0.6f, -0.7f);
    private const float WallDistance = 11f; // From the body's centre to a wrist whose hand is on the wall

    private readonly struct ArmJoints
    {
        public readonly Vector2 shoulder;
        public readonly Vector2 elbow;
        public readonly Vector2 wrist;

        public ArmJoints(Vector2 newShoulder, Vector2 newElbow, Vector2 newWrist)
        {
            shoulder = newShoulder;
            elbow = newElbow;
            wrist = newWrist;
        }
    }

    private readonly struct LegJoints
    {
        public readonly Vector2 hip;
        public readonly Vector2 knee;
        public readonly Vector2 ankle;
        public readonly float thighAngle;
        public readonly float shinAngle;

        public LegJoints(Vector2 newHip, Vector2 newKnee, Vector2 newAnkle)
        {
            hip = newHip;
            knee = newKnee;
            ankle = newAnkle;
            thighAngle = AngleFromDown(knee - hip);
            shinAngle = AngleFromDown(ankle - knee);
        }

        public LegPose GetStandingPose() { return new LegPose { thigh = thighAngle, knee = thighAngle - shinAngle }; }
    }

    private LegPose front;
    private LegPose back;
    private float lean;
    private float drop; // How far the body moves down to keep a foot on the ground
    private float runAmount; // 0 still, 1 running
    private float sprintAmount; // 0 jogging, 1 sprinting
    private float runPhase;
    private float duckAmount; // 0 standing, 1 crouched
    private float crouchWalkAmount;
    private float clock; // For everything that repeats
    private float landing; // 1 is a hard landing, fading to 0
    private float fallSpeed;
    private bool wasGrounded;
    private bool isSettling; // Just landed, and the body is still sinking to its feet

    private int heldHands; // The front hand holds first
    private bool isHoldingItem; // In his fist, so it goes wherever his arm goes
    private bool isItemAside; // In his other hand, and never in the way
    private Vector2 frontFist;
    private Vector2 backFist;
    private Vector2 itemGrip; // Pixels from the body's centre in the drawing
    private float itemRestAngle;
    private float itemRunAngle;
    private bool isItemTrailing;
    private float trailAmount; // 0 not, 1 sprinting like a ninja
    private int secondGrip; // Pixels down the handle to his other hand, 0 for none
    private Vector2 weaponJoint; // Where the weapon turns in the drawing, and where that is now
    private Vector2 weaponPlace;
    private float weaponTurn;
    private Vector2 fistPlace;
    private Vector2 solePlace;
    private float itemLength; // Pixels past his fist, 0 for bare hands
    private bool hasFrontHand;

    // Against a wall
    private const float MostGunPush = 11f; // Pixels his arms can pull a gun in
    private readonly WeaponBlocker blocker = new();
    private float gunLength; // Pixels from his shoulder
    private float gunPush;
    private HeldPlace lastHeld;
    private bool wasHeldFreely;
    private bool hasWallTouch;
    private WallTouch wallTouch;

    private bool isFrontHandFree;
    private bool isBackHandFree;
    private ArmPose looseFront;
    private ArmPose looseBack;
    private float braceAmount; // 0 hands on the gun, 1 free hands on the wall
    private float braceSide = 1f; // 1 is ahead, -1 behind
    private bool isBracingLedge;
    private Vector2 ledgePoint; // Pixels from the body's centre, ahead is positive

    private const float RecoilKickTime = 0.035f; // Seconds to reach the full kick, so the shot leaves before the gun rises
    private float kickPush;
    private float kickRise;
    private float kickAge;
    private float recoilPush;
    private float recoilRise;
    private float recoilRecoverSpeed;

    private static readonly Vector2 Waist = new(-1f, -3f); // Where he keeps his magazines
    private const float ReloadTilt = 14f; // Degrees the gun points up meanwhile
    private float reloadProgress = -1f; // 0 to 1, below 0 when he isn't
    private float reloadAmount; // How much his free hand is busy with it
    private float reloadTilt;
    private Vector2 reloadPoint;
    private Vector2 gripPoint;
    private Vector2 magazinePoint; // Of the gun, held straight ahead
    private bool isLongGun;
    private Vector2 frontHold;
    private Vector2 backHold;
    private Vector2 gunHang;
    private int gunForward;
    private bool hasBackHand;

    private readonly List<PoseLayer> layers = new(); // Over everything else, for one frame
    private float shownLean; // With the layers
    private float bodyTurn; // Degrees he's turned back as a whole, around his hips
    private Vector2 turnMiddle;
    private float layerArms; // How much they have his arms

    private Vector2 shoulder;
    private Vector2 drawnShoulder;
    private float shownAimAngle;
    private float shownFacing;

    public void Initialize(int shoulderHeight)
    {
        shoulder = new Vector2(0f, shoulderHeight);
        front = FrontLeg.GetStandingPose();
        back = BackLeg.GetStandingPose();
        lean = 0f;
        drop = 0f;
        runAmount = 0f;
        runPhase = 0f;
        sprintAmount = 0f;
        duckAmount = 0f;
        crouchWalkAmount = 0f;
        clock = 0f;
        landing = 0f;
        fallSpeed = 0f;
        wasGrounded = true;
        isSettling = false;
        heldHands = 0;
        isHoldingItem = false;
        isItemAside = false;
        isItemTrailing = false;
        trailAmount = 0f;
        looseFront = config.restFrontArm;
        looseBack = config.restBackArm;
        braceAmount = 0f;
        kickPush = 0f;
        kickRise = 0f;
        kickAge = 0f;
        recoilPush = 0f;
        recoilRise = 0f;
        reloadProgress = -1f;
        reloadAmount = 0f;
        reloadTilt = 0f;
        shownAimAngle = 0f;
        shownFacing = 1f;
        gunPush = 0f;
        wasHeldFreely = false;
        hasWallTouch = false;
        drawnShoulder = shoulder * PixelScale.UnitsPerPixel;
    }

    // Where the shoulder is drawn, or what his gun turns around, in units from the body's centre
    public Vector2 GetDrawnShoulder() { return drawnShoulder; }

    // Where the gun is drawn pointing, which recoil moves away from the real aim
    public Vector2 GetShownAim()
    {
        Vector2 direction = Turn(Vector2.right, shownAimAngle);
        return new Vector2(direction.x * shownFacing, direction.y);
    }

    public float GetRunPhase() { return runPhase; }
    public void SetHeldHands(int hands) { heldHands = hands; }

    // Null for anything that isn't a gun
    public void SetGun(WeaponLookData gun)
    {
        gunForward = gun == null ? 0 : gun.heldForward;
        gunLength = gun == null ? 0 : gun.muzzleDistance + gunForward;
        isLongGun = gun != null && gun.isLong;
        gunHang = gun == null ? Vector2.zero : gun.hangShift;
        if (gun == null) return;

        magazinePoint = gun.magazinePoint - PixelBody.CanvasCenter;
        frontHold = gun.frontHold - PixelBody.CanvasCenter;
        backHold = gun.backHold - PixelBody.CanvasCenter;
    }

    public void SetSolidLayers(LayerMask layers) { blocker.SetLayers(layers); }

    // Null for a gun or bare hands
    public void SetHeldItem(WeaponLookData item, bool isTwoHanded)
    {
        isHoldingItem = item != null;
        isItemAside = false;
        secondGrip = 0;
        isItemTrailing = isHoldingItem && item.isTrailing;
        itemLength = isHoldingItem ? item.GetShape().bounds.yMax - item.grip.y : 0f;
        wasHeldFreely = false;
        if (!isHoldingItem) return;

        blocker.SetShape(item.GetShape().bounds, item.grip);
        itemGrip = item.grip - PixelBody.CanvasCenter;
        itemRestAngle = item.restAngle;
        itemRunAngle = item.runAngle;
        if (isTwoHanded) secondGrip = item.secondGrip;
    }

    // Whatever it is, he only carries it in his other hand for a moment
    public void SetItemAside(WeaponLookData item, bool isGun)
    {
        const float straight = 90f; // A gun is drawn pointing ahead, everything else up

        SetHeldItem(item, false);
        isItemAside = true;
        isItemTrailing = false;
        itemRestAngle = isGun ? straight : 0f;
        itemRunAngle = itemRestAngle;
        if (isGun) itemGrip = item.isLong ? item.backHold - PixelBody.CanvasCenter : FrontArm.wrist + FistFromWrist;
    }

    // Where his fist is drawn, in units from the body's centre
    public Vector2 GetHandPoint(bool isBack)
    {
        Vector2 fist = isBack ? backFist : frontFist;
        return new Vector2(fist.x * shownFacing, fist.y) * PixelScale.UnitsPerPixel;
    }

    // Where a point of the weapon's drawing is now, in units from the body's centre
    public Vector2 GetWeaponPoint(Vector2 drawnPoint)
    {
        Vector2 point = TurnWhole(weaponPlace + Turn(drawnPoint - weaponJoint, weaponTurn));
        return new Vector2(point.x * shownFacing, point.y) * PixelScale.UnitsPerPixel;
    }

    // Only in the frame it's against one, while he swings
    public bool TryGetWallTouch(out WallTouch touch)
    {
        touch = wallTouch;
        return hasWallTouch;
    }

    public float GetWeaponTurn() { return weaponTurn + bodyTurn; }

    // Along what he hits with: 0 is his fist, 1 the tip. In units from the body's centre
    public Vector2 GetReachPoint(float share)
    {
        Vector2 point = TurnWhole(fistPlace + Turn(Vector2.up * (itemLength * share), isHoldingItem ? weaponTurn : 0f));
        return new Vector2(point.x * shownFacing, point.y) * PixelScale.UnitsPerPixel;
    }

    // The bottom of his front foot
    public Vector2 GetSole() { return new Vector2(solePlace.x * shownFacing, solePlace.y) * PixelScale.UnitsPerPixel; }

    private Vector2 TurnWhole(Vector2 point) { return bodyTurn == 0f ? point : turnMiddle + Turn(point - turnMiddle, bodyTurn); }
    public float GetShownFacing() { return shownFacing; }

    public void AddLayer(PoseLayer layer) { layers.Add(layer); }
    public void SetReload(float progress) { reloadProgress = progress; }

    // The bottom of the grip, in units from the body's centre
    public Vector2 GetGrip() { return new Vector2(gripPoint.x * shownFacing, gripPoint.y) * PixelScale.UnitsPerPixel; }

    // Where the new one is while he brings it up, in units from the body's centre
    public bool TryGetNewMagazine(out Vector2 place)
    {
        place = new Vector2(reloadPoint.x * shownFacing, reloadPoint.y) * PixelScale.UnitsPerPixel;
        return isBackHandFree && reloadProgress > TakenAt && reloadProgress < InsertedAt;
    }

    public void Recoil(WeaponLookData look)
    {
        kickPush = look.recoilPush.GetRandom();
        kickRise = look.recoilRise.GetRandom();
        kickAge = 0f;
        recoilRecoverSpeed = look.recoilRecoverSpeed;
    }

    /// <summary>
    /// wallSide is -1 for a wall on the left, 1 for the right, 0 for none.
    /// </summary>
    public void UpdatePose(PlayerMoveState move, Vector2 aim, int wallSide, PlayerVitalsController vitals)
    {
        float facing = aim.x < 0f ? -1f : 1f;
        foreach (PoseLayer layer in layers)
        {
            if (layer.isTurnedAround) facing = -facing;
        }

        float forwardSpeed = move.velocity.x * facing;
        float blend = 1f - Mathf.Exp(-config.blendSpeed * Time.deltaTime);
        bool isRunning = move.playerState == PlayerState.Jogging || move.playerState == PlayerState.Sprinting;
        bool isCrouchWalking = move.playerState == PlayerState.Crouching && Mathf.Abs(forwardSpeed) > 0.1f;
        bool isGrounded = move.IsGrounded();

        clock += Time.deltaTime;
        UpdateLanding(move, isGrounded);
        UpdateRecoil();

        bool isBracing = move.playerState == PlayerState.Wall_Sliding && wallSide != 0;
        if (isBracing)
        {
            braceSide = wallSide * facing;
            isBracingLedge = false;
        }

        if (move.IsOnLedge())
        {
            isBracing = true;
            isBracingLedge = true;
            Vector2 toLedge = (move.ledge - (Vector2)transform.position) / PixelScale.UnitsPerPixel;
            ledgePoint = new Vector2((toLedge.x - move.ledgeSide) * facing, toLedge.y);
        }

        braceAmount = Mathf.Lerp(braceAmount, isBracing ? 1f : 0f, blend);

        PickPose(move, wallSide * facing, forwardSpeed, out LegPose targetFront, out LegPose targetBack, out float targetLean);
        front = LegPose.Blend(front, targetFront, blend);
        back = LegPose.Blend(back, targetBack, blend);

        runAmount = Mathf.Lerp(runAmount, isRunning ? 1f : 0f, blend);
        if (isRunning) sprintAmount = Mathf.Lerp(sprintAmount, move.playerState == PlayerState.Sprinting ? 1f : 0f, blend);
        crouchWalkAmount = Mathf.Lerp(crouchWalkAmount, isCrouchWalking ? 1f : 0f, blend);
        duckAmount = Mathf.Lerp(duckAmount, move.isCrouched ? 1f : 0f, blend);
        bool isTrailing = isItemTrailing && move.playerState == PlayerState.Sprinting && forwardSpeed > 0f;
        trailAmount = Mathf.Lerp(trailAmount, isTrailing ? 1f : 0f, blend);
        lean = Mathf.Lerp(lean, targetLean + (isTrailing ? config.trailLean : 0f), blend);
        looseFront = ArmPose.Blend(looseFront, isGrounded ? config.restFrontArm : config.airFrontArm, blend);
        looseBack = ArmPose.Blend(looseBack, isGrounded ? config.restBackArm : config.airBackArm, blend);
        // Moves smoothly by itself, and drifts onto the shared phase so everyone's legs agree
        runPhase += GetPhaseStep(move, move.velocity.x, Time.deltaTime);
        float drift = Mathf.DeltaAngle(runPhase * Mathf.Rad2Deg, move.runPhase * Mathf.Rad2Deg) * Mathf.Deg2Rad;
        runPhase += drift * blend;

        float stride = move.HasBothLegs() ? 1f : config.hopStride;
        LegPose shownFront = LegPose.Blend(front, GetRunPose(runPhase, stride), runAmount);
        LegPose shownBack = LegPose.Blend(back, GetRunPose(runPhase + Mathf.PI, stride), runAmount);
        shownFront = AddCrouchStep(shownFront, runPhase);
        shownBack = AddCrouchStep(shownBack, runPhase + Mathf.PI);

        float landingShown = landing * (1f - duckAmount); // Already low
        shownFront = LegPose.Blend(shownFront, config.landFront, landingShown);
        shownBack = LegPose.Blend(shownBack, config.landBack, landingShown);

        LegPose standingFront = shownFront;
        LegPose standingBack = shownBack;
        float frontSole = config.footFollow;
        float backSole = config.footFollow;
        shownLean = lean;
        layerArms = 0f;
        bodyTurn = 0f;
        float sink = 0f;
        foreach (PoseLayer layer in layers)
        {
            bodyTurn = Mathf.LerpAngle(bodyTurn, layer.turn, layer.body); // A full flip ends where it began
            sink = Mathf.Lerp(sink, layer.sink, layer.body);
            shownFront = LegPose.Blend(shownFront, layer.pose.frontLeg, layer.frontLeg);
            shownBack = LegPose.Blend(shownBack, layer.pose.backLeg, layer.backLeg);
            frontSole = Mathf.Lerp(frontSole, 1f, layer.frontSole);
            backSole = Mathf.Lerp(backSole, 1f, layer.backSole);
            shownLean = Mathf.Lerp(shownLean, layer.pose.lean, layer.body);
            layerArms = Mathf.Max(layerArms, layer.arms);
        }

        // Kicking with the only leg he has left, he hangs in the air for a moment instead of dropping onto it
        if (move.HasBothLegs())
        {
            standingFront = shownFront;
            standingBack = shownBack;
        }

        float lowest = move.HasNoLegs() ? HipCenter.y - 4f : float.MaxValue; // Sits on what's left
        if (!move.HasLost(BodyLoss.Front_Leg)) lowest = Mathf.Min(lowest, GetLowestPoint(FrontLeg, standingFront, frontSole));
        if (!move.HasLost(BodyLoss.Back_Leg)) lowest = Mathf.Min(lowest, GetLowestPoint(BackLeg, standingBack, backSole));
        if (move.playerState == PlayerState.Climbing) drop = Mathf.Max(0f, GetLowestPoint(FrontLeg, shownFront, frontSole) - ledgePoint.y); // Foot on the ledge
        else UpdateDrop(isGrounded, lowest - GroundHeight, blend);
        const float lyingTurn = 45f; // From here on he isn't standing on his feet anymore
        float shownDrop = isGrounded ? Mathf.Lerp(drop, sink, Mathf.Abs(Mathf.DeltaAngle(0f, bodyTurn)) / lyingTurn) : drop;
        if (isGrounded && bodyTurn != 0f) shownDrop = Mathf.Min(shownDrop, GetTurnedRoom(shownFront, frontSole, shownBack, backSole));
        Vector2 bodyShift = Vector2.down * Mathf.Round(shownDrop);
        turnMiddle = HipCenter + bodyShift;

        PoseLeg(FrontLeg, shownFront, frontSole, bodyShift, BodySegment.Thigh_Front, BodySegment.Shin_Front, BodySegment.Foot_Front);
        PoseLeg(BackLeg, shownBack, backSole, bodyShift, BodySegment.Thigh_Back, BodySegment.Shin_Back, BodySegment.Foot_Back);
        hasFrontHand = !move.HasLost(BodyLoss.Front_Hand);
        hasBackHand = !move.HasLost(BodyLoss.Back_Hand);
        isFrontHandFree = hasFrontHand && heldHands < 1;
        isBackHandFree = hasBackHand && heldHands < (move.HasLost(BodyLoss.Front_Hand) ? 1 : 2);
        PoseUpperBody(aim, bodyShift, facing, move.playerState == PlayerState.Idle || move.playerState == PlayerState.Crouching ? vitals : null);

        pixelBody.SetFacing(facing);
        pixelBody.ApplyPose();
        layers.Clear();
    }

    // How far the legs get through their cycle, in radians. Backward steps count down
    public float GetPhaseStep(PlayerMoveState move, float speed, float deltaTime)
    {
        int cycleLength;
        if (move.playerState == PlayerState.Jogging) cycleLength = config.jogCycleLength;
        else if (move.playerState == PlayerState.Sprinting) cycleLength = config.runCycleLength;
        else if (move.playerState == PlayerState.Crouching) cycleLength = config.crouchCycleLength;
        else return 0f;

        float facing = move.aim.x < 0f ? -1f : 1f;
        return speed * facing * deltaTime / (cycleLength * PixelScale.UnitsPerPixel) * Mathf.PI * 2f;
    }

    // Everything goes through here, so his whole body can turn at once
    private void Place(BodySegment segment, float degrees, Vector2 joint, Vector2 place)
    {
        if (bodyTurn == 0f)
        {
            pixelBody.SetSegment(segment, degrees, joint, place);
            return;
        }

        // His head stays behind the rest, because he keeps looking where he goes
        const float headLag = 38f;
        float turn = segment == BodySegment.Head ? bodyTurn - headLag * Mathf.Sin(bodyTurn * Mathf.Deg2Rad) : bodyTurn;
        pixelBody.SetSegment(segment, degrees + turn, joint, turnMiddle + Turn(place - turnMiddle, bodyTurn));
    }

    #region LEGS
    private void PickPose(PlayerMoveState move, float wallAhead, float forwardSpeed, out LegPose newFront, out LegPose newBack, out float newLean)
    {
        newFront = FrontLeg.GetStandingPose();
        newBack = BackLeg.GetStandingPose();
        newLean = 0f;

        switch (move.playerState)
        {
            case PlayerState.Jogging:
            case PlayerState.Sprinting:
                newLean = forwardSpeed * config.leanPerSpeed;
                break;
            case PlayerState.Jumping:
            case PlayerState.Falling:
                PickAirPose(move.velocity.y, out newFront, out newBack, out newLean);
                newLean += forwardSpeed * config.airLeanPerSpeed;
                break;
            case PlayerState.Crouching:
                newFront = config.crouchFront;
                newBack = config.crouchBack;
                newLean = config.crouchLean;
                break;
            case PlayerState.Sliding:
                bool isForward = forwardSpeed >= 0f;
                newFront = isForward ? config.slideFront : config.slideBackwardFront;
                newBack = isForward ? config.slideBack : config.slideBackwardBack;
                newLean = isForward ? config.slideLean : config.slideBackwardLean;
                break;
            case PlayerState.Hanging:
                float sway = Mathf.Sin(clock * config.hangSwayRate * Mathf.PI * 2f) * config.hangSway;
                newFront = config.hangFront;
                newBack = config.hangBack;
                newFront.thigh += sway;
                newBack.thigh += sway * 0.6f;
                newLean = move.ledgeSide * shownFacing < 0f ? config.hangAwayLean : 0f;
                break;
            case PlayerState.Climbing:
                newFront = config.climbFront;
                newBack = move.climbProgress < 0.6f ? config.climbBack : config.climbFront;
                newLean = config.climbLean * move.ledgeSide * shownFacing;
                break;
            case PlayerState.Wall_Sliding:
                PickWallPose(wallAhead < 0f, out newFront, out newBack, out newLean);
                break;
        }
    }

    // Kicks off the ground, tucks in at the top, then reaches for the floor
    private void PickAirPose(float verticalSpeed, out LegPose newFront, out LegPose newBack, out float newLean)
    {
        float amount = Mathf.Clamp01(Mathf.Abs(verticalSpeed) / config.fullPoseSpeed);
        bool isRising = verticalSpeed > 0f;

        newFront = LegPose.Blend(config.topFront, isRising ? config.jumpFront : config.fallFront, amount);
        newBack = LegPose.Blend(config.topBack, isRising ? config.jumpBack : config.fallBack, amount);
        newLean = Mathf.Lerp(config.topLean, isRising ? 0f : config.fallLean, amount);
        if (isRising) return;

        float kick = Mathf.Sin(clock * config.fallFlutterRate * Mathf.PI * 2f) * config.fallFlutter * amount;
        newFront.thigh += kick;
        newBack.thigh -= kick;
    }

    private void PickWallPose(bool isFacingAway, out LegPose newFront, out LegPose newBack, out float newLean)
    {
        newFront = isFacingAway ? config.wallAwayFront : config.wallFront;
        newBack = isFacingAway ? config.wallAwayBack : config.wallBack;
        newLean = isFacingAway ? config.wallAwayLean : config.wallLean;

        float angle = clock * config.wallSwayRate * Mathf.PI * 2f;
        float bracing = Mathf.Sin(angle) * config.wallSway;
        float hanging = Mathf.Sin(angle - 1f) * config.wallSway;

        // The leg on the wall slips and catches, the other one swings to balance
        newFront.thigh += isFacingAway ? hanging : bracing;
        newFront.knee += isFacingAway ? 0f : bracing;
        newBack.thigh += isFacingAway ? bracing * 0.5f : hanging;
        newBack.knee += isFacingAway ? bracing : 0f;
    }

    private void UpdateDrop(bool isGrounded, float groundedDrop, float blend)
    {
        if (!isGrounded)
        {
            drop = Mathf.Lerp(drop, 0f, blend);
            return;
        }

        drop = isSettling ? Mathf.MoveTowards(drop, groundedDrop, LandingDropSpeed * Time.deltaTime) : groundedDrop;
        if (drop == groundedDrop) isSettling = false;
    }

    private void UpdateLanding(PlayerMoveState move, bool isGrounded)
    {
        landing *= Mathf.Exp(-config.landRecoverSpeed * Time.deltaTime);
        if (isGrounded && !wasGrounded)
        {
            landing = Mathf.Clamp01(fallSpeed / config.hardLandingSpeed);
            isSettling = true;
        }

        fallSpeed = isGrounded ? 0f : Mathf.Max(0f, -move.velocity.y);
        wasGrounded = isGrounded;
    }

    private LegPose GetRunPose(float phase, float stride)
    {
        float lift = Mathf.Max(0f, Mathf.Cos(phase)); // The leg is coming forward
        return new LegPose
        {
            thigh = config.thighForward + Mathf.Lerp(config.jogThighSwing, config.thighSwing, sprintAmount) * stride * Mathf.Sin(phase),
            knee = config.stanceKnee + Mathf.Lerp(config.jogSwingKnee, config.swingKnee, sprintAmount) * stride * lift
        };
    }

    private LegPose AddCrouchStep(LegPose pose, float phase)
    {
        float swing = config.crouchSwing * crouchWalkAmount;
        return new LegPose { thigh = pose.thigh + swing * Mathf.Sin(phase), knee = pose.knee + swing * Mathf.Max(0f, Mathf.Cos(phase)) };
    }

    private void SolveLeg(LegJoints leg, LegPose pose, out float thighTurn, out float shinTurn, out Vector2 knee, out Vector2 ankle)
    {
        thighTurn = pose.thigh - leg.thighAngle;
        shinTurn = pose.thigh - pose.knee - leg.shinAngle;
        knee = leg.hip + Turn(leg.knee - leg.hip, thighTurn);
        ankle = knee + Turn(leg.ankle - leg.knee, shinTurn);
    }

    private float GetLowestPoint(LegJoints leg, LegPose pose, float footFollow)
    {
        SolveLeg(leg, pose, out _, out float shinTurn, out _, out Vector2 ankle);
        float footTurn = shinTurn * footFollow;

        return ankle.y + Mathf.Min(Turn(HeelFromAnkle, footTurn).y, Turn(ToeFromAnkle, footTurn).y);
    }

    // How far his body can go down while it's turned, before a leg goes into the ground
    private float GetTurnedRoom(LegPose frontPose, float frontSole, LegPose backPose, float backSole)
    {
        float lowest = Mathf.Min(GetLowestTurnedPoint(FrontLeg, frontPose, frontSole), GetLowestTurnedPoint(BackLeg, backPose, backSole));
        return HipCenter.y + lowest - GroundHeight;
    }

    // From his hips
    private float GetLowestTurnedPoint(LegJoints leg, LegPose pose, float footFollow)
    {
        SolveLeg(leg, pose, out _, out float shinTurn, out Vector2 knee, out Vector2 ankle);
        float heel = Turn(ankle + Turn(HeelFromAnkle, shinTurn * footFollow) - HipCenter, bodyTurn).y;
        float toe = Turn(ankle + Turn(ToeFromAnkle, shinTurn * footFollow) - HipCenter, bodyTurn).y;
        return Mathf.Min(Turn(knee - HipCenter, bodyTurn).y, Mathf.Min(heel, toe));
    }

    private void PoseLeg(LegJoints leg, LegPose pose, float footFollow, Vector2 shift, BodySegment thigh, BodySegment shin, BodySegment foot)
    {
        SolveLeg(leg, pose, out float thighTurn, out float shinTurn, out Vector2 knee, out Vector2 ankle);

        Place(thigh, thighTurn, leg.hip, leg.hip + shift);
        Place(shin, shinTurn, leg.knee, knee + shift);
        Place(foot, shinTurn * footFollow, leg.ankle, ankle + shift);
        if (foot == BodySegment.Foot_Front) solePlace = TurnWhole(ankle + shift + Turn((HeelFromAnkle + ToeFromAnkle) * 0.5f, shinTurn * footFollow));
    }
    #endregion

    #region UPPER BODY
    private void UpdateRecoil()
    {
        float strength = kickAge / RecoilKickTime;
        if (strength > 1f) strength = Mathf.Exp(-recoilRecoverSpeed * (kickAge - RecoilKickTime));

        recoilPush = kickPush * strength;
        recoilRise = kickRise * strength;
        kickAge += Time.deltaTime;
    }

    private Vector2 GetBreathShift(PlayerVitalsController vitals, float delay)
    {
        if (vitals == null) return Vector2.zero;

        float sink = 0.5f - 0.5f * Mathf.Cos((vitals.GetBreathPhase() - delay) * Mathf.PI * 2f);
        float depth = Mathf.Lerp(config.restedBreathDepth, config.spentBreathDepth, vitals.GetExertion());
        return Vector2.down * Mathf.Round(sink * depth);
    }

    private void PoseUpperBody(Vector2 aim, Vector2 bodyShift, float facing, PlayerVitalsController breathing)
    {
        Vector2 chestShift = bodyShift + GetBreathShift(breathing, 0f);
        Vector2 headShift = bodyShift + GetBreathShift(breathing, config.headDelay);

        // The head and arms move in whole pixels and don't lean, which would scramble the face
        Vector2 leanShift = RoundToPixels(Turn(shoulder - HipCenter, -shownLean) - (shoulder - HipCenter));
        chestShift += leanShift;
        headShift += leanShift + Vector2.down * Mathf.Round(config.crouchHeadDuck * duckAmount);
        foreach (PoseLayer layer in layers) headShift.x += Mathf.Round(layer.pose.headShift * layer.body);

        shownFacing = facing;
        blocker.SetBody(pixelBody.transform.position, facing);
        reloadTilt = Mathf.Lerp(reloadTilt, reloadProgress >= 0f ? ReloadTilt : 0f, 1f - Mathf.Exp(-config.blendSpeed * Time.deltaTime));
        shownAimAngle = Mathf.Atan2(aim.y, Mathf.Abs(aim.x)) * Mathf.Rad2Deg + recoilRise + reloadTilt;
        Vector2 armShift = chestShift - RoundToPixels(Turn(Vector2.right, shownAimAngle) * recoilPush);

        bool isHoldingGun = heldHands > 0;
        gunPush = isHoldingGun ? Mathf.Min(MostGunPush + gunForward, blocker.GetOverlap(shoulder + armShift + gunHang, shownAimAngle, gunLength)) : 0f;
        Vector2 gunShift = armShift + gunHang + RoundToPixels(Turn(Vector2.right, shownAimAngle) * (gunForward - gunPush));

        UpdateReload(gunShift, chestShift);

        Place(BodySegment.Torso, -shownLean, HipCenter, HipCenter + chestShift - leanShift);
        Place(BodySegment.Neck, 0f, shoulder, shoulder + chestShift);
        Place(BodySegment.Head, 0f, shoulder, shoulder + headShift);

        if (!isHoldingItem) PoseWeapon(shownAimAngle, shoulder, shoulder + gunShift);
        PoseArm(FrontArm, looseFront, runPhase + Mathf.PI, isFrontHandFree, armShift, chestShift, BodySegment.Upper_Arm_Front, BodySegment.Forearm_Front, BodySegment.Hand_Front);
        PoseArm(BackArm, looseBack, runPhase, isBackHandFree, armShift, chestShift, BodySegment.Upper_Arm_Back, BodySegment.Forearm_Back, BodySegment.Hand_Back);

        pixelBody.SetHeadInFront(heldHands > 0 && shownAimAngle > config.headInFrontAngle);
        drawnShoulder = new Vector2(gunShift.x * facing, shoulder.y + gunShift.y) * PixelScale.UnitsPerPixel;
    }
    #endregion

    private void PoseWeapon(float turn, Vector2 joint, Vector2 place)
    {
        weaponTurn = turn;
        weaponJoint = joint;
        weaponPlace = place;
        fistPlace = place;
        Place(BodySegment.Weapon, turn, joint, place);
    }

    #region WALLS
    // A swing stops at what it runs into. Otherwise he pulls it in, or holds it up
    private HeldPlace KeepOutOfWalls(HeldPlace wanted, bool canPull)
    {
        SwingState swing = SwingState.None;
        foreach (PoseLayer layer in layers)
        {
            if (layer.swing != SwingState.None) swing = layer.swing;
        }

        hasWallTouch = false;
        if (swing == SwingState.Stopping && wasHeldFreely && blocker.IsFree(lastHeld))
        {
            hasWallTouch = blocker.TryStop(lastHeld, wanted, out lastHeld, out wallTouch);
            return lastHeld;
        }

        lastHeld = blocker.Fit(wanted, canPull);
        wasHeldFreely = lastHeld.fist == wanted.fist && lastHeld.turn == wanted.turn && blocker.IsFree(lastHeld);
        if (wasHeldFreely || swing == SwingState.None) return lastHeld;

        hasWallTouch = true;
        wallTouch = blocker.FindTouch(lastHeld, wanted);
        wallTouch.isPushed = true;
        return lastHeld;
    }

    private Vector2 TurnBack(Vector2 point) { return bodyTurn == 0f ? point : turnMiddle + Turn(point - turnMiddle, -bodyTurn); }
    #endregion

    #region RELOADING
    // Parts of the whole reload
    private const float DownAt = 0.2f; // His hand is at his waist
    private const float TakenAt = 0.42f; // The new magazine is in it
    private const float UpAt = 0.78f; // Right under the gun
    private const float InsertedAt = 0.9f;

    private void UpdateReload(Vector2 armShift, Vector2 chestShift)
    {
        gripPoint = shoulder + Turn(magazinePoint - shoulder, shownAimAngle) + armShift;
        float wanted = reloadProgress >= 0f && reloadProgress < InsertedAt ? 1f : 0f;
        reloadAmount = Mathf.MoveTowards(reloadAmount, wanted, Time.deltaTime * 9f);
        if (reloadProgress < 0f) return;

        Vector2 waist = Waist + chestShift;
        Vector2 under = gripPoint + Turn(Vector2.down * 5f, shownAimAngle);
        if (reloadProgress < DownAt) reloadPoint = Vector2.Lerp(gripPoint, waist, Mathf.SmoothStep(0f, 1f, reloadProgress / DownAt));
        else if (reloadProgress < TakenAt) reloadPoint = waist;
        else if (reloadProgress < UpAt) reloadPoint = Vector2.Lerp(waist, under, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(TakenAt, UpAt, reloadProgress)));
        else reloadPoint = Vector2.Lerp(under, gripPoint, Mathf.InverseLerp(UpAt, InsertedAt, reloadProgress));
    }
    #endregion

    #region ARMS
    // An arm on the gun turns with it in one piece. With no gun it hangs, or swings while running. A free hand braces on a wall
    private void PoseArm(ArmJoints arm, ArmPose loose, float swingPhase, bool isFree, Vector2 armShift, Vector2 chestShift, BodySegment upperArm, BodySegment forearm, BodySegment hand)
    {
        Vector2 start = shoulder + Turn(arm.shoulder - shoulder, shownAimAngle) + armShift;
        float upperTurn = shownAimAngle;
        float lowerTurn = shownAimAngle;
        float handTurn = 0f;
        float itemAngle = Mathf.LerpAngle(Mathf.LerpAngle(itemRestAngle, itemRunAngle, runAmount), config.trailAngle, trailAmount);

        if (heldHands == 0)
        {
            ArmPose running = new() { upperArm = config.armSwing * (secondGrip > 0 ? config.twoHandedSwing : 1f) * Mathf.Sin(swingPhase), elbow = config.runElbow };
            ArmPose shown = ArmPose.Blend(loose, running, runAmount);

            bool isFront = upperArm == BodySegment.Upper_Arm_Front;
            shown = ArmPose.Blend(shown, isFront ? config.trailFrontArm : config.trailBackArm, trailAmount);
            float shift = 0f;
            foreach (PoseLayer layer in layers)
            {
                shown = ArmPose.Blend(shown, isFront ? layer.pose.frontArm : layer.pose.backArm, layer.arms);
                shift = Mathf.Lerp(shift, isFront ? layer.pose.frontShift : layer.pose.backShift, layer.arms);
                handTurn = Mathf.Lerp(handTurn, 0f, layer.arms) + (isFront ? layer.frontHandTurn : layer.backHandTurn);
                if (layer.isMovingItem) itemAngle = Mathf.LerpAngle(itemAngle, layer.itemAngle, layer.arms);
            }

            start = arm.shoulder + chestShift + Vector2.right * Mathf.Round(shift);
            upperTurn = shown.upperArm - AngleFromDown(arm.elbow - arm.shoulder);
            lowerTurn = shown.upperArm + shown.elbow - AngleFromDown(arm.wrist - arm.elbow);
        }

        if (heldHands > 0 && (gunPush > 0f || isLongGun))
        {
            Vector2 hold = upperArm == BodySegment.Upper_Arm_Front ? frontHold : backHold;
            Vector2 straightWrist = isLongGun ? hold - FistFromWrist : arm.wrist;
            Vector2 pulledWrist = shoulder + Turn(straightWrist - shoulder, shownAimAngle) + armShift + gunHang + RoundToPixels(Turn(Vector2.right, shownAimAngle) * (gunForward - gunPush));
            SolveArm(arm, start, pulledWrist, out upperTurn, out lowerTurn);
            handTurn = shownAimAngle - lowerTurn;
        }

        float bracing = heldHands == 0 ? braceAmount * (1f - layerArms) : braceAmount;
        if (isFree && bracing > 0.01f)
        {
            start = Vector2.Lerp(start, arm.shoulder + chestShift, bracing);
            SolveArm(arm, start, GetBracePoint(arm), out float upperBrace, out float lowerBrace);
            upperTurn = Mathf.LerpAngle(upperTurn, upperBrace, bracing);
            lowerTurn = Mathf.LerpAngle(lowerTurn, lowerBrace, bracing);
        }

        if (upperArm == BodySegment.Upper_Arm_Back && (isFree || isLongGun && hasBackHand) && reloadAmount > 0.01f)
        {
            start = Vector2.Lerp(start, arm.shoulder + chestShift, reloadAmount);
            SolveArm(arm, start, reloadPoint, out float upperReach, out float lowerReach);
            upperTurn = Mathf.LerpAngle(upperTurn, upperReach, reloadAmount);
            lowerTurn = Mathf.LerpAngle(lowerTurn, lowerReach, reloadAmount);
        }

        // The front arm was posed first, so the handle is already where it goes
        bool isSecondHand = isHoldingItem && secondGrip > 0 && trailAmount < 0.5f && upperArm == BodySegment.Upper_Arm_Back && isFree && hasFrontHand;
        if (isSecondHand)
        {
            Vector2 handle = weaponPlace + Turn(Vector2.down * secondGrip, weaponTurn);
            SolveArm(arm, start, handle - Turn(FistFromWrist, lowerTurn), out upperTurn, out lowerTurn);
        }

        Vector2 elbow = start + Turn(arm.elbow - arm.shoulder, upperTurn);
        Vector2 wrist = elbow + Turn(arm.wrist - arm.elbow, lowerTurn);

        bool isItemHand = isHoldingItem && hand == (hasFrontHand && !isItemAside ? BodySegment.Hand_Front : BodySegment.Hand_Back);
        float itemTurn = 0f;
        if (isItemHand)
        {
            // The drawing points up, so that is its zero
            Vector2 forearmWay = arm.wrist - arm.elbow;
            itemTurn = Mathf.Atan2(forearmWay.y, forearmWay.x) * Mathf.Rad2Deg + lowerTurn + itemAngle - 90f;
            Vector2 fist = TurnWhole(wrist + Turn(FistFromWrist, lowerTurn + handTurn));
            HeldPlace wanted = new() { fist = fist, turn = itemTurn + bodyTurn };
            HeldPlace kept = isItemAside ? wanted : KeepOutOfWalls(wanted, bracing < 0.5f);
            itemTurn = kept.turn - bodyTurn;
            if (kept.fist != fist)
            {
                SolveArm(arm, start, TurnBack(kept.fist) - Turn(FistFromWrist, lowerTurn + handTurn), out upperTurn, out lowerTurn);
                elbow = start + Turn(arm.elbow - arm.shoulder, upperTurn);
                wrist = elbow + Turn(arm.wrist - arm.elbow, lowerTurn);
            }
        }

        Place(upperArm, upperTurn, arm.shoulder, start);
        Place(forearm, lowerTurn, arm.elbow, elbow);
        Place(hand, lowerTurn + handTurn, arm.wrist, wrist);

        if (hand == BodySegment.Hand_Front && !isHoldingItem) fistPlace = wrist;
        Vector2 closed = TurnWhole(wrist + Turn(FistFromWrist * 2f, lowerTurn + handTurn));
        if (hand == BodySegment.Hand_Front) frontFist = closed;
        else backFist = closed;
        if (isItemHand) PoseWeapon(itemTurn, itemGrip, wrist + Turn(FistFromWrist, lowerTurn + handTurn));
    }

    private Vector2 GetBracePoint(ArmJoints arm)
    {
        if (isBracingLedge) return ledgePoint;

        float height = braceSide > 0f ? config.braceHeight : config.braceAwayHeight;
        float slip = Mathf.Sin(clock * config.wallSwayRate * Mathf.PI * 2f) * config.braceSlip;

        return new Vector2(braceSide * WallDistance, arm.shoulder.y + height + slip);
    }

    // Finds how to bend the elbow so the wrist reaches its target, always bending downward
    private static void SolveArm(ArmJoints arm, Vector2 start, Vector2 end, out float upperTurn, out float lowerTurn)
    {
        Vector2 upper = arm.elbow - arm.shoulder;
        Vector2 lower = arm.wrist - arm.elbow;
        float upperLength = upper.magnitude;
        float lowerLength = lower.magnitude;

        Vector2 reach = end - start;
        float distance = Mathf.Clamp(reach.magnitude, Mathf.Abs(upperLength - lowerLength) + 0.01f, upperLength + lowerLength - 0.01f);
        float bend = (upperLength * upperLength + distance * distance - lowerLength * lowerLength) / (2f * upperLength * distance);
        float bendAngle = Mathf.Acos(Mathf.Clamp(bend, -1f, 1f)) * Mathf.Rad2Deg;
        float reachAngle = Mathf.Atan2(reach.y, reach.x) * Mathf.Rad2Deg;
        float upperAngle = reach.x >= 0f ? reachAngle - bendAngle : reachAngle + bendAngle;

        Vector2 newUpper = Turn(Vector2.right, upperAngle) * upperLength;
        Vector2 newLower = reach.normalized * distance - newUpper;
        upperTurn = Vector2.SignedAngle(upper, newUpper);
        lowerTurn = Vector2.SignedAngle(lower, newLower);
    }
    #endregion

    private static Vector2 RoundToPixels(Vector2 vector) { return new Vector2(Mathf.Round(vector.x), Mathf.Round(vector.y)); }

    private static float AngleFromDown(Vector2 direction) { return Mathf.Atan2(direction.x, -direction.y) * Mathf.Rad2Deg; }

    private static Vector2 Turn(Vector2 vector, float degrees) { return Quaternion.Euler(0f, 0f, degrees) * vector; }
}
