using Unity.Netcode;
using UnityEngine;

/// <summary>
/// A weapon nobody is holding, with the bullets it has left.
/// </summary>
public class DroppedWeapon : DroppedObject
{
    [SerializeField] private WeaponRegistry weapons;

    private WeaponState state;
    private bool hasLine;

    // Server only, while it flies through the air at someone
    private PlayerNetworkController thrower;
    private bool isDangerous;
    private Vector2 lastPosition;

    public WeaponState GetState() { return state; }

    protected override PixelBodyData GetLook() { return weapons.Get(state.id).look.GetBody(state, false); }
    protected override PixelBodyData GetShape() { return weapons.Get(state.id).look.body; }
    protected override bool IsGlinting() { return state.HasBullets(); }
    protected override bool HasLine() { return hasLine; }

    /// <summary>
    /// Server only.
    /// </summary>
    public static DroppedWeapon Spawn(DroppedWeapon prefab, WeaponState state, Vector2 position, float angle, float facing, Vector2 velocity, float spin, uint[] stains)
    {
        DroppedWeapon weapon = Instantiate(prefab, position, Quaternion.Euler(0f, 0f, angle));
        weapon.state = state;
        weapon.Launch(facing, velocity, spin, stains);
        return weapon;
    }

    protected override void OnSynchronize<T>(ref BufferSerializer<T> serializer)
    {
        base.OnSynchronize(ref serializer);
        state.NetworkSerialize(serializer);
    }

    #region PICKING UP
    /// <summary>
    /// The nearest one within reach of someone's body. One that still has bullets always comes first.
    /// </summary>
    public static DroppedWeapon FindNearest(Vector2 center, float reach)
    {
        DroppedWeapon nearest = null;
        float nearestDistance = 0f;

        foreach (DroppedObject dropped in All)
        {
            if (dropped is not DroppedWeapon weapon) continue;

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

    // Null for none. Only on the screen of whoever would pick it up
    public static void ShowLine(DroppedWeapon chosen)
    {
        foreach (DroppedObject dropped in All)
        {
            if (dropped is DroppedWeapon weapon) weapon.hasLine = weapon == chosen;
        }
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
}
