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
    [SerializeField] private AttackHitbox hitboxPrefab; // For its shards, when it breaks

    private const int StuckOrder = 12; // In front of players
    private const float MostStuckTurn = 45f; // Degrees a blade can go in crooked

    private readonly NetworkVariable<StuckState> stuck = new();
    private WeaponState state;
    private bool hasLine;
    private int freeOrder;

    // Server only, while it flies through the air at someone
    private PlayerNetworkController thrower;
    private bool isDangerous;
    private float momentum; // Times the damage, for how fast he was
    private float homing; // Degrees per second
    private bool isReturning; // To whoever threw it
    private float returnsAt;
    private BoomerangSettings boomerang;
    private bool isEndless; // Its wounds never stop bleeding
    private Vector2 lastPosition;
    private Vector2 lastDry; // Where it was a tick ago, to notice blood in between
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

    // The one closest to what he points at, on the way there or right beside it
    public static DroppedWeapon FindPointedAt(Vector2 from, Vector2 point, float range, float reach)
    {
        DroppedWeapon best = null;
        float bestDistance = float.MaxValue;
        Vector2 way = Vector2.ClampMagnitude(point - from, range);
        foreach (DroppedObject dropped in All)
        {
            if (dropped is not DroppedWeapon weapon) continue;

            Vector2 place = weapon.transform.position;
            float along = Mathf.Clamp01(Vector2.Dot(place - from, way) / Mathf.Max(0.001f, way.sqrMagnitude));
            float distance = Vector2.Distance(place, point);
            if (Vector2.Distance(place, from + way * along) > reach || distance >= bestDistance) continue;

            best = weapon;
            bestDistance = distance;
        }

        return best;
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
    public void BeDangerous(PlayerNetworkController newThrower, float newMomentum)
    {
        thrower = newThrower;
        momentum = newMomentum;
        PlayerCardController cards = thrower.GetCardController();
        isEndless = cards.Count(CardID.Blood_Moon) > 0;
        homing = cards.GetStat(StatID.Homing, 0f);
        if (cards.Count(CardID.Boomerang) > 0) StartReturning();
        isDangerous = true;
        lastPosition = body.position;
    }

    void FixedUpdate()
    {
        if (IsSpawned && IsServer && body.simulated) FlyThrough();
        if (isReturning) body.linearVelocity += Vector2.up * (GetGravity() * Time.fixedDeltaTime); // The lift of its spin holds it up, like a real one
        if (isReturning && ComeBack()) return;
        if (!isDangerous) return;

        Steer();
        Vector2 from = lastPosition;
        Vector2 way = body.position - from;
        lastPosition = body.position;
        if (way != Vector2.zero) TryStrike(from, way.normalized, way.magnitude);
        if (body.linearVelocity.magnitude < handling.dangerousSpeed && !isReturning) isDangerous = false;
    }

    // Server only. Off the floor, by a kick
    public void KickAway(PlayerNetworkController kicker, Vector2 velocity, float newMomentum)
    {
        const float lift = 6f; // Pixels, so it doesn't scrape along

        body.position += Vector2.up * (lift * PixelScale.UnitsPerPixel);
        body.linearVelocity = velocity;
        body.angularVelocity = -Mathf.Sign(velocity.x) * handling.throwSpin;
        BeDangerous(kicker, newMomentum);
    }

    // Toward what he points at now, until it's past that
    private void Steer()
    {
        if (homing <= 0f || isReturning && Time.time >= returnsAt || !thrower.IsSpawned) return;

        Vector2 wanted = thrower.GetPlayerController().GetAimPoint() - body.position;
        float turn = Vector2.SignedAngle(body.linearVelocity, wanted);
        if (wanted.magnitude < 0.7f || Mathf.Abs(turn) > 100f) return;

        float most = homing * Time.fixedDeltaTime;
        body.linearVelocity = Quaternion.Euler(0f, 0f, Mathf.Clamp(turn, -most, most)) * body.linearVelocity;
    }

    #region COMING BACK
    private void StartReturning()
    {
        boomerang = thrower.GetCardController().GetConfig().boomerang;
        momentum *= boomerang.power;
        returnsAt = Time.time + boomerang.delay;
        if (isReturning) return;

        isReturning = true;
    }

    // Anything in the way does that
    private void StopReturning() { isReturning = false; }

    // True once he has it again
    private bool ComeBack()
    {
        if (Time.time < returnsAt) return false;

        bool isLost = !thrower.IsSpawned || thrower.GetPlayerController().IsDead() || Time.time > returnsAt + boomerang.time;
        if (isLost)
        {
            StopReturning();
            return false;
        }

        Vector2 way = (Vector2)thrower.transform.position - body.position;
        body.linearVelocity = Vector2.MoveTowards(body.linearVelocity, way.normalized * handling.throwSpeed, boomerang.pull * Time.fixedDeltaTime);
        if (way.magnitude > boomerang.catchReach) return false;
        if (thrower.GetWeaponController().TryCatch(this)) return true;

        StopReturning();
        return false;
    }
    #endregion

    #region BREAKING
    // Only what's for hitting. A gun stays whole
    private bool IsBreaking() { return weapons.Get(state.id).melee != null && thrower.GetCardController().GetStat(StatID.Shards, 0f) > 0f; }

    private void Break(Vector2 place, Vector2 way, bool isBody, ulong struck)
    {
        System.Collections.Generic.List<Vector2Int> places = new();
        ListPixels(places);
        MatterManager.Instance.Shatter(places, way * 4f + Vector2.up * 3f, 4f);
        BreakRpc(thrower.NetworkObjectId, place, way, isBody, struck);
        NetworkObject.Despawn();
    }

    // Everyone sees the shards, but only the server's hurt
    [Rpc(SendTo.ClientsAndHost)]
    private void BreakRpc(ulong owner, Vector2 place, Vector2 way, bool isBody, ulong struck)
    {
        PlayerNetworkController thrownBy = PlayerNetworkController.All.Find(player => player.NetworkObjectId == owner);
        PlayerNetworkController hit = PlayerNetworkController.All.Find(player => player.NetworkObjectId == struck);
        if (thrownBy != null) hitboxPrefab.SpreadShards(thrownBy, place, way, isBody, hit);
    }
    #endregion

    // Like in molasses. It stops where it went in, and sinks from there
    private void FlyThrough()
    {
        HangingBlood hanging = BloodManager.Instance.GetHanging();
        Vector2 way = body.position - lastDry;
        float distance = way.magnitude;
        float dry = lastDry == Vector2.zero ? distance : hanging.GetDistance(lastDry, way.normalized, distance);
        bool isIn = dry < distance || hanging.Contains(body.position);
        if (isIn && dry < distance) body.position = lastDry + way.normalized * Mathf.Min(distance, dry + PixelScale.UnitsPerPixel);
        if (isIn) SlowDown(handling.matter.bloodDensity); // Something this big and heavy hardly notices air
        lastDry = body.position;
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
        StopReturning();
        HitForce force = GetForce();
        body.linearVelocity = new Vector2(-body.linearVelocity.x * handling.bounceOff, handling.bounceLift);
        MaterialID surface = struck.GetPlayerController().GetPixelBody().GetOutside(struckSegment, struckCell); // Before it's torn off
        SoundHitRpc(surface, from + direction * distance, isHandle);
        if (!struck.GetDamageController().HitBody(struckPose, struckSegment, struckCell, direction, attack, force)) return;
        if (IsBreaking())
        {
            Break(from + direction * distance, direction, true, struck.NetworkObjectId);
            return;
        }

        if (!weapon.isSticking || isHandle) return;

        Vector2 bladeWay = Quaternion.Euler(0f, 0f, Mathf.Clamp(turn, -MostStuckTurn, MostStuckTurn)) * direction;
        StickIn(struck, struckSegment, struckCell, bladeWay);
    }

    // Like a bullet, it hits as hard as it's fast. A normal throw is 1
    private HitForce GetForce()
    {
        float speed = Mathf.Clamp(body.linearVelocity.magnitude / handling.throwSpeed, handling.throwPower.Min, handling.throwPower.Max);
        return new HitForce { power = speed * momentum, depth = 1f, push = speed, isEndless = isEndless, attacker = thrower };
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
        if (!IsSpawned || !IsServer || !isLevel) return;

        if (isDangerous && IsBreaking())
        {
            isDangerous = false;
            ContactPoint2D wall = collision.GetContact(0);
            Break(wall.point, wall.normal, false, 0);
            return;
        }

        StopReturning();
        if (Time.time - lastDropSound < handling.dropPause) return;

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
    public void StickIn(PlayerNetworkController struck, BodySegment segment, Vector2Int cell, Vector2 direction)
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
