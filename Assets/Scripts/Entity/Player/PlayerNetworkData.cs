using Unity.Netcode;
using UnityEngine;

// What a player pressed in one tick. This is all a client ever tells the server
public struct PlayerInputState : INetworkSerializable
{
    public int tick;
    public float move;
    public bool isJumpPressed;
    public bool isJumpHeld;
    public bool isCrouchHeld;
    public bool isTriggerPressed;
    public bool isTriggerHeld;
    public Vector2 aim;
    public float viewedTick; // The server tick this player was seeing everyone else at

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref tick);
        serializer.SerializeValue(ref move);
        serializer.SerializeValue(ref isJumpPressed);
        serializer.SerializeValue(ref isJumpHeld);
        serializer.SerializeValue(ref isCrouchHeld);
        serializer.SerializeValue(ref isTriggerPressed);
        serializer.SerializeValue(ref isTriggerHeld);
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
    public float coyoteTimer;
    public float jumpBufferTimer;
    public float wallJumpLockTimer;
    public WeaponState weapon;

    public readonly bool IsGrounded()
    {
        return playerState == PlayerState.Idle || playerState == PlayerState.Running
            || playerState == PlayerState.Crouching || playerState == PlayerState.Sliding;
    }

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref position);
        serializer.SerializeValue(ref velocity);
        serializer.SerializeValue(ref aim);
        serializer.SerializeValue(ref playerState);
        serializer.SerializeValue(ref isCrouched);
        serializer.SerializeValue(ref coyoteTimer);
        serializer.SerializeValue(ref jumpBufferTimer);
        serializer.SerializeValue(ref wallJumpLockTimer);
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

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref fireTimer);
        serializer.SerializeValue(ref burstTimer);
        serializer.SerializeValue(ref burstShotsLeft);
        serializer.SerializeValue(ref isTriggerPending);
        serializer.SerializeValue(ref shotCount);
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
