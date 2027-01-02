using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public enum WoundKind : byte
{
    Tear,
    Crust, // Closes an earlier one with hardened blood. The depth is how far it sticks out
    Chip, // Only breaks crust
    Strip, // All his flesh, until only bones are left
    Needle // Of hardened blood, stuck in him. The angle goes all the way around, and the depth is how far it's in
}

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
    public WoundKind kind;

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

    public static WoundData CreateChip(BodySegment segment, Vector2Int cell, float size)
    {
        WoundData chip = CreateHole(segment, cell, Mathf.Clamp(Mathf.RoundToInt(size), 2, 12), 1);
        chip.kind = WoundKind.Chip;
        return chip;
    }

    public static WoundData CreateNeedle(PixelPose pose, BodySegment segment, Vector2Int cell, Vector2 direction, int stickOut, int stickIn)
    {
        Vector2 way = PixelBody.TurnIntoDrawing(pose, segment, direction);
        WoundData needle = CreateHole(segment, cell, stickOut, stickIn);
        needle.kind = WoundKind.Needle;
        needle.sliceAngle = (byte)(Mathf.RoundToInt(Mathf.Repeat(Mathf.Atan2(way.y, way.x) / (Mathf.PI * 2f), 1f) * 256f) % 256);
        return needle;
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
        serializer.SerializeValue(ref kind);
        if (sliceWidth > 0 || kind == WoundKind.Needle) serializer.SerializeValue(ref sliceAngle);
    }
}

// What a bigger hit adds to an attack
public struct HitForce
{
    public float power; // Times the damage
    public float depth; // Times how far it goes in
    public float push; // Times how far a blunt hit shoves him
    public Vector2 launch; // Speed he flies off with. Zero leaves it to the attack
    public PlayerNetworkController attacker; // Null for nobody's fault
    public bool isEndless; // The wound never stops bleeding by itself
    public bool isNeedle; // It stays stuck in him
    public bool isSkewer; // What it kills or cuts off goes along with it, into the wall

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
    private PlayerToolController toolController; // The same
    private PlayerVoiceController voiceController;
    private PlayerMeleeController meleeController;
    private Vector2 lastThrow;
    private BodyBlood blood; // Server only
    private float drunk; // Milliliters, not enough for a whole one yet
    private int acid; // Drops on him that haven't eaten a hole yet
    private int windsUsed; // In this round
    private float safeUntil; // After a second wind
    private float dodged; // Milliliters of damage in this round, with the Not Guilty card
    private int bonesTorn; // By the last hit
    private sbyte hitSide; // The way the one right now pushes him. 0 when it isn't a hit
    private PlayerNetworkController lastAttacker;
    private readonly NetworkVariable<bool> isOnDeathRow = new(); // Dead, but fighting on
    private float rowEnds;
    private readonly NetworkVariable<ulong> plague = new(); // Whoever's plague he has, 0 for nobody's. Everyone sees it in his blood
    private float nextCough;
    private int poison; // Pixels of someone's poisoned blood on him, not enough yet
    private bool isSkeleton; // Server only. Fights on without his flesh
    private float boneHealth; // 1 for a whole metal one
    private Vector2 skewerWay; // Only during the hit
    private BodySegment skewered;
    private int giftsUsed; // In this round, with the Crowd Favorite card
    private PlayerCardController cards;
    private byte[] stainsOnJoin; // The blood on him, until his wounds are torn
    private readonly List<WoundData> wounds = new();
    private readonly List<OpenWound> open = new(); // Server only, until they close with the Crust synergy

    private struct OpenWound
    {
        public WoundData wound;
        public float closesAt;
    }

    public int GetWoundCount() { return wounds.Count; }

    public override void OnNetworkSpawn()
    {
        healthController = GetComponent<HealthController>();
        playerController = GetComponent<PlayerController>();
        voiceController = GetComponent<PlayerVoiceController>();
        meleeController = GetComponent<PlayerMeleeController>();
        cards = GetComponent<PlayerCardController>();
        bool isUnarmed = TryGetComponent(out PlayerDummyController dummy) && !dummy.IsArmed();
        if (!isUnarmed) weaponController = GetComponent<PlayerWeaponController>();
        if (!isUnarmed) toolController = GetComponent<PlayerToolController>();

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
    /// Tears the body at the pixel a bullet hit. Only the server's copy counts. False if it went right through him.
    /// </summary>
    public bool HitBody(PixelPose pose, BodySegment segment, Vector2Int cell, Vector2 direction, AttackData attack, HitForce force)
    {
        if (!IsServer || IsSafe()) return true;
        if (CanDodge() && TryDodge(GetDamage(pose, segment, cell, direction, attack, force))) return false;

        if (force.attacker != null) lastAttacker = force.attacker;
        if (isSkeleton)
        {
            HitSkeleton(pose, segment, cell, direction, attack, force);
            return true;
        }

        skewerWay = force.isSkewer ? direction : Vector2.zero;
        skewered = segment;
        playerController.BreakCharge();
        lastThrow = force.launch != Vector2.zero ? force.launch / config.deathThrow : direction * attack.pieceThrow.GetRandom();

        if (pixelBody.IsCrust(segment, cell))
        {
            BreakCrust(segment, cell, direction, attack.isBlunt ? BluntChip : attack.woundSize.GetRandom() * force.power);
            if (attack.isBlunt) playerController.TakeHit(direction * (attack.push * force.push), false);
            return true;
        }

        if (attack.isBlunt)
        {
            Bruise(pose, segment, cell, direction, attack, force);
            return true;
        }

        CatchPlague(force.attacker);
        WoundData wound = WoundData.Create(pixelBody, pose, segment, cell, direction, attack, force);
        bool isThick = cards.Count(CardID.Thick_Skin) > 0 && force.launch == Vector2.zero; // Sprint attacks still get through
        if (isThick) wound.depth = (byte)Mathf.Max(1, wound.depth - 1);
        bonesTorn = 0;
        hitSide = (sbyte)(direction.x < 0f ? -1 : 1);
        bool isCutInHalf = Tear(wound, direction, direction, attack.pieceThrow, Vector2.zero, force.isEndless);
        hitSide = 0;
        if (bonesTorn > 0 && force.attacker != null) Splinter(force.attacker, pose, segment, cell, direction);
        DieFromTear(isCutInHalf);
        skewerWay = Vector2.zero;
        if (force.isNeedle && !healthController.IsDead()) StickNeedle(pose, segment, cell, direction, force.attacker);
        return true;
    }

    /// <summary>
    /// Server only. He flew into a wall much too fast. All of him ends up on it or around it.
    /// </summary>
    public void Burst(Vector2 way)
    {
        if (!healthController.CanDie() || healthController.IsDead() || IsSafe()) return;

        lastThrow = -way * config.crashThrow;
        FloatRange thrown = new(config.crashThrow * 0.4f, config.crashThrow);
        int count = config.crashWounds.GetRandom();
        for (int i = 0; i < count; i++)
        {
            Vector2Int cell = new(Random.Range(0, PixelBody.CanvasWidth), Random.Range(0, PixelBody.CanvasHeight));
            BodySegment segment = (BodySegment)Random.Range(0, (int)BodySegment.Hand_Back + 1);
            Vector2 bounce = -way * config.crashBounce.GetRandom() + Vector2.up * config.crashLift.GetRandom(); // Each part its own, so they spread out
            if (!pixelBody.TryFindNearest(segment, cell, out BodySegment hit, out Vector2Int nearest)) break; // Nothing left

            Tear(WoundData.CreateHole(hit, nearest, config.crashSize.GetRandom(), config.crashDepth), way, -way, thrown, bounce, false);
        }

        if (!TryCheatDeath()) healthController.Kill();
    }

    // Server only. An explosion tears whatever it gets to, and throws him
    public void TakeBlast(BlastMap map, ExplosionData data, PlayerNetworkController owner)
    {
        if (IsSafe()) return;

        BlastWounds blast = new(pixelBody, pixelBody.GetPose(), map, data);
        if (blast.share <= 0f) return;

        if (owner != null) lastAttacker = owner;
        if (isSkeleton)
        {
            LoseBones(IsMetal() ? cards.GetSynergies().skeleton.blastDamage * blast.share : blast.share > 0.15f ? 1f : 0f);
            if (!healthController.IsDead()) playerController.TakeLaunch(playerController.GetMoveState().velocity + blast.push, data.launchTime * blast.share, 0f);
            return;
        }

        CatchPlague(owner);
        playerController.BreakCharge();
        lastThrow = blast.push / config.deathThrow;
        bool isEndless = owner != null && owner.GetCardController().Count(CardID.Blood_Moon) > 0;
        bool isThick = cards.Count(CardID.Thick_Skin) > 0;
        bool isCutInHalf = false;
        for (int i = 0; i < blast.count && blast.TryGetHole(out WoundData wound, out Vector2 velocity); i++)
        {
            if (TryDodge(GetWoundDamage(wound))) continue;
            if (pixelBody.IsCrust(wound.segment, new Vector2Int(wound.x, wound.y)))
            {
                BreakCrust(wound.segment, new Vector2Int(wound.x, wound.y), velocity.normalized, wound.size);
                continue;
            }

            if (isThick) wound.depth = (byte)Mathf.Max(1, wound.depth - 1);
            float speed = velocity.magnitude;
            Vector2 way = velocity / speed;
            isCutInHalf |= Tear(wound, way, way, new FloatRange(speed * 0.6f, speed), velocity * Random.Range(0.3f, 1f), isEndless);
        }

        if (blast.count > 0) DieFromTear(isCutInHalf);
        if (!healthController.IsDead()) playerController.TakeLaunch(playerController.GetMoveState().velocity + blast.push, data.launchTime * blast.share, 0f);
    }

    // Server only. A bullet that bounces around inside him
    public void Rattle(int holes, AttackData attack, HitForce force)
    {
        if (healthController.IsDead() || IsSafe()) return;

        bool isCutInHalf = false;
        for (int i = 0; i < holes; i++)
        {
            Vector2Int spot = new(Random.Range(0, PixelBody.CanvasWidth), Random.Range(0, PixelBody.CanvasHeight));
            if (!pixelBody.TryFindNearest(BodySegment.Torso, spot, out BodySegment hit, out Vector2Int nearest)) break;

            Vector2 way = Random.insideUnitCircle.normalized;
            WoundData wound = WoundData.CreateHole(hit, nearest, Mathf.RoundToInt(attack.woundSize.GetRandom() * force.power), attack.woundDepth.Max + 1);
            isCutInHalf |= Tear(wound, way, way, attack.pieceThrow, Vector2.zero, force.isEndless);
        }

        DieFromTear(isCutInHalf);
    }

    private void DieFromTear(bool isCutInHalf)
    {
        UpdateLosses();
        bool isDeadly = isCutInHalf || IsUseless(BodySegment.Head) || IsUseless(BodySegment.Torso);
        if (isDeadly && healthController.CanDie() && !healthController.IsDead() && TryCheatDeath()) return;

        if (isDeadly) healthController.Kill();
        UpdateHealth();
    }

    // Server only. For what he does himself
    public void Spend(int volume)
    {
        blood.Lose(volume);
        UpdateHealth();
    }

    // Server only. The part of his health is out of 1, and it can kill him
    public void PayWithHealth(float share)
    {
        lastThrow = Vector2.zero;
        blood.Pay(share);
        UpdateHealth();
    }

    // Server only. His own, back again
    public void RegainHealth(float share)
    {
        if (healthController.IsDead()) return;

        blood.Gain(blood.GetHealthVolume(share));
        UpdateHealth();
    }

    #region BONES
    private bool IsMetal() { return cards.GetSynergyCount(SynergyID.Terminator) > 0; }

    // Server only. Everything soft bursts off him, and he fights on
    private void BecomeSkeleton()
    {
        SkeletonSettings settings = cards.GetSynergies().skeleton;
        isSkeleton = true;
        boneHealth = 1f;
        safeUntil = Time.time + settings.safeTime;
        ClearWounds();
        SendHealRpc();
        FillBlood();

        WoundData strip = new() { kind = WoundKind.Strip, seed = (ushort)Random.Range(0, ushort.MaxValue) };
        AddWound(strip, out TornPixels torn);
        SendWoundRpc(strip, 0);
        BurstApart(torn.pixels, settings);
        BloodManager.Instance.AddSplash(pixelBody.transform.position, Vector2.zero, settings.blood, 90f, new BloodOrigin { bleeder = GetComponent<PlayerNetworkController>(), isMadeUp = true });
        UpdateLosses();
        healthController.SetHealth(IsMetal() ? 100f : 10f);
    }

    // To all sides, or the heap would hide him
    private void BurstApart(List<MatterPixel> pixels, SkeletonSettings settings)
    {
        const int groups = 14;

        List<MatterPixel>[] parts = new List<MatterPixel>[groups];
        for (int i = 0; i < groups; i++) parts[i] = new List<MatterPixel>();
        foreach (MatterPixel pixel in pixels) parts[(pixel.cell.x / 4 + pixel.cell.y / 4 * 5) % groups].Add(pixel);
        for (int i = 0; i < groups; i++)
        {
            float angle = Mathf.Lerp(12f, 168f, (i + 0.5f) / groups) * Mathf.Deg2Rad;
            Vector2 way = new(Mathf.Cos(angle), Mathf.Sin(angle));
            Vector2 velocity = playerController.GetMoveState().velocity + way * settings.burstSpeed.GetRandom();
            MatterManager.Instance.Throw(parts[i], pixelBody.GetPose(), pixelBody.transform.position, velocity, way);
        }
    }

    // Any real hit is too much for bones. For metal ones only what's heavy counts
    private void HitSkeleton(PixelPose pose, BodySegment segment, Vector2Int cell, Vector2 direction, AttackData attack, HitForce force)
    {
        if (IsMetal() && !attack.isBlunt) return;

        lastThrow = direction * 6f;
        if (attack.isBlunt) playerController.TakeHit(direction * (attack.push * force.push), false);
        if (!IsMetal()) Tear(WoundData.Create(pixelBody, pose, segment, cell, direction, attack, force), direction, direction, attack.pieceThrow, Vector2.zero, false);
        LoseBones(IsMetal() ? cards.GetSynergies().skeleton.bluntDamage * force.power : 1f);
    }

    private void LoseBones(float share)
    {
        boneHealth -= share;
        if (boneHealth <= 0.01f) healthController.Kill();
        else if (IsMetal()) healthController.SetHealth(boneHealth * 100f);
    }

    // Server only. One he shoots, out of his arms, legs or ribs
    public void LoseBone()
    {
        const int size = 3;
        const int depth = 9; // Through everything

        for (int tries = 0; tries < 12; tries++)
        {
            BodySegment segment = (BodySegment)Random.Range(0, (int)BodySegment.Hand_Back + 1);
            Vector2Int spot = new(Random.Range(0, PixelBody.CanvasWidth), Random.Range(0, PixelBody.CanvasHeight));
            if (!pixelBody.TryFindNearest(segment, spot, out BodySegment hit, out Vector2Int nearest) || hit == BodySegment.Head || hit == BodySegment.Neck || hit == BodySegment.Weapon) continue;

            bool isCutInHalf = Tear(WoundData.CreateHole(hit, nearest, size, depth), Vector2.up, Vector2.up, new FloatRange(0.5f, 2f), Vector2.zero, false);
            DieFromTear(isCutInHalf);
            return;
        }
    }
    #endregion

    #region SCABS
    private const float BluntChip = 6f; // Pixels

    // Server only. It takes the hit for him. More copies make it tougher
    private void BreakCrust(BodySegment segment, Vector2Int cell, Vector2 direction, float size)
    {
        WoundData chip = WoundData.CreateChip(segment, cell, size * cards.GetSynergies().crust.breaks / Mathf.Max(1, cards.GetSynergyCount(SynergyID.Crust)));
        Tear(chip, direction, -direction, new FloatRange(1f, 3f), Vector2.zero, false);
    }

    // Server only
    private void StickNeedle(PixelPose pose, BodySegment segment, Vector2Int cell, Vector2 direction, PlayerNetworkController shooter)
    {
        ScabSettings scabs = shooter.GetCardController().GetSynergies().scabs;
        AddAndSend(WoundData.CreateNeedle(pose, segment, cell, direction, scabs.stickOut.GetRandom(), scabs.stickIn));
    }

    private void CloseWounds()
    {
        for (int i = open.Count - 1; i >= 0; i--)
        {
            if (Time.time < open[i].closesAt) continue;

            WoundData crust = open[i].wound;
            crust.kind = WoundKind.Crust;
            crust.depth = (byte)cards.GetSynergies().crust.thickness;
            open.RemoveAt(i);
            AddAndSend(crust);
        }
    }

    private void AddAndSend(WoundData wound)
    {
        AddWound(wound, out _);
        SendWoundRpc(wound, 0);
    }

    // Server only. The blood of this player's rocket hardens, and bursts into needles
    public void BurstIntoNeedles(Vector2 place, Vector2 normal) { NeedlesRpc(place, normal); }

    // Everyone sees them, but only the server's hurt
    [Rpc(SendTo.ClientsAndHost)]
    private void NeedlesRpc(Vector2 place, Vector2 normal) { StartCoroutine(SpreadNeedles(place, normal)); }

    private IEnumerator SpreadNeedles(Vector2 place, Vector2 normal)
    {
        SynergyConfig synergies = cards.GetSynergies();
        yield return new WaitForSeconds(synergies.bloodRocket.pushDelay);

        cards.GetConfig().boneShards.prefab.SpreadNeedles(synergies.scabs, GetComponent<PlayerNetworkController>(), place, normal);
    }
    #endregion

    #region CARDS
    // Server only. Bone out of him flies on and cuts whoever is behind
    private void Splinter(PlayerNetworkController attacker, PixelPose pose, BodySegment segment, Vector2Int cell, Vector2 way)
    {
        int copies = attacker.GetCardController().Count(CardID.Splinters);
        if (copies == 0) return;

        int count = Mathf.Min(Mathf.CeilToInt(bonesTorn / 3f), cards.GetConfig().splinters.most);
        if (attacker.GetCardController().GetSynergyCount(SynergyID.Bone_Swarm) > 0) count = Mathf.CeilToInt(count * cards.GetSynergies().boneSwarm.more);
        Vector2 place = (Vector2)pixelBody.transform.position + PixelBody.GetDrawnPoint(segment, cell + new Vector2(0.5f, 0.5f), pose);
        SpreadBonesRpc(attacker.NetworkObjectId, place, way, 25f, count, copies, 0);
    }

    // Server only. His bones tear out of him, for whoever that kills
    private void BurstBones(PlayerNetworkController owner, int copies)
    {
        CardConfig cardConfig = cards.GetConfig();
        for (int i = 0; i < cardConfig.boneBomb.holes; i++)
        {
            Vector2Int spot = new(Random.Range(0, PixelBody.CanvasWidth), Random.Range(0, PixelBody.CanvasHeight));
            BodySegment segment = (BodySegment)Random.Range(0, (int)BodySegment.Hand_Back + 1);
            if (!pixelBody.TryFindNearest(segment, spot, out BodySegment hit, out Vector2Int nearest)) break;

            Vector2 way = Random.insideUnitCircle.normalized;
            Tear(WoundData.CreateHole(hit, nearest, config.crashSize.Min, config.crashDepth), way, way, new FloatRange(4f, 10f), way * 8f, false);
        }

        float count = cardConfig.boneBomb.bones * copies;
        ChainReactionSettings chain = cards.GetSynergies().chainReaction;
        bool isChain = owner.GetCardController().GetSynergyCount(SynergyID.Chain_Reaction) > 0;
        if (isChain) SpreadBonesRpc(owner.NetworkObjectId, pixelBody.transform.position, Vector2.up, 180f, Mathf.RoundToInt(count * chain.more), chain.power, chain.pierces);
        else SpreadBonesRpc(owner.NetworkObjectId, pixelBody.transform.position, Vector2.up, 180f, Mathf.RoundToInt(count), 1f, 0);
    }

    // Everyone sees them, but only the server's hurt
    [Rpc(SendTo.ClientsAndHost)]
    private void SpreadBonesRpc(ulong ownerNumber, Vector2 place, Vector2 way, float spread, int count, float power, int pierces)
    {
        PlayerNetworkController owner = PlayerNetworkController.All.Find(player => player.NetworkObjectId == ownerNumber);
        if (owner == null) return;

        CardConfig cardConfig = cards.GetConfig();
        cardConfig.boneShards.prefab.SpreadBones(cardConfig.boneShards.attack, owner, place, way, spread, count, power, pierces, GetComponent<PlayerNetworkController>());
    }

    // Server only. Someone else's blood, or flesh
    public void Drink(float volume)
    {
        if (healthController.IsDead()) return;

        drunk += volume;
        int whole = Mathf.FloorToInt(drunk);
        drunk -= whole;
        blood.Gain(whole);
        UpdateHealth();
    }

    public bool HasPlague() { return plague.Value != 0; }
    public ulong GetPlagueOwner() { return plague.Value; }

    // Server only. Poisoned blood landed on him. It never hurts the one it belongs to
    public void TouchPlague(ulong from, int pixels)
    {
        if (from == 0 || from == NetworkObjectId || HasPlague() || isSkeleton || healthController.IsDead() || IsSafe()) return;

        PlayerNetworkController owner = PlayerNetworkController.All.Find(player => player.NetworkObjectId == from);
        if (owner == null) return;

        PlagueSettings settings = owner.GetCardController().GetSynergies().plague;
        poison += pixels;
        if (poison < settings.drops) return;

        CatchPlague(owner);
        Vector2Int spot = new(Random.Range(0, PixelBody.CanvasWidth), Random.Range(0, PixelBody.CanvasHeight));
        if (!pixelBody.TryFindNearest(BodySegment.Torso, spot, out BodySegment hit, out Vector2Int cell)) return;

        lastThrow = Vector2.zero;
        DieFromTear(Tear(WoundData.CreateHole(hit, cell, settings.holeSize, settings.holeDepth), Vector2.down, Vector2.up, new FloatRange(0.5f, 1.5f), Vector2.zero, true));
    }

    private void CatchPlague(PlayerNetworkController owner)
    {
        bool isCatching = owner != null && owner.gameObject != gameObject && owner.GetCardController().GetSynergyCount(SynergyID.Plague) > 0;
        if (!isCatching || HasPlague()) return;

        plague.Value = owner.NetworkObjectId;
        lastAttacker = owner;
        nextCough = Time.time + owner.GetCardController().GetSynergies().plague.coughTime.GetRandom();
    }

    // Server only. His blood out of his mouth, at whoever is in front of him
    private void Cough()
    {
        if (!HasPlague() || isSkeleton || Time.time < nextCough) return;

        PlagueSettings settings = cards.GetSynergies().plague;
        nextCough = Time.time + settings.coughTime.GetRandom();
        PixelPose pose = pixelBody.GetPose();
        blood.Spit(pixelBody, pose, BodySegment.Head, Mouth, new Vector2(pose.facing, 0.35f), settings.coughVolume, pixelBody.transform.position, playerController.GetMoveState().velocity);
        UpdateHealth();
    }

    private bool CanDodge() { return dodged < cards.Count(CardID.Not_Guilty) * cards.GetConfig().notGuilty.volume; }

    // Server only. The one that uses it up still goes right through him
    private bool TryDodge(float damage)
    {
        if (!CanDodge()) return false;

        float most = cards.Count(CardID.Not_Guilty) * cards.GetConfig().notGuilty.volume;
        ShowDodgeRpc(1f - dodged / most);
        dodged += damage;
        return true;
    }

    // About how much blood a hit would cost him
    private float GetDamage(PixelPose pose, BodySegment segment, Vector2Int cell, Vector2 direction, AttackData attack, HitForce force)
    {
        if (attack.isBlunt) return attack.bluntBleeding * force.power * (segment == BodySegment.Head ? attack.headBleeding : 1f);

        WoundData wound = WoundData.Create(pixelBody, pose, segment, cell, direction, attack, force);
        return GetWoundDamage(wound);
    }

    // A deep one opens more than flesh, and even one that hardly touches him counts for half its size
    private float GetWoundDamage(WoundData wound)
    {
        const float fleshDepth = 2f;

        float radius = wound.size * 0.5f;
        float area = wound.sliceWidth > 0 ? wound.size * wound.sliceWidth : Mathf.PI * radius * radius;
        float pixels = Mathf.Max(pixelBody.CountFlesh(wound), area * 0.5f);
        return pixels * BloodManager.Instance.GetConfig().fleshBleeding * Mathf.Max(1f, wound.depth / fleshDepth);
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void ShowDodgeRpc(float left)
    {
        CardConfig cardConfig = cards.GetConfig();
        playerController.Pulse(cardConfig.notGuilty.color, cardConfig.notGuilty.time, Mathf.Lerp(cardConfig.notGuilty.flash.Min, cardConfig.notGuilty.flash.Max, left));
    }

    public bool IsOnDeathRow() { return isOnDeathRow.Value; }
    private bool IsSafe() { return Time.time < safeUntil || isOnDeathRow.Value; }

    // Server only. A second wind, or a few more seconds on death row
    private bool TryCheatDeath()
    {
        if (isOnDeathRow.Value) return true;
        if (isSkeleton) return false;

        if (windsUsed < cards.Count(CardID.Second_Wind))
        {
            windsUsed++;
            safeUntil = Time.time + cards.GetConfig().secondWind.safeTime;
            MakeWhole();
            return true;
        }

        if (cards.GetSynergyCount(SynergyID.Skeleton) > 0)
        {
            BecomeSkeleton();
            return true;
        }

        int rows = cards.Count(CardID.Death_Row);
        if (rows == 0) return false;

        isOnDeathRow.Value = true;
        rowEnds = Time.time + cards.GetConfig().deathRow.time * rows;
        MakeWhole();
        return true;
    }

    // Server only. Someone died because of him
    private void NoteKill()
    {
        if (!isOnDeathRow.Value) return;

        isOnDeathRow.Value = false;
        FillBlood();
        blood.LoseShare(1f - cards.GetConfig().deathRow.health);
        UpdateHealth();
    }

    // With one drop of blood left
    private void MakeWhole()
    {
        lastThrow = Vector2.zero; // What would have killed him doesn't throw him when he dies later
        ClearWounds();
        FillBlood();
        blood.Lose(int.MaxValue);
        UpdateLosses();
        SendHealRpc();
        UpdateHealth();
    }

    // Server only. Acid blood on him. It takes a few drops to get through
    public void Corrode(int number, int drops, PlayerCardController acidCards)
    {
        CardConfig cardConfig = acidCards.GetConfig();
        acid += drops;
        if (acid < cardConfig.acidBlood.drops || IsSafe()) return;

        acid = 0;
        if (isSkeleton)
        {
            LoseBones(IsMetal() ? cards.GetSynergies().skeleton.acidDamage : 1f);
            return;
        }

        BodySegment segment = PixelBody.GetSegment(number);
        if (segment == BodySegment.Weapon || !pixelBody.TryFindNearest(segment, PixelBody.GetCell(number), out BodySegment hit, out Vector2Int cell)) return;

        if (pixelBody.IsCrust(hit, cell))
        {
            BreakCrust(hit, cell, Vector2.up, cardConfig.acidBlood.holeSize);
            return;
        }

        int depth = cardConfig.acidBlood.holeDepth + acidCards.Count(CardID.Acid_Blood) - 1;
        WoundData wound = WoundData.CreateHole(hit, cell, cardConfig.acidBlood.holeSize, depth);
        if (TryDodge(GetWoundDamage(wound))) return;

        lastThrow = Vector2.zero;
        DieFromTear(Tear(wound, Vector2.down, Vector2.up, new FloatRange(0.5f, 1.5f), Vector2.zero, false));
    }
    #endregion

    // Server only. True if it cut him in half
    private bool Tear(WoundData wound, Vector2 direction, Vector2 thrownWay, FloatRange thrown, Vector2 bounce, bool isEndless)
    {
        List<PiecePixel[]> loose = AddWound(wound, out TornPixels torn);
        SendWoundRpc(wound, hitSide);
        ShowWound(wound, hitSide);
        foreach (MatterPixel pixel in torn.pixels)
        {
            if (MatterColors.GetMaterial(pixel.color) == MaterialID.Bone) bonesTorn++;
        }

        if (wound.kind == WoundKind.Tear && wound.depth > 0 && cards.GetSynergyCount(SynergyID.Crust) > 0) open.Add(new OpenWound { wound = wound, closesAt = Time.time + cards.GetSynergies().crust.closeTime });

        float bleeding = blood.GetVolume(torn);
        float soaked = blood.SoakClothes(torn, bleeding);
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
            SeveredPiece severed = SpawnPiece(piece, share, thrownWay * thrown.GetRandom(), config.pieceSpin);
            severed.OpenCut(wound, direction, cutVolume);
            if (skewerWay != Vector2.zero) severed.Skewer(PixelBody.GetSegment(piece[0].number), skewerWay, lastAttacker.GetCardController().GetSynergies().skewer);
        }

        if (wound.kind == WoundKind.Tear) blood.Open(pixelBody, pixelBody.GetPose(), wound, direction, bleeding, soaked, pixelBody.transform.position, velocity, isEndless);
        return isCutInHalf;
    }

    // Server only. He's in one of the rays: whatever is in there turns into slag, and burned edges don't bleed
    public void Melt(RectInt area, PlayerNetworkController caller)
    {
        if (IsSafe()) return;

        MeltPixels(pixelBody.FindInside(pixelBody.GetPose(), area, meltedPlaces), caller);
    }

    // The same for a ray out of a gun. In pixels
    public void MeltAlong(Vector2 start, Vector2 way, float length, float radius, PlayerNetworkController caller)
    {
        if (!IsSafe()) MeltPixels(pixelBody.FindAlong(pixelBody.GetPose(), start, way, length, radius, meltedPlaces), caller);
    }

    private void MeltPixels(ushort[] melted, PlayerNetworkController caller)
    {
        if (melted.Length == 0) return;

        PixelPose pose = pixelBody.GetPose();
        if (caller != null) lastAttacker = caller;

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

        if (isSkeleton) healthController.Kill(); // Not even metal bones withstand that
        DieFromTear(isCutInHalf);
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
        if (IsSpawned && IsServer && isOnDeathRow.Value && Time.time >= rowEnds)
        {
            isOnDeathRow.Value = false;
            healthController.Kill();
            return;
        }

        if (IsSpawned && IsServer && !healthController.IsDead()) CloseWounds();
        if (IsSpawned && IsServer && !healthController.IsDead() && !playerController.IsHeld()) Cough();
        if (!IsSpawned || !IsServer || healthController.IsDead() || playerController.GetMoveState().IsLeaving() || !blood.IsBleeding()) return;

        lastThrow = Vector2.zero; // Bleeding out just drops him
        blood.Run(pixelBody.GetPose(), pixelBody.transform.position, playerController.GetMoveState().velocity, true, Time.fixedDeltaTime);
        UpdateHealth();
    }

    private void UpdateHealth()
    {
        if (healthController.CanDie() && !healthController.IsDead() && blood.GetHealth() <= 0f && TryCheatDeath()) return;

        if (healthController.CanDie()) healthController.SetHealth(blood.GetHealth());
        else blood.Refill(); // Never runs dry

        float health = healthController.GetHealth();
        bool isHelped = health > 0f && health <= cards.GetConfig().crowdFavorite.health && giftsUsed < cards.Count(CardID.Crowd_Favorite);
        if (!isHelped || weaponController == null) return;

        giftsUsed++;
        weaponController.ReceiveGift(cards.GetConfig());
    }

    private void FillBlood()
    {
        BloodConfig bloodConfig = BloodManager.Instance.GetConfig();
        int volume = Mathf.RoundToInt(cards.GetStat(StatID.Blood_Volume, bloodConfig.bodyVolume));
        blood = new BodyBlood(bloodConfig, volume, volume, cards.GetStat(StatID.Bleed_Time, bloodConfig.bleedDuration), GetComponent<PlayerNetworkController>(), cards.GetConfig().bloodMoon);
        blood.SetFullest(1 + cards.GetSynergyCount(SynergyID.Blood_Bag));
    }

    /// <summary>
    /// A bullet went through something sticking out past his body, like a mohawk or a cigarette. It comes off, and he isn't hurt.
    /// </summary>
    public void Graze(BodySegment segment, Vector2Int cell, Vector2 direction)
    {
        if (!IsServer) return;

        WoundData wound = WoundData.CreateGraze(segment, cell);
        AddWound(wound, out TornPixels torn);
        SendWoundRpc(wound, 0);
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
        return SeveredPiece.Spawn(config.piecePrefab, piece, pieceBlood, pixelBody.GetPose(), playerController.GetLook(), pixelBody.IsHeadgearOff(), pixelBody.transform.position, velocity, spin, pixelBody.HasMetalBones());
    }

    // The body stays behind when its player dies, still bleeding, and lets go of what it held
    private void DropBody()
    {
        bool isKilled = lastAttacker != null && lastAttacker.IsSpawned && lastAttacker.gameObject != gameObject;
        if (isKilled) lastAttacker.GetDamageController().NoteKill();

        PlayerNetworkController self = GetComponent<PlayerNetworkController>();
        int bombs = cards.Count(CardID.Bone_Bomb);
        bool isContagious = lastAttacker != null && lastAttacker.IsSpawned && lastAttacker.GetCardController().Count(CardID.Contagious) > 0;
        if (bombs > 0) BurstBones(self, bombs);
        else if (isContagious) BurstBones(lastAttacker, 1);

        if (cards.GetSynergyCount(SynergyID.Last_Ray) > 0) MeltRayManager.Instance.CallDown(transform.position, self);

        if (weaponController != null) weaponController.Drop(lastThrow * config.deathThrow);
        if (toolController != null) toolController.DropAll(lastThrow * config.deathThrow);

        PiecePixel[] left = pixelBody.ReadPixels();
        pixelBody.SetVisible(false); // What was on it is on the one he leaves behind now
        if (left.Length == 0) return;

        bool wasPushed = Mathf.Abs(lastThrow.x) > 0.1f; // Otherwise he drops to either side
        float way = wasPushed ? Mathf.Sign(lastThrow.x) : Random.value < 0.5f ? -1f : 1f;
        SeveredPiece corpse = SpawnPiece(left, blood, lastThrow * config.deathThrow, new FloatRange(-60f, 60f));
        if (skewerWay != Vector2.zero) corpse.Skewer(skewered, skewerWay, lastAttacker.GetCardController().GetSynergies().skewer);
        else corpse.Topple(way);
    }

    // Metal bones hold everything together, however little is left on them
    private bool IsUseless(BodySegment segment) { return !isSkeleton && !pixelBody.HasMetalBones() && pixelBody.GetShareLeft(segment) < UselessShare; }

    private void UpdateLosses()
    {
        BodyLoss losses = BodyLoss.None;
        if (IsUseless(BodySegment.Hand_Front)) losses |= BodyLoss.Front_Hand;
        if (IsUseless(BodySegment.Hand_Back)) losses |= BodyLoss.Back_Hand;
        if (IsUseless(BodySegment.Thigh_Front) || IsUseless(BodySegment.Shin_Front) || IsUseless(BodySegment.Foot_Front)) losses |= BodyLoss.Front_Leg;
        if (IsUseless(BodySegment.Thigh_Back) || IsUseless(BodySegment.Shin_Back) || IsUseless(BodySegment.Foot_Back)) losses |= BodyLoss.Back_Leg;

        playerController.SetLosses(losses);
        if (weaponController != null) weaponController.DropWithoutHands();
        if (toolController != null) toolController.DropWithoutHand();
    }

    // Server only. The whole body, limbs included
    public void Heal()
    {
        windsUsed = 0;
        giftsUsed = 0;
        isOnDeathRow.Value = false;
        cards.StartRound();
        dodged = 0f;
        isSkeleton = false;
        lastAttacker = null;
        safeUntil = 0f;
        acid = 0;
        poison = 0;
        plague.Value = 0;
        ClearWounds();
        FillBlood();
        UpdateLosses();
        SendHealRpc();
    }

    private void ClearWounds()
    {
        wounds.Clear();
        open.Clear();
        pixelBody.ClearWounds();
    }

    // Everyone's body loses the same pixels; the pieces themselves come from the server
    [Rpc(SendTo.NotServer)]
    private void SendWoundRpc(WoundData wound, sbyte side)
    {
        AddWound(wound, out _);
        ShowWound(wound, side);
    }

    private void ShowWound(WoundData wound, sbyte side)
    {
        if (wound.kind == WoundKind.Crust || wound.kind == WoundKind.Needle || wound.kind == WoundKind.Strip) return; // The hit itself was already shown

        if (wound.kind == WoundKind.Tear) voiceController.TakeWound(wound);
        if (side != 0 && wound.depth > 0) meleeController.FlinchFromWound(wound.size, side > 0);
    }

    [Rpc(SendTo.NotServer)]
    private void SendHealRpc() { ClearWounds(); }
}
