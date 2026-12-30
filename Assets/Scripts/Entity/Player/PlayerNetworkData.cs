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
    public bool isTriggerPressed;
    public bool isTriggerHeld;
    public bool isReloadPressed;
    public Vector2 aim;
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
        serializer.SerializeValue(ref isTriggerPressed);
        serializer.SerializeValue(ref isTriggerHeld);
        serializer.SerializeValue(ref isReloadPressed);
        serializer.SerializeValue(ref aim);
        serializer.SerializeValue(ref viewedTick);
    }
}

// Everything the next movement tick depends on, so a tick can be replayed from it with the same result
public struct PlayerMoveState : INetworkSerializable
{
    public Vector2 position;
    public Vector2 velocity;
    public Vector2 aim;
    public PlayerState playerState;
    public bool isCrouched; // The small body, for crouching and sliding
    public BodyLoss losses;
    public float runPhase; // Where the legs are in their cycle, so every machine draws the body where the server hits it
    public float coyoteTimer;
    public float jumpBufferTimer;
    public float wallJumpLockTimer;
    public float ledgeCooldownTimer; // Can't grab again right after letting go
    public bool hasJumped; // In the air from a jump, not from walking off or dropping

    // Only while on a ledge
    public Vector2 ledge; // Its top corner
    public int ledgeSide; // -1 when the ledge is to the left, 1 to the right
    public float hangTime;
    public bool hasLetGo; // Stopped pushing toward the ledge since grabbing it, so a new press climbs at once
    public float climbProgress; // 0 to 1
    public Vector2 climbStart;
    public WeaponState weapon;

    public readonly bool HasLost(BodyLoss part) { return (losses & part) == part; }
    public readonly bool HasNoLegs() { return HasLost(BodyLoss.Front_Leg | BodyLoss.Back_Leg); }
    public readonly bool HasBothLegs() { return (losses & (BodyLoss.Front_Leg | BodyLoss.Back_Leg)) == 0; }
    public readonly int CountHands() { return (HasLost(BodyLoss.Front_Hand) ? 0 : 1) + (HasLost(BodyLoss.Back_Hand) ? 0 : 1); }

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
        serializer.SerializeValue(ref playerState);
        serializer.SerializeValue(ref isCrouched);
        serializer.SerializeValue(ref losses);
        serializer.SerializeValue(ref runPhase);
        serializer.SerializeValue(ref coyoteTimer);
        serializer.SerializeValue(ref jumpBufferTimer);
        serializer.SerializeValue(ref wallJumpLockTimer);
        serializer.SerializeValue(ref ledgeCooldownTimer);
        serializer.SerializeValue(ref hasJumped);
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
    }
}

public struct WeaponState : INetworkSerializable
{
    public float fireTimer;
    public float burstTimer;
    public int burstShotsLeft;
    public bool isTriggerPending; // Kept until the shot goes off, so a press just before the weapon is ready still counts
    public int shotCount; // Also seeds each shot's spread, so every machine draws the same one
    public bool isLoaded; // Got its first bullets
    public bool isChambered; // The next shot is ready
    public bool hasMagazine;
    public byte bullets; // In the magazine
    public bool isReloading;
    public float reloadTimer; // Seconds left
    public byte emptyCount; // Goes up each time the trigger is pulled for nothing

    public readonly bool HasSameAmmo(WeaponState other)
    {
        return isChambered == other.isChambered && hasMagazine == other.hasMagazine && bullets == other.bullets && isReloading == other.isReloading;
    }

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref fireTimer);
        serializer.SerializeValue(ref burstTimer);
        serializer.SerializeValue(ref burstShotsLeft);
        serializer.SerializeValue(ref isTriggerPending);
        serializer.SerializeValue(ref shotCount);
        serializer.SerializeValue(ref isLoaded);
        serializer.SerializeValue(ref isChambered);
        serializer.SerializeValue(ref hasMagazine);
        serializer.SerializeValue(ref bullets);
        serializer.SerializeValue(ref isReloading);
        serializer.SerializeValue(ref reloadTimer);
        serializer.SerializeValue(ref emptyCount);
    }
}

public struct ShotData : INetworkSerializable
{
    public int tick;
    public Vector2 position; // The shoulder it was fired from
    public Vector2 aim;
    public int shotNumber;

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref tick);
        serializer.SerializeValue(ref position);
        serializer.SerializeValue(ref aim);
        serializer.SerializeValue(ref shotNumber);
    }
}
