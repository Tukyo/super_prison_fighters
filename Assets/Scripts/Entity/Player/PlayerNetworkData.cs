using Unity.Netcode;
using UnityEngine;

// What a player pressed in one tick. This is all a client ever tells the server
public struct PlayerInputState : INetworkSerializable
{
    public int tick;
    public float move;
    public float climb; // Up or down, only used on a ledge
    public bool isJumpPressed;
    public bool isJumpHeld;
    public bool isCrouchHeld;
    public bool isSprintHeld;
    public bool isDashPressed;
    public bool isTriggerPressed;
    public bool isTriggerHeld;
    public bool isReloadPressed;
    public bool isKickPressed;
    public bool isKickHeld;
    public bool isPickUpPressed;
    public bool isThrowPressed;
    public bool isToolPressed;
    public bool isToolHeld;
    public bool isAbilityPressed; // What a card lets him do
    public Vector2 aim;
    public float aimDistance; // Units from his shoulder to what he points at
    public float viewedTick; // The server tick this player was seeing everyone else at

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref tick);
        serializer.SerializeValue(ref move);
        serializer.SerializeValue(ref climb);
        serializer.SerializeValue(ref isJumpPressed);
        serializer.SerializeValue(ref isJumpHeld);
        serializer.SerializeValue(ref isCrouchHeld);
        serializer.SerializeValue(ref isSprintHeld);
        serializer.SerializeValue(ref isDashPressed);
        serializer.SerializeValue(ref isTriggerPressed);
        serializer.SerializeValue(ref isTriggerHeld);
        serializer.SerializeValue(ref isReloadPressed);
        serializer.SerializeValue(ref isKickPressed);
        serializer.SerializeValue(ref isKickHeld);
        serializer.SerializeValue(ref isPickUpPressed);
        serializer.SerializeValue(ref isThrowPressed);
        serializer.SerializeValue(ref isToolPressed);
        serializer.SerializeValue(ref isToolHeld);
        serializer.SerializeValue(ref isAbilityPressed);
        serializer.SerializeValue(ref aim);
        serializer.SerializeValue(ref aimDistance);
        serializer.SerializeValue(ref viewedTick);
    }
}

// Everything the next movement tick depends on, so a tick can be replayed from it with the same result
public struct PlayerMoveState : INetworkSerializable
{
    public Vector2 position;
    public Vector2 velocity;
    public Vector2 aim;
    public float aimDistance;
    public PlayerState playerState;
    public bool isCrouched; // The small body, for crouching and sliding
    public BodyLoss losses;
    public float runPhase; // Where the legs are in their cycle, so every machine draws the body where the server hits it
    public float coyoteTimer;
    public float jumpBufferTimer;
    public float wallJumpLockTimer;
    public float ledgeCooldownTimer; // Can't grab again right after letting go
    public bool hasJumped; // In the air from a jump, not from walking off or dropping
    public float wallSpeed; // What running into a wall just cost him, for a kick to give back
    public float wallSpeedTimer;
    public float push; // Sideways speed from being hit, on top of his own

    // Only while on a ledge
    public Vector2 ledge; // Its top corner
    public int ledgeSide; // -1 when the ledge is to the left, 1 to the right
    public float hangTime;
    public bool hasLetGo; // Stopped pushing toward the ledge since grabbing it, so a new press climbs at once
    public float climbProgress; // 0 to 1
    public Vector2 climbStart;
    public WeaponState weapon;
    public MeleeState melee;
    public FlinchState flinch;
    public InventoryState inventory;
    public ToolState tool; // What he's about to throw
    public float exertion; // 0 rested, 1 spent
    public float freezeTimer; // Stopped for a blink by a big hit
    public float launchTimer; // Flying from one, and barely steering
    public float dashTimer; // Seconds left of a dash. Nothing can hit him, and he can't attack
    public float dashCooldownTimer;
    public float dashBufferTimer;
    public float dashExitSpeed; // What he has left after it. Its sign is the side he dashes to
    public Vector2 dashWay; // Straight to that side, but for the Free Dash synergy
    public byte dashCount; // Since the last time he had to wait
    public byte airJumpCount; // Since he last stood on something
    public float leaveTimer; // Disappearing after a round, counting up. He stays gone until he arrives again
    public float arriveTimer; // Appearing at the start of a round, and can't do anything yet
    public byte skating; // 0 to SkatingSteps, by how soaked the ground was
    public byte adrenaline; // 0 to AdrenalineSteps, by how much blood he has lost. The server's, so a client runs just as fast
    public bool isSpent; // Can't sprint until he has caught some of his breath

    public const int AdrenalineSteps = 10;
    public const int SkatingSteps = 4;

    public readonly bool HasLost(BodyLoss part) { return (losses & part) == part; }
    public readonly bool HasNoLegs() { return HasLost(BodyLoss.Front_Leg | BodyLoss.Back_Leg); }
    public readonly bool HasBothLegs() { return (losses & (BodyLoss.Front_Leg | BodyLoss.Back_Leg)) == 0; }
    public readonly int CountHands() { return (HasLost(BodyLoss.Front_Hand) ? 0 : 1) + (HasLost(BodyLoss.Back_Hand) ? 0 : 1); }

    public readonly bool HasLimb(MeleeLimb limb, bool isFront)
    {
        if (limb == MeleeLimb.Hands) return !HasLost(isFront ? BodyLoss.Front_Hand : BodyLoss.Back_Hand);
        return !HasLost(isFront ? BodyLoss.Front_Leg : BodyLoss.Back_Leg);
    }

    public readonly int CountLimbs(MeleeLimb limb) { return (HasLimb(limb, true) ? 1 : 0) + (HasLimb(limb, false) ? 1 : 0); }

    public readonly bool IsLeaving() { return leaveTimer > 0f; }
    public readonly bool IsDashing() { return dashTimer > 0f; }
    public readonly bool IsOnLedge() { return playerState == PlayerState.Hanging || playerState == PlayerState.Climbing; }

    public readonly bool IsGrounded()
    {
        return playerState == PlayerState.Idle || playerState == PlayerState.Jogging || playerState == PlayerState.Sprinting
            || playerState == PlayerState.Crouching || playerState == PlayerState.Sliding;
    }

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref position);
        serializer.SerializeValue(ref velocity);
        serializer.SerializeValue(ref aim);
        serializer.SerializeValue(ref aimDistance);
        serializer.SerializeValue(ref playerState);
        serializer.SerializeValue(ref isCrouched);
        serializer.SerializeValue(ref losses);
        serializer.SerializeValue(ref runPhase);
        serializer.SerializeValue(ref coyoteTimer);
        serializer.SerializeValue(ref jumpBufferTimer);
        serializer.SerializeValue(ref wallJumpLockTimer);
        serializer.SerializeValue(ref ledgeCooldownTimer);
        serializer.SerializeValue(ref hasJumped);
        serializer.SerializeValue(ref wallSpeed);
        serializer.SerializeValue(ref wallSpeedTimer);
        serializer.SerializeValue(ref push);
        if (IsOnLedge())
        {
            serializer.SerializeValue(ref ledge);
            serializer.SerializeValue(ref ledgeSide);
            serializer.SerializeValue(ref hangTime);
            serializer.SerializeValue(ref hasLetGo);
            serializer.SerializeValue(ref climbProgress);
            serializer.SerializeValue(ref climbStart);
        }

        weapon.NetworkSerialize(serializer);
        melee.NetworkSerialize(serializer);
        flinch.NetworkSerialize(serializer);
        inventory.NetworkSerialize(serializer);
        tool.NetworkSerialize(serializer);
        serializer.SerializeValue(ref exertion);
        serializer.SerializeValue(ref isSpent);
        serializer.SerializeValue(ref adrenaline);
        serializer.SerializeValue(ref skating);
        serializer.SerializeValue(ref freezeTimer);
        serializer.SerializeValue(ref launchTimer);
        serializer.SerializeValue(ref arriveTimer);
        serializer.SerializeValue(ref leaveTimer);
        serializer.SerializeValue(ref dashTimer);
        serializer.SerializeValue(ref dashCooldownTimer);
        serializer.SerializeValue(ref dashBufferTimer);
        serializer.SerializeValue(ref dashCount);
        serializer.SerializeValue(ref airJumpCount);
        if (!IsDashing()) return;

        serializer.SerializeValue(ref dashExitSpeed);
        serializer.SerializeValue(ref dashWay);
    }
}

public struct WeaponState : INetworkSerializable
{
    public WeaponID id;
    public byte changeCount; // Goes up each time he gets or loses one
    public bool isClaimed; // Someone had it before. The first one gives it his paint, and it keeps that
    public uint paint; // See WeaponPaint
    public float fireTimer;
    public float burstTimer;
    public int burstShotsLeft;
    public byte spin; // Ticks its barrels have been speeding up
    public byte drink; // Ticks an empty launcher has been drinking his blood
    public bool isTriggerPending; // Kept until the shot goes off, so a press just before the weapon is ready still counts
    public int shotCount; // Also seeds each shot's spread, so every machine draws the same one
    public bool isLoaded; // Got its first bullets
    public bool isChambered; // The next shot is ready
    public bool hasMagazine;
    public byte bullets; // In the magazine
    public bool isReloading;
    public float reloadTimer; // Seconds left
    public bool isBloodShot; // The last one was his own blood
    public byte emptyCount; // Goes up each time the trigger is pulled for nothing

    public readonly bool HasBullets() { return !isLoaded || isChambered || (hasMagazine && bullets > 0); }

    // Nothing in his hands, or something else. What everyone counts along with carries on
    public readonly WeaponState ChangeTo(WeaponState next)
    {
        next.shotCount = shotCount;
        next.emptyCount = emptyCount;
        next.changeCount = (byte)(changeCount + 1);
        return next;
    }

    public readonly bool IsSameWeapon(WeaponState other) { return id == other.id && changeCount == other.changeCount; }

    public readonly bool HasSameAmmo(WeaponState other)
    {
        return isChambered == other.isChambered && hasMagazine == other.hasMagazine && bullets == other.bullets && isReloading == other.isReloading;
    }

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref id);
        serializer.SerializeValue(ref changeCount);
        serializer.SerializeValue(ref isClaimed);
        serializer.SerializeValue(ref paint);
        serializer.SerializeValue(ref fireTimer);
        serializer.SerializeValue(ref burstTimer);
        serializer.SerializeValue(ref burstShotsLeft);
        serializer.SerializeValue(ref spin);
        serializer.SerializeValue(ref drink);
        serializer.SerializeValue(ref isTriggerPending);
        serializer.SerializeValue(ref shotCount);
        serializer.SerializeValue(ref isLoaded);
        serializer.SerializeValue(ref isChambered);
        serializer.SerializeValue(ref hasMagazine);
        serializer.SerializeValue(ref bullets);
        serializer.SerializeValue(ref isReloading);
        serializer.SerializeValue(ref reloadTimer);
        serializer.SerializeValue(ref emptyCount);
        serializer.SerializeValue(ref isBloodShot);
    }
}

public enum ToolPhase : byte
{
    None,
    Pulling, // The pin is still in
    Holding,
    Throwing, // Let go of the button, but it's still in his hand
    Recovering
}

public struct ToolState : INetworkSerializable
{
    public ToolPhase phase;
    public WeaponID id;
    public bool isInBackHand; // Because he lost the other one
    public byte paint;
    public float time; // Seconds since this phase began
    public float fuse; // Seconds left

    public readonly bool HasPinOut() { return phase == ToolPhase.Holding || phase == ToolPhase.Throwing; }

    public void Enter(ToolPhase next)
    {
        phase = next;
        time = 0f;
    }

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref phase);
        if (phase == ToolPhase.None) return;

        serializer.SerializeValue(ref id);
        serializer.SerializeValue(ref isInBackHand);
        serializer.SerializeValue(ref paint);
        serializer.SerializeValue(ref time);
        serializer.SerializeValue(ref fuse);
    }
}

public enum MeleeMove : byte
{
    None,
    Punch, // Or a swing with what he holds
    Kick,
    Throw
}

public struct MeleeState : INetworkSerializable
{
    public MeleeMove move; // The last one, also when it's over
    public float time; // Seconds since it started
    public byte count; // Goes up with each one
    public bool isBackLimb;
    public bool isBackNext;
    public MeleeMove nextMove; // The newest press, kept for a moment in case he's almost ready
    public float nextMoveTimer;
    public bool hasKickedOff; // This kick already turned him around on a wall
    public bool hasHit; // Someone, with a sprint attack
    public bool isSprintStopped; // He let go of a sprint attack too soon, and can't sprint until this swing is over

    // Sprint attacks
    public bool isSprintAttack;
    public bool isCharging; // Holding it, still running
    public bool isLocked; // Let go: he can't do anything else until it's over
    public bool isRight; // Where he goes
    public float charge; // 0 to 1
    public float hitTime; // When it hit someone

    public void Stop()
    {
        move = MeleeMove.None;
        nextMove = MeleeMove.None;
        isSprintStopped = false;
        isSprintAttack = false;
        isCharging = false;
        isLocked = false;
    }

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref move);
        serializer.SerializeValue(ref time);
        serializer.SerializeValue(ref count);
        serializer.SerializeValue(ref isBackLimb);
        serializer.SerializeValue(ref isBackNext);
        serializer.SerializeValue(ref nextMove);
        serializer.SerializeValue(ref nextMoveTimer);
        serializer.SerializeValue(ref hasKickedOff);
        serializer.SerializeValue(ref hasHit);
        serializer.SerializeValue(ref isSprintStopped);
        serializer.SerializeValue(ref isSprintAttack);
        if (!isSprintAttack) return;

        serializer.SerializeValue(ref isCharging);
        serializer.SerializeValue(ref isLocked);
        serializer.SerializeValue(ref isRight);
        serializer.SerializeValue(ref charge);
        serializer.SerializeValue(ref hitTime);
    }
}

// How getting hit looks. It never holds him back
public struct FlinchState : INetworkSerializable
{
    public float timer; // Seconds left
    public byte count; // Goes up with each hit
    public bool isFoldedOver;
    public bool isPushedRight;

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref timer);
        serializer.SerializeValue(ref count);
        serializer.SerializeValue(ref isFoldedOver);
        serializer.SerializeValue(ref isPushedRight);
    }
}

// A punch or kick that landed, for everyone who has yet to see it
public struct HitData : INetworkSerializable
{
    public int tick;
    public SoundID sound;
    public Vector2 place;

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref tick);
        serializer.SerializeValue(ref sound);
        serializer.SerializeValue(ref place);
    }
}

public struct ShotData : INetworkSerializable
{
    public int tick;
    public WeaponID weapon;
    public Vector2 position; // The shoulder it was fired from
    public Vector2 aim;
    public int shotNumber;
    public bool isBlood;

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref tick);
        serializer.SerializeValue(ref weapon);
        serializer.SerializeValue(ref position);
        serializer.SerializeValue(ref aim);
        serializer.SerializeValue(ref shotNumber);
        serializer.SerializeValue(ref isBlood);
    }
}
