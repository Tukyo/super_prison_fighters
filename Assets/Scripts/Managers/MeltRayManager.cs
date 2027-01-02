using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

// Where one ray strikes, in pixels from the middle of the world
public struct MeltRayData : INetworkSerializable
{
    public short x;
    public short floor; // The first open pixel above it
    public short top;
    public ushort seed;

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref x);
        serializer.SerializeValue(ref floor);
        serializer.SerializeValue(ref top);
        serializer.SerializeValue(ref seed);
    }
}

/// <summary>
/// Cleans up between rounds: one after the other, rays of light melt every weapon lying around, and whatever or whoever is next to it.
/// The server decides what melts.
/// </summary>
public class MeltRayManager : NetworkBehaviour
{
    public static MeltRayManager Instance { get; private set; }

    [Header("References")]
    [SerializeField] private MeltRayConfig config;

    private class Strike
    {
        public MeltRayData ray;
        public float startsAt; // When it starts to burn
        public bool hasStarted;
        public PlayerNetworkController caller; // Null when it's only cleaning up
        public bool isDragged; // Along with his cursor
        public float longer; // Seconds
        public int lastMelted; // Where
    }

    private LevelPixels level;
    private BurnMarks marks;
    private readonly List<MeltRayData> struck = new(); // For someone who joins late

    // Server only
    private readonly List<DroppedObject> items = new();
    private readonly List<List<DroppedObject>> targets = new(); // Everything one ray takes care of
    private readonly List<float> targetTimes = new();
    private readonly List<Strike> strikes = new();
    private readonly Dictionary<ushort, MeltRay> shown = new(); // On every machine, by their seed

    public BurnMarks GetMarks() { return marks; }
    public MeltRayConfig GetConfig() { return config; }

    void Awake()
    {
        Instance = this;
        level = LevelManager.GetPixels();
        marks = new BurnMarks(level, config);
    }

    public override void OnDestroy()
    {
        if (Instance == this) Instance = null;
        marks.Remove();
        base.OnDestroy();
    }

    protected override void OnSynchronize<T>(ref BufferSerializer<T> serializer)
    {
        MeltRayData[] rays = struck.ToArray();
        serializer.SerializeValue(ref rays);
        if (!serializer.IsReader) return;

        ClearAll();
        foreach (MeltRayData ray in rays)
        {
            struck.Add(ray);
            marks.Scorch(ray, false);
        }
    }

    void Update() { marks.Update(); }

    #region SERVER
    /// <summary>
    /// Goes after everything that lies around now, one right after the other. Returns how many seconds it takes, 0 if there's nothing.
    /// </summary>
    public float Clean(float longest)
    {
        StopCleaning();
        DroppedObject.ListAll(items);
        while (items.Count > 0) targets.Add(TakeBiggestGroup());
        for (int i = targets.Count - 1; i > 0; i--)
        {
            int other = Random.Range(0, i + 1);
            (targets[i], targets[other]) = (targets[other], targets[i]);
        }

        if (targets.Count == 0) return 0f;

        float oneRay = config.GetTotalTime() + config.fadeTime;
        float gap = Mathf.Min(config.gap, (longest - oneRay) / targets.Count); // Closer together when there's a lot
        for (int i = 0; i < targets.Count; i++) targetTimes.Add(Time.time + i * gap);
        return (targets.Count - 1) * gap + oneRay;
    }

    // What the ray that melts the most of them would melt
    private List<DroppedObject> TakeBiggestGroup()
    {
        List<DroppedObject> best = new();
        foreach (DroppedObject middle in items)
        {
            RectInt area = GetArea(CreateRay(middle.transform.position));
            List<DroppedObject> group = items.FindAll(item => item == middle || item.IsPartlyIn(area));
            if (group.Count > best.Count) best = group;
        }

        items.RemoveAll(best.Contains);
        return best;
    }

    public void StopCleaning()
    {
        targets.Clear();
        targetTimes.Clear();
        strikes.Clear();
    }

    void FixedUpdate()
    {
        if (!IsSpawned || !IsServer) return;

        while (targets.Count > 0 && Time.time >= targetTimes[0])
        {
            List<DroppedObject> group = targets[0];
            targets.RemoveAt(0);
            targetTimes.RemoveAt(0);
            group.RemoveAll(item => item == null || !item.IsSpawned); // The winner may have taken it
            if (group.Count > 0) Aim(FindMiddle(group), null);
        }

        for (int i = strikes.Count - 1; i >= 0; i--)
        {
            if (strikes[i].isDragged) Drag(strikes[i]);
            if (Time.time >= strikes[i].startsAt) Burn(strikes[i]);
            if (Time.time >= strikes[i].startsAt + config.burnTime + strikes[i].longer) strikes.RemoveAt(i);
        }
    }

    // Between the outermost ones
    private static Vector2 FindMiddle(List<DroppedObject> group)
    {
        Vector2 place = group[0].transform.position;
        float left = place.x;
        float right = place.x;
        foreach (DroppedObject item in group)
        {
            left = Mathf.Min(left, item.transform.position.x);
            right = Mathf.Max(right, item.transform.position.x);
        }

        place.x = (left + right) * 0.5f;
        return place;
    }

    // The Warden's. In a wall there's no place for one
    public void CallDown(Vector2 place, PlayerNetworkController caller)
    {
        Vector2Int pixel = Vector2Int.FloorToInt(place / PixelScale.UnitsPerPixel);
        while (!IsOpen(pixel.x, pixel.y) && level.TryGetCell(pixel.x, pixel.y, out _)) pixel.y++;
        Aim((pixel + Vector2.one * 0.5f) * PixelScale.UnitsPerPixel, caller);
    }

    private void Aim(Vector2 place, PlayerNetworkController caller)
    {
        MeltRayData ray = CreateRay(place);
        bool isDragged = caller != null && caller.GetCardController().GetSynergyCount(SynergyID.Dragged_Ray) > 0;
        float longer = isDragged ? caller.GetCardController().GetSynergies().draggedRay.time : 0f;
        strikes.Add(new Strike { ray = ray, startsAt = Time.time + config.warningTime, caller = caller, isDragged = isDragged, longer = longer, lastMelted = ray.x });
        ShowRayRpc(ray);
    }

    private void Drag(Strike strike)
    {
        if (!strike.caller.IsSpawned) return;

        Vector2 wanted = strike.caller.GetPlayerController().GetAimPoint() / PixelScale.UnitsPerPixel;
        float step = strike.caller.GetCardController().GetSynergies().draggedRay.speed * Time.fixedDeltaTime / PixelScale.UnitsPerPixel;
        int x = Mathf.RoundToInt(Mathf.MoveTowards(strike.ray.x, wanted.x, step));
        if (!IsOpen(x, strike.ray.floor + 1)) return;

        ushort seed = strike.ray.seed;
        strike.ray = CreateRay(new Vector2(x + 0.5f, strike.ray.floor + 1.5f) * PixelScale.UnitsPerPixel);
        strike.ray.seed = seed;
        MoveRayRpc(strike.ray, strike.longer);

        const int every = 10; // Pixels
        if (!strike.hasStarted || Mathf.Abs(x - strike.lastMelted) < every) return;

        strike.lastMelted = x;
        MatterManager.Instance.Melt(GetArea(strike.ray), seed);
        ScorchRpc(strike.ray);
    }

    private MeltRayData CreateRay(Vector2 place)
    {
        Vector2Int pixel = Vector2Int.FloorToInt(place / PixelScale.UnitsPerPixel);
        int floor = pixel.y;
        while (IsOpen(pixel.x, floor - 1)) floor--;

        int top = floor;
        while (top - floor < config.height && (top <= pixel.y || IsOpen(pixel.x, top))) top++;

        return new MeltRayData { x = (short)pixel.x, floor = (short)floor, top = (short)top, seed = (ushort)Random.Range(0, ushort.MaxValue) };
    }

    private bool IsOpen(int x, int y) { return level.TryGetCell(x, y, out int cell) && !level.solid[cell]; }

    private RectInt GetArea(MeltRayData ray)
    {
        const int under = 4; // The floor isn't always level
        return new RectInt(ray.x - config.radius, ray.floor - under, config.radius * 2 + 1, ray.top - ray.floor + under);
    }

    // For bots. Which way to run when a ray is about to hit someone there, or already does
    public bool TryFindDanger(Vector2 place, out float away)
    {
        const int space = 14; // Pixels, because he's wide too

        away = 0f;
        Vector2 pixel = place / PixelScale.UnitsPerPixel;
        foreach (Strike strike in strikes)
        {
            RectInt area = GetArea(strike.ray);
            bool isInside = Mathf.Abs(pixel.x - strike.ray.x) < config.radius + space && pixel.y > area.yMin && pixel.y < area.yMax + space;
            if (!isInside) continue;

            away = pixel.x < strike.ray.x ? -1f : 1f;
            return true;
        }

        return false;
    }

    // As long as it burns, for whoever walks into it. What lies there only melts once
    private void Burn(Strike strike)
    {
        RectInt area = GetArea(strike.ray);
        if (!strike.hasStarted)
        {
            strike.hasStarted = true;
            MatterManager.Instance.Melt(area, strike.ray.seed);
            ScorchRpc(strike.ray);
        }

        foreach (PlayerNetworkController player in PlayerNetworkController.All)
        {
            PlayerMoveState state = player.GetPlayerController().GetMoveState();
            if (state.playerState != PlayerState.Dead && !state.IsDashing()) player.GetDamageController().Melt(area, strike.caller);
        }

        for (int i = SeveredPiece.All.Count - 1; i >= 0; i--) SeveredPiece.All[i].Melt(area);
        DroppedObject.MeltAll(area);
    }

    // F5 while testing
    public void Clear()
    {
        StopCleaning();
        ClearRpc();
    }
    #endregion

    #region EVERY MACHINE
    [Rpc(SendTo.ClientsAndHost)]
    private void ShowRayRpc(MeltRayData ray)
    {
        MeltRay newRay = Instantiate(config.rayPrefab);
        newRay.Play(config, ray);
        shown[ray.seed] = newRay;
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void MoveRayRpc(MeltRayData ray, float longer) { if (shown.TryGetValue(ray.seed, out MeltRay moved) && moved != null) moved.Move(ray, longer); }

    [Rpc(SendTo.ClientsAndHost)]
    private void ScorchRpc(MeltRayData ray)
    {
        struck.Add(ray);
        marks.Scorch(ray, true);
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void ClearRpc() { ClearAll(); }

    private void ClearAll()
    {
        struck.Clear();
        marks.Clear();
    }
    #endregion
}
