using Unity.Netcode;
using UnityEngine;

// One single grenade or the like, wherever it is
public struct ToolItem : INetworkSerializable
{
    public WeaponID id;
    public bool isClaimed; // Someone had it before. The first one gives it his paint
    public byte paint; // See WeaponPaint. Two zones at most
    public float fuse; // Seconds left. 0 while the pin is still in

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref id);
        serializer.SerializeValue(ref isClaimed);
        serializer.SerializeValue(ref paint);
        serializer.SerializeValue(ref fuse);
    }
}

/// <summary>
/// A grenade or the like that nobody holds. With its pin in, whoever has room for it takes it by himself. Without, it goes off.
/// </summary>
public class DroppedTool : DroppedObject
{
    [SerializeField] private WeaponRegistry weapons;

    private ToolItem item;
    private float explodesAt;
    private PlayerNetworkController thrower; // Server only. Whoever touched it last

    private bool IsLit() { return item.fuse > 0f; }
    public bool IsFreeFor(PlayerNetworkController player) { return !IsLit() && player.GetToolController().CanTake(item.id); } // Server only
    private WeaponData GetData() { return weapons.Get(item.id); }

    public override bool IsSmall() { return true; }
    protected override ItemLookData GetLook() { return GetData().look; }
    protected override ItemDrawing GetDrawing() { return GetLook().GetDrawing(false, !IsLit(), item.paint); }
    protected override ItemDrawing GetShape() { return GetLook().GetShape(); }
    protected override uint GetPaint() { return item.paint; }
    protected override bool IsGlinting() { return !IsLit(); }
    protected override SoundID GetDropSound() { return GetData().look.dropSound; }
    protected override float GetDropPitch() { return GetData().look.dropPitch; }

    /// <summary>
    /// Server only. Nobody threw it when the thrower is null.
    /// </summary>
    public static void Spawn(DroppedTool prefab, ToolItem item, Vector2 position, float angle, float facing, Vector2 velocity, float spin, PlayerNetworkController thrower)
    {
        DroppedTool tool = Instantiate(prefab, position, Quaternion.Euler(0f, 0f, angle));
        tool.item = item;
        tool.explodesAt = Time.time + item.fuse;
        tool.thrower = thrower;
        tool.Launch(facing, velocity, spin, new uint[PixelBody.TotalPixels]);
    }

    protected override void OnSynchronize<T>(ref BufferSerializer<T> serializer)
    {
        base.OnSynchronize(ref serializer);
        if (serializer.IsWriter && IsLit()) item.fuse = Mathf.Max(0.01f, explodesAt - Time.time);
        item.NetworkSerialize(serializer);
        if (serializer.IsReader) explodesAt = Time.time + item.fuse;
    }

    // For bots. Which way to run from one that is about to go off
    public static bool TryFindDanger(Vector2 place, float distance, out float away)
    {
        away = 0f;
        foreach (DroppedObject dropped in All)
        {
            if (dropped is not DroppedTool tool || !tool.IsLit()) continue;

            Vector2 way = place - (Vector2)tool.transform.position;
            if (way.magnitude > distance) continue;

            away = way.x < 0f ? -1f : 1f;
            return true;
        }

        return false;
    }

    #region SERVER
    public override void KickAway(PlayerNetworkController kicker, Vector2 velocity, float momentum)
    {
        base.KickAway(kicker, velocity, momentum);
        thrower = kicker;
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        if (!IsSpawned || !IsServer || !IsLevel(collision)) return;

        TryBounce(collision);
        SoundLanding(collision);
    }

    void FixedUpdate()
    {
        if (!IsSpawned || !IsServer) return;

        if (!IsLit()) FindTaker();
        else if (Time.time >= explodesAt) Explode();
    }

    private void Explode()
    {
        Vector2 place = transform.position;
        WeaponData data = GetData();
        NetworkObject.Despawn(); // First, or it would be thrown around by its own blast
        ExplosionManager.Instance.ExplodeItem(data.tool.explosion, data.look, item.paint, place, thrower);
    }

    // The nearest one who can have it
    private void FindTaker()
    {
        PlayerToolController nearest = null;
        float nearestDistance = handling.pickUpReach * PixelScale.UnitsPerPixel;
        foreach (PlayerNetworkController player in PlayerNetworkController.All)
        {
            PlayerToolController controller = player.GetToolController();
            if (controller == null || !controller.CanTake(item.id)) continue;

            float distance = GetDistance(player.GetPlayerController().GetMoveState().position);
            if (distance > nearestDistance) continue;

            nearest = controller;
            nearestDistance = distance;
        }

        if (nearest == null) return;

        nearest.Take(item);
        NetworkObject.Despawn();
    }
    #endregion

    // Every machine lets it blink by itself
    void LateUpdate()
    {
        if (!IsSpawned || !IsLit()) return;

        ToolData tool = GetData().tool;
        bool isOn = tool.look.IsBlinking(explodesAt - Time.time, tool.fuse);
        pixelBody.ChangeWeaponLook(GetLook().GetDrawing(isOn, false, item.paint));
        if (isOn) LightManager.Instance.AddGlow(transform.position, tool.look.lightRadius, tool.look.lightColor);
    }
}
