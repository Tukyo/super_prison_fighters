using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// A weapon nobody is holding, with the bullets it has left. Bullets treat it like a piece of the level that can be knocked around, so it
/// never breaks.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(PolygonCollider2D))]
public class DroppedWeapon : NetworkBehaviour
{
    [Header("References")]
    [SerializeField] private WeaponRegistry weapons;
    [SerializeField] private WeaponHandlingConfig handling;
    [SerializeField] private PlayerLookConfig look;
    [SerializeField] private PixelBody pixelBody;

    [Header("Settings")]
    [SerializeField] private float gravity = 45f;
    [SerializeField] private float hitPush = 7f; // Speed a bullet gives it
    [SerializeField] private float hitLift = 9f; // And how much of a hop
    [SerializeField] private float hitSpin = 500f; // Degrees per second, either way

    private static readonly List<DroppedWeapon> All = new(); // Oldest first

    private const float BodyHalfHeight = 22f; // Pixels from someone's middle to his feet

    private WeaponState state;
    private Rigidbody2D body;
    private float facing;
    private byte[] stains; // The blood on it when it was dropped, or when someone joined
    private bool isReady;
    private bool hasLine;
    private float glintOffset;

    // Server only, while it flies through the air at someone
    private PlayerNetworkController thrower;
    private bool isDangerous;
    private Vector2 lastPosition;

    public WeaponState GetState() { return state; }
    public uint[] ReadStains() { return pixelBody.ReadStains(); }

    /// <summary>
    /// Server only.
    /// </summary>
    public static DroppedWeapon Spawn(DroppedWeapon prefab, WeaponState state, Vector2 position, float angle, float facing, Vector2 velocity, float spin, uint[] stains)
    {
        DroppedWeapon weapon = Instantiate(prefab, position, Quaternion.Euler(0f, 0f, angle));
        weapon.state = state;
        weapon.facing = facing;
        weapon.stains = LevelPixels.Pack(stains);
        weapon.NetworkObject.Spawn(true);

        weapon.body.linearVelocity = velocity;
        weapon.body.angularVelocity = spin;
        return weapon;
    }

    // Server only
    public static void ClearAll()
    {
        while (All.Count > 0) All[0].NetworkObject.Despawn();
    }

    protected override void OnSynchronize<T>(ref BufferSerializer<T> serializer)
    {
        if (serializer.IsWriter && isReady) stains = LevelPixels.Pack(ReadStains());
        state.NetworkSerialize(serializer);
        serializer.SerializeValue(ref facing);
        serializer.SerializeValue(ref stains);
    }

    public override void OnNetworkSpawn()
    {
        body = GetComponent<Rigidbody2D>();
        body.gravityScale = gravity / -Physics2D.gravity.y;

        pixelBody.Initialize(look);
        WeaponLookData weaponLook = weapons.Get(state.id).look;
        pixelBody.SetWeapon(weaponLook.GetBody(state, false));
        pixelBody.SetWeaponShape(weaponLook.body);
        GetComponent<PolygonCollider2D>().SetPath(0, pixelBody.ShowWeaponAlone(facing));

        uint[] amounts = new uint[PixelBody.TotalPixels];
        LevelPixels.Unpack(stains, amounts);
        pixelBody.SetStains(amounts);
        hasLine = false;
        glintOffset = Random.Range(0f, handling.glintInterval);
        isReady = true;
        All.Add(this);
    }

    public override void OnNetworkDespawn() { All.Remove(this); }

    public override void OnDestroy()
    {
        All.Remove(this);
        base.OnDestroy();
    }

    #region PICKING UP
    /// <summary>
    /// The nearest one within reach of someone's body. One that still has bullets always comes first.
    /// </summary>
    public static DroppedWeapon FindNearest(Vector2 center, float reach)
    {
        DroppedWeapon nearest = null;
        float nearestDistance = 0f;

        foreach (DroppedWeapon weapon in All)
        {
            float distance = weapon.GetDistance(center);
            if (distance > reach) continue;

            bool isBetter = nearest == null || distance < nearestDistance;
            if (nearest != null && weapon.state.HasBullets() != nearest.state.HasBullets()) isBetter = weapon.state.HasBullets();
            if (!isBetter) continue;

            nearest = weapon;
            nearestDistance = distance;
        }

        return nearest;
    }

    // Units from the line between his head and his feet
    private float GetDistance(Vector2 center)
    {
        float halfHeight = BodyHalfHeight * PixelScale.UnitsPerPixel;
        Vector2 place = transform.position;
        return Vector2.Distance(place, new Vector2(center.x, Mathf.Clamp(place.y, center.y - halfHeight, center.y + halfHeight)));
    }

    // Null for none. Only on the screen of whoever would pick it up
    public static void ShowLine(DroppedWeapon chosen)
    {
        foreach (DroppedWeapon weapon in All) weapon.hasLine = weapon == chosen;
    }

    void Update()
    {
        if (!isReady || !IsSpawned) return;

        float time = Mathf.Repeat(Time.time + glintOffset, handling.glintInterval) / handling.glintTime;
        bool isGlinting = state.HasBullets() && !hasLine && time < 1f;
        pixelBody.SetPickUpLook(hasLine ? 1f : 0f, isGlinting ? Mathf.Sin(time * Mathf.PI) : 0f);
    }
    #endregion

    #region THROWN
    // Server only
    public void BeDangerous(PlayerNetworkController newThrower)
    {
        thrower = newThrower;
        isDangerous = true;
        lastPosition = body.position;
    }

    void FixedUpdate()
    {
        if (!isDangerous) return;

        Vector2 from = lastPosition;
        Vector2 way = body.position - from;
        lastPosition = body.position;
        if (way != Vector2.zero) TryStrike(from, way.normalized, way.magnitude);
        if (body.linearVelocity.magnitude < handling.dangerousSpeed) isDangerous = false;
    }

    // One person per throw, and then it falls down
    private void TryStrike(Vector2 from, Vector2 direction, float distance)
    {
        AttackData attack = weapons.Get(state.id).thrown;
        PlayerNetworkController struck = null;
        PixelPose struckPose = null;
        BodySegment struckSegment = default;
        Vector2Int struckCell = default;

        foreach (PlayerNetworkController target in PlayerNetworkController.All)
        {
            if (target == thrower || !target.TryGetPastBody(0f, out Vector2 center, out PixelPose pose)) continue;

            PixelBody targetBody = target.GetPlayerController().GetPixelBody();
            if (!targetBody.TryHitPixel(pose, from - center, direction, distance, attack.size.y, out float hitDistance, out BodySegment segment, out Vector2Int cell)) continue;

            distance = hitDistance;
            struck = target;
            struckPose = pose;
            struckSegment = segment;
            struckCell = cell;
        }

        if (struck == null) return;

        isDangerous = false;
        body.linearVelocity = new Vector2(-body.linearVelocity.x * handling.bounceOff, handling.bounceLift);
        struck.GetDamageController().HitBody(struckPose, struckSegment, struckCell, direction, attack);
    }
    #endregion

    public void Hit(Vector2 point, Vector2 direction)
    {
        if (!IsServer) return;

        body.AddForceAtPosition(direction * (hitPush * body.mass), point, ForceMode2D.Impulse);
        body.linearVelocity = new Vector2(body.linearVelocity.x, hitLift);
        body.angularVelocity = Random.Range(-hitSpin, hitSpin);
    }
}
