using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

// One pixel of a piece: its number on the body's canvases, and how torn it is
public struct PiecePixel
{
    public ushort number;
    public byte damage;
}

// Every bone at one moment, small enough to send many times a second
public struct RagdollState : INetworkSerializable
{
    public Vector2 center;
    public BoneState[] bones;

    private const float PositionSteps = 512f; // Per unit

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref center);
        bones ??= new BoneState[RagdollBones.Data.Length];

        for (int i = 0; i < bones.Length; i++)
        {
            short x = (short)Mathf.RoundToInt(bones[i].position.x * PositionSteps);
            short y = (short)Mathf.RoundToInt(bones[i].position.y * PositionSteps);
            short angle = (short)Mathf.RoundToInt(Mathf.DeltaAngle(0f, bones[i].angle) * 100f);
            serializer.SerializeValue(ref x);
            serializer.SerializeValue(ref y);
            serializer.SerializeValue(ref angle);
            bones[i] = new BoneState { position = new Vector2(x, y) / PositionSteps, angle = angle / 100f };
        }
    }
}

/// <summary>
/// Anything that came off a body, or the whole body of someone who died. It keeps its pixels and wounds, goes limp at every joint it still
/// has, and can be shot apart further. The server moves it.
/// </summary>
public class SeveredPiece : NetworkBehaviour
{
    [Header("References")]
    [SerializeField] private GoreConfig config;
    [SerializeField] private PlayerLookConfig look;
    [SerializeField] private PixelBody pixelBody;

    public static readonly List<SeveredPiece> All = new(); // Oldest first

    private const int TicksPerState = 2;

    private PiecePixel[] pixels;
    private readonly PixelPose startPose = new(); // How it was bent when it came off
    private readonly PixelPose pose = new(); // How it lies now
    private readonly Vector2[] starts = new Vector2[RagdollBones.Data.Length];
    private int lookIndex;
    private bool isReady;

    private RagdollBones ragdoll; // Server only
    private PhysicsMaterial2D material;
    private RagdollState state;
    private RagdollState shown;
    private int ticksUntilState;
    private bool hasSentRest;
    private bool isResting;
    private int moveCount; // Goes up each time it stops or starts moving
    private bool isStill; // Nothing to do until it moves again

    public PixelBody GetPixelBody() { return pixelBody; }
    public bool IsResting() { return ragdoll != null && ragdoll.IsResting; }

    /// <summary>
    /// Server only. The pose is in the body's own space, around the middle of the body it came off.
    /// </summary>
    public static void Spawn(SeveredPiece prefab, PiecePixel[] pixels, PixelPose pose, int lookIndex, Vector2 bodyCenter, Vector2 velocity, FloatRange spin)
    {
        SeveredPiece piece = Instantiate(prefab, bodyCenter, Quaternion.identity);
        piece.pixels = pixels;
        piece.startPose.CopyFrom(pose);
        piece.lookIndex = lookIndex;
        piece.FindStarts();
        piece.state = new RagdollState { center = bodyCenter, bones = new BoneState[RagdollBones.Data.Length] };
        for (int i = 0; i < piece.starts.Length; i++) piece.state.bones[i].position = piece.starts[i];

        piece.NetworkObject.Spawn(true);
        piece.ragdoll.Throw(velocity, spin);
        if (All.Count > piece.config.maxPieces) All[0].NetworkObject.Despawn();
    }

    private void FindStarts()
    {
        for (int i = 0; i < starts.Length; i++) starts[i] = PixelBody.GetMiddle(pixels, startPose, RagdollBones.GetMask(RagdollBones.Data[i]));
    }

    protected override void OnSynchronize<T>(ref BufferSerializer<T> serializer)
    {
        if (serializer.IsWriter && isReady) pixels = pixelBody.ReadPixels();

        int count = serializer.IsWriter ? pixels.Length : 0;
        serializer.SerializeValue(ref count);
        if (serializer.IsReader) pixels = new PiecePixel[count];

        for (int i = 0; i < count; i++)
        {
            serializer.SerializeValue(ref pixels[i].number);
            serializer.SerializeValue(ref pixels[i].damage);
        }

        for (int i = 0; i < startPose.segments.Length; i++) serializer.SerializeValue(ref startPose.segments[i]);
        for (int i = 0; i < starts.Length; i++) serializer.SerializeValue(ref starts[i]);
        serializer.SerializeValue(ref startPose.facing);
        serializer.SerializeValue(ref lookIndex);
        serializer.SerializeValue(ref isResting);
        serializer.SerializeValue(ref moveCount);
        state.NetworkSerialize(serializer);
    }

    public override void OnNetworkSpawn()
    {
        pixelBody.Initialize(look, look.GetJumpsuit(lookIndex));
        pixelBody.KeepOnly(pixels, config);

        shown = new RagdollState { center = state.center, bones = (BoneState[])state.bones.Clone() };
        ShowState();

        if (IsServer)
        {
            material = new PhysicsMaterial2D { bounciness = config.pieceBounciness, friction = config.pieceFriction };
            ragdoll = new RagdollBones(gameObject.layer, pixelBody, startPose, starts, state.center, config, material);
        }

        isReady = true;
        All.Add(this);
    }

    public override void OnNetworkDespawn() { All.Remove(this); }

    public override void OnDestroy()
    {
        All.Remove(this); // Leaving play mode doesn't always despawn first
        if (ragdoll != null) ragdoll.Remove();
        Destroy(material);
        base.OnDestroy();
    }

    #region MOVING
    void FixedUpdate()
    {
        if (!IsSpawned || !IsServer) return;
        if (ragdoll.IsResting && hasSentRest) return;

        ragdoll.UpdateRest(Time.fixedDeltaTime, config);
        ReadRagdoll();

        if (ragdoll.IsResting)
        {
            hasSentRest = true;
            moveCount++;
            SetResting(true);
            SendRestRpc(state, moveCount);
            return;
        }

        ticksUntilState--;
        if (ticksUntilState > 0) return;

        ticksUntilState = TicksPerState;
        SendStateRpc(state, moveCount);
    }

    void Update()
    {
        if (!IsSpawned || isStill) return;

        float blend = IsServer ? 1f : 1f - Mathf.Exp(-config.pieceSmoothing * Time.deltaTime);
        shown.center = Vector2.Lerp(shown.center, state.center, blend);
        for (int i = 0; i < shown.bones.Length; i++)
        {
            shown.bones[i].position = Vector2.Lerp(shown.bones[i].position, state.bones[i].position, blend);
            shown.bones[i].angle = Mathf.LerpAngle(shown.bones[i].angle, state.bones[i].angle, blend);
        }

        ShowState();
        if (!isResting || !HasArrived()) return;

        shown.center = state.center;
        state.bones.CopyTo(shown.bones, 0);
        ShowState();
        pixelBody.MarkCover();
        isStill = true;
    }

    private bool HasArrived()
    {
        const float close = 0.002f;
        if ((shown.center - state.center).magnitude > close) return false;

        for (int i = 0; i < shown.bones.Length; i++)
        {
            if ((shown.bones[i].position - state.bones[i].position).magnitude > close) return false;
            if (Mathf.Abs(Mathf.DeltaAngle(shown.bones[i].angle, state.bones[i].angle)) > 0.2f) return false;
        }

        return true;
    }

    private void SetResting(bool newIsResting)
    {
        isResting = newIsResting;
        isStill = false;
    }

    // The middle follows the torso, or whatever is left that comes first
    private void ReadRagdoll()
    {
        bool hasCenter = false;
        for (int i = 0; i < state.bones.Length; i++)
        {
            if (!ragdoll.TryGetWorld(i, out Vector2 position, out float angle)) continue;

            if (!hasCenter) state.center = position;
            hasCenter = true;
            state.bones[i] = new BoneState { position = position - state.center, angle = angle };
        }
    }

    [Rpc(SendTo.NotServer, Delivery = RpcDelivery.Unreliable)]
    private void SendStateRpc(RagdollState newState, int newMove)
    {
        if (newMove < moveCount) return; // Sent before it came to rest, but arrived after

        moveCount = newMove;
        state = newState;
        if (isResting) SetResting(false);
    }

    [Rpc(SendTo.NotServer)]
    private void SendRestRpc(RagdollState newState, int newMove)
    {
        moveCount = newMove;
        state = newState;
        SetResting(true);
    }

    private void ShowState()
    {
        transform.position = shown.center;

        for (int i = 0; i < shown.bones.Length; i++)
        {
            foreach (BodySegment segment in RagdollBones.Data[i].segments)
            {
                pose.MoveSegment(startPose, segment, starts[i], shown.bones[i].position, shown.bones[i].angle);
            }
        }

        pose.facing = startPose.facing;
        pixelBody.ShowPose(pose);
    }
    #endregion

    #region HITS
    public bool TryHitPixel(Vector2 start, Vector2 direction, float maxDistance, int thickness, out float distance, out BodySegment segment, out Vector2Int cell)
    {
        return pixelBody.TryHitPixel(pose, start - (Vector2)transform.position, direction, maxDistance, thickness, out distance, out segment, out cell);
    }

    public void Hit(BodySegment segment, Vector2Int cell, Vector2 point, Vector2 direction, AttackData attack)
    {
        if (!IsServer) return;

        WoundData wound = WoundData.Create(pixelBody, pose, segment, cell, direction, attack);
        List<PiecePixel[]> loose = pixelBody.WoundAndSplit(wound, config);
        SendWoundRpc(wound);

        Vector2 moving = ragdoll.GetVelocity(segment);
        foreach (PiecePixel[] piece in loose)
        {
            Spawn(config.piecePrefab, piece, pose, lookIndex, transform.position, moving + direction * attack.pieceThrow.GetRandom(), config.pieceSpin);
        }

        if (pixelBody.ReadPixels().Length == 0)
        {
            NetworkObject.Despawn();
            return;
        }

        ragdoll.UpdateShapes(pixelBody);
        ragdoll.Push(segment, point, direction * attack.pieceThrow.GetRandom());
        hasSentRest = false;
        moveCount++;
        SetResting(false);
    }

    [Rpc(SendTo.NotServer)]
    private void SendWoundRpc(WoundData wound) { pixelBody.WoundAndSplit(wound, config); }
    #endregion
}
