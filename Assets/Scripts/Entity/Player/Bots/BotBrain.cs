using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Decides which buttons a bot presses. He has the same ones as a person and nothing else. Server only.
/// </summary>
public class BotBrain
{
    private const float SameFloor = 1.1f; // Units up or down at which he can fight someone
    private const float HeadHeight = 0.42f; // Units above the middle of a body
    private const float SlideTime = 0.45f;
    private const float ThinkTime = 0.15f; // Seconds between two looks around

    private readonly BotConfig config;
    private readonly PlayerNetworkController self;
    private readonly PlayerController player;
    private readonly PlayerWeaponController weapon;
    private readonly BotMap map;
    private readonly LayerMask solidLayers;
    private readonly List<DroppedObject> items = new();

    private PlayerNetworkController target;
    private DroppedObject wanted;
    private float wantedSince;
    private DroppedObject givenUp; // Couldn't get there
    private float givenUpUntil;
    private float nextThought;

    private float nextAttack;
    private float aimOff;
    private bool isAimingHigh;
    private float backOffUntil;
    private float restlessUntil; // Dances around for a moment
    private float restlessWay;

    private float burstUntil; // Holds the trigger

    private Vector2 throwAim; // For what he has on his belt
    private float throwFlight; // Seconds it takes
    private float throwLeft; // Seconds the fuse has when it gets there
    private float nextThrowAim;

    private float slideUntil;
    private float nextWallKick;

    private bool isCharging; // A sprint attack
    private float chargeStart;
    private float nextCharge;

    private float dodgeAt = float.PositiveInfinity;
    private float dodgeUntil;
    private float dodgeWay;
    private int seenSwing; // The last one he made up his mind about
    private int seenShot;
    private bool hasWallJumped; // Once for each dodge
    private bool isDashingAway; // Dodges with a dash this time

    private float jumpUntil;
    private float jumpWay;
    private float jumpEdge;
    private bool isJumpingOut; // Past that edge first
    private bool isRunningUp; // Away from the edge first, to be fast enough
    private bool isLeaping; // Needs a dash to get across
    private Vector2 lastPlace;
    private float stuckTime;

    public BotBrain(BotConfig newConfig, PlayerNetworkController newSelf, BotMap newMap)
    {
        config = newConfig;
        self = newSelf;
        player = self.GetPlayerController();
        weapon = self.GetWeaponController();
        map = newMap;
        solidLayers = player.GetMovementConfig().solidLayers;
    }

    public void Press(ref PlayerInputState input)
    {
        Decide(ref input);

        // He means to go where he runs, not at whoever he aims at
        bool isFreeDash = input.isDashPressed && input.move != 0f && self.GetCardController().GetSynergyCount(SynergyID.Free_Dash) > 0;
        if (isFreeDash) input.aim = input.move < 0f ? Vector2.left : Vector2.right;
    }

    private void Decide(ref PlayerInputState input)
    {
        PlayerMoveState state = player.GetMoveState();
        if (state.playerState == PlayerState.Dead || state.arriveTimer > 0f)
        {
            Forget();
            return;
        }

        if (Time.time >= nextThought) Think(state);

        Vector2 toTarget = target != null ? GetTargetPlace(state) - state.position : new Vector2(player.GetAim().x, 0f);
        input.aim = Aim(toTarget);
        input.aimDistance = toTarget.magnitude;
        input.isAbilityPressed = target != null && Random.value < 0.004f; // Now and then, if he has a card for it
        if (!state.IsGrounded() && !state.hasJumped) input.climb = -1f; // Walked off, so he doesn't grab the ledge he just left
        if (TryEscapeRay(state, ref input)) return;
        if (state.IsOnLedge())
        {
            Climb(state, ref input);
            return;
        }

        if (TryGrenade(state, toTarget, ref input)) return;

        bool isBusyDodging = target != null && TryDodge(state, toTarget, ref input);
        if (isBusyDodging) return;

        if (wanted != null) GoFor(state, wanted.transform.position, ref input);
        else if (target != null && IsApart(state, toTarget))
        {
            GoFor(state, GetTargetPlace(state), ref input);
            if (weapon.IsGun() && HasAmmo(state)) Fire(state, toTarget, ref input);
        }
        else if (target != null) Fight(state, toTarget, ref input);
        else Wander(ref input);

        if (wanted != null && wanted is DroppedWeapon && Vector2.Distance(wanted.transform.position, state.position) < 0.9f) input.isPickUpPressed = true;
        if (wanted != null && target != null && Mathf.Abs(toTarget.y) < SameFloor && Mathf.Abs(toTarget.x) < GetReach()) Swing(state, ref input); // Not without a fight
        Reload(state, ref input);
        TryWallKick(state, toTarget, ref input);
        Slide(state, ref input);
        GetUnstuck(state, ref input);
    }

    // Or where his body double is
    private Vector2 GetTargetPlace(PlayerMoveState state) { return BloodManager.Instance.GetHanging().GetSeenPlace(target, state.position); }

    private void Forget()
    {
        target = null;
        wanted = null;
        isCharging = false;
        isJumpingOut = false;
        slideUntil = 0f;
        burstUntil = 0f;
        dodgeAt = float.PositiveInfinity;
        dodgeUntil = 0f;
        jumpUntil = 0f;
        nextCharge = Time.time + 0.5f;
    }

    #region LOOKING AROUND
    private void Think(PlayerMoveState state)
    {
        nextThought = Time.time + ThinkTime;
        aimOff = Random.Range(-config.aimError, config.aimError);
        if (Random.value < 0.15f) isAimingHigh = Random.value < config.headChance;
        target = PickTarget(state);
        ChooseWanted(PickItem(state));
    }

    // Not the same one forever
    private void ChooseWanted(DroppedObject found)
    {
        if (found != wanted) wantedSince = Time.time;
        wanted = found;
        if (wanted == null || Time.time < wantedSince + config.patience) return;

        givenUp = wanted;
        givenUpUntil = Time.time + config.patience;
        wanted = null;
    }

    // The closest one, but somebody on his own floor before anyone else, and he doesn't change his mind too easily
    private PlayerNetworkController PickTarget(PlayerMoveState state)
    {
        PlayerNetworkController best = null;
        float bestScore = float.MaxValue;
        foreach (PlayerNetworkController other in PlayerNetworkController.All)
        {
            if (other == self || other.GetPlayerController().IsDead()) continue;

            Vector2 away = (Vector2)other.transform.position - state.position;
            float score = Mathf.Abs(away.x) + Mathf.Abs(away.y) * 2.5f + other.GetHealthController().GetHealth() * 0.02f;
            if (other == target) score -= 1.5f;
            if (score >= bestScore) continue;

            best = other;
            bestScore = score;
        }

        return best;
    }

    // A weapon, or something for his belt
    private DroppedObject PickItem(PlayerMoveState state)
    {
        const float close = 4f; // Nobody turns his back on someone this near

        int mine = weapon.IsGun() && !HasAmmo(state) ? 0 : config.GetValue(state.weapon.id);
        int hands = state.CountHands();
        DroppedObject best = null;
        float bestScore = 0f;
        Vector2 toTarget = target != null ? GetTargetPlace(state) - state.position : Vector2.positiveInfinity;
        bool isInFight = Mathf.Abs(toTarget.x) < close && Mathf.Abs(toTarget.y) < SameFloor;
        DroppedObject.ListAll(items);
        foreach (DroppedObject item in items)
        {
            if (item == givenUp && Time.time < givenUpUntil) continue;

            int gain = GetGain(item, mine, hands);
            if (gain <= 0 || !CanReach(state.position, item.transform.position)) continue;

            Vector2 away = (Vector2)item.transform.position - state.position;
            float distance = Mathf.Abs(away.x) + Mathf.Abs(away.y) * 2f;
            bool isEmptyHanded = mine == 0 && item is DroppedWeapon;
            float farthest = isInFight ? config.detour : isEmptyHanded ? float.PositiveInfinity : config.detour + gain * config.detourPerRank;
            if (distance > farthest) continue;

            float score = (gain + 2f) / (distance + 2f);
            if (score <= bestScore) continue;

            best = item;
            bestScore = score;
        }

        return best;
    }

    private bool CanReach(Vector2 from, Vector2 place)
    {
        Vector2 pixel = from / PixelScale.UnitsPerPixel;
        int here = map.FindUnder(pixel);
        int there = map.FindUnder(place / PixelScale.UnitsPerPixel + Vector2.up * 2f);
        return here == there || map.TryFindWay(here, there, pixel.x, out BotMap.Link _);
    }

    // How much better off he'd be with it. 0 when he can't use it
    private int GetGain(DroppedObject item, int mine, int hands)
    {
        const int toolGain = 3;

        if (item is DroppedTool tool) return tool.IsFreeFor(self) ? toolGain : 0;
        if (item is not DroppedWeapon found || found.IsStuck() || found.IsInPieces()) return 0;

        WeaponState held = found.GetState();
        bool isEmpty = held.isLoaded && !held.HasBullets();
        bool canHold = hands >= Mathf.Max(1, weapon.CountHandsNeeded(held.id));
        return isEmpty || !canHold ? 0 : config.GetValue(held.id) - mine;
    }

    private bool HasAmmo(PlayerMoveState state)
    {
        bool hasBullets = !state.weapon.isLoaded || state.weapon.isChambered || state.weapon.HasBullets();
        return hasBullets || weapon.IsReloadable() && state.inventory.Count(weapon.GetHeldKind()) > 0;
    }

    // Or in the middle of a jump to get to him
    private bool IsApart(PlayerMoveState state, Vector2 toTarget)
    {
        const float near = 3f; // Units

        if (Mathf.Abs(toTarget.y) > SameFloor || Time.time < jumpUntil) return true;
        if (Mathf.Abs(toTarget.x) < near || weapon.IsGun() && HasAmmo(state)) return false;

        int here = map.FindUnder(state.position / PixelScale.UnitsPerPixel);
        return here != map.FindUnder(GetTargetPlace(state) / PixelScale.UnitsPerPixel);
    }

    private Vector2 Aim(Vector2 toTarget)
    {
        if (isAimingHigh) toTarget.y += HeadHeight;
        if (weapon.IsGun() && target != null)
        {
            float flying = toTarget.magnitude / weapon.GetBulletSpeed();
            toTarget += target.GetPlayerController().GetMoveState().velocity * flying;
            toTarget += Vector2.up * (weapon.GetBulletFall() * flying * flying * 0.5f); // It drops on the way
        }

        return (Quaternion.Euler(0f, 0f, aimOff) * toTarget).normalized;
    }

    private bool CanSee(Vector2 from, Vector2 toTarget) { return !Physics2D.Raycast(from, toTarget, toTarget.magnitude, solidLayers); }
    #endregion

    #region STAYING ALIVE
    // Also from a grenade
    private bool TryEscapeRay(PlayerMoveState state, ref PlayerInputState input)
    {
        const float grenadeDistance = 2.6f; // Units

        float away = 0f;
        bool isInRay = MeltRayManager.Instance != null && MeltRayManager.Instance.TryFindDanger(state.position, out away);
        if (!isInRay && !DroppedTool.TryFindDanger(state.position, grenadeDistance, out away)) return false;

        input.move = away;
        input.isSprintHeld = true;
        input.isDashPressed = CanDash(state);
        return true;
    }

    // Whenever a person could, as long as he isn't too tired to run afterwards
    private bool CanDash(PlayerMoveState state)
    {
        bool isReady = state.dashCooldownTimer <= 0f || state.dashCount < self.GetCardController().GetStat(StatID.Dashes, 1f);
        bool isBusy = state.IsDashing() || state.IsOnLedge() || state.launchTimer > 0f || state.melee.isLocked;
        return isReady && !isBusy && !state.isSpent && !state.HasNoLegs() && state.exertion < config.mostTired;
    }

    // Sees a swing, a charge or a shot coming, and after a moment he jumps over it, or back, or dashes through it
    private bool TryDodge(PlayerMoveState state, Vector2 toTarget, ref PlayerInputState input)
    {
        MeleeState theirs = target.GetPlayerController().GetMoveState().melee;
        float danger = theirs.isSprintAttack ? 5f : 2.2f;
        bool isComing = theirs.move != MeleeMove.None && theirs.time < 0.4f && Mathf.Abs(toTarget.x) < danger && Mathf.Abs(toTarget.y) < 2f;
        if (isComing && theirs.count != seenSwing)
        {
            seenSwing = theirs.count;
            isDashingAway = Random.value < config.dashDodgeChance;
            if (Random.value < config.dodgeChance) dodgeAt = Time.time + config.reactionTime.GetRandom();
        }

        int shots = target.GetPlayerController().GetMoveState().weapon.shotCount;
        if (shots != seenShot && Mathf.Abs(toTarget.y) < 2f) // The next one won't hit him
        {
            isDashingAway = true;
            if (Random.value < config.dodgeChance * config.dashDodgeChance) dodgeAt = Time.time + config.reactionTime.GetRandom();
        }

        seenShot = shots;

        if (Time.time >= dodgeAt)
        {
            dodgeAt = float.PositiveInfinity;
            dodgeUntil = Time.time + Random.Range(0.18f, 0.35f);
            dodgeWay = theirs.isSprintAttack ? Mathf.Sign(toTarget.x) : -Mathf.Sign(toTarget.x); // Over a charge, away from a swing
            isCharging = false;
            hasWallJumped = false;
            input.isDashPressed = isDashingAway && CanDash(state);
            if (input.isDashPressed) dodgeWay = weapon.IsGun() ? -Mathf.Sign(toTarget.x) : Mathf.Sign(toTarget.x); // Nothing can hit him, so he goes right past
            else if (isDashingAway && Random.value < config.slideChance) slideUntil = Time.time + SlideTime; // Under it
            else input.isJumpPressed = theirs.isSprintAttack || Random.value < 0.5f;
        }

        if (Time.time >= dodgeUntil) return false;

        input.move = dodgeWay;
        input.isSprintHeld = true;
        input.isJumpHeld = true;
        TryWallJump(state, ref input);
        Slide(state, ref input);
        return true;
    }

    // With a wall behind him he jumps off it, over whoever is after him
    private void TryWallJump(PlayerMoveState state, ref PlayerInputState input)
    {
        const float near = 1.5f; // Units
        const float touching = 0.45f;

        if (hasWallJumped) return;

        LayerMask walls = player.GetMovementConfig().wallLayers;
        RaycastHit2D wall = Physics2D.Raycast(state.position, Vector2.right * dodgeWay, near, walls);
        if (wall.collider == null) return;

        slideUntil = 0f;
        if (state.IsGrounded()) input.isJumpPressed = true;
        if (state.IsGrounded() || wall.distance > touching) return;

        input.isJumpPressed = true;
        hasWallJumped = true;
        dodgeWay = -dodgeWay;
        dodgeUntil = Time.time + 0.3f;
    }
    #endregion

    #region FIGHTING
    private float GetReach()
    {
        MeleeData melee = weapon.GetMelee();
        return (melee == null ? 24f : melee.reach) * PixelScale.UnitsPerPixel;
    }

    private void Fight(PlayerMoveState state, Vector2 toTarget, ref PlayerInputState input)
    {
        if (weapon.IsGun() && HasAmmo(state))
        {
            Shoot(state, toTarget, ref input);
            return;
        }

        float distance = Mathf.Abs(toTarget.x);
        float way = Mathf.Sign(toTarget.x);
        float reach = GetReach();
        if (weapon.HasWeapon() && TryThrow(state, toTarget, distance, ref input)) return;
        if (weapon.GetMelee() == null) isCharging = false; // An empty gun
        else if (TryCharge(state, distance, way, reach, ref input)) return;

        if (Time.time < backOffUntil)
        {
            input.move = -way;
            input.isSprintHeld = true;
            return;
        }

        bool isSliding = distance > 2.5f && distance < 7f && state.playerState == PlayerState.Sprinting && Random.value < config.slideChance * Time.fixedDeltaTime;
        if (isSliding) slideUntil = Time.time + SlideTime;

        bool isInReach = distance < reach * 0.92f;
        input.move = isInReach ? GetDance(way) : way;
        input.isSprintHeld = !isInReach && state.exertion < 0.85f;
        bool isDashRange = distance > 2.5f && distance < 7f;
        if (isDashRange && CanDash(state) && Random.value < config.dashInChance * Time.fixedDeltaTime) input.isDashPressed = true;
        if (!isInReach) return;

        if (!Swing(state, ref input)) return;

        if (Random.value < config.jumpAttackChance) input.isJumpPressed = true;
        if (Random.value < config.backOffChance) backOffUntil = Time.time + Random.Range(0.15f, 0.45f);
    }

    // Never stands still
    private float GetDance(float way)
    {
        if (Time.time >= restlessUntil)
        {
            restlessUntil = Time.time + Random.Range(0.08f, 0.3f);
            restlessWay = Random.value < 0.6f ? 1f : -1f;
        }

        return way * restlessWay;
    }

    // True when he starts one
    private bool Swing(PlayerMoveState state, ref PlayerInputState input)
    {
        if (Time.time < nextAttack || isCharging) return false;

        MeleeData melee = weapon.GetMelee();
        float needed = melee == null ? 0.3f : melee.duration;
        nextAttack = Time.time + needed + config.attackPause.GetRandom();
        input.isKickPressed = melee == null || Random.value < config.kickChance;
        input.isTriggerPressed = !input.isKickPressed;
        return true;
    }

    // Needs a run-up: charges on the way, and lets go right before he's there
    private bool TryCharge(PlayerMoveState state, float distance, float way, float reach, ref PlayerInputState input)
    {
        const float nearest = 4.5f;
        const float farthest = 11f;

        if (state.melee.isLocked)
        {
            isCharging = false;
            return true;
        }

        if (!isCharging)
        {
            bool canStart = Time.time >= nextCharge && distance > nearest && distance < farthest && state.playerState == PlayerState.Sprinting && state.exertion < 0.6f && !state.isSpent;
            if (!canStart) return false;

            nextCharge = Time.time + Random.Range(1f, 2.5f);
            if (Random.value >= config.sprintAttackChance) return false;

            isCharging = true;
            chargeStart = Time.time;
            input.isTriggerPressed = true;
        }

        input.move = way;
        input.isSprintHeld = true;
        float letGoAt = reach + 1.3f; // Units; the lunge covers the rest
        bool isReady = Time.time > chargeStart + weapon.GetMelee().sprintAttack.minTime;
        bool isDone = distance < letGoAt && isReady || Time.time > chargeStart + 1.4f || Time.time > chargeStart + 0.1f && !state.melee.isCharging;
        isCharging = !isDone;
        input.isTriggerHeld = isCharging;
        return true;
    }

    private bool TryThrow(PlayerMoveState state, Vector2 toTarget, float distance, ref PlayerInputState input)
    {
        bool isEmptyGun = weapon.IsGun();
        if (weapon.IsLauncher() && Time.time < nextAttack) return false; // Or it would fly into his own rocket
        bool isGoodMoment = (isEmptyGun || distance > 2.5f) && distance < 8f && CanSee(state.position, toTarget);
        if (!isGoodMoment || !isEmptyGun && Random.value > config.throwChance * Time.fixedDeltaTime) return false;

        input.isThrowPressed = true;
        return true;
    }

    // Keeps the distance his gun is made for, and never stops moving
    private void Shoot(PlayerMoveState state, Vector2 toTarget, ref PlayerInputState input)
    {
        FloatRange liked = config.GetHabit(state.weapon.id).distance;
        float distance = Mathf.Abs(toTarget.x);
        float way = Mathf.Sign(toTarget.x);
        bool isTooClose = distance < liked.Min;
        bool isTooFar = distance > liked.Max;
        input.move = isTooFar ? way : isTooClose ? -way : GetDance(way);
        input.isSprintHeld = isTooClose || isTooFar;
        if (state.IsGrounded() && Random.value < 0.6f * Time.fixedDeltaTime) input.isJumpPressed = true;
        if (isTooClose && CanDash(state) && Random.value < config.dashInChance * 3f * Time.fixedDeltaTime) input.isDashPressed = true;
        Fire(state, toTarget, ref input);
    }

    // In bursts with an automatic gun
    private void Fire(PlayerMoveState state, Vector2 toTarget, ref PlayerInputState input)
    {
        const float rocketPause = 1f; // Seconds

        GunHabit habit = config.GetHabit(state.weapon.id);
        bool isSafe = !weapon.IsLauncher() || toTarget.magnitude > habit.distance.Min; // Or he'd blow himself up
        bool canHit = isSafe && toTarget.magnitude < habit.reach && CanSee(state.position, toTarget);
        if (!canHit)
        {
            burstUntil = 0f;
            return;
        }

        if (weapon.IsCharging())
        {
            input.isTriggerHeld = !weapon.IsChargeFull(); // Lets go right when it's ready
            return;
        }

        if (Time.time < burstUntil)
        {
            input.isTriggerHeld = true;
            return;
        }

        if (Time.time < nextAttack) return;

        input.isTriggerPressed = true;
        nextAttack = Time.time + (weapon.IsLauncher() ? rocketPause : config.shotPause.GetRandom());
        if (!weapon.IsAutomatic()) return;

        float burst = habit.burst.GetRandom();
        input.isTriggerHeld = true;
        burstUntil = Time.time + burst;
        nextAttack += burst;
    }

    private void Reload(PlayerMoveState state, ref PlayerInputState input)
    {
        if (!weapon.IsGun() || !weapon.IsReloadable() || !state.weapon.isLoaded || state.weapon.isChambered || state.weapon.isReloading) return;
        input.isReloadPressed = state.inventory.Count(weapon.GetHeldKind()) > 0;
    }
    #endregion

    #region GRENADES
    /// <summary>
    /// Cooks one until it would go off right after it lands. True while he's busy with it.
    /// </summary>
    private bool TryGrenade(PlayerMoveState state, Vector2 toTarget, ref PlayerInputState input)
    {
        ToolPhase phase = state.tool.phase;
        if (phase == ToolPhase.None)
        {
            if (!CanStartGrenade(state, toTarget)) return false;

            throwLeft = config.grenadeLeft.GetRandom();
            nextThrowAim = 0f;
            isCharging = false;
            input.isToolPressed = true;
        }
        else if (target != null && phase != ToolPhase.Recovering && Time.time >= nextThrowAim)
        {
            nextThrowAim = Time.time + 0.1f;
            TryFindThrow(state, toTarget);
        }

        bool isLate = phase == ToolPhase.Holding && state.tool.fuse <= throwFlight + throwLeft;
        input.isToolHeld = phase == ToolPhase.None || phase == ToolPhase.Pulling || phase == ToolPhase.Holding && !isLate;
        input.aim = throwAim;

        float way = Mathf.Sign(toTarget.x);
        bool isTooClose = target != null && Mathf.Abs(toTarget.x) < config.grenadeDistance.Min;
        input.move = isTooClose ? -way : GetDance(way);
        input.isSprintHeld = isTooClose;
        return true;
    }

    private bool CanStartGrenade(PlayerMoveState state, Vector2 toTarget)
    {
        bool isReady = target != null && state.inventory.tools > 0 && state.CountHands() > 0 && state.IsGrounded() && !state.IsDashing() && !state.melee.isSprintAttack;
        float distance = toTarget.magnitude;
        bool isRightDistance = distance > config.grenadeDistance.Min && distance < config.grenadeDistance.Max;
        return isReady && isRightDistance && Random.value < config.grenadeChance * Time.fixedDeltaTime && TryFindThrow(state, toTarget);
    }

    // Tries every angle and keeps the one that gets closest without hitting anything on the way
    private bool TryFindThrow(PlayerMoveState state, Vector2 toTarget)
    {
        const float step = 0.05f; // Seconds
        const float longest = 1.5f;

        ToolData data = self.GetToolController().GetThrowable();
        WeaponHandlingConfig handling = weapon.GetHandling();
        Vector2 start = player.GetShoulderOffset();
        Vector2 theirs = target.GetPlayerController().GetMoveState().velocity * 0.5f; // He won't keep running all the time
        float side = Mathf.Sign(toTarget.x);
        float best = config.grenadeMiss;
        bool isFound = false;

        for (float angle = -20f; angle <= 80f; angle += 5f)
        {
            Vector2 aim = new(Mathf.Cos(angle * Mathf.Deg2Rad) * side, Mathf.Sin(angle * Mathf.Deg2Rad));
            Vector2 velocity = aim * data.throwSpeed + state.velocity * handling.throwCarry + Vector2.up * data.throwLift;
            float closest = best;
            float flight = 0f;
            for (float time = step; time <= longest; time += step)
            {
                float miss = (GetPlace(start, velocity, time) - toTarget - theirs * time).magnitude;
                if (miss >= closest) continue;

                closest = miss;
                flight = time;
            }

            if (flight == 0f || !IsPathClear(state.position, start, velocity, flight)) continue;

            best = closest;
            throwAim = aim;
            throwFlight = flight;
            isFound = true;
        }

        return isFound;
    }

    private Vector2 GetPlace(Vector2 start, Vector2 velocity, float time)
    {
        return start + velocity * time + Vector2.down * (weapon.GetHandling().matter.gravity * time * time * 0.5f);
    }

    private bool IsPathClear(Vector2 middle, Vector2 start, Vector2 velocity, float flight)
    {
        const float step = 0.1f;

        Vector2 from = start;
        for (float time = step; time < flight; time += step)
        {
            Vector2 to = GetPlace(start, velocity, time);
            if (Physics2D.Linecast(middle + from, middle + to, solidLayers)) return false;
            from = to;
        }

        return true;
    }
    #endregion

    #region GETTING THERE
    private void Wander(ref PlayerInputState input)
    {
        if (Time.time >= restlessUntil)
        {
            restlessUntil = Time.time + Random.Range(0.5f, 1.5f);
            restlessWay = Random.Range(-1, 2);
        }

        input.move = restlessWay;
    }

    private void GoFor(PlayerMoveState state, Vector2 place, ref PlayerInputState input)
    {
        Vector2 pixel = state.position / PixelScale.UnitsPerPixel;
        Vector2 goal = place / PixelScale.UnitsPerPixel;
        input.isSprintHeld = state.exertion < 0.85f;

        if (Time.time < jumpUntil)
        {
            if (isJumpingOut && (jumpEdge - pixel.x) * jumpWay > BotMap.EdgeSpace) isJumpingOut = false;
            input.move = isJumpingOut ? -jumpWay : jumpWay;
            input.isJumpHeld = true;
            if (CanJumpAgain(state)) input.isJumpPressed = true;
            if (!isLeaping) return;

            input.isSprintHeld = true;
            bool isPastTop = !state.IsGrounded() && state.velocity.y <= 0f;
            if (isPastTop && CanDash(state)) input.isDashPressed = true;
            return;
        }

        int here = map.FindUnder(pixel);
        int there = map.FindUnder(goal + Vector2.up * 2f);
        if (!map.TryFindWay(here, there, pixel.x, out BotMap.Link link))
        {
            input.move = Mathf.Abs(goal.x - pixel.x) < 5f ? 0f : Mathf.Sign(goal.x - pixel.x);
            return;
        }

        float left = link.from - pixel.x;
        input.move = Mathf.Sign(left);
        if (!link.isUp) return; // Just walks off

        if (link.isAround)
        {
            RunAndJump(state, link, left, ref input);
            return;
        }

        const float closeEnough = 9f;
        if (Mathf.Abs(left) < 45f) input.isSprintHeld = false; // Or he runs past it
        if (Mathf.Abs(left) > closeEnough || !state.IsGrounded()) return;

        Jump(link, ref input);
    }

    // Out from under the other floor before his head hits it, so he needs all of his speed
    private void RunAndJump(PlayerMoveState state, BotMap.Link link, float left, ref PlayerInputState input)
    {
        const float runUp = 75f; // Pixels

        float toGo = -left * link.side;
        bool isFast = -state.velocity.x * link.side > player.GetMovementConfig().sprintSpeed * 0.9f;
        if (toGo > runUp) isRunningUp = false;
        else if (toGo < 15f && !isFast) isRunningUp = true;

        input.move = isRunningUp ? link.side : -link.side;
        input.isSprintHeld = true;
        if (!isRunningUp && toGo <= 0f && state.IsGrounded()) Jump(link, ref input);
    }

    private void Jump(BotMap.Link link, ref PlayerInputState input)
    {
        jumpUntil = Time.time + 0.75f;
        jumpWay = link.side;
        jumpEdge = link.edge;
        isJumpingOut = link.isAround;
        isLeaping = link.isLeap;
        input.move = isJumpingOut ? -link.side : link.side;
        input.isJumpPressed = true;
        input.isJumpHeld = true;
    }

    // Up, or off it if there's no room
    private void Climb(PlayerMoveState state, ref PlayerInputState input)
    {
        bool isBlocked = state.hangTime > config.longestHang;
        input.move = isBlocked ? 0f : state.ledgeSide;
        input.climb = isBlocked ? -1f : 1f;
    }

    // With a card for it, once the first jump is used up
    private bool CanJumpAgain(PlayerMoveState state)
    {
        bool hasJumpLeft = state.airJumpCount < self.GetCardController().GetStat(StatID.Air_Jumps, 0f);
        return hasJumpLeft && !state.IsGrounded() && state.velocity.y < 0f;
    }

    // Goes on as long as he's fast enough
    private void Slide(PlayerMoveState state, ref PlayerInputState input)
    {
        if (state.playerState == PlayerState.Crouching) slideUntil = 0f;
        if (Time.time >= slideUntil || !state.IsGrounded() || isCharging) return;

        input.isCrouchHeld = true;
        input.isJumpPressed = false;
    }

    // Ran into a wall with someone behind him: a kick turns all of that speed around
    private void TryWallKick(PlayerMoveState state, Vector2 toTarget, ref PlayerInputState input)
    {
        bool isFast = state.wallSpeedTimer > 0f && Mathf.Abs(state.wallSpeed) >= player.GetMovementConfig().sprintSpeed * 0.9f;
        if (!isFast || target == null || toTarget.x * state.wallSpeed > 0f || Time.time < nextWallKick) return;

        nextWallKick = Time.time + 0.5f;
        input.aim = Vector2.right * Mathf.Sign(state.wallSpeed);
        input.move = Mathf.Sign(state.wallSpeed);
        input.isKickPressed = true;
        input.isTriggerPressed = false;
        input.isTriggerHeld = false;
    }

    // Wants to move but doesn't
    private void GetUnstuck(PlayerMoveState state, ref PlayerInputState input)
    {
        bool isMoving = (state.position - lastPlace).magnitude > 0.02f;
        lastPlace = state.position;
        stuckTime = isMoving || input.move == 0f || state.IsOnLedge() ? 0f : stuckTime + Time.fixedDeltaTime;
        if (stuckTime < 0.5f) return;

        stuckTime = 0f;
        jumpUntil = Time.time + 0.4f;
        jumpWay = -input.move;
        isJumpingOut = false;
        isLeaping = false;
        input.isJumpPressed = true;
    }
    #endregion
}
