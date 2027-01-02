using System.Collections.Generic;
using Unity.Mathematics;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Rendering;

// A bullet going through matter that lies around
public struct KnockData : INetworkSerializable
{
    public short fromX; // Pixels from the middle of the world
    public short fromY;
    public short toX;
    public short toY;
    public short velocityX; // The fastest a pixel can leave, in MatterGrid.Steps per tick
    public short velocityY;
    public byte radius;
    public ushort seed;

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref fromX);
        serializer.SerializeValue(ref fromY);
        serializer.SerializeValue(ref toX);
        serializer.SerializeValue(ref toY);
        serializer.SerializeValue(ref velocityX);
        serializer.SerializeValue(ref velocityY);
        serializer.SerializeValue(ref radius);
        serializer.SerializeValue(ref seed);
    }
}

// A blast throws everything around that it gets to
public struct BlastData : INetworkSerializable
{
    public Vector2Int place; // Pixels from the middle of the world
    public short reach; // Pixels
    public short push; // What water right next to it gets, in MatterGrid.Steps per tick
    public byte lift; // Parts of 256. How much of that also goes up
    public ushort seed;

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref place);
        serializer.SerializeValue(ref reach);
        serializer.SerializeValue(ref push);
        serializer.SerializeValue(ref lift);
        serializer.SerializeValue(ref seed);
    }

    // Whole numbers, so everyone gets the same. It lies on something, so what would push it down throws it up instead
    public readonly Vector2Int GetVelocity(Vector2Int away, int steps, int blastShare, uint random)
    {
        int most = reach * BlastMap.Steps;
        int strength = push * (most - steps) / most * blastShare / 256;
        strength = strength * (150 + (int)(random & 127)) / 256;
        int aside = (int)(random >> 8 & 127) - 64;

        int length = math.max(16, (int)math.sqrt((away.x * away.x + away.y * away.y) * 256f)); // In sixteenths of a pixel
        int velocityX = strength * 16 * away.x / length;
        int velocityY = strength * 16 * math.abs(away.y) / length + strength * lift / 256;
        return new Vector2Int(velocityX + velocityY * aside / 256, velocityY + math.abs(velocityX) * aside / 512);
    }
}

// Everything lying there turns into slag
public struct MeltData : INetworkSerializable
{
    public RectInt area; // Pixels from the middle of the world
    public ushort seed;

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        Vector2Int corner = area.position;
        Vector2Int size = area.size;
        serializer.SerializeValue(ref corner);
        serializer.SerializeValue(ref size);
        area = new RectInt(corner, size);
        serializer.SerializeValue(ref seed);
    }
}

/// <summary>
/// Every loose pixel that isn't blood. Like with stains, a clump is followed to where it ends up the moment it's known, so the result only
/// depends on the order things came off in, which is the same for everyone. What you see flying then catches up.
/// </summary>
[RequireComponent(typeof(MeshFilter))]
[RequireComponent(typeof(MeshRenderer))]
public class MatterManager : NetworkBehaviour
{
    public static MatterManager Instance { get; private set; }

    [Header("References")]
    [SerializeField] private MatterConfig config;
    [SerializeField] private BloodConfig bloodConfig;
    [SerializeField] private MeshFilter lyingMesh; // Drawn behind the players, unlike what flies

    private class Flight
    {
        public ClumpData clump;
        public ClumpStep[] path;
        public int[] cells; // Where it ends up
        public float bornAt;
        public List<ClumpImpact> impacts; // Null when it makes no sound
        public int heard; // How many of those already sounded
        public bool isHot; // Molten
        public float glowTime; // Seconds until it has its own color, 0 when it's cold
    }

    private LevelPixels level;
    private MatterGrid grid;
    private MatterMotion[] motions; // By MaterialID
    private uint[] shown; // Follows the grid once things have visibly landed
    private bool isChanged;
    private Texture2D texture;

    private readonly List<ClumpData> newClumps = new(); // Server only, until the end of the tick
    private readonly List<KnockData> newKnocks = new();
    private readonly List<MeltData> newMelts = new();
    private readonly List<BlastData> newBlasts = new();
    private readonly List<Vector2Int> newEaten = new();
    private readonly List<Vector2Int> newSlag = new(); // Pixels that melted off a body or a weapon
    private readonly List<Flight> flights = new();
    private readonly PixelMesh flying = new();
    private readonly List<WeaponPieces> broken = new(); // Weapons on their way back together
    private bool wasDrawn;
    private readonly List<int> cells = new();
    private readonly List<int> around = new();

    private static readonly int MatterID = Shader.PropertyToID("_Matter");
    private static readonly int AreaID = Shader.PropertyToID("_MatterArea");

    public MatterGrid GetGrid() { return grid; }
    public bool HasFlights() { return flights.Count > 0; }
    public void AddPieces(WeaponPieces pieces) { broken.Add(pieces); }
    public void RemovePieces(WeaponPieces pieces) { broken.Remove(pieces); }
    public bool IsLying(int cell) { return shown[cell] != 0; } // And visibly there, not still on its way

    void Awake()
    {
        Instance = this;
        level = LevelManager.GetPixels();
        grid = new MatterGrid(level);
        shown = new uint[level.Count];

        motions = new MatterMotion[System.Enum.GetValues(typeof(MaterialID)).Length];
        foreach (MaterialRegistry.Entry entry in config.materials.entries) motions[(int)entry.id] = new MatterMotion(entry.data, config, bloodConfig.matterCapacity);

        texture = new Texture2D(level.width, level.height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        isChanged = true;
        Upload();
        Shader.SetGlobalTexture(MatterID, texture);
        Shader.SetGlobalVector(AreaID, new Vector4(level.origin.x, level.origin.y, level.width, level.height));

        flying.Create(GetComponent<MeshFilter>());
        PixelMesh lying = new();
        lying.Create(lyingMesh);
        lying.AddBlock(level.origin, new Vector2Int(level.width, level.height), default, 0f);
        lying.Upload();
    }

    public override void OnDestroy()
    {
        if (Instance == this) Instance = null;
        Destroy(texture);
        Destroy(lyingMesh.sharedMesh);
        flying.Remove();
        base.OnDestroy();
    }

    protected override void OnSynchronize<T>(ref BufferSerializer<T> serializer)
    {
        byte[] packed = serializer.IsWriter ? grid.Pack() : null;
        serializer.SerializeValue(ref packed);
        if (!serializer.IsReader) return;

        ClearAll();
        grid.Unpack(packed);
        ShowAll();
    }

    public override void OnNetworkDespawn() { ClearAll(); }

    #region COMING OFF
    /// <summary>
    /// Server only. Lets go of pixels torn off a body, from where they were on it.
    /// </summary>
    public void Throw(List<MatterPixel> pixels, PixelPose pose, Vector2 center, Vector2 velocity, Vector2 direction)
    {
        foreach (List<int> members in ClumpData.Divide(pixels, config.materials, (uint)UnityEngine.Random.Range(1, int.MaxValue)))
        {
            MatterPixel first = pixels[members[0]];
            MaterialData data = config.materials.Get(MatterColors.GetMaterial(first.color));

            Vector2 way = UnityEngine.Random.value < data.throughShare ? direction : -direction;
            way = Quaternion.Euler(0f, 0f, UnityEngine.Random.Range(-data.spread, data.spread)) * way;
            Vector2 thrown = velocity + way * data.speed.GetRandom() + Vector2.up * config.lift.GetRandom();

            // On a bent limb it starts at the nearest quarter turn, so its pixels stay whole
            BodySegment segment = PixelBody.GetGroupSegment(first.group);
            int turn = Mathf.RoundToInt(pose.GetAngle(segment) / 90f);
            Vector2 point = center + PixelBody.GetDrawnPoint(segment, first.cell + new Vector2(0.5f, 0.5f), pose);
            Vector2Int start = Vector2Int.FloorToInt(point / PixelScale.UnitsPerPixel);

            ClumpData clump = CreateClump(start, members.Count, ToShort(MatterGrid.ToSteps(thrown.x)), ToShort(MatterGrid.ToSteps(thrown.y)), (uint)UnityEngine.Random.Range(0, 256));
            for (int i = 0; i < members.Count; i++)
            {
                Vector2Int offset = ClumpData.Turn(pixels[members[i]].cell - first.cell, turn);
                clump.SetOffset(i, pose.facing < 0f ? -offset.x : offset.x, offset.y);
                clump.colors[i] = pixels[members[i]].color;
                clump.blood[i] = pixels[members[i]].blood;
            }

            newClumps.Add(clump);
        }
    }

    /// <summary>
    /// Server only. Something of metal breaks into its pixels, from where they are. The speed is in units.
    /// </summary>
    public void Shatter(List<Vector2Int> places, Vector2 velocity, float spread)
    {
        foreach (Vector2Int place in places)
        {
            Vector2 thrown = velocity + UnityEngine.Random.insideUnitCircle * spread;
            byte shade = (byte)UnityEngine.Random.Range(95, 175);
            ClumpData clump = CreateClump(place, 1, ToShort(MatterGrid.ToSteps(thrown.x)), ToShort(MatterGrid.ToSteps(thrown.y)), (uint)UnityEngine.Random.Range(0, 256));
            clump.SetOffset(0, 0, 0);
            clump.colors[0] = MatterColors.Pack(new Color32(shade, shade, (byte)(shade + 8), 255), MaterialID.Metal);
            newClumps.Add(clump);
        }
    }

    /// <summary>
    /// Server only. A needle of hardened blood breaks on a wall. The place is in units.
    /// </summary>
    public void Crumble(Vector2 place, Vector2 normal, ScabSettings settings)
    {
        Vector2Int start = Vector2Int.FloorToInt((place + normal * PixelScale.UnitsPerPixel) / PixelScale.UnitsPerPixel);
        int count = settings.crumbs.GetRandom();
        for (int i = 0; i < count; i++)
        {
            Vector2 thrown = normal * UnityEngine.Random.Range(1f, 4f) + UnityEngine.Random.insideUnitCircle * 2.5f;
            ClumpData clump = CreateClump(start, 1, ToShort(MatterGrid.ToSteps(thrown.x)), ToShort(MatterGrid.ToSteps(thrown.y)), (uint)UnityEngine.Random.Range(0, 256));
            clump.SetOffset(0, 0, 0);
            clump.colors[0] = MatterColors.Pack(Color.Lerp(settings.darkCrumb, settings.lightCrumb, UnityEngine.Random.value), MaterialID.Scab);
            newClumps.Add(clump);
        }
    }

    /// <summary>
    /// Server only. Hot metal flies out in all directions, one pixel of each color. The speed is in units.
    /// </summary>
    public void Burst(Vector2 place, List<Color32> colors, FloatRange speed)
    {
        Vector2Int start = Vector2Int.FloorToInt(place / PixelScale.UnitsPerPixel);
        foreach (Color32 color in colors)
        {
            Vector2 thrown = UnityEngine.Random.insideUnitCircle.normalized * speed.GetRandom();
            thrown.y = Mathf.Abs(thrown.y); // Mostly off the floor anyway
            ClumpData clump = CreateClump(start, 1, ToShort(MatterGrid.ToSteps(thrown.x)), ToShort(MatterGrid.ToSteps(thrown.y)), (uint)UnityEngine.Random.Range(0, 256));
            clump.SetOffset(0, 0, 0);
            clump.colors[0] = MatterColors.Pack(color, MaterialID.Metal);
            clump.isHot = true;
            newClumps.Add(clump);
        }
    }

    /// <summary>
    /// Server only. Lets a whole drawing fall, such as a shell. The place is its middle.
    /// </summary>
    public void Eject(LoosePieceData piece, Vector2 place, Vector2 velocity)
    {
        Vector2Int middle = piece.size / 2;
        List<int> filled = new();
        for (int i = 0; i < piece.pixels.Length; i++)
        {
            if (piece.pixels[i].a != 0) filled.Add(i);
        }

        Vector2Int start = Vector2Int.FloorToInt(place / PixelScale.UnitsPerPixel);
        ClumpData clump = CreateClump(start, filled.Count, ToShort(MatterGrid.ToSteps(velocity.x)), ToShort(MatterGrid.ToSteps(velocity.y)), (uint)UnityEngine.Random.Range(0, 256));
        for (int i = 0; i < filled.Count; i++)
        {
            clump.SetOffset(i, filled[i] % piece.size.x - middle.x, filled[i] / piece.size.x - middle.y);
            clump.colors[i] = MatterColors.Pack(piece.pixels[filled[i]], piece.material);
        }

        newClumps.Add(clump);
    }

    /// <summary>
    /// Server only. Knocks away what lies in the path of a bullet, and around where it stops.
    /// </summary>
    public void Knock(Vector2 from, Vector2 to, Vector2 direction, bool isStopped)
    {
        if (!IsSpawned || !IsServer) return;

        AddKnock(from, to, direction, config.pathRadius);
        if (isStopped) AddKnock(to, to, direction, config.hitRadius);
    }

    /// <summary>
    /// If a clump with at least that many pixels is flying there. The distance gets shorter then. What lies around is in the background,
    /// so it never counts.
    /// </summary>
    public bool IsInTheWay(Vector2 start, Vector2 way, float radius, int smallest, ref float distance)
    {
        Vector2 from = start / PixelScale.UnitsPerPixel;
        float reach = radius / PixelScale.UnitsPerPixel;
        float nearest = distance / PixelScale.UnitsPerPixel;
        bool isFound = false;
        foreach (Flight flight in flights)
        {
            int tick = Mathf.FloorToInt((Time.time - flight.bornAt) / Time.fixedDeltaTime);
            if (flight.clump.colors.Length < smallest || tick < 0 || tick >= flight.path.Length - 1) continue;

            ClumpStep step = flight.path[tick];
            for (int i = 0; i < flight.clump.colors.Length; i++)
            {
                Vector2 away = new Vector2Int(step.x, step.y) + flight.clump.GetOffset(i, step.turn) + Vector2.one * 0.5f - from;
                float along = Vector2.Dot(away, way);
                if (along < 0f || along > nearest || Mathf.Abs(Vector2.Dot(away, Vector2.Perpendicular(way))) > reach) continue;

                nearest = along;
                isFound = true;
            }
        }

        distance = nearest * PixelScale.UnitsPerPixel;
        return isFound;
    }

    // Server only
    public void Melt(RectInt area, ushort seed) { newMelts.Add(new MeltData { area = area, seed = seed }); }

    // Server only
    public void Blast(BlastMap map, ExplosionData data)
    {
        newBlasts.Add(new BlastData
        {
            place = map.start,
            reach = (short)map.reach,
            push = ToShort(MatterGrid.ToSteps(data.push)),
            lift = (byte)Mathf.RoundToInt(data.lift * 255f),
            seed = (ushort)UnityEngine.Random.Range(0, ushort.MaxValue)
        });
    }

    // Server only. That part of them drips down from there as slag
    public void AddSlag(List<Vector2Int> pixels, float share)
    {
        foreach (Vector2Int pixel in pixels)
        {
            if (UnityEngine.Random.value < share) newSlag.Add(pixel);
        }
    }

    private void AddKnock(Vector2 from, Vector2 to, Vector2 direction, int radius)
    {
        Vector2Int start = Vector2Int.FloorToInt(from / PixelScale.UnitsPerPixel);
        Vector2Int end = Vector2Int.FloorToInt(to / PixelScale.UnitsPerPixel);
        if (!grid.HasAny(start, end, radius)) return;

        float speed = MatterGrid.ToSteps(config.knockSpeed.GetRandom());
        newKnocks.Add(new KnockData
        {
            fromX = (short)start.x,
            fromY = (short)start.y,
            toX = (short)end.x,
            toY = (short)end.y,
            velocityX = ToShort(direction.x * speed),
            velocityY = ToShort((Mathf.Abs(direction.y) * 0.5f + config.knockLift) * speed), // Up, because it came from the floor
            radius = (byte)radius,
            seed = (ushort)UnityEngine.Random.Range(0, ushort.MaxValue)
        });
    }

    /// <summary>
    /// Offline only, for this machine alone. It can come off later: then only its flight is worked out now.
    /// </summary>
    public void Launch(ClumpData clump, float bornAt) { Fly(clump, bornAt); }

    // Everything in the air lies where it was going to land
    public void FinishFlights()
    {
        foreach (Flight flight in flights)
        {
            foreach (int cell in flight.cells) Show(cell);
        }

        flights.Clear();
        flying.Clear();
        flying.Upload();
    }

    private static ClumpData CreateClump(Vector2Int start, int size, short velocityX, short velocityY, uint seed)
    {
        return new ClumpData
        {
            x = (short)start.x,
            y = (short)start.y,
            velocityX = velocityX,
            velocityY = velocityY,
            seed = (byte)seed,
            offsets = new byte[size],
            colors = new uint[size],
            blood = new ushort[size]
        };
    }

    private static short ToShort(float number) { return (short)Mathf.Clamp(number, short.MinValue, short.MaxValue); }
    #endregion

    #region UNDERFOOT
    // How many pixels of these lie at someone's feet
    public int CountLying(Vector2 feet, float reach, MaterialID[] materials)
    {
        int count = 0;
        foreach (int cell in ListAround(feet, reach, 0, 3))
        {
            if (shown[cell] != 0 && System.Array.IndexOf(materials, MatterColors.GetMaterial(shown[cell])) >= 0) count++;
        }

        return count;
    }

    // How soaked the ground is, as a part of what it can hold
    public float GetGroundBlood(Vector2 feet, float reach)
    {
        int capacity = BloodManager.Instance.GetConfig().pixelCapacity;
        int count = 0;
        float blood = 0f;
        foreach (int cell in ListAround(feet, reach, -3, -1))
        {
            bool isTop = level.solid[cell] && cell + level.width < level.Count && !level.solid[cell + level.width];
            if (!isTop) continue;

            count++;
            blood += Mathf.Min(1f, BloodAmount.GetVolume(level.blood[cell]) / (float)capacity);
        }

        return count > 0 ? blood / count : 0f;
    }

    // The wettest pixel under someone's feet
    public bool TryFindGroundBlood(Vector2 feet, float reach, out int found, out int volume)
    {
        found = 0;
        volume = 0;
        foreach (int cell in ListAround(feet, reach, -4, 1))
        {
            if (BloodAmount.GetVolume(level.blood[cell]) <= volume) continue;

            found = cell;
            volume = BloodAmount.GetVolume(level.blood[cell]);
        }

        return volume > 0;
    }

    // Server only. One pixel of flesh or organ that lies there, if there is any
    public bool TryEat(Vector2 feet, float reach)
    {
        foreach (int cell in ListAround(feet, reach, 0, 6))
        {
            if (shown[cell] == 0 || grid.Get(cell) == 0) continue;

            MaterialID material = MatterColors.GetMaterial(grid.Get(cell));
            Vector2Int pixel = new Vector2Int(cell % level.width, cell / level.width) + level.origin;
            if (material != MaterialID.Flesh && material != MaterialID.Organ || newEaten.Contains(pixel)) continue;

            newEaten.Add(pixel);
            return true;
        }

        return false;
    }

    /// <summary>
    /// Whatever lies there and has a sound makes it, very softly.
    /// </summary>
    public void Rattle(Vector2 feet, float reach)
    {
        foreach (int cell in ListAround(feet, reach, 0, 3))
        {
            if (shown[cell] == 0) continue;

            CollisionSoundData sound = config.materials.Get(MatterColors.GetMaterial(shown[cell])).sound;
            if (sound == null) continue;

            AudioManager.Instance.PlayCollision(sound, MaterialID.Stone, feet, sound.speeds.Min);
            return;
        }
    }

    // Pixels up or down from the feet
    private List<int> ListAround(Vector2 feet, float reach, int from, int to)
    {
        around.Clear();
        Vector2Int middle = Vector2Int.RoundToInt(feet / PixelScale.UnitsPerPixel);
        for (int y = from; y <= to; y++)
        {
            for (int x = -Mathf.RoundToInt(reach); x <= reach; x++)
            {
                if (level.TryGetCell(middle.x + x, middle.y + y, out int cell)) around.Add(cell);
            }
        }

        return around;
    }
    #endregion

    #region EVERY MACHINE
    void FixedUpdate()
    {
        if (!IsSpawned || !IsServer || newClumps.Count + newKnocks.Count + newMelts.Count + newBlasts.Count + newSlag.Count + newEaten.Count == 0) return;

        ClumpData[] clumps = newClumps.ToArray();
        KnockData[] knocks = newKnocks.ToArray();
        MeltData[] melts = newMelts.ToArray();
        BlastData[] blasts = newBlasts.ToArray();
        Vector2Int[] slag = newSlag.ToArray();
        Vector2Int[] eaten = newEaten.ToArray();
        newEaten.Clear();
        newClumps.Clear();
        newKnocks.Clear();
        newMelts.Clear();
        newBlasts.Clear();
        newSlag.Clear();
        SendInParts(clumps, knocks, melts, blasts, slag, eaten);
        Apply(clumps, knocks, melts, blasts, slag, eaten);
    }

    // One message can't hold everything that comes off several people at once. The parts are applied in the same order as here
    private void SendInParts(ClumpData[] clumps, KnockData[] knocks, MeltData[] melts, BlastData[] blasts, Vector2Int[] slag, Vector2Int[] eaten)
    {
        const int mostPixels = 2000; // About 20 KB

        int first = 0;
        int pixels = 0;
        for (int i = 0; i < clumps.Length; i++)
        {
            pixels += clumps[i].colors.Length;
            if (pixels < mostPixels || i == clumps.Length - 1) continue;

            SendMatterRpc(clumps[first..(i + 1)], new KnockData[0], new MeltData[0], blasts, new Vector2Int[0], new Vector2Int[0]);
            blasts = new BlastData[0];
            first = i + 1;
            pixels = 0;
        }

        SendMatterRpc(clumps[first..], knocks, melts, blasts, slag, eaten);
    }

    [Rpc(SendTo.NotServer)]
    private void SendMatterRpc(ClumpData[] clumps, KnockData[] knocks, MeltData[] melts, BlastData[] blasts, Vector2Int[] slag, Vector2Int[] eaten) { Apply(clumps, knocks, melts, blasts, slag, eaten); }

    private void Apply(ClumpData[] clumps, KnockData[] knocks, MeltData[] melts, BlastData[] blasts, Vector2Int[] slag, Vector2Int[] eaten)
    {
        foreach (BlastData blast in blasts) ThrowAround(blast); // Before anything new lands, because that already flies
        foreach (ClumpData clump in clumps) Fly(clump, Time.time);
        foreach (KnockData knock in knocks) Scatter(knock);
        foreach (MeltData melt in melts) MeltArea(melt);
        foreach (Vector2Int pixel in slag) Drip(pixel, 0);
        foreach (Vector2Int pixel in eaten) TakeOutArea(new RectInt(pixel, Vector2Int.one));
    }

    private List<MatterPixel> TakeOutArea(RectInt area)
    {
        cells.Clear();
        List<MatterPixel> pixels = grid.TakeArea(area, MaterialID.Slag, cells);
        ShowTaken();
        return pixels;
    }

    private void MeltArea(MeltData melt)
    {
        foreach (MatterPixel pixel in TakeOutArea(melt.area)) Drip(pixel.cell, melt.seed);
    }

    // Its color, its way down and when it lets go come from its place, so they're the same for everyone
    private void Drip(Vector2Int pixel, int seed)
    {
        const int mostAside = 200; // MatterGrid.Steps per tick

        MeltRayConfig melting = MeltRayManager.Instance.GetConfig();
        uint random = math.hash(new int3(pixel.x, pixel.y, seed));
        Color32 color = melting.slagColors[random % (uint)melting.slagColors.Length];
        short aside = (short)((int)(random >> 4 & 1023) * mostAside * 2 / 1023 - mostAside);
        ClumpData clump = CreateClump(pixel, 1, aside, 0, random >> 16 & 255);
        clump.SetOffset(0, 0, 0);
        clump.colors[0] = MatterColors.Pack(color, MaterialID.Slag);
        Fly(clump, Time.time + (random >> 24) / 255f * melting.mostDelay);
        flights[^1].isHot = true;
    }

    private void Fly(ClumpData clump, float bornAt)
    {
        cells.Clear();
        MaterialID material = MatterColors.GetMaterial(clump.colors[0]);
        List<ClumpImpact> impacts = config.materials.Get(material).sound != null ? new List<ClumpImpact>() : null;
        ClumpStep[] path = grid.Drop(clump, motions[(int)material], cells, impacts);
        foreach (int cell in cells) BloodManager.Instance.GetStains().Refresh(cell);
        float glowTime = clump.isHot ? config.glowTime * (0.7f + clump.seed / 255f * 0.6f) : 0f;
        flights.Add(new Flight { clump = clump, path = path, cells = cells.ToArray(), bornAt = bornAt, impacts = impacts, glowTime = glowTime });
    }

    private void Scatter(KnockData knock)
    {
        cells.Clear();
        List<MatterPixel> pixels = grid.TakeOut(new Vector2Int(knock.fromX, knock.fromY), new Vector2Int(knock.toX, knock.toY), knock.radius, cells);
        ShowTaken();

        uint number = 0;
        foreach (List<int> members in ClumpData.Divide(pixels, config.materials, knock.seed))
        {
            uint random = math.hash(new uint2(knock.seed, number++));
            int strength = 100 + (int)(random & 127); // Out of 256
            int aside = (int)(random >> 8 & 127) - 64;
            int velocityX = (knock.velocityX * strength + knock.velocityY * aside) / 256;
            int velocityY = knock.velocityY * strength / 256;

            FlyOff(pixels, members, new Vector2Int(velocityX, velocityY), random >> 16 & 255);
        }
    }

    private void ThrowAround(BlastData blast)
    {
        cells.Clear();
        BlastMap map = new(level, blast.place, blast.reach, true);
        List<MatterPixel> pixels = grid.TakeBlasted(map, cells);
        ShowTaken();

        uint number = 0;
        foreach (List<int> members in ClumpData.Divide(pixels, config.materials, blast.seed))
        {
            uint random = math.hash(new uint2(blast.seed, number++));
            MatterPixel first = pixels[members[0]];
            map.TryGetSteps(first.cell, out int steps);
            int blastShare = motions[(int)MatterColors.GetMaterial(first.color)].blastShare;
            FlyOff(pixels, members, blast.GetVelocity(first.cell - blast.place, steps, blastShare, random), random >> 16 & 255);
        }
    }

    private void ShowTaken()
    {
        foreach (int cell in cells)
        {
            Show(cell);
            BloodManager.Instance.GetStains().Refresh(cell);
        }
    }

    // Some of what was just taken out, as one clump
    private void FlyOff(List<MatterPixel> pixels, List<int> members, Vector2Int velocity, uint seed)
    {
        ClumpData clump = CreateClump(pixels[members[0]].cell, members.Count, ToShort(velocity.x), ToShort(velocity.y), seed);
        for (int i = 0; i < members.Count; i++)
        {
            Vector2Int offset = pixels[members[i]].cell - pixels[members[0]].cell;
            clump.SetOffset(i, offset.x, offset.y);
            clump.colors[i] = pixels[members[i]].color;
            clump.blood[i] = pixels[members[i]].blood;
        }

        Fly(clump, Time.time);
    }

    // Server only, or offline
    public void Clear()
    {
        newClumps.Clear();
        newKnocks.Clear();
        newMelts.Clear();
        newBlasts.Clear();
        newSlag.Clear();
        newEaten.Clear();
        if (IsSpawned) ClearRpc();
        else ClearAll();
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void ClearRpc() { ClearAll(); }

    private void ClearAll()
    {
        flights.Clear();
        grid.Clear();
        flying.Clear();
        flying.Upload();
        ShowAll();
    }
    #endregion

    #region SHOWING
    void LateUpdate()
    {
        bool isDrawn = flights.Count + broken.Count > 0;
        flying.Clear();

        for (int i = flights.Count - 1; i >= 0; i--)
        {
            Flight flight = flights[i];
            float ticks = (Time.time - flight.bornAt) / Time.fixedDeltaTime;
            if (ticks < 0f) continue; // Hasn't come off yet

            Sound(flight, ticks);
            if (ticks < flight.path.Length - 1)
            {
                DrawFlight(flight, ticks);
                continue;
            }

            foreach (int cell in flight.cells) Land(cell, flight.isHot);
            flights[i] = flights[^1];
            flights.RemoveAt(flights.Count - 1);
        }

        foreach (WeaponPieces pieces in broken) pieces.Draw(flying);
        if (isDrawn || wasDrawn) flying.Upload();
        wasDrawn = isDrawn;
        Upload();
    }

    private void Sound(Flight flight, float ticks)
    {
        if (flight.impacts == null) return;

        CollisionSoundData sound = config.materials.Get(MatterColors.GetMaterial(flight.clump.colors[0])).sound;
        for (; flight.heard < flight.impacts.Count && flight.impacts[flight.heard].tick <= ticks; flight.heard++)
        {
            ClumpImpact impact = flight.impacts[flight.heard];
            ClumpStep step = flight.path[impact.tick];
            AudioManager.Instance.PlayCollision(sound, impact.surface, new Vector2(step.x, step.y) * PixelScale.UnitsPerPixel, impact.speed / MatterGrid.ToSteps(1f));
        }
    }

    private void DrawFlight(Flight flight, float ticks)
    {
        int tick = Mathf.FloorToInt(ticks);
        ClumpStep from = flight.path[tick];
        ClumpStep to = flight.path[tick + 1];
        int x = Mathf.RoundToInt(Mathf.Lerp(from.x, to.x, ticks - tick));
        int y = Mathf.RoundToInt(Mathf.Lerp(from.y, to.y, ticks - tick));

        float glow = flight.glowTime > 0f ? 1f - ticks * Time.fixedDeltaTime / flight.glowTime : 0f;
        if (glow > 0f)
        {
            DrawGlow(flight, tick, glow);
            return;
        }

        for (int i = 0; i < flight.clump.colors.Length; i++)
        {
            flying.AddBlock(new Vector2Int(x, y) + flight.clump.GetOffset(i, from.turn), Vector2Int.one, MatterColors.GetColor(flight.clump.colors[i]), flight.isHot ? 1f : BloodAmount.GetShare(flight.clump.blood[i], bloodConfig.matterCapacity) / 255f);
        }
    }

    // With a short line behind it. Matter_Shader shows slag as hot as its number says
    private void DrawGlow(Flight flight, int tick, float heat)
    {
        const int trail = 3; // Ticks

        Color32 hot = new(0, 0, 0, (byte)(MaterialID.Slag + 1));
        for (int i = Mathf.Max(0, tick - trail); i <= tick; i++)
        {
            float left = heat - (tick - i) * 0.14f;
            if (left > 0.3f) flying.AddBlock(new Vector2Int(flight.path[i].x, flight.path[i].y), Vector2Int.one, hot, left);
        }
    }

    private void Land(int cell, bool isHot)
    {
        Show(cell);
        if (isHot) MeltRayManager.Instance.GetMarks().Heat(cell, 1f);
    }

    private void Show(int cell)
    {
        shown[cell] = grid.Get(cell);
        isChanged = true;
    }

    private void ShowAll()
    {
        for (int i = 0; i < shown.Length; i++) shown[i] = grid.Get(i);
        isChanged = true;
    }

    private void Upload()
    {
        if (!isChanged) return;

        isChanged = false;
        texture.SetPixelData(shown, 0);
        texture.Apply(false);
    }
    #endregion
}
