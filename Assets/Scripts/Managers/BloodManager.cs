using System.Collections.Generic;
using Unity.Mathematics;
using Unity.Netcode;
using UnityEngine;

// One strand of blood leaving a wound. Every machine breaks it into the same drops and lands them in the same places
public struct SpurtData : INetworkSerializable
{
    public short x; // Pixels from the middle of the world
    public short y;
    public short velocityX; // BloodStains.Steps per tick
    public short velocityY;
    public byte length; // Pixels
    public BloodKind kind;
    public ushort seed;

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref x);
        serializer.SerializeValue(ref y);
        serializer.SerializeValue(ref velocityX);
        serializer.SerializeValue(ref velocityY);
        serializer.SerializeValue(ref length);
        serializer.SerializeValue(ref kind);
        serializer.SerializeValue(ref seed);
    }
}

// A lot of blood bursting apart. Every machine makes the same drops out of it, and each of them lands by itself
public struct SplashData : INetworkSerializable
{
    public short x; // Pixels from the middle of the world
    public short y;
    public sbyte normalX; // Out of the wall it hit. Zero in the air
    public sbyte normalY;
    public ushort pixels; // Of blood
    public short speed; // BloodStains.Steps per tick
    public BloodKind kind;
    public ushort seed;

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref x);
        serializer.SerializeValue(ref y);
        serializer.SerializeValue(ref normalX);
        serializer.SerializeValue(ref normalY);
        serializer.SerializeValue(ref pixels);
        serializer.SerializeValue(ref speed);
        serializer.SerializeValue(ref kind);
        serializer.SerializeValue(ref seed);
    }
}

// Whose blood it is. Only the server knows
public struct BloodOrigin
{
    public PixelBody body; // It has to get off this first
    public PlayerNetworkController bleeder; // Null for nobody's
    public bool isMadeUp; // More than anyone lost
}

// Where a drop ended up. The server decides, because bodies move while it flies
public struct LandingData : INetworkSerializable
{
    public int drop; // Its number
    public ulong target; // The body or gun it hit; 0 for the level and what lies in it
    public int place; // The pixel's number there
    public short velocityX; // BloodStains.Steps per tick; on a body, as in its drawing
    public short velocityY;
    public byte size;
    public BloodKind kind;

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        bool isLevel = target == 0;
        serializer.SerializeValue(ref drop);
        serializer.SerializeValue(ref isLevel);
        if (!isLevel) serializer.SerializeValue(ref target);
        serializer.SerializeValue(ref place);
        serializer.SerializeValue(ref velocityX);
        serializer.SerializeValue(ref velocityY);
        serializer.SerializeValue(ref size);
        serializer.SerializeValue(ref kind);
    }
}

/// <summary>
/// All blood outside of the bodies it came from. Every machine shows the same drops flying, and the server tells what each one hits. From
/// there it soaks in the same way everywhere, so everyone ends up with the same stains.
/// </summary>
[RequireComponent(typeof(MeshFilter))]
[RequireComponent(typeof(MeshRenderer))]
public class BloodManager : NetworkBehaviour
{
    public static BloodManager Instance { get; private set; }

    [Header("References")]
    [SerializeField] private BloodConfig config;

    // One to four pixels that fly together
    private struct Drop
    {
        public int number;
        public Vector2 start; // Pixels
        public Vector2 velocity; // Pixels per tick
        public float bornAt; // When it leaves the wound; the end of a strand comes later
        public float landsAt; // On the level at the latest
        public int size;
        public float shade;
        public BloodKind kind;
        public bool isWave; // Looks like one liquid with the others around it
        public bool hasLanded; // Gone once all landings of this tick are through

        // Server only
        public int x; // BloodStains.Steps
        public int y;
        public int velocityX;
        public int velocityY;
        public int ticks;
        public BloodOrigin origin; // Its body only until it left that
    }

    // A body as it is this tick
    private struct Catcher
    {
        public PixelBody body;
        public Vector2 center; // Pixels
        public Vector2 right;
        public float reach;
    }

    // A pixel under the level that lets go of a drop now and then
    private struct Drip
    {
        public int cell;
        public float nextAt;
    }

    private LevelPixels level;
    private BloodStains stains;
    private HangingBlood hanging;
    private int gravity; // BloodStains.Steps per tick, every tick
    private int nextDrop;
    private readonly List<SpurtData> newSpurts = new(); // Server only, until the end of the tick
    private readonly List<BloodOrigin> newOrigins = new();
    private readonly List<SplashData> newSplashes = new();
    private readonly List<BloodOrigin> splashOrigins = new();
    private readonly List<int> newDrinks = new(); // Pixels of the floor
    private readonly List<LandingData> newLandings = new();
    private readonly List<int> newDrips = new(); // The pixels they fall from
    private readonly List<Drip> drips = new(); // Server only
    private readonly HashSet<int> dripping = new(); // Their pixels
    private readonly List<Catcher> catchers = new();
    private readonly List<Catcher> nearby = new();
    private readonly List<Drop> drops = new();
    private readonly HashSet<PixelBody> stained = new(); // Bodies that got blood on them since the last frame
    private readonly PixelMesh flying = new();
    private readonly List<BloodBlob> blobs = new();
    private BloodWave wave;
    private readonly List<BloodStream> streams = new();

    private static readonly int DarkID = Shader.PropertyToID("_BloodDark");
    private static readonly int BrightID = Shader.PropertyToID("_BloodBright");
    private static readonly int AcidID = Shader.PropertyToID("_AcidColors");
    private static readonly int PoisonID = Shader.PropertyToID("_PoisonColors");
    private static readonly int ThinID = Shader.PropertyToID("_BloodThin");

    public BloodConfig GetConfig() { return config; }
    public BloodStains GetStains() { return stains; }
    public HangingBlood GetHanging() { return hanging; }

    void Awake()
    {
        Instance = this;
        level = LevelManager.GetPixels();
        stains = new BloodStains(config, level);

        float ticksPerSecond = 1f / Time.fixedDeltaTime;
        gravity = Mathf.RoundToInt(config.matter.gravity / PixelScale.UnitsPerPixel * BloodStains.Steps / (ticksPerSecond * ticksPerSecond));

        hanging = new HangingBlood(stains, gravity);
        wave = new BloodWave(level);
        flying.Create(GetComponent<MeshFilter>());

        Shader.SetGlobalVector(DarkID, config.darkColor.linear);
        Shader.SetGlobalVector(BrightID, config.brightColor.linear);
        Shader.SetGlobalFloat(ThinID, config.thinStain);
        Shader.SetGlobalVectorArray(AcidID, System.Array.ConvertAll(config.acidColors, color => (Vector4)color.linear));
        Shader.SetGlobalVectorArray(PoisonID, System.Array.ConvertAll(config.poisonColors, color => (Vector4)color.linear));
    }

    public override void OnDestroy()
    {
        if (Instance == this) Instance = null;
        stains.Remove();
        flying.Remove();
        base.OnDestroy();
    }

    protected override void OnSynchronize<T>(ref BufferSerializer<T> serializer)
    {
        byte[] packed = serializer.IsWriter ? stains.Pack() : null;
        serializer.SerializeValue(ref packed);
        serializer.SerializeValue(ref nextDrop);
        if (!serializer.IsReader) return;

        ClearAll();
        stains.Unpack(packed);
    }

    public override void OnNetworkDespawn() { ClearAll(); }

    #region SPURTS
    /// <summary>
    /// Server only, or offline. The point and velocity are in units, the length in pixels. The origin is whose it is.
    /// </summary>
    public void AddSpurt(Vector2 point, Vector2 velocity, int length, BloodOrigin origin)
    {
        Vector2Int pixel = Vector2Int.FloorToInt(point / PixelScale.UnitsPerPixel);
        Vector2 perTick = velocity * (Time.fixedDeltaTime / PixelScale.UnitsPerPixel * BloodStains.Steps);

        newSpurts.Add(new SpurtData
        {
            x = (short)pixel.x,
            y = (short)pixel.y,
            velocityX = ToShort(perTick.x),
            velocityY = ToShort(perTick.y),
            length = (byte)length,
            kind = GetKind(origin.bleeder),
            seed = (ushort)UnityEngine.Random.Range(0, ushort.MaxValue)
        });
        newOrigins.Add(origin);
    }

    /// <summary>
    /// Server only. The point is in units. The reach is how many pixels to each side it covers on a level floor.
    /// </summary>
    public void AddSplash(Vector2 point, Vector2 normal, int pixels, float reach, BloodOrigin origin)
    {
        Vector2Int pixel = Vector2Int.FloorToInt(point / PixelScale.UnitsPerPixel);
        Vector2Int way = Vector2Int.RoundToInt(normal);
        newSplashes.Add(new SplashData
        {
            x = (short)pixel.x,
            y = (short)pixel.y,
            normalX = (sbyte)way.x,
            normalY = (sbyte)way.y,
            pixels = (ushort)pixels,
            speed = ToShort(Mathf.Sqrt(gravity * reach * BloodStains.Steps)), // Just enough to get that far at 45 degrees
            kind = GetKind(origin.bleeder),
            seed = (ushort)UnityEngine.Random.Range(1, ushort.MaxValue)
        });
        splashOrigins.Add(origin);
    }

    // Server only. Out of one and into the other, see BloodStream
    public void AddStream(Vector2 place, Vector2 way, PlayerNetworkController drinker, int count, float volume, BloodKind kind) { StreamRpc(place, way, drinker.NetworkObjectId, count, volume, kind); }

    [Rpc(SendTo.ClientsAndHost)]
    private void StreamRpc(Vector2 place, Vector2 way, ulong drinker, int count, float volume, BloodKind kind)
    {
        PlayerNetworkController player = PlayerNetworkController.All.Find(other => other.NetworkObjectId == drinker);
        if (player != null) streams.Add(new BloodStream(place, way, player, count, volume, kind));
    }

    public void AddBlob(BloodBlob blob) { blobs.Add(blob); }
    public void RemoveBlob(BloodBlob blob) { blobs.Remove(blob); }

    public static BloodKind GetKind(PlayerNetworkController bleeder)
    {
        if (IsAcid(bleeder)) return BloodKind.Acid;
        return bleeder != null && bleeder.IsSpawned && bleeder.GetDamageController().HasPlague() ? BloodKind.Poison : BloodKind.Blood;
    }

    // Nobody's never is
    public static bool IsAcid(PlayerNetworkController bleeder) { return bleeder != null && bleeder.IsSpawned && bleeder.GetCardController().Count(CardID.Acid_Blood) > 0; }

    private static short ToShort(float number) { return (short)Mathf.Clamp(number, short.MinValue, short.MaxValue); }

    void FixedUpdate()
    {
        bool isDeciding = !IsSpawned || IsServer; // Offline, as on the title screen, it runs alone
        hanging.Update(isDeciding);
        if (!isDeciding) return;

        foreach (PlayerNetworkController player in PlayerNetworkController.All)
        {
            PlayerController controller = player.GetPlayerController();
            if (!controller.IsDead()) hanging.Smear(controller.GetPixelBody(), controller.GetMoveState().velocity);
        }

        if (drops.Count > 0) FlyDrops();
        PickDrips();
        if (newSpurts.Count + newSplashes.Count + newLandings.Count + newDrips.Count + newDrinks.Count == 0) return;

        SpurtData[] spurts = newSpurts.ToArray();
        SplashData[] splashes = newSplashes.ToArray();
        LandingData[] landings = newLandings.ToArray();
        int[] falling = newDrips.ToArray();
        int[] drunk = newDrinks.ToArray();
        if (IsSpawned) SendBloodRpc(spurts, splashes, landings, falling, drunk);
        LandAll(landings);
        for (int i = 0; i < spurts.Length; i++) Spill(spurts[i], newOrigins[i]);
        for (int i = 0; i < splashes.Length; i++) Splash(splashes[i], splashOrigins[i]);
        foreach (int cell in falling) LetGo(cell);
        foreach (int cell in drunk) stains.TakeAll(cell);

        newSpurts.Clear();
        newOrigins.Clear();
        newSplashes.Clear();
        splashOrigins.Clear();
        newLandings.Clear();
        newDrips.Clear();
        newDrinks.Clear();
    }

    [Rpc(SendTo.NotServer)]
    private void SendBloodRpc(SpurtData[] spurts, SplashData[] splashes, LandingData[] landings, int[] falling, int[] drunk)
    {
        LandAll(landings);
        foreach (SpurtData spurt in spurts) Spill(spurt, default);
        foreach (SplashData splash in splashes) Splash(splash, default);
        foreach (int cell in falling) LetGo(cell);
        foreach (int cell in drunk) stains.TakeAll(cell);
    }

    // The front is the fastest, so the strand stretches, and tears wherever two drops drift apart
    private void Spill(SpurtData spurt, BloodOrigin origin)
    {
        const int bendLength = 5; // Pixels between two spots that stray their own way

        int speed = math.max(BloodStains.Steps, math.max(math.abs((int)spurt.velocityX), math.abs((int)spurt.velocityY)));
        for (int before = 0; before < spurt.length;)
        {
            uint random = math.hash(new uint2(spurt.seed, (uint)before));
            int size = math.min(GetDropSize(random), spurt.length - before);

            int along = 256 - before * 256 / spurt.length * config.strandStretch / 100;
            int bend = GetBend(spurt.seed, before / bendLength) * (bendLength - before % bendLength);
            bend += GetBend(spurt.seed, before / bendLength + 1) * (before % bendLength);
            int aside = bend / bendLength * config.strandBend / 100;
            int velocityX = (spurt.velocityX * along - spurt.velocityY * aside) / 256;
            int velocityY = (spurt.velocityY * along + spurt.velocityX * aside) / 256;

            int x = spurt.x * BloodStains.Steps + BloodStains.Steps / 2;
            int y = spurt.y * BloodStains.Steps + BloodStains.Steps / 2;
            float delay = before * BloodStains.Steps / (float)speed; // Ticks until this part has left the wound
            float bornAt = Time.time + delay * Time.fixedDeltaTime;

            drops.Add(new Drop
            {
                number = nextDrop++,
                start = new Vector2(x, y) / BloodStains.Steps,
                velocity = new Vector2(velocityX, velocityY) / BloodStains.Steps,
                bornAt = bornAt,
                landsAt = bornAt + stains.GetFlightTicks(x, y, velocityX, velocityY, gravity) * Time.fixedDeltaTime,
                size = size,
                kind = spurt.kind,
                shade = (random >> 17 & 255) / 255f,
                x = x,
                y = y,
                velocityX = velocityX,
                velocityY = velocityY,
                origin = origin
            });
            before += size;
        }
    }

    // Most of it stays low and comes down everywhere along the floor. The rest goes up. In the air a part of it goes down right away
    private void Splash(SplashData splash, BloodOrigin origin)
    {
        const float lowShare = 0.7f;
        const float highSpeed = 0.64f;
        const float slowShare = 0.2f; // Stays behind, so it isn't hollow
        const float downShare = 0.35f;
        const float spread = 5f; // Pixels
        const int mostPixels = 2; // In one drop. Smaller ones fill the gaps better

        float loudness = Mathf.Sqrt(Mathf.Clamp01((float)splash.pixels / config.loudSplash));
        AudioManager.Instance.PlayAt(config.splashSound, new Vector2(splash.x, splash.y) * PixelScale.UnitsPerPixel, loudness);

        Unity.Mathematics.Random random = new(splash.seed);
        float2 normal = new(splash.normalX, splash.normalY);
        for (int before = 0; before < splash.pixels;)
        {
            int size = math.min(random.NextInt(1, mostPixels + 1), splash.pixels - before);
            before += size;

            bool isLow = random.NextFloat() < lowShare;
            float angle = isLow ? math.asin(random.NextFloat()) * 0.5f : random.NextFloat(0.4f, math.PI * 0.5f); // Low ones land evenly spread
            float side = random.NextBool() ? 1f : -1f;
            float speed = splash.speed * random.NextFloat(0.9f, 1.06f) * (isLow ? 1f : highSpeed);
            speed *= 1f + 0.13f * math.sin(angle * 9f + side) + 0.1f * math.sin(angle * 17f + 2f * side); // Lumps
            if (random.NextFloat() < slowShare) speed *= random.NextFloat(0.25f, 0.9f);

            float2 way = new(side * math.cos(angle), math.sin(angle));
            bool isGoingDown = math.all(normal == 0f) && random.NextFloat() < downShare;
            if (isGoingDown) way.y = -way.y;
            way -= normal * math.min(0f, math.dot(way, normal)) * 2f;

            float2 start = new float2(splash.x, splash.y) + 0.5f + random.NextFloat2Direction() * random.NextFloat(spread);
            int x = (int)(start.x * BloodStains.Steps);
            int y = (int)(start.y * BloodStains.Steps);
            int velocityX = (int)(way.x * speed);
            int velocityY = (int)(way.y * speed);
            drops.Add(new Drop
            {
                number = nextDrop++,
                start = new Vector2(x, y) / BloodStains.Steps,
                velocity = new Vector2(velocityX, velocityY) / BloodStains.Steps,
                bornAt = Time.time,
                landsAt = Time.time + stains.GetFlightTicks(x, y, velocityX, velocityY, gravity) * Time.fixedDeltaTime,
                size = size,
                kind = splash.kind,
                isWave = true,
                shade = random.NextFloat(),
                x = x,
                y = y,
                velocityX = velocityX,
                velocityY = velocityY,
                origin = origin
            });
        }
    }

    private static int GetDropSize(uint random)
    {
        uint pick = random >> 24 & 7;
        return pick < 2 ? 1 : pick < 5 ? 2 : 4;
    }

    // -256 to 255
    private static int GetBend(ushort seed, int spot) { return (int)(math.hash(new uint3(seed, (uint)spot, 1)) & 511) - 256; }
    #endregion

    #region LANDING
    // Server only
    private void FlyDrops()
    {
        catchers.Clear();
        foreach (PixelBody body in PixelBody.All)
        {
            if (!body.IsVisible() || body.Owner == null || !body.Owner.IsSpawned) continue;
            catchers.Add(new Catcher { body = body, center = body.transform.position / PixelScale.UnitsPerPixel, right = body.transform.right, reach = body.GetCatchReach() });
        }

        for (int i = drops.Count - 1; i >= 0; i--)
        {
            Drop drop = drops[i];
            if (Time.time < drop.bornAt) continue;

            if (TryHit(ref drop, out LandingData landing)) newLandings.Add(landing);
            else if (drop.ticks > BloodStains.MostTicks) drops.RemoveAt(i);
            else drops[i] = drop;
        }
    }

    // One tick further
    private bool TryHit(ref Drop drop, out LandingData landing)
    {
        int startCheck = drop.ticks == 0 ? 0 : 1;
        drop.ticks++;
        drop.velocityY -= gravity;
        int checks = BloodStains.CountChecks(drop.velocityX, drop.velocityY);

        nearby.Clear();
        Vector2 from = new Vector2(drop.x, drop.y) / BloodStains.Steps;
        foreach (Catcher catcher in catchers)
        {
            float farthest = catcher.reach + checks * 1.5f;
            if ((catcher.center - from).sqrMagnitude < farthest * farthest) nearby.Add(catcher);
        }

        bool isLeaving = false;
        for (int i = startCheck; i <= checks; i++)
        {
            int x = drop.x + drop.velocityX * i / checks;
            int y = drop.y + drop.velocityY * i / checks;

            if (level.TryGetCell(x >> 8, y >> 8, out int cell) && (level.solid[cell] || MatterManager.Instance.IsLying(cell)))
            {
                landing = CreateLanding(drop, 0, cell, drop.velocityX, drop.velocityY);
                return true;
            }

            isLeaving = false;
            foreach (Catcher catcher in nearby)
            {
                Vector2 way = new Vector2(x, y) / BloodStains.Steps - catcher.center;
                if (way.sqrMagnitude > catcher.reach * catcher.reach) continue; // Most of its path is farther out than the body reaches

                Vector2 away = TurnBack(way, catcher.right);
                if (!catcher.body.TryCatch(away, out int number)) continue;

                bool isOwn = drop.origin.bleeder != null && drop.origin.bleeder.GetPlayerController().GetPixelBody() == catcher.body;
                if (catcher.body.IsSlick(drop.kind, isOwn)) continue;
                if (catcher.body == drop.origin.body)
                {
                    isLeaving = true;
                    continue;
                }

                Vector2 speed = TurnBack(new Vector2(drop.velocityX, drop.velocityY), catcher.right);
                Vector2 drawn = PixelBody.TurnIntoDrawing(catcher.body.GetPose(), PixelBody.GetSegment(number), speed);
                landing = CreateLanding(drop, catcher.body.Owner.NetworkObjectId, number, drawn.x, drawn.y);
                React(drop, catcher.body, number);
                return true;
            }

            if (!isLeaving) drop.origin.body = null;
        }

        drop.x += drop.velocityX;
        drop.y += drop.velocityY;
        landing = default;
        return false;
    }

    // Server only. Some people drink it, and some blood burns
    private void React(Drop drop, PixelBody body, int number)
    {
        PlayerNetworkController hit = PlayerNetworkController.All.Find(player => player.GetPlayerController().GetPixelBody() == body);
        PlayerNetworkController bleeder = drop.origin.bleeder;
        if (hit == null || hit == bleeder || hit.GetPlayerController().IsDead()) return;

        PlayerCardController cards = hit.GetCardController();
        float share = cards.GetStat(StatID.Blood_Drinking, 0f) * (drop.origin.isMadeUp ? cards.GetConfig().vampire.leakyShare : 1f);
        if (share > 0f) hit.GetDamageController().Drink(drop.size * config.dropVolume * share);

        if (IsAcid(bleeder)) hit.GetDamageController().Corrode(number, drop.size, bleeder.GetCardController());
        if (bleeder != null && bleeder.IsSpawned) hit.GetDamageController().TouchPlague(bleeder.GetDamageController().GetPlagueOwner(), drop.size);
    }

    // Server only
    public void TakeOffFloor(int cell) { newDrinks.Add(cell); }

    // To how something lies that has been turned
    private static Vector2 TurnBack(Vector2 way, Vector2 right) { return new Vector2(Vector2.Dot(way, right), way.y * right.x - way.x * right.y); }

    private static LandingData CreateLanding(Drop drop, ulong target, int place, float velocityX, float velocityY)
    {
        return new LandingData
        {
            drop = drop.number,
            target = target,
            place = place,
            velocityX = ToShort(velocityX),
            velocityY = ToShort(velocityY),
            size = (byte)drop.size,
            kind = drop.kind
        };
    }

    private void LandAll(LandingData[] landings)
    {
        if (landings.Length == 0) return;

        foreach (LandingData landing in landings) Land(landing);
        drops.RemoveAll(drop => drop.hasLanded); // All at once, because a big wave has thousands
    }

    // Their numbers only ever go up along the list. Less than 0 when it isn't there
    private int FindDrop(int number)
    {
        int first = 0;
        int last = drops.Count - 1;
        while (first <= last)
        {
            int middle = (first + last) / 2;
            int found = drops[middle].number;
            if (found == number) return middle;
            if (found < number) first = middle + 1;
            else last = middle - 1;
        }

        return -1;
    }

    private void Land(LandingData landing)
    {
        int index = FindDrop(landing.drop);
        if (index >= 0)
        {
            Drop landed = drops[index];
            landed.hasLanded = true;
            drops[index] = landed;
        }

        uint seed = math.hash(new uint2((uint)landing.drop, 7));
        int volume = landing.size * config.dropVolume;
        if (landing.target == 0)
        {
            int last = stains.Soak(landing.place, landing.velocityX, landing.velocityY, seed, volume, landing.kind);
            if (!IsSpawned || IsServer) StartDripping(last);
            return;
        }

        if (!NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(landing.target, out NetworkObject target)) return;

        PixelBody body = target.GetComponentInChildren<PixelBody>();
        body.Soak(landing.place, landing.velocityX, landing.velocityY, seed, volume, landing.kind, config);
        stained.Add(body);
    }

    #region DRIPPING
    // Server only, or offline
    private void StartDripping(int cell)
    {
        if (stains.CanDrip(cell) && dripping.Add(cell)) drips.Add(new Drip { cell = cell, nextAt = Time.time + config.dripDelay.GetRandom() });
    }

    // It goes on until the pixel has nothing left to spare
    private void PickDrips()
    {
        for (int i = drips.Count - 1; i >= 0; i--)
        {
            Drip drip = drips[i];
            if (Time.time < drip.nextAt) continue;

            if (!stains.CanDrip(drip.cell))
            {
                dripping.Remove(drip.cell);
                drips.RemoveAt(i);
                continue;
            }

            newDrips.Add(drip.cell);
            drip.nextAt = Time.time + config.dripDelay.GetRandom();
            drips[i] = drip;
        }
    }

    // Takes one drop out of the pixel, and lets it fall from right under it
    private void LetGo(int cell)
    {
        BloodKind kind = stains.GetKind(cell);
        stains.TakeDrop(cell);
        Spill(new SpurtData
        {
            x = (short)(level.origin.x + cell % level.width),
            y = (short)(level.origin.y + cell / level.width - 1),
            length = 1,
            kind = kind,
            seed = (ushort)math.hash(new uint2((uint)cell, (uint)nextDrop))
        }, default);
    }
    #endregion

    // Server only, or offline
    public void Clear()
    {
        newSpurts.Clear();
        newOrigins.Clear();
        newSplashes.Clear();
        splashOrigins.Clear();
        newDrinks.Clear();
        if (IsSpawned) ClearRpc();
        else ClearAll();
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void ClearRpc() { ClearAll(); }

    private void ClearAll()
    {
        drops.Clear();
        streams.Clear();
        hanging.Clear();
        drips.Clear();
        dripping.Clear();
        flying.Clear();
        flying.Upload();
        stains.Clear();
    }
    #endregion

    #region SHOWING
    void LateUpdate()
    {
        foreach (PixelBody body in stained)
        {
            if (body != null) body.UploadStains();
        }

        stained.Clear();
        stains.Upload();
        DrawDrops();
    }

    private void DrawDrops()
    {
        flying.Clear();
        wave.Clear();
        foreach (Drop drop in drops)
        {
            bool isFlying = Time.time >= drop.bornAt && Time.time < drop.landsAt;
            if (isFlying) DrawDrop(in drop, (Time.time - drop.bornAt) / Time.fixedDeltaTime);
        }

        foreach (BloodStream stream in streams)
        {
            stream.Update(Time.deltaTime, IsServer);
            stream.Draw(wave);
        }

        streams.RemoveAll(stream => stream.IsOver());
        wave.Draw(flying);
        foreach (BloodBlob blob in blobs) blob.Draw(flying);
        hanging.Draw(flying);
        flying.Upload();
    }

    // For its shader. Above 1 it shines, and every other kind is 2 more
    public static float GetShade(float shade, BloodKind kind) { return shade + 2f * (int)kind; }

    // A line along its flight while it's still part of the strand, then a block. Always as many pixels as it holds
    private void DrawDrop(in Drop drop, float ticks)
    {
        float fall = gravity / (float)BloodStains.Steps;
        Vector2 middle = drop.start + drop.velocity * ticks + Vector2.down * (fall * ticks * (ticks + 1f) * 0.5f); // The same path the server follows
        Vector2 way = drop.velocity + Vector2.down * (fall * ticks);
        float longest = Mathf.Max(0.001f, Mathf.Abs(way.x), Mathf.Abs(way.y));
        bool isLine = ticks < config.gatherTicks || drop.size == 2;

        for (int i = 0; i < drop.size; i++)
        {
            Vector2 offset = isLine ? way / longest * -i : new Vector2(i % 2, i / 2);
            Vector2Int pixel = Vector2Int.FloorToInt(middle + offset);
            if (drop.isWave) wave.Add(pixel, drop.shade, drop.kind);
            else flying.AddBlock(pixel, Vector2Int.one, default, GetShade(drop.shade, drop.kind));
        }
    }
    #endregion
}
