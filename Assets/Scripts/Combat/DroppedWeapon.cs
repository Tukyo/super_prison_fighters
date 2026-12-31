using System;
using Unity.Netcode;
using UnityEngine;

// Where a blade is in someone's body
public struct StuckState : INetworkSerializable, IEquatable<StuckState>
{
    public ulong target; // 0 for nobody
    public BodySegment segment;
    public Vector2 cell; // On his canvas
    public float turn; // Degrees, from how that part of him is turned

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref target);
        serializer.SerializeValue(ref segment);
        serializer.SerializeValue(ref cell);
        serializer.SerializeValue(ref turn);
    }

    public readonly bool Equals(StuckState other) { return target == other.target && segment == other.segment && cell == other.cell && turn == other.turn; }
}

/// <summary>
/// A weapon nobody is holding, with the bullets it has left. A thrown blade can stick in someone until it's pulled out or he dies.
/// </summary>
public class DroppedWeapon : DroppedObject
{
    [SerializeField] private WeaponRegistry weapons;

    private const int StuckOrder = 12; // In front of players
    private const float MostStuckTurn = 45f; // Degrees a blade can go in crooked

    private readonly NetworkVariable<StuckState> stuck = new();
    private WeaponState state;
    private bool hasLine;
    private int freeOrder;

    // Server only, while it flies through the air at someone
    private PlayerNetworkController thrower;
    private bool isDangerous;
    private Vector2 lastPosition;
    private float lastDropSound = float.NegativeInfinity;

    public WeaponState GetState() { return state; }
    public bool IsStuck() { return stuck.Value.target != 0; }

    protected override ItemDrawing GetDrawing() { return GetFloorLook() != null ? GetShape() : weapons.Get(state.id).look.GetStateDrawing(state, false); }
    protected override ItemDrawing GetShape() { return GetLook().GetDrawing(false, true); }
    private ItemLookData GetFloorLook() { return weapons.Get(state.id).look.floorLook; }

    protected override ItemLookData GetLook()
    {
        ItemLookData floorLook = GetFloorLook();
        return floorLook != null ? floorLook : weapons.Get(state.id).look;
    }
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

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();
        freeOrder = pixelBody.GetRenderer().sortingOrder;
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
        WeaponData weapon = weapons.Get(state.id);
        float turn = Vector2.SignedAngle(direction, transform.up); // It's drawn pointing up
        bool isHandle = weapon.isSticking && Mathf.Abs(turn) > weapon.stickAngle;
        AttackData attack = GetAttack(isHandle);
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
        HitForce force = GetForce();
        body.linearVelocity = new Vector2(-body.linearVelocity.x * handling.bounceOff, handling.bounceLift);
        MaterialID surface = struck.GetPlayerController().GetPixelBody().GetOutside(struckSegment, struckCell); // Before it's torn off
        SoundHitRpc(surface, from + direction * distance, isHandle);
        struck.GetDamageController().HitBody(struckPose, struckSegment, struckCell, direction, attack, force);
        if (!weapon.isSticking || isHandle) return;

        Vector2 bladeWay = Quaternion.Euler(0f, 0f, Mathf.Clamp(turn, -MostStuckTurn, MostStuckTurn)) * direction;
        StickIn(struck, struckSegment, struckCell, bladeWay);
    }

    // Like a bullet, it hits as hard as it's fast. A normal throw is 1
    private HitForce GetForce()
    {
        float speed = Mathf.Clamp(body.linearVelocity.magnitude / handling.throwSpeed, handling.throwPower.Min, handling.throwPower.Max);
        return new HitForce { power = speed, depth = 1f, push = speed };
    }

    private AttackData GetAttack(bool isHandle)
    {
        WeaponData weapon = weapons.Get(state.id);
        return isHandle ? weapon.thrownHandle : weapon.thrown;
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void SoundHitRpc(MaterialID surface, Vector2 place, bool isHandle)
    {
        HitSoundData sounds = GetAttack(isHandle).hitSounds;
        if (sounds != null) AudioManager.Instance.PlayAt(sounds.Get(surface), place, 1f);
    }
    #endregion

    #region LANDING
    void OnCollisionEnter2D(Collision2D collision)
    {
        bool isLevel = (handling.solidLayers & (1 << collision.gameObject.layer)) != 0;
        if (!IsSpawned || !IsServer || !isLevel || Time.time - lastDropSound < handling.dropPause) return;

        // Only toward what it hits, so sliding along the floor is silent
        ContactPoint2D contact = collision.GetContact(0);
        float speed = Mathf.Abs(Vector2.Dot(contact.relativeVelocity, contact.normal));
        if (speed < handling.dropSpeeds.Min) return;

        lastDropSound = Time.time;
        float strength = Mathf.Pow(Mathf.InverseLerp(handling.dropSpeeds.Min, handling.dropSpeeds.Max, speed), handling.dropCurve);
        SoundDropRpc(contact.point, Mathf.Lerp(handling.quietestDrop, 1f, strength));
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void SoundDropRpc(Vector2 place, float loudness)
    {
        WeaponLookData look = weapons.Get(state.id).look;
        AudioManager.Instance.PlayPitched(look.dropSound, place, loudness, look.dropPitch);
    }
    #endregion

    #region STUCK
    private void StickIn(PlayerNetworkController struck, BodySegment segment, Vector2Int cell, Vector2 direction)
    {
        PixelBody target = struck.GetPlayerController().GetPixelBody();
        if (struck.GetPlayerController().IsDead() || !target.TryFindNearest(segment, cell, out BodySegment place, out Vector2Int nearest)) return;

        PixelPose pose = target.GetPose();
        float angle = Mathf.Atan2(direction.y, direction.x * pose.facing) * Mathf.Rad2Deg - 90f; // It's drawn pointing up
        stuck.Value = new StuckState { target = struck.NetworkObjectId, segment = place, cell = nearest + new Vector2(0.5f, 0.5f), turn = angle - pose.GetAngle(place) };
        ShowStuck();
    }

    // After he moved, on every machine
    void LateUpdate()
    {
        if (IsSpawned) ShowStuck();
    }

    private void ShowStuck()
    {
        bool isStuck = stuck.Value.target != 0;
        if (body.simulated == isStuck)
        {
            body.simulated = !isStuck;
            pixelBody.GetRenderer().sortingOrder = isStuck ? StuckOrder : freeOrder;
        }

        if (!isStuck) return;

        if (TryGetTarget(out PixelBody target)) FollowBody(target);
        else if (IsServer) FallOut();
    }

    private bool TryGetTarget(out PixelBody target)
    {
        target = null;
        if (!NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(stuck.Value.target, out NetworkObject owner)) return false;

        PlayerController player = owner.GetComponent<PlayerController>();
        target = player.GetPixelBody();
        return !player.IsDead() && target.CountShownIn(1 << (int)stuck.Value.segment) > 0;
    }

    private void FollowBody(PixelBody target)
    {
        PixelPose pose = target.GetPose();
        float turn = pose.GetAngle(stuck.Value.segment) + stuck.Value.turn;
        Vector2 way = Quaternion.Euler(0f, 0f, turn) * Vector2.up;
        way.x *= pose.facing;

        float outside = GetShape().bounds.height * 0.5f - handling.stickDepth;
        Vector2 wound = (Vector2)target.transform.position + PixelBody.GetDrawnPoint(stuck.Value.segment, stuck.Value.cell, pose);
        transform.SetPositionAndRotation(wound - way * (outside * PixelScale.UnitsPerPixel), Quaternion.Euler(0f, 0f, pose.facing * turn));
    }

    private void FallOut()
    {
        stuck.Value = default;
        ShowStuck();
        body.position = transform.position;
        body.rotation = transform.eulerAngles.z;
        body.linearVelocity = Vector2.up * handling.dropLift;
        body.angularVelocity = UnityEngine.Random.Range(-handling.dropSpin, handling.dropSpin);
    }
    #endregion
}
