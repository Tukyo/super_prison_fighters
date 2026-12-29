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
    [SerializeField] private MeshFilter lyingMesh; // Drawn behind the players, unlike what flies

    private struct Flight
    {
        public ClumpData clump;
        public List<ClumpStep> path;
        public int[] cells; // Where it ends up
        public float bornAt;
    }

    private LevelPixels level;
    private MatterGrid grid;
    private MatterMotion[] motions; // By SurfaceID
    private byte[] shown; // Follows the grid once things have visibly landed
    private bool isChanged;
    private Texture2D texture;
    private Texture2D palette;

    private readonly List<ClumpData> newClumps = new(); // Server only, until the end of the tick
    private readonly List<KnockData> newKnocks = new();
    private readonly List<Flight> flights = new();
    private readonly PixelMesh flying = new();
    private readonly List<int> cells = new();

    private static readonly int MatterID = Shader.PropertyToID("_Matter");
    private static readonly int PaletteID = Shader.PropertyToID("_MatterPalette");
    private static readonly int AreaID = Shader.PropertyToID("_MatterArea");

    public MatterGrid GetGrid() { return grid; }
    public bool IsLying(int cell) { return shown[cell] != 0; } // And visibly there, not still on its way

    void Awake()
    {
        Instance = this;
        level = LevelManager.GetPixels();
        grid = new MatterGrid(level);
        shown = new byte[level.Count];

        SurfaceID[] bodyMaterials = { SurfaceID.Metal, SurfaceID.Cloth, SurfaceID.Flesh, SurfaceID.Bone, SurfaceID.Organ };
        motions = new MatterMotion[System.Enum.GetValues(typeof(SurfaceID)).Length];
        foreach (SurfaceID id in bodyMaterials) motions[(int)id] = new MatterMotion(config.materials.Get(id));

        texture = new Texture2D(level.width, level.height, TextureFormat.R8, false, true) { filterMode = FilterMode.Point };
        palette = MatterColors.CreatePalette(config.look);
        isChanged = true;
        Upload();
        Shader.SetGlobalTexture(MatterID, texture);
        Shader.SetGlobalTexture(PaletteID, palette);
        Shader.SetGlobalVector(AreaID, new Vector4(level.origin.x, level.origin.y, level.width, level.height));

        flying.Create(GetComponent<MeshFilter>());
        PixelMesh lying = new();
        lying.Create(lyingMesh);
        lying.AddBlock(level.origin, new Vector2Int(level.width, level.height), 0f, 0f);
        lying.Upload();
    }

    public override void OnDestroy()
    {
        if (Instance == this) Instance = null;
        Destroy(texture);
        Destroy(palette);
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
    public void Throw(List<MatterPixel> pixels, PixelPose pose, Vector2 center, Vector2 velocity, Vector2 direction, int lookIndex)
    {
        for (int i = 0; i < pixels.Count; i++)
        {
            MatterPixel pixel = pixels[i];
            pixel.color = MatterColors.Get(pixel.color, lookIndex, config.look);
            pixels[i] = pixel;
        }

        foreach (List<int> members in ClumpData.Divide(pixels, config.materials, (uint)UnityEngine.Random.Range(1, int.MaxValue)))
        {
            MatterPixel first = pixels[members[0]];
            MatterData data = config.materials.Get(MatterColors.GetMaterial(first.color));

            Vector2 way = UnityEngine.Random.value < data.throughShare ? direction : -direction;
            way = Quaternion.Euler(0f, 0f, UnityEngine.Random.Range(-data.spread, data.spread)) * way;
            Vector2 thrown = velocity + way * data.speed.GetRandom();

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
    /// Server only. Knocks away what lies in the path of a bullet, and around where it stops.
    /// </summary>
    public void Knock(Vector2 from, Vector2 to, Vector2 direction, bool isStopped)
    {
        if (!IsSpawned || !IsServer) return;

        AddKnock(from, to, direction, config.pathRadius);
        if (isStopped) AddKnock(to, to, direction, config.hitRadius);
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
            colors = new byte[size],
            blood = new ushort[size]
        };
    }

    private static short ToShort(float number) { return (short)Mathf.Clamp(number, short.MinValue, short.MaxValue); }
    #endregion

    #region EVERY MACHINE
    void FixedUpdate()
    {
        if (!IsSpawned || !IsServer || newClumps.Count + newKnocks.Count == 0) return;

        ClumpData[] clumps = newClumps.ToArray();
        KnockData[] knocks = newKnocks.ToArray();
        newClumps.Clear();
        newKnocks.Clear();
        SendMatterRpc(clumps, knocks);
        Apply(clumps, knocks);
    }

    [Rpc(SendTo.NotServer)]
    private void SendMatterRpc(ClumpData[] clumps, KnockData[] knocks) { Apply(clumps, knocks); }

    private void Apply(ClumpData[] clumps, KnockData[] knocks)
    {
        foreach (ClumpData clump in clumps) Fly(clump);
        foreach (KnockData knock in knocks) Scatter(knock);
    }

    private void Fly(ClumpData clump)
    {
        cells.Clear();
        SurfaceID material = MatterColors.GetMaterial(clump.colors[0]);
        List<ClumpStep> path = grid.Drop(clump, motions[(int)material], cells);
        foreach (int cell in cells) BloodManager.Instance.GetStains().Refresh(cell);
        flights.Add(new Flight { clump = clump, path = path, cells = cells.ToArray(), bornAt = Time.time });
    }

    private void Scatter(KnockData knock)
    {
        cells.Clear();
        List<MatterPixel> pixels = grid.TakeOut(new Vector2Int(knock.fromX, knock.fromY), new Vector2Int(knock.toX, knock.toY), knock.radius, cells);
        foreach (int cell in cells)
        {
            Show(cell);
            BloodManager.Instance.GetStains().Refresh(cell);
        }

        uint number = 0;
        foreach (List<int> members in ClumpData.Divide(pixels, config.materials, knock.seed))
        {
            uint random = math.hash(new uint2(knock.seed, number++));
            int strength = 100 + (int)(random & 127); // Out of 256
            int aside = (int)(random >> 8 & 127) - 64;
            int velocityX = (knock.velocityX * strength + knock.velocityY * aside) / 256;
            int velocityY = knock.velocityY * strength / 256;

            ClumpData clump = CreateClump(pixels[members[0]].cell, members.Count, (short)velocityX, (short)velocityY, random >> 16 & 255);
            for (int i = 0; i < members.Count; i++)
            {
                Vector2Int offset = pixels[members[i]].cell - pixels[members[0]].cell;
                clump.SetOffset(i, offset.x, offset.y);
                clump.colors[i] = pixels[members[i]].color;
                clump.blood[i] = pixels[members[i]].blood;
            }

            Fly(clump);
        }
    }

    // Server only
    public void Clear()
    {
        newClumps.Clear();
        newKnocks.Clear();
        ClearRpc();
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
        bool hadFlights = flights.Count > 0;
        flying.Clear();

        for (int i = flights.Count - 1; i >= 0; i--)
        {
            Flight flight = flights[i];
            float ticks = (Time.time - flight.bornAt) / Time.fixedDeltaTime;
            if (ticks < flight.path.Count - 1)
            {
                DrawFlight(flight, ticks);
                continue;
            }

            foreach (int cell in flight.cells) Show(cell);
            flights[i] = flights[^1];
            flights.RemoveAt(flights.Count - 1);
        }

        if (hadFlights) flying.Upload();
        Upload();
    }

    private void DrawFlight(Flight flight, float ticks)
    {
        BloodConfig bloodConfig = BloodManager.Instance.GetConfig();
        int tick = Mathf.FloorToInt(ticks);
        ClumpStep from = flight.path[tick];
        ClumpStep to = flight.path[tick + 1];
        int x = Mathf.RoundToInt(Mathf.Lerp(from.x, to.x, ticks - tick));
        int y = Mathf.RoundToInt(Mathf.Lerp(from.y, to.y, ticks - tick));

        for (int i = 0; i < flight.clump.colors.Length; i++)
        {
            flying.AddBlock(new Vector2Int(x, y) + flight.clump.GetOffset(i, from.turn), Vector2Int.one, flight.clump.colors[i], BloodConfig.GetShare(flight.clump.blood[i], bloodConfig.matterCapacity) / 255f);
        }
    }

    private void Show(int cell)
    {
        shown[cell] = (byte)grid.Get(cell);
        isChanged = true;
    }

    private void ShowAll()
    {
        for (int i = 0; i < shown.Length; i++) shown[i] = (byte)grid.Get(i);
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
