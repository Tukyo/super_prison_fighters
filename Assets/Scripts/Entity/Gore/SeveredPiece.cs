using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

// One pixel of a piece: its number on the body's canvases, and how torn it is
public struct PiecePixel
{
    public ushort number;
    public byte damage;
    public ushort blood; // On it, not in it
    public byte scab; // See PixelBody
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
    [SerializeField] private CardConfig cardConfig;
    [SerializeField] private PlayerLookConfig look;
    [SerializeField] private PixelBody pixelBody;
    [SerializeField] private BodyFallSound fallSound;

    public static readonly List<SeveredPiece> All = new(); // Oldest first

    private const int TicksPerState = 2;
    private static readonly List<Vector2Int> meltedPlaces = new();

    private PiecePixel[] pixels;
    private readonly PixelPose startPose = new(); // How it was bent when it came off
    private readonly PixelPose pose = new(); // How it lies now
    private readonly Vector2[] starts = new Vector2[RagdollBones.Data.Length];
    private PrisonerLook prisoner;
    private bool hasLostHeadgear;
    private bool isReady;
    private bool hasMetalBones;
    private bool isBody; // Has the torso, so it falls like a body

    private BodyBlood blood; // Server only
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
    public static SeveredPiece Spawn(SeveredPiece prefab, PiecePixel[] pixels, BodyBlood blood, PixelPose pose, PrisonerLook prisoner, bool hasLostHeadgear, Vector2 bodyCenter, Vector2 velocity, FloatRange spin, bool isMetal)
    {
        SeveredPiece piece = Instantiate(prefab, bodyCenter, Quaternion.identity);
        piece.pixels = pixels;
        piece.hasMetalBones = isMetal;
        piece.blood = blood;
        piece.startPose.CopyFrom(pose);
        piece.prisoner = prisoner;
        piece.hasLostHeadgear = hasLostHeadgear;
        piece.FindStarts();
        piece.state = new RagdollState { center = bodyCenter, bones = new BoneState[RagdollBones.Data.Length] };
        for (int i = 0; i < piece.starts.Length; i++) piece.state.bones[i].position = piece.starts[i];

        piece.NetworkObject.Spawn(true);
        piece.ragdoll.Throw(velocity, spin);
        return piece;
    }

    // Server only. A bullet takes it along, and pins it to the wall
    public void Skewer(BodySegment segment, Vector2 way, SkewerSettings settings) { ragdoll.Skewer(segment, way, settings); }

    // Server only. For a whole body, the way the shot went
    public void Topple(float way) { ragdoll.Topple(way * config.toppleSpeed, config.stiffTime); }

    private void FindStarts()
    {
        for (int i = 0; i < starts.Length; i++) starts[i] = PixelBody.GetMiddle(pixels, startPose, RagdollBones.GetMask(RagdollBones.Data[i]));
    }

    protected override void OnSynchronize<T>(ref BufferSerializer<T> serializer)
    {
        if (serializer.IsWriter && isReady) pixels = pixelBody.ReadPixels();
        if (serializer.IsWriter && isReady) hasLostHeadgear = pixelBody.IsHeadgearOff();

        int count = serializer.IsWriter ? pixels.Length : 0;
        serializer.SerializeValue(ref count);
        if (serializer.IsReader) pixels = new PiecePixel[count];

        for (int i = 0; i < count; i++)
        {
            serializer.SerializeValue(ref pixels[i].number);
            serializer.SerializeValue(ref pixels[i].damage);
            serializer.SerializeValue(ref pixels[i].blood);
            serializer.SerializeValue(ref pixels[i].scab);
        }

        for (int i = 0; i < startPose.segments.Length; i++) serializer.SerializeValue(ref startPose.segments[i]);
        for (int i = 0; i < starts.Length; i++) serializer.SerializeValue(ref starts[i]);
        serializer.SerializeValue(ref startPose.facing);
        prisoner.NetworkSerialize(serializer);
        serializer.SerializeValue(ref hasLostHeadgear);
        serializer.SerializeValue(ref hasMetalBones);
        serializer.SerializeValue(ref isResting);
        serializer.SerializeValue(ref moveCount);
        state.NetworkSerialize(serializer);
    }

    public override void OnNetworkSpawn()
    {
        pixelBody.Initialize(look);
        pixelBody.Dress(prisoner);
        pixelBody.SetMetalBones(hasMetalBones, cardConfig.adamantium.bones);
        pixelBody.KeepOnly(pixels, hasLostHeadgear, config);

        shown = new RagdollState { center = state.center, bones = (BoneState[])state.bones.Clone() };
        ShowState();

        if (IsServer)
        {
            material = new PhysicsMaterial2D { bounciness = config.pieceBounciness, friction = config.pieceFriction };
            ragdoll = new RagdollBones(gameObject.layer, pixelBody, startPose, starts, state.center, config, material);
        }

        isBody = pixelBody.CountShownIn(1 << (int)BodySegment.Torso) > 0;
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
        if (blood.IsBleeding()) blood.Run(pose, transform.position, Vector2.zero, false, Time.fixedDeltaTime);
        if (ragdoll.IsResting && hasSentRest) return;

        ragdoll.FlySkewered(config.pieceLayersToHit);
        ragdoll.HoldStraight(Time.fixedDeltaTime, config);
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
        if (isBody) fallSound.UpdateFall(shown.center);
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
    public bool TryGraze(Vector2 start, Vector2 direction, float maxDistance, int thickness, out BodySegment segment, out Vector2Int cell)
    {
        return pixelBody.TryGraze(pose, start - (Vector2)transform.position, direction, maxDistance, thickness, out segment, out cell);
    }

    // Something sticking out past the body: it comes off, and nothing else happens
    public void Graze(BodySegment segment, Vector2Int cell, Vector2 direction)
    {
        if (!IsServer) return;

        WoundData wound = WoundData.CreateGraze(segment, cell);
        pixelBody.WoundAndSplit(wound, config, out TornPixels torn);
        SendWoundRpc(wound);
        MatterManager.Instance.Throw(torn.pixels, pose, transform.position, Vector2.zero, direction);
    }

    public bool TryHitPixel(Vector2 start, Vector2 direction, float maxDistance, int thickness, out float distance, out BodySegment segment, out Vector2Int cell)
    {
        return pixelBody.TryHitPixel(pose, start - (Vector2)transform.position, direction, maxDistance, thickness, out distance, out segment, out cell);
    }

    public void Hit(BodySegment segment, Vector2Int cell, Vector2 point, Vector2 direction, AttackData attack, HitForce force)
    {
        if (!IsServer) return;

        if (attack.isBlunt)
        {
            Shove(segment, point, direction * attack.pieceThrow.GetRandom());
            return;
        }

        WoundData wound = WoundData.Create(pixelBody, pose, segment, cell, direction, attack, force);
        if (TryTear(wound, point, direction, attack.pieceThrow)) Shove(segment, point, direction * attack.pieceThrow.GetRandom());
    }

    // Server only
    public void TakeBlast(BlastMap map, ExplosionData data)
    {
        BlastWounds wounds = new(pixelBody, pose, map, data);
        if (wounds.share <= 0f) return;

        for (int i = 0; i < wounds.count && wounds.TryGetHole(out WoundData wound, out Vector2 velocity); i++)
        {
            float speed = velocity.magnitude;
            if (!TryTear(wound, transform.position, velocity / speed, new FloatRange(speed * 0.6f, speed))) return;
        }

        ragdoll.Fling(wounds.push, data.spin);
        StartMoving();
    }

    // False if that was the last of it
    private bool TryTear(WoundData wound, Vector2 point, Vector2 direction, FloatRange thrownSpeed)
    {
        List<PiecePixel[]> loose = pixelBody.WoundAndSplit(wound, config, out TornPixels torn);
        SendWoundRpc(wound);

        Vector2 moving = ragdoll.GetVelocity(wound.segment);
        float bleeding = blood.GetVolume(torn);
        float soaked = blood.SoakClothes(torn, bleeding);
        MatterManager.Instance.Throw(torn.pixels, pose, transform.position, moving, direction);
        int rest = pixelBody.CountAllShown();
        blood.MoveBleeds(pixelBody);

        int undivided = rest;
        foreach (PiecePixel[] piece in loose) undivided += piece.Length;

        foreach (PiecePixel[] piece in loose)
        {
            float cutVolume = blood.GetCutVolume(piece.Length, rest);
            bleeding += cutVolume;

            BodyBlood share = blood.TakeShare(piece.Length, undivided);
            undivided -= piece.Length;
            Vector2 thrown = moving + direction * thrownSpeed.GetRandom();
            Spawn(config.piecePrefab, piece, share, pose, prisoner, pixelBody.IsHeadgearOff(), transform.position, thrown, config.pieceSpin, hasMetalBones).OpenCut(wound, direction, cutVolume);
        }

        if (rest == 0)
        {
            blood.SprayAll(point, moving + direction * thrownSpeed.GetRandom());
            NetworkObject.Despawn();
            return false;
        }

        blood.Open(pixelBody, pose, wound, direction, bleeding, soaked, transform.position, moving, false);
        ragdoll.UpdateShapes(pixelBody);
        return true;
    }

    // Server only. What's in there turns into slag, and burned edges don't bleed
    public void Melt(RectInt area)
    {
        ushort[] melted = pixelBody.FindInside(pose, area, meltedPlaces);
        if (melted.Length == 0) return;

        MatterManager.Instance.AddSlag(meltedPlaces, MeltRayManager.Instance.GetConfig().bodyShare);
        List<PiecePixel[]> loose = pixelBody.MeltAndSplit(melted, config, out TornPixels crumbs);
        SendMeltRpc(melted);
        MatterManager.Instance.Throw(crumbs.pixels, pose, transform.position, Vector2.zero, Vector2.up);
        blood.MoveBleeds(pixelBody);

        int undivided = pixelBody.CountAllShown();
        bool isGone = undivided == 0;
        foreach (PiecePixel[] piece in loose) undivided += piece.Length;
        foreach (PiecePixel[] piece in loose)
        {
            BodyBlood share = blood.TakeShare(piece.Length, undivided);
            undivided -= piece.Length;
            Spawn(config.piecePrefab, piece, share, pose, prisoner, pixelBody.IsHeadgearOff(), transform.position, Vector2.zero, config.pieceSpin, hasMetalBones);
        }

        if (isGone)
        {
            NetworkObject.Despawn();
            return;
        }

        ragdoll.UpdateShapes(pixelBody);
        if (!pixelBody.TryFindNearest(BodySegment.Torso, Vector2Int.zero, out BodySegment left, out _)) return;

        const float jolt = 1.5f; // So it notices that something is missing
        ragdoll.Push(left, transform.position, Vector2.up * jolt);
        StartMoving();
    }

    [Rpc(SendTo.NotServer)]
    private void SendMeltRpc(ushort[] melted) { pixelBody.MeltAndSplit(melted, config, out _); }

    private void Shove(BodySegment segment, Vector2 point, Vector2 velocity)
    {
        ragdoll.Push(segment, point, velocity);
        StartMoving();
    }

    private void StartMoving()
    {
        hasSentRest = false;
        moveCount++;
        SetResting(false);
    }

    // Server only. Its own side of the cut that took it off; the first spray goes back toward the body
    public void OpenCut(WoundData wound, Vector2 direction, float volume)
    {
        blood.Open(pixelBody, pose, wound, -direction, volume, 0f, transform.position, Vector2.zero, false);
    }

    [Rpc(SendTo.NotServer)]
    private void SendWoundRpc(WoundData wound) { pixelBody.WoundAndSplit(wound, config, out _); }
    #endregion
}
