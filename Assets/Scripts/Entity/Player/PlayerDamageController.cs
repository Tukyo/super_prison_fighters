using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

// One bullet hole. Every machine tears the same pixels from the same numbers
public struct WoundData : INetworkSerializable
{
    public BodySegment segment;
    public byte x; // On the body's canvas
    public byte y;
    public byte size; // Pixels across
    public byte depth; // 0 only takes what sticks out past his body
    public ushort seed; // Its ragged edge
    public byte sliceWidth; // 0 for a hole, otherwise it's a straight cut and the size is its length
    public byte sliceAngle; // In the drawing: 256 steps for half a turn

    private const byte GrazeSize = 3;

    public static WoundData Create(PixelBody body, PixelPose pose, BodySegment segment, Vector2Int cell, Vector2 direction, AttackData attack, HitForce force)
    {
        cell = body.PushCell(pose, cell, segment, direction, attack.woundReach.GetRandom());

        return new WoundData
        {
            segment = segment,
            x = (byte)cell.x,
            y = (byte)cell.y,
            size = (byte)Mathf.Min(255f, Mathf.RoundToInt(attack.woundSize.GetRandom() * force.power)),
            depth = (byte)Mathf.Max(1, Mathf.RoundToInt(attack.woundDepth.GetRandom() * force.depth)),
            sliceWidth = (byte)Mathf.RoundToInt(attack.sliceWidth * force.power),
            sliceAngle = GetSliceAngle(pose, segment, direction, attack.sliceTilt),
            seed = (ushort)Random.Range(0, ushort.MaxValue)
        };
    }

    // Straight through him, the way it was swung
    private static byte GetSliceAngle(PixelPose pose, BodySegment segment, Vector2 direction, float tilt)
    {
        Vector2 way = PixelBody.TurnIntoDrawing(pose, segment, direction);
        float angle = Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg + Random.Range(-tilt, tilt);
        return (byte)(Mathf.RoundToInt(Mathf.Repeat(angle, 180f) / 180f * 256f) % 256);
    }

    // From the middle of the wound to a pixel
    public readonly float GetDistance(int pixelX, int pixelY)
    {
        Vector2 way = new(pixelX - x, pixelY - y);
        if (sliceWidth == 0) return way.magnitude;

        float angle = sliceAngle / 256f * Mathf.PI;
        Vector2 line = new(Mathf.Cos(angle), Mathf.Sin(angle));
        float beyond = Mathf.Max(0f, Mathf.Abs(Vector2.Dot(way, line)) - size * 0.5f);
        float across = way.x * line.y - way.y * line.x;
        return new Vector2(beyond, across).magnitude;
    }

    public readonly float GetRadius() { return (sliceWidth == 0 ? size : sliceWidth) * 0.5f; }

    public static WoundData CreateHole(BodySegment segment, Vector2Int cell, int size, int depth)
    {
        return new WoundData { segment = segment, x = (byte)cell.x, y = (byte)cell.y, size = (byte)size, depth = (byte)depth, seed = (ushort)Random.Range(0, ushort.MaxValue) };
    }

    public static WoundData CreateGraze(BodySegment segment, Vector2Int cell)
    {
        return new WoundData { segment = segment, x = (byte)cell.x, y = (byte)cell.y, size = GrazeSize, seed = (ushort)Random.Range(0, ushort.MaxValue) };
    }

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref segment);
        serializer.SerializeValue(ref x);
        serializer.SerializeValue(ref y);
        serializer.SerializeValue(ref size);
        serializer.SerializeValue(ref depth);
        serializer.SerializeValue(ref seed);
        serializer.SerializeValue(ref sliceWidth);
        if (sliceWidth > 0) serializer.SerializeValue(ref sliceAngle);
    }
}

// What a bigger hit adds to an attack
public struct HitForce
{
    public float power; // Times the damage
    public float depth; // Times how far it goes in
    public float push; // Times how far a blunt hit shoves him
    public Vector2 launch; // Speed he flies off with. Zero leaves it to the attack

    public static readonly HitForce Normal = new() { power = 1f, depth = 1f, push = 1f };
}

// What a body has lost for good, until it respawns
[System.Flags]
public enum BodyLoss : byte
{
    None = 0,
    Front_Hand = 1,
    Back_Hand = 2,
    Front_Leg = 4,
    Back_Leg = 8
}

/// <summary>
/// The server decides where a bullet tears the body and tells everyone, and keeps his blood, which is his life. The list of wounds is the whole story, so someone who joins late
/// gets the list and ends up with the same body.
/// </summary>
[RequireComponent(typeof(HealthController))]
[RequireComponent(typeof(PlayerController))]
public class PlayerDamageController : NetworkBehaviour
{
    [Header("References")]
    [SerializeField] private GoreConfig config;
    [SerializeField] private PixelBody pixelBody;

    private static readonly List<Vector2Int> meltedPlaces = new();
    private const float UselessShare = 0.4f; // With less than this left, a part doesn't work anymore
    private const int OpenWoundReach = 4; // Pixels around a blunt hit where an open wound counts
    private static readonly Vector2Int Mouth = new(19, 41); // On the body's canvas
    private const int CutInHalfBones = 4; // Pixels of the torso's bone in something that came off

    private HealthController healthController;
    private PlayerController playerController;
    private PlayerWeaponController weaponController; // Null when unarmed
    private PlayerVoiceController voiceController;
    private Vector2 lastThrow;
    private BodyBlood blood; // Server only
    private byte[] stainsOnJoin; // The blood on him, until his wounds are torn
    private readonly List<WoundData> wounds = new();

    public int GetWoundCount() { return wounds.Count; }

    public override void OnNetworkSpawn()
    {
        healthController = GetComponent<HealthController>();
        playerController = GetComponent<PlayerController>();
        voiceController = GetComponent<PlayerVoiceController>();
        bool isUnarmed = TryGetComponent(out PlayerDummyController dummy) && !dummy.IsArmed();
        if (!isUnarmed) weaponController = GetComponent<PlayerWeaponController>();

        if (!IsServer) return;

        wounds.Clear();
        FillBlood();
        healthController.OnRespawned += Heal;
        healthController.OnDied += DropBody;
    }

    protected override void OnNetworkPostSpawn()
    {
        foreach (WoundData wound in wounds) pixelBody.WoundAndSplit(wound, config, out _);
        if (stainsOnJoin == null) return;

        uint[] stains = new uint[PixelBody.TotalPixels];
        LevelPixels.Unpack(stainsOnJoin, stains);
        pixelBody.SetStains(stains);
        stainsOnJoin = null;
    }

    public override void OnNetworkDespawn()
    {
        if (!IsServer) return;

        healthController.OnRespawned -= Heal;
        healthController.OnDied -= DropBody;
    }

    protected override void OnSynchronize<T>(ref BufferSerializer<T> serializer)
    {
        int count = wounds.Count;
        serializer.SerializeValue(ref count);
        if (serializer.IsReader) wounds.Clear();

        for (int i = 0; i < count; i++)
        {
            WoundData wound = serializer.IsReader ? default : wounds[i];
            wound.NetworkSerialize(serializer);
            if (serializer.IsReader) wounds.Add(wound);
        }

        if (serializer.IsWriter) stainsOnJoin = LevelPixels.Pack(pixelBody.ReadStains());
        serializer.SerializeValue(ref stainsOnJoin);
        if (serializer.IsWriter) stainsOnJoin = null;
    }

    /// <summary>
    /// Tears the body at the pixel a bullet hit. Only the server's copy counts.
    /// </summary>
    public void HitBody(PixelPose pose, BodySegment segment, Vector2Int cell, Vector2 direction, AttackData attack, HitForce force)
    {
        if (!IsServer) return;

        playerController.BreakCharge();
        lastThrow = force.launch != Vector2.zero ? force.launch / config.deathThrow : direction * attack.pieceThrow.GetRandom();

        if (attack.isBlunt)
        {
            Bruise(pose, segment, cell, direction, attack, force);
            return;
        }

        WoundData wound = WoundData.Create(pixelBody, pose, segment, cell, direction, attack, force);
        bool isCutInHalf = Tear(wound, direction, direction, attack.pieceThrow, Vector2.zero);
        UpdateLosses();
        if (isCutInHalf || IsUseless(BodySegment.Head) || IsUseless(BodySegment.Torso)) healthController.Kill();
        UpdateHealth();
    }

    /// <summary>
    /// Server only. He flew into a wall much too fast. All of him ends up on it or around it.
    /// </summary>
    public void Burst(Vector2 way)
    {
        if (!healthController.CanDie() || healthController.IsDead()) return;

        lastThrow = -way * config.crashThrow;
        FloatRange thrown = new(config.crashThrow * 0.4f, config.crashThrow);
        int count = config.crashWounds.GetRandom();
        for (int i = 0; i < count; i++)
        {
            Vector2Int cell = new(Random.Range(0, PixelBody.CanvasWidth), Random.Range(0, PixelBody.CanvasHeight));
            BodySegment segment = (BodySegment)Random.Range(0, (int)BodySegment.Hand_Back + 1);
            Vector2 bounce = -way * config.crashBounce.GetRandom() + Vector2.up * config.crashLift.GetRandom(); // Each part its own, so they spread out
            if (!pixelBody.TryFindNearest(segment, cell, out BodySegment hit, out Vector2Int nearest)) break; // Nothing left

            Tear(WoundData.CreateHole(hit, nearest, config.crashSize.GetRandom(), config.crashDepth), way, -way, thrown, bounce);
        }

        healthController.Kill();
    }

    // Server only. True if it cut him in half
    private bool Tear(WoundData wound, Vector2 direction, Vector2 thrownWay, FloatRange thrown, Vector2 bounce)
    {
        List<PiecePixel[]> loose = AddWound(wound, out TornPixels torn);
        SendWoundRpc(wound);
        voiceController.TakeWound(wound);
        float bleeding = blood.SoakClothes(torn, blood.GetVolume(torn));
        MatterManager.Instance.Throw(torn.pixels, pixelBody.GetPose(), pixelBody.transform.position, playerController.GetMoveState().velocity + bounce, thrownWay);

        bool isCutInHalf = false;
        Vector2 velocity = playerController.GetMoveState().velocity;
        int rest = pixelBody.CountAllShown();
        blood.MoveBleeds(pixelBody);

        int undivided = rest;
        foreach (PiecePixel[] piece in loose) undivided += piece.Length;

        foreach (PiecePixel[] piece in loose)
        {
            isCutInHalf |= CountTorsoBones(piece) >= CutInHalfBones;
            float cutVolume = blood.GetCutVolume(piece.Length, rest);
            bleeding += cutVolume;

            BodyBlood share = blood.TakeShare(piece.Length, undivided);
            undivided -= piece.Length;
            SpawnPiece(piece, share, thrownWay * thrown.GetRandom(), config.pieceSpin).OpenCut(wound, direction, cutVolume);
        }

        blood.Open(pixelBody, pixelBody.GetPose(), wound, direction, bleeding, pixelBody.transform.position, velocity);
        return isCutInHalf;
    }

    // Server only. He's in one of the rays: whatever is in there turns into slag, and burned edges don't bleed
    public void Melt(RectInt area)
    {
        PixelPose pose = pixelBody.GetPose();
        ushort[] melted = pixelBody.FindInside(pose, area, meltedPlaces);
        if (melted.Length == 0) return;

        MatterManager.Instance.AddSlag(meltedPlaces, MeltRayManager.Instance.GetConfig().bodyShare);
        List<PiecePixel[]> loose = pixelBody.MeltAndSplit(melted, config, out TornPixels crumbs);
        SendMeltRpc(melted);
        voiceController.TakeBurn();
        lastThrow = Vector2.zero;
        MatterManager.Instance.Throw(crumbs.pixels, pose, pixelBody.transform.position, Vector2.zero, Vector2.up);
        blood.MoveBleeds(pixelBody);

        bool isCutInHalf = false;
        int undivided = pixelBody.CountAllShown();
        foreach (PiecePixel[] piece in loose) undivided += piece.Length;
        foreach (PiecePixel[] piece in loose)
        {
            isCutInHalf |= CountTorsoBones(piece) >= CutInHalfBones;
            BodyBlood share = blood.TakeShare(piece.Length, undivided);
            undivided -= piece.Length;
            SpawnPiece(piece, share, Vector2.zero, config.pieceSpin);
        }

        UpdateLosses();
        if (isCutInHalf || IsUseless(BodySegment.Head) || IsUseless(BodySegment.Torso)) healthController.Kill();
    }

    [Rpc(SendTo.NotServer)]
    private void SendMeltRpc(ushort[] melted)
    {
        pixelBody.MeltAndSplit(melted, config, out _);
        voiceController.TakeBurn();
    }

    // Nothing comes off but his hat and mask. He spits out blood, or loses it where he was already open
    private void Bruise(PixelPose pose, BodySegment segment, Vector2Int cell, Vector2 direction, AttackData attack, HitForce force)
    {
        bool isHead = segment == BodySegment.Head;
        bool isOpen = pixelBody.IsOpenNear(segment, cell, OpenWoundReach);
        if (isHead && !pixelBody.IsHeadgearOff()) Graze(segment, cell, direction);

        float volume = attack.bluntBleeding * force.power;
        if (isHead) volume *= attack.headBleeding;
        if (isOpen) volume *= attack.woundBleeding;

        Vector2 ahead = new(pose.facing * 0.6f, 0.8f);
        BodySegment from = isOpen ? segment : BodySegment.Head;
        Vector2 velocity = playerController.GetMoveState().velocity;
        blood.Spit(pixelBody, pixelBody.GetPose(), from, isOpen ? cell : Mouth, isOpen ? -direction : ahead, volume, pixelBody.transform.position, velocity);

        playerController.TakeHit(direction * (attack.push * force.push), !isHead && attack.isFoldingOver);
        UpdateHealth();
    }

    void FixedUpdate()
    {
        if (!IsSpawned || !IsServer || healthController.IsDead() || playerController.GetMoveState().IsLeaving() || !blood.IsBleeding()) return;

        lastThrow = Vector2.zero; // Bleeding out just drops him
        blood.Run(pixelBody.GetPose(), pixelBody.transform.position, playerController.GetMoveState().velocity, true, Time.fixedDeltaTime);
        UpdateHealth();
    }

    private void UpdateHealth()
    {
        if (healthController.CanDie()) healthController.SetHealth(blood.GetHealth());
        else blood.Refill(); // Never runs dry
    }

    private void FillBlood()
    {
        BloodConfig bloodConfig = BloodManager.Instance.GetConfig();
        PlayerCardController cards = GetComponent<PlayerCardController>();
        int volume = Mathf.RoundToInt(cards.GetStat(StatID.Blood_Volume, bloodConfig.bodyVolume));
        blood = new BodyBlood(bloodConfig, volume, volume, cards.GetStat(StatID.Bleed_Time, bloodConfig.bleedDuration));
    }

    /// <summary>
    /// A bullet went through something sticking out past his body, like a mohawk or a cigarette. It comes off, and he isn't hurt.
    /// </summary>
    public void Graze(BodySegment segment, Vector2Int cell, Vector2 direction)
    {
        if (!IsServer) return;

        WoundData wound = WoundData.CreateGraze(segment, cell);
        AddWound(wound, out TornPixels torn);
        SendWoundRpc(wound);
        MatterManager.Instance.Throw(torn.pixels, pixelBody.GetPose(), pixelBody.transform.position, playerController.GetMoveState().velocity, direction);
    }

    private List<PiecePixel[]> AddWound(WoundData wound, out TornPixels torn)
    {
        wounds.Add(wound);
        return pixelBody.WoundAndSplit(wound, config, out torn);
    }

    private int CountTorsoBones(PiecePixel[] piece)
    {
        int count = 0;
        foreach (PiecePixel pixel in piece)
        {
            if (PixelBody.GetSegment(pixel.number) == BodySegment.Torso && pixelBody.WasBone(pixel.number)) count++;
        }

        return count;
    }

    private SeveredPiece SpawnPiece(PiecePixel[] piece, BodyBlood pieceBlood, Vector2 thrown, FloatRange spin)
    {
        Vector2 velocity = playerController.GetMoveState().velocity + thrown;
        return SeveredPiece.Spawn(config.piecePrefab, piece, pieceBlood, pixelBody.GetPose(), playerController.GetLook(), pixelBody.IsHeadgearOff(), pixelBody.transform.position, velocity, spin);
    }

    // The body stays behind when its player dies, still bleeding, and lets go of what it held
    private void DropBody()
    {
        if (weaponController != null) weaponController.Drop(lastThrow * config.deathThrow);

        PiecePixel[] left = pixelBody.ReadPixels();
        pixelBody.SetVisible(false); // What was on it is on the one he leaves behind now
        if (left.Length == 0) return;

        bool wasPushed = Mathf.Abs(lastThrow.x) > 0.1f; // Otherwise he drops to either side
        float way = wasPushed ? Mathf.Sign(lastThrow.x) : Random.value < 0.5f ? -1f : 1f;
        SpawnPiece(left, blood, lastThrow * config.deathThrow, new FloatRange(-60f, 60f)).Topple(way);
    }

    private bool IsUseless(BodySegment segment) { return pixelBody.GetShareLeft(segment) < UselessShare; }

    private void UpdateLosses()
    {
        BodyLoss losses = BodyLoss.None;
        if (IsUseless(BodySegment.Hand_Front)) losses |= BodyLoss.Front_Hand;
        if (IsUseless(BodySegment.Hand_Back)) losses |= BodyLoss.Back_Hand;
        if (IsUseless(BodySegment.Thigh_Front) || IsUseless(BodySegment.Shin_Front) || IsUseless(BodySegment.Foot_Front)) losses |= BodyLoss.Front_Leg;
        if (IsUseless(BodySegment.Thigh_Back) || IsUseless(BodySegment.Shin_Back) || IsUseless(BodySegment.Foot_Back)) losses |= BodyLoss.Back_Leg;

        playerController.SetLosses(losses);
        if (weaponController != null) weaponController.DropWithoutHands();
    }

    // Server only. The whole body, limbs included
    public void Heal()
    {
        ClearWounds();
        FillBlood();
        UpdateLosses();
        SendHealRpc();
    }

    private void ClearWounds()
    {
        wounds.Clear();
        pixelBody.ClearWounds();
    }

    // Everyone's body loses the same pixels; the pieces themselves come from the server
    [Rpc(SendTo.NotServer)]
    private void SendWoundRpc(WoundData wound)
    {
        AddWound(wound, out _);
        voiceController.TakeWound(wound);
    }

    [Rpc(SendTo.NotServer)]
    private void SendHealRpc() { ClearWounds(); }
}
