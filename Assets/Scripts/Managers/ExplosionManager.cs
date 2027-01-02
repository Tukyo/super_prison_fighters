using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

// One that went off, in pixels from the middle of the world
public struct ExplosionMark : INetworkSerializable
{
    public ExplosionID id;
    public short x;
    public short y;
    public ushort seed;

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref id);
        serializer.SerializeValue(ref x);
        serializer.SerializeValue(ref y);
        serializer.SerializeValue(ref seed);
    }
}

/// <summary>
/// Anything that explodes goes through here. The server tears and throws bodies, weapons and matter. Everyone shows the fire, and
/// scorches the level alike.
/// </summary>
public class ExplosionManager : NetworkBehaviour
{
    public static ExplosionManager Instance { get; private set; }

    [Header("References")]
    [SerializeField] private ExplosionRegistry explosions;

    private readonly List<ExplosionMark> marks = new(); // For someone who joins late
    private readonly List<PlayerNetworkController> players = new(); // Server only
    private readonly List<SeveredPiece> pieces = new();
    private readonly List<Waiting> waiting = new();

    private struct Waiting
    {
        public ExplosionID id;
        public Vector2 place;
        public PlayerNetworkController owner;
        public float time;
    }

    void Awake() { Instance = this; }

    public override void OnDestroy()
    {
        if (Instance == this) Instance = null;
        base.OnDestroy();
    }

    protected override void OnSynchronize<T>(ref BufferSerializer<T> serializer)
    {
        ExplosionMark[] sent = marks.ToArray();
        serializer.SerializeValue(ref sent);
        if (!serializer.IsReader) return;

        marks.Clear();
        marks.AddRange(sent);
    }

    // Once everything else is there, because the rays wipe all marks when they get theirs
    protected override void OnNetworkSessionSynchronized()
    {
        foreach (ExplosionMark mark in marks) Scorch(mark, explosions.Get(mark.id).look);
    }

    #region SERVER
    /// <summary>
    /// The owner gets the kills, and is hurt like everyone else. Null for nobody's fault.
    /// </summary>
    public void Explode(ExplosionID id, Vector2 place, PlayerNetworkController owner)
    {
        if (!IsSpawned || !IsServer) return;

        ExplosionData data = explosions.Get(id);
        BlastMap map = new(LevelManager.GetPixels(), Vector2Int.FloorToInt(place / PixelScale.UnitsPerPixel), data.reach, true);

        // What comes off now already flies, so it doesn't get hit again
        players.Clear();
        players.AddRange(PlayerNetworkController.All);
        pieces.Clear();
        pieces.AddRange(SeveredPiece.All);
        DroppedObject.BlastAll(map, data, owner);
        foreach (SeveredPiece piece in pieces) piece.TakeBlast(map, data);
        foreach (PlayerNetworkController player in players)
        {
            if (player.TryGetPastBody(0f, out _, out _)) player.GetDamageController().TakeBlast(map, data, owner);
        }

        MatterManager.Instance.Blast(map, data);
        if (data.look == null) return; // Blood has no fire

        ExplodeRpc(new ExplosionMark { id = id, x = (short)map.start.x, y = (short)map.start.y, seed = (ushort)Random.Range(0, ushort.MaxValue) });
    }

    public void ExplodeLater(ExplosionID id, Vector2 place, PlayerNetworkController owner, float delay)
    {
        waiting.Add(new Waiting { id = id, place = place, owner = owner, time = Time.time + delay });
    }

    void FixedUpdate()
    {
        for (int i = waiting.Count - 1; i >= 0; i--)
        {
            Waiting next = waiting[i];
            if (Time.time < next.time) continue;

            waiting.RemoveAt(i);
            Explode(next.id, next.place, next.owner != null && next.owner.IsSpawned ? next.owner : null);
        }
    }

    /// <summary>
    /// The same, with something that breaks into its pixels.
    /// </summary>
    public void ExplodeItem(ExplosionID id, ItemLookData look, uint paint, Vector2 place, PlayerNetworkController owner)
    {
        List<Vector2Int> cells = new();
        List<Color32> colors = new();
        look.ListPixels(false, false, paint, cells, colors);
        MatterManager.Instance.Burst(place, colors, explosions.Get(id).shrapnelSpeed);
        Explode(id, place, owner);
    }

    // F5 while testing. The rays wipe the marks themselves
    public void Clear()
    {
        waiting.Clear();
        ClearRpc();
    }
    #endregion

    #region EVERY MACHINE
    [Rpc(SendTo.ClientsAndHost)]
    private void ExplodeRpc(ExplosionMark mark)
    {
        marks.Add(mark);
        ExplosionLookData look = explosions.Get(mark.id).look;
        BlastMap map = new(LevelManager.GetPixels(), new Vector2Int(mark.x, mark.y), look.GetReach(), true);
        Scorch(mark, look);
        Instantiate(look.prefab).Play(look, map, mark.seed);
    }

    private static void Scorch(ExplosionMark mark, ExplosionLookData look)
    {
        BlastMap map = new(LevelManager.GetPixels(), new Vector2Int(mark.x, mark.y), Mathf.CeilToInt(look.scorchReach * BurnMarks.MostCharred), false);
        MeltRayManager.Instance.GetMarks().Char(map, look.scorchReach, mark.seed);
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void ClearRpc() { marks.Clear(); }
    #endregion
}
