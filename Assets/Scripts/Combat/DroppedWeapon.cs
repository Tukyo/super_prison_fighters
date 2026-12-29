using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// A weapon nobody is holding. Bullets treat it like a piece of the level that can be knocked around, so it never breaks.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(PolygonCollider2D))]
public class DroppedWeapon : NetworkBehaviour
{
    [Header("References")]
    [SerializeField] private WeaponRegistry weapons;
    [SerializeField] private PlayerLookConfig look;
    [SerializeField] private PixelBody pixelBody;

    [Header("Settings")]
    [SerializeField] private float gravity = 45f;
    [SerializeField] private float hitPush = 7f; // Speed a bullet gives it
    [SerializeField] private float hitLift = 9f; // And how much of a hop
    [SerializeField] private float hitSpin = 500f; // Degrees per second, either way

    private static readonly List<DroppedWeapon> All = new(); // Oldest first

    private readonly NetworkVariable<WeaponID> id = new();
    private Rigidbody2D body;
    private float facing;
    private byte[] stains; // The blood on it when it was dropped, or when someone joined
    private bool isReady;

    public WeaponID GetID() { return id.Value; }

    /// <summary>
    /// Server only.
    /// </summary>
    public static void Spawn(DroppedWeapon prefab, WeaponID id, Vector2 position, float angle, float facing, Vector2 velocity, float spin, ushort[] stains)
    {
        DroppedWeapon weapon = Instantiate(prefab, position, Quaternion.Euler(0f, 0f, angle));
        weapon.id.Value = id;
        weapon.facing = facing;
        weapon.stains = LevelPixels.Pack(stains);
        weapon.NetworkObject.Spawn(true);

        weapon.body.linearVelocity = velocity;
        weapon.body.angularVelocity = spin;
    }

    // Server only
    public static void ClearAll()
    {
        while (All.Count > 0) All[0].NetworkObject.Despawn();
    }

    protected override void OnSynchronize<T>(ref BufferSerializer<T> serializer)
    {
        if (serializer.IsWriter && isReady) stains = LevelPixels.Pack(pixelBody.ReadStains());
        serializer.SerializeValue(ref facing);
        serializer.SerializeValue(ref stains);
    }

    public override void OnNetworkSpawn()
    {
        body = GetComponent<Rigidbody2D>();
        body.gravityScale = gravity / -Physics2D.gravity.y;

        pixelBody.Initialize(look, look.GetJumpsuit(PlayerLookConfig.DummyIndex));
        pixelBody.SetWeapon(weapons.Get(id.Value).look.body);
        GetComponent<PolygonCollider2D>().SetPath(0, pixelBody.ShowWeaponAlone(facing));

        ushort[] amounts = new ushort[PixelBody.TotalPixels];
        LevelPixels.Unpack(stains, amounts);
        pixelBody.SetStains(amounts);
        isReady = true;
        All.Add(this);
    }

    public override void OnNetworkDespawn() { All.Remove(this); }

    public override void OnDestroy()
    {
        All.Remove(this);
        base.OnDestroy();
    }

    public void Hit(Vector2 point, Vector2 direction)
    {
        if (!IsServer) return;

        body.AddForceAtPosition(direction * (hitPush * body.mass), point, ForceMode2D.Impulse);
        body.linearVelocity = new Vector2(body.linearVelocity.x, hitLift);
        body.angularVelocity = Random.Range(-hitSpin, hitSpin);
    }
}
