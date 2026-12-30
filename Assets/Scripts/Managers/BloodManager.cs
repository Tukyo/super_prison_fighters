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
    public ushort seed;

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref x);
        serializer.SerializeValue(ref y);
        serializer.SerializeValue(ref velocityX);
        serializer.SerializeValue(ref velocityY);
        serializer.SerializeValue(ref length);
        serializer.SerializeValue(ref seed);
    }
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

        // Server only
        public int x; // BloodStains.Steps
        public int y;
        public int velocityX;
        public int velocityY;
        public int ticks;
        public PixelBody source; // The body it's still leaving
    }

    // A body as it is this tick
    private struct Catcher
    {
        public PixelBody body;
        public Vector2 center; // Pixels
        public Vector2 right;
    }

    // A pixel under the level that lets go of a drop now and then
    private struct Drip
    {
        public int cell;
        public float nextAt;
    }

    private LevelPixels level;
    private BloodStains stains;
    private int gravity; // BloodStains.Steps per tick, every tick
    private int nextDrop;
    private readonly List<SpurtData> newSpurts = new(); // Server only, until the end of the tick
    private readonly List<PixelBody> newSources = new();
    private readonly List<LandingData> newLandings = new();
    private readonly List<int> newDrips = new(); // The pixels they fall from
    private readonly List<Drip> drips = new(); // Server only
    private readonly HashSet<int> dripping = new(); // Their pixels
    private readonly List<Catcher> catchers = new();
    private readonly List<Catcher> nearby = new();
    private readonly List<Drop> drops = new();
    private readonly HashSet<PixelBody> stained = new(); // Bodies that got blood on them since the last frame
    private readonly PixelMesh flying = new();

    private static readonly int DarkID = Shader.PropertyToID("_BloodDark");
    private static readonly int BrightID = Shader.PropertyToID("_BloodBright");
    private static readonly int ThinID = Shader.PropertyToID("_BloodThin");

    public BloodConfig GetConfig() { return config; }
    public BloodStains GetStains() { return stains; }

    void Awake()
    {
        Instance = this;
        level = LevelManager.GetPixels();
        stains = new BloodStains(config, level);

        float ticksPerSecond = 1f / Time.fixedDeltaTime;
        gravity = Mathf.RoundToInt(config.dropGravity / PixelScale.UnitsPerPixel * BloodStains.Steps / (ticksPerSecond * ticksPerSecond));

        flying.Create(GetComponent<MeshFilter>());

        Shader.SetGlobalVector(DarkID, config.darkColor.linear);
        Shader.SetGlobalVector(BrightID, config.brightColor.linear);
        Shader.SetGlobalFloat(ThinID, config.thinStain);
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
    /// Server only, or offline. The point and velocity are in units, the length in pixels. The source is the body it comes out of.
    /// </summary>
    public void AddSpurt(Vector2 point, Vector2 velocity, int length, PixelBody source)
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
            seed = (ushort)UnityEngine.Random.Range(0, ushort.MaxValue)
        });
        newSources.Add(source);
    }

    private static short ToShort(float number) { return (short)Mathf.Clamp(number, short.MinValue, short.MaxValue); }

    void FixedUpdate()
    {
        if (IsSpawned && !IsServer) return; // Offline, as on the title screen, it runs alone

        if (drops.Count > 0) FlyDrops();
        PickDrips();
        if (newSpurts.Count + newLandings.Count + newDrips.Count == 0) return;

        SpurtData[] spurts = newSpurts.ToArray();
        LandingData[] landings = newLandings.ToArray();
        int[] falling = newDrips.ToArray();
        if (IsSpawned) SendBloodRpc(spurts, landings, falling);
        foreach (LandingData landing in landings) Land(landing);
        for (int i = 0; i < spurts.Length; i++) Spill(spurts[i], newSources[i]);
        foreach (int cell in falling) LetGo(cell);

        newSpurts.Clear();
        newSources.Clear();
        newLandings.Clear();
        newDrips.Clear();
    }

    [Rpc(SendTo.NotServer)]
    private void SendBloodRpc(SpurtData[] spurts, LandingData[] landings, int[] falling)
    {
        foreach (LandingData landing in landings) Land(landing);
        foreach (SpurtData spurt in spurts) Spill(spurt, null);
        foreach (int cell in falling) LetGo(cell);
    }

    // The front is the fastest, so the strand stretches, and tears wherever two drops drift apart
    private void Spill(SpurtData spurt, PixelBody source)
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
                shade = (random >> 17 & 255) / 255f,
                x = x,
                y = y,
                velocityX = velocityX,
                velocityY = velocityY,
                source = source
            });
            before += size;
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
            catchers.Add(new Catcher { body = body, center = body.transform.position / PixelScale.UnitsPerPixel, right = body.transform.right });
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
        const float reach = 62f; // Nothing on a body is farther from its middle

        int startCheck = drop.ticks == 0 ? 0 : 1;
        drop.ticks++;
        drop.velocityY -= gravity;
        int checks = BloodStains.CountChecks(drop.velocityX, drop.velocityY);

        nearby.Clear();
        Vector2 from = new Vector2(drop.x, drop.y) / BloodStains.Steps;
        foreach (Catcher catcher in catchers)
        {
            float farthest = reach + checks * 1.5f;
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
                Vector2 away = TurnBack(way, catcher.right);
                if (!catcher.body.TryCatch(away, out int number)) continue;

                if (catcher.body == drop.source)
                {
                    isLeaving = true;
                    continue;
                }

                Vector2 speed = TurnBack(new Vector2(drop.velocityX, drop.velocityY), catcher.right);
                Vector2 drawn = PixelBody.TurnIntoDrawing(catcher.body.GetPose(), PixelBody.GetSegment(number), speed);
                landing = CreateLanding(drop, catcher.body.Owner.NetworkObjectId, number, drawn.x, drawn.y);
                return true;
            }

            if (!isLeaving) drop.source = null;
        }

        drop.x += drop.velocityX;
        drop.y += drop.velocityY;
        landing = default;
        return false;
    }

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
            size = (byte)drop.size
        };
    }

    private void Land(LandingData landing)
    {
        int index = drops.FindIndex(drop => drop.number == landing.drop);
        if (index >= 0) drops.RemoveAt(index);

        uint seed = math.hash(new uint2((uint)landing.drop, 7));
        int volume = landing.size * config.dropVolume;
        if (landing.target == 0)
        {
            int last = stains.Soak(landing.place, landing.velocityX, landing.velocityY, seed, volume);
            if (!IsSpawned || IsServer) StartDripping(last);
            return;
        }

        if (!NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(landing.target, out NetworkObject target)) return;

        PixelBody body = target.GetComponentInChildren<PixelBody>();
        body.Soak(landing.place, landing.velocityX, landing.velocityY, seed, volume, config);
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
        stains.TakeDrop(cell);
        Spill(new SpurtData
        {
            x = (short)(level.origin.x + cell % level.width),
            y = (short)(level.origin.y + cell / level.width - 1),
            length = 1,
            seed = (ushort)math.hash(new uint2((uint)cell, (uint)nextDrop))
        }, null);
    }
    #endregion

    // Server only, or offline
    public void Clear()
    {
        newSpurts.Clear();
        newSources.Clear();
        if (IsSpawned) ClearRpc();
        else ClearAll();
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void ClearRpc() { ClearAll(); }

    private void ClearAll()
    {
        drops.Clear();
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
        foreach (Drop drop in drops)
        {
            bool isFlying = Time.time >= drop.bornAt && Time.time < drop.landsAt;
            if (isFlying) DrawDrop(drop, (Time.time - drop.bornAt) / Time.fixedDeltaTime);
        }

        flying.Upload();
    }

    // A line along its flight while it's still part of the strand, then a block. Always as many pixels as it holds
    private void DrawDrop(Drop drop, float ticks)
    {
        float fall = gravity / (float)BloodStains.Steps;
        Vector2 middle = drop.start + drop.velocity * ticks + Vector2.down * (fall * ticks * (ticks + 1f) * 0.5f); // The same path the server follows
        Vector2 way = drop.velocity + Vector2.down * (fall * ticks);
        float longest = Mathf.Max(0.001f, Mathf.Abs(way.x), Mathf.Abs(way.y));
        bool isLine = ticks < config.gatherTicks || drop.size == 2;

        for (int i = 0; i < drop.size; i++)
        {
            Vector2 offset = isLine ? way / longest * -i : new Vector2(i % 2, i / 2);
            flying.AddBlock(Vector2Int.FloorToInt(middle + offset), Vector2Int.one, default, drop.shade);
        }
    }
    #endregion
}
