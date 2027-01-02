using Unity.Netcode;
using UnityEngine;

/// <summary>
/// A full magazine lying around. Whoever gets close enough and has room for it takes it by himself.
/// </summary>
public class DroppedMagazine : DroppedObject
{
    [SerializeField] private InventoryConfig inventory;

    private MagazineKind kind;

    public override bool IsSmall() { return true; }
    protected override ItemLookData GetLook() { return inventory.Get(kind).floorLook; }
    protected override ItemDrawing GetDrawing() { return GetLook().GetDrawing(false, true, 0); }
    protected override ItemDrawing GetShape() { return GetDrawing(); }
    protected override bool IsGlinting() { return true; }
    protected override SoundID GetDropSound() { return inventory.Get(kind).dropSound; }
    protected override float GetDropPitch() { return inventory.Get(kind).dropPitch; }

    /// <summary>
    /// Server only.
    /// </summary>
    public static void Spawn(DroppedMagazine prefab, MagazineKind kind, Vector2 position, float angle, float facing, Vector2 velocity, float spin)
    {
        DroppedMagazine magazine = Instantiate(prefab, position, Quaternion.Euler(0f, 0f, angle));
        magazine.kind = kind;
        magazine.Launch(facing, velocity, spin, new uint[PixelBody.TotalPixels]);
    }

    protected override void OnSynchronize<T>(ref BufferSerializer<T> serializer)
    {
        base.OnSynchronize(ref serializer);
        serializer.SerializeValue(ref kind);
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

        PlayerWeaponController taker = FindTaker();
        if (taker == null) return;

        taker.AddMagazine(kind);
        Drip();
        NetworkObject.Despawn();
    }

    // The nearest one who can have it
    private PlayerWeaponController FindTaker()
    {
        PlayerWeaponController nearest = null;
        float nearestDistance = handling.pickUpReach * PixelScale.UnitsPerPixel;

        foreach (PlayerNetworkController player in PlayerNetworkController.All)
        {
            PlayerWeaponController controller = player.GetWeaponController();
            if (controller == null || !controller.CanTake(kind)) continue;

            float distance = GetDistance(player.GetPlayerController().GetMoveState().position);
            if (distance > nearestDistance) continue;

            nearest = controller;
            nearestDistance = distance;
        }

        return nearest;
    }

    // The blood on it falls off, because on his belt there is no place for it
    private void Drip()
    {
        BloodConfig config = BloodManager.Instance.GetConfig();
        long volume = 0;
        foreach (uint amount in ReadStains()) volume += BloodAmount.GetVolume(amount);

        int drops = (int)(volume / config.dropVolume);
        while (drops > 0)
        {
            int length = Mathf.Min(drops, config.strandLength);
            BloodManager.Instance.AddSpurt(transform.position, body.linearVelocity + Random.insideUnitCircle, length, default);
            drops -= length;
        }
    }
}
