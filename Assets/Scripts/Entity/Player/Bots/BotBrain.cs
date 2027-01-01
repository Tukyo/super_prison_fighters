using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Decides which buttons a bot presses. He has the same ones as a person and nothing else. Server only.
/// </summary>
public class BotBrain
{
    private const float SameFloor = 1.1f; // Units up or down at which he can fight someone
    private const float HeadHeight = 0.42f; // Units above the middle of a body
    private const float ThinkTime = 0.15f; // Seconds between two looks around

    private readonly BotConfig config;
    private readonly PlayerNetworkController self;
    private readonly PlayerController player;
    private readonly PlayerWeaponController weapon;
    private readonly BotMap map;
    private readonly LayerMask solidLayers;
    private readonly List<DroppedObject> items = new();

    private PlayerNetworkController target;
    private DroppedWeapon wanted;
    private float nextThought;

    private float nextAttack;
    private float aimOff;
    private bool isAimingHigh;
    private float backOffUntil;
    private float restlessUntil; // Dances around for a moment
    private float restlessWay;

    private bool isCharging; // A sprint attack
    private float chargeStart;
    private float nextCharge;

    private float dodgeAt = float.PositiveInfinity;
    private float dodgeUntil;
    private float dodgeWay;
    private int seenSwing; // The last one he made up his mind about
    private int seenShot;
    private bool isDashingAway; // Dodges with a dash this time

    private float jumpUntil;
    private float jumpWay;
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
        PlayerMoveState state = player.GetMoveState();
        if (state.playerState == PlayerState.Dead || state.arriveTimer > 0f)
        {
            Forget();
            return;
        }

        if (Time.time >= nextThought) Think(state);

        Vector2 toTarget = target != null ? (Vector2)target.transform.position - state.position : new Vector2(player.GetAim().x, 0f);
        input.aim = Aim(toTarget);
        input.aimDistance = toTarget.magnitude;
        input.isAbilityPressed = target != null && Random.value < 0.004f; // Now and then, if he has a card for it
        if (TryEscapeRay(state, ref input)) return;

        bool isBusyDodging = target != null && TryDodge(state, toTarget, ref input);
        if (isBusyDodging) return;

        if (wanted != null) GoFor(state, wanted.transform.position, ref input);
        else if (target != null && Mathf.Abs(toTarget.y) > SameFloor) GoFor(state, target.transform.position, ref input);
        else if (target != null) Fight(state, toTarget, ref input);
        else Wander(ref input);

        if (wanted != null && Vector2.Distance(wanted.transform.position, state.position) < 0.9f) input.isPickUpPressed = true;
        if (wanted != null && target != null && Mathf.Abs(toTarget.y) < SameFloor && Mathf.Abs(toTarget.x) < GetReach()) Swing(state, ref input); // Not without a fight
        Reload(state, ref input);
        GetUnstuck(state, ref input);
    }

    private void Forget()
    {
        target = null;
        wanted = null;
        isCharging = false;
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
        wanted = PickWeapon(state);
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

    private DroppedWeapon PickWeapon(PlayerMoveState state)
    {
        int mine = weapon.IsGun() && !HasAmmo(state) ? 0 : config.GetValue(state.weapon.id);
        int hands = state.CountHands();
        DroppedWeapon best = null;
        float bestScore = 0f;
        DroppedObject.ListAll(items);
        foreach (DroppedObject item in items)
        {
            if (item is not DroppedWeapon found || found.IsStuck()) continue;

            WeaponState held = found.GetState();
            int gain = config.GetValue(held.id) - mine;
            Vector2 away = (Vector2)found.transform.position - state.position;
            float distance = Mathf.Abs(away.x) + Mathf.Abs(away.y) * 2f;
            bool isUseless = gain <= 0 || hands < 2 && held.id != WeaponID.Shiv && held.id != WeaponID.Pistol || held.id == WeaponID.Pistol && held.isLoaded && !held.HasBullets();
            if (isUseless || distance > config.detour) continue;

            float score = (gain + 2f) / (distance + 2f);
            if (score <= bestScore) continue;

            best = found;
            bestScore = score;
        }

        return best;
    }

    private bool HasAmmo(PlayerMoveState state)
    {
        bool hasBullets = !state.weapon.isLoaded || state.weapon.isChambered || state.weapon.HasBullets();
        return hasBullets || state.inventory.Count(weapon.GetHeldKind()) > 0;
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
            input.isDashPressed = isDashingAway && CanDash(state);
            if (input.isDashPressed) dodgeWay = weapon.IsGun() ? -Mathf.Sign(toTarget.x) : Mathf.Sign(toTarget.x); // Nothing can hit him, so he goes right past
            else input.isJumpPressed = theirs.isSprintAttack || Random.value < 0.5f;
        }

        if (Time.time >= dodgeUntil) return false;

        input.move = dodgeWay;
        input.isSprintHeld = true;
        input.isJumpHeld = true;
        return true;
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
        if (TryCharge(state, distance, way, reach, ref input)) return;

        if (Time.time < backOffUntil)
        {
            input.move = -way;
            input.isSprintHeld = true;
            return;
        }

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
        input.isKickPressed = Random.value < config.kickChance;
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
        bool isGoodMoment = distance > 2.5f && distance < 8f && CanSee(state.position, toTarget);
        if (!isGoodMoment || !isEmptyGun && Random.value > config.throwChance * Time.fixedDeltaTime) return false;

        input.isThrowPressed = true;
        return true;
    }

    // Keeps some distance, and never stops moving
    private void Shoot(PlayerMoveState state, Vector2 toTarget, ref PlayerInputState input)
    {
        const float tooClose = 3f;
        const float tooFar = 9f;

        float distance = Mathf.Abs(toTarget.x);
        float way = Mathf.Sign(toTarget.x);
        input.move = distance > tooFar ? way : distance < tooClose ? -way : GetDance(way);
        input.isSprintHeld = distance < tooClose || distance > tooFar;
        if (state.IsGrounded() && Random.value < 0.6f * Time.fixedDeltaTime) input.isJumpPressed = true;
        if (distance < tooClose && CanDash(state) && Random.value < config.dashInChance * 3f * Time.fixedDeltaTime) input.isDashPressed = true;
        if (Time.time < nextAttack || !CanSee(state.position, toTarget)) return;

        nextAttack = Time.time + config.shotPause.GetRandom();
        input.isTriggerPressed = true;
    }

    private void Reload(PlayerMoveState state, ref PlayerInputState input)
    {
        if (!weapon.IsGun() || !state.weapon.isLoaded || state.weapon.isChambered || state.weapon.isReloading) return;
        input.isReloadPressed = state.inventory.Count(weapon.GetHeldKind()) > 0;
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

        if (state.IsOnLedge())
        {
            input.move = state.ledgeSide;
            input.climb = 1f;
            return;
        }

        if (Time.time < jumpUntil)
        {
            input.move = jumpWay;
            input.isJumpHeld = true;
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

        const float closeEnough = 9f;
        if (Mathf.Abs(left) < 45f) input.isSprintHeld = false; // Or he runs past it
        if (Mathf.Abs(left) > closeEnough || !state.IsGrounded()) return;

        jumpUntil = Time.time + 0.75f;
        jumpWay = link.side;
        input.move = link.side;
        input.isJumpPressed = true;
        input.isJumpHeld = true;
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
        input.isJumpPressed = true;
    }
    #endregion
}
