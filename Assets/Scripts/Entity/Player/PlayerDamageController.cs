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
    public PlayerNetworkController attacker; // Null for nobody's fault
    public bool isEndless; // The wound never stops bleeding by itself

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
    private int giftsUsed; // In this round, with the Crowd Favorite card
    private PlayerCardController cards;
    private byte[] stainsOnJoin; // The blood on him, until his wounds are torn
    private readonly List<WoundData> wounds = new();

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
        playerController.BreakCharge();
        lastThrow = force.launch != Vector2.zero ? force.launch / config.deathThrow : direction * attack.pieceThrow.GetRandom();

        if (attack.isBlunt)
        {
            Bruise(pose, segment, cell, direction, attack, force);
            return true;
        }

        WoundData wound = WoundData.Create(pixelBody, pose, segment, cell, direction, attack, force);
        bool isThick = cards.Count(CardID.Thick_Skin) > 0 && force.launch == Vector2.zero; // Sprint attacks still get through
        if (isThick) wound.depth = (byte)Mathf.Max(1, wound.depth - 1);
        bonesTorn = 0;
        hitSide = (sbyte)(direction.x < 0f ? -1 : 1);
        bool isCutInHalf = Tear(wound, direction, direction, attack.pieceThrow, Vector2.zero, force.isEndless);
        hitSide = 0;
        if (bonesTorn > 0 && force.attacker != null) Splinter(force.attacker, pose, segment, cell, direction);
        DieFromTear(isCutInHalf);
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
        playerController.BreakCharge();
        lastThrow = blast.push / config.deathThrow;
        bool isEndless = owner != null && owner.GetCardController().Count(CardID.Blood_Moon) > 0;
        bool isThick = cards.Count(CardID.Thick_Skin) > 0;
        bool isCutInHalf = false;
        for (int i = 0; i < blast.count && blast.TryGetHole(out WoundData wound, out Vector2 velocity); i++)
        {
            if (TryDodge(GetWoundDamage(wound))) continue;

            if (isThick) wound.depth = (byte)Mathf.Max(1, wound.depth - 1);
            float speed = velocity.magnitude;
            Vector2 way = velocity / speed;
            isCutInHalf |= Tear(wound, way, way, new FloatRange(speed * 0.6f, speed), velocity * Random.Range(0.3f, 1f), isEndless);
        }

        if (blast.count > 0) DieFromTear(isCutInHalf);
        if (!healthController.IsDead()) playerController.TakeLaunch(playerController.GetMoveState().velocity + blast.push, data.launchTime * blast.share, 0f);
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

    #region CARDS
    // Server only. Bone out of him flies on and cuts whoever is behind
    private void Splinter(PlayerNetworkController attacker, PixelPose pose, BodySegment segment, Vector2Int cell, Vector2 way)
    {
        int copies = attacker.GetCardController().Count(CardID.Splinters);
        if (copies == 0) return;

        int count = Mathf.Min(Mathf.CeilToInt(bonesTorn / 3f), cards.GetConfig().splinters.most);
        Vector2 place = (Vector2)pixelBody.transform.position + PixelBody.GetDrawnPoint(segment, cell + new Vector2(0.5f, 0.5f), pose);
        SpreadBonesRpc(attacker.NetworkObjectId, place, way, 25f, count, copies);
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

        SpreadBonesRpc(owner.NetworkObjectId, pixelBody.transform.position, Vector2.up, 180f, cardConfig.boneBomb.bones * copies, 1f);
    }

    // Everyone sees them, but only the server's hurt
    [Rpc(SendTo.ClientsAndHost)]
    private void SpreadBonesRpc(ulong ownerNumber, Vector2 place, Vector2 way, float spread, int count, float power)
    {
        PlayerNetworkController owner = PlayerNetworkController.All.Find(player => player.NetworkObjectId == ownerNumber);
        if (owner == null) return;

        CardConfig cardConfig = cards.GetConfig();
        cardConfig.boneShards.prefab.SpreadBones(cardConfig.boneShards.attack, owner, place, way, spread, count, power, GetComponent<PlayerNetworkController>());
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

        if (windsUsed < cards.Count(CardID.Second_Wind))
        {
            windsUsed++;
            safeUntil = Time.time + cards.GetConfig().secondWind.safeTime;
            MakeWhole();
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
        BodySegment segment = PixelBody.GetSegment(number);
        if (segment == BodySegment.Weapon || !pixelBody.TryFindNearest(segment, PixelBody.GetCell(number), out BodySegment hit, out Vector2Int cell)) return;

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
            SpawnPiece(piece, share, thrownWay * thrown.GetRandom(), config.pieceSpin).OpenCut(wound, direction, cutVolume);
        }

        blood.Open(pixelBody, pixelBody.GetPose(), wound, direction, bleeding, soaked, pixelBody.transform.position, velocity, isEndless);
        return isCutInHalf;
    }

    // Server only. He's in one of the rays: whatever is in there turns into slag, and burned edges don't bleed
    public void Melt(RectInt area, PlayerNetworkController caller)
    {
        if (IsSafe()) return;

        PixelPose pose = pixelBody.GetPose();
        ushort[] melted = pixelBody.FindInside(pose, area, meltedPlaces);
        if (melted.Length == 0) return;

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

        int bombs = cards.Count(CardID.Bone_Bomb);
        bool isContagious = lastAttacker != null && lastAttacker.IsSpawned && lastAttacker.GetCardController().Count(CardID.Contagious) > 0;
        if (bombs > 0) BurstBones(GetComponent<PlayerNetworkController>(), bombs);
        else if (isContagious) BurstBones(lastAttacker, 1);

        if (weaponController != null) weaponController.Drop(lastThrow * config.deathThrow);
        if (toolController != null) toolController.DropAll(lastThrow * config.deathThrow);

        PiecePixel[] left = pixelBody.ReadPixels();
        pixelBody.SetVisible(false); // What was on it is on the one he leaves behind now
        if (left.Length == 0) return;

        bool wasPushed = Mathf.Abs(lastThrow.x) > 0.1f; // Otherwise he drops to either side
        float way = wasPushed ? Mathf.Sign(lastThrow.x) : Random.value < 0.5f ? -1f : 1f;
        SpawnPiece(left, blood, lastThrow * config.deathThrow, new FloatRange(-60f, 60f)).Topple(way);
    }

    // Metal bones hold everything together, however little is left on them
    private bool IsUseless(BodySegment segment) { return !pixelBody.HasMetalBones() && pixelBody.GetShareLeft(segment) < UselessShare; }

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
        lastAttacker = null;
        safeUntil = 0f;
        acid = 0;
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
    private void SendWoundRpc(WoundData wound, sbyte side)
    {
        AddWound(wound, out _);
        ShowWound(wound, side);
    }

    private void ShowWound(WoundData wound, sbyte side)
    {
        voiceController.TakeWound(wound);
        if (side != 0 && wound.depth > 0) meleeController.FlinchFromWound(wound.size, side > 0);
    }

    [Rpc(SendTo.NotServer)]
    private void SendHealRpc() { ClearWounds(); }
}
