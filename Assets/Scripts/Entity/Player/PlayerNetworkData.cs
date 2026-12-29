using Unity.Netcode;
using UnityEngine;

// What a player pressed in one tick. This is all a client ever tells the server
public struct PlayerInputState : INetworkSerializable
{
    public int tick;
    public float move;
    public bool isJumpPressed;
    public bool isJumpHeld;
    public Vector2 aim;

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref tick);
        serializer.SerializeValue(ref move);
        serializer.SerializeValue(ref isJumpPressed);
        serializer.SerializeValue(ref isJumpHeld);
        serializer.SerializeValue(ref aim);
    }
}

// Everything the next movement tick depends on, so a tick can be replayed from it with the same result
public struct PlayerMoveState : INetworkSerializable
{
    public Vector2 position;
    public Vector2 velocity;
    public Vector2 aim;
    public PlayerState playerState;
    public float coyoteTimer;
    public float jumpBufferTimer;
    public float wallJumpLockTimer;

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref position);
        serializer.SerializeValue(ref velocity);
        serializer.SerializeValue(ref aim);
        serializer.SerializeValue(ref playerState);
        serializer.SerializeValue(ref coyoteTimer);
        serializer.SerializeValue(ref jumpBufferTimer);
        serializer.SerializeValue(ref wallJumpLockTimer);
    }
}
