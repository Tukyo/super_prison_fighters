using System;
using System.Collections.Generic;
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
    private readonly NetworkVariable<bool> isAloft = new(); // Someone's cards hold it in the air, so nobody can pick it up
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
    private float steeredUntil; // To the cursor of whoever threw it
    private float stormEnds; // Until then it circles him
    private float stormAngle;
    private bool isPet; // Floats at his shoulder
    private readonly Dictionary<PlayerNetworkController, float> cutUntil = new(); // When it can hit them again, while it stays in the air
    private bool isEndless; // Its wounds never stop bleeding
    private WeaponPieces pieces; // While it's broken and on its way back together, on every machine
    private int seenShots; // Of whoever threw it, to fire a piece along with each
    private int seenSwings;
    private Vector2 lastPosition;
    private Vector2 lastDry; // Where it was a tick ago, to notice blood in between

    public WeaponState GetState() { return state; }
    public bool IsStuck() { return stuck.Value.target != 0; }
    public bool IsInPieces() { return pieces != null; }
    protected override bool IsStuckInSomeone() { return IsStuck() || IsInPieces(); }

    protected override ItemDrawing GetDrawing() { return GetFloorLook() != null ? GetFloorLook().GetDrawing(false, true, state.paint) : weapons.Get(state.id).look.GetStateDrawing(state, false); }
    protected override uint GetPaint() { return state.paint; }
    protected override ItemDrawing GetShape() { return GetLook().GetShape(); }
    protected override SoundID GetDropSound() { return weapons.Get(state.id).look.dropSound; }
    protected override float GetDropPitch() { return weapons.Get(state.id).look.dropPitch; }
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
            if (dropped is not DroppedWeapon weapon || weapon.isAloft.Value) continue;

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
            if (dropped is not DroppedWeapon weapon || weapon.isAloft.Value) continue;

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
        if (pieces != null)
        {
            MovePieces();
            return;
        }

        if (IsSpawned && IsServer && isAloft.Value != IsStayingUp()) isAloft.Value = IsStayingUp();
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
    public override void KickAway(PlayerNetworkController kicker, Vector2 velocity, float newMomentum)
    {
        base.KickAway(kicker, velocity, newMomentum);
        BeDangerous(kicker, newMomentum);
    }

    // Flies at people like a thrown one
    protected override void TakeBlast(Vector2 velocity, float spin, PlayerNetworkController owner)
    {
        if (IsStuck() || IsInPieces()) return;

        base.TakeBlast(velocity, spin, owner);
        if (owner != null) BeDangerous(owner, 1f);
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
        isReturning = true;
        PlayerCardController cards = thrower.GetCardController();
        if (cards.GetSynergyCount(SynergyID.Remote_Blade) > 0) steeredUntil = Time.time + cards.GetSynergies().remoteBlade.time;
    }

    private void StopReturning()
    {
        isReturning = false;
        steeredUntil = 0f;
        stormEnds = 0f;
        isPet = false;
    }

    private bool IsSteered() { return Time.time < steeredUntil; }
    private bool IsStorming() { return Time.time < stormEnds; }
    private bool IsHeldUp() { return isReturning && (isPet || IsStorming()); } // Whatever it hits. A steered one gets lost
    private bool IsStayingUp() { return isReturning && (isPet || IsSteered() || IsStorming()); }
    public bool IsPetOf(PlayerNetworkController owner) { return isPet && thrower == owner; }

    public void BecomePet(PlayerNetworkController owner)
    {
        isPet = true;
        BeDangerous(owner, 1f);
        boomerang = owner.GetCardController().GetConfig().boomerang;
        isReturning = true;
        steeredUntil = 0f;
        returnsAt = Time.time;
    }

    // At his shoulder, until someone comes too close
    private void Guard()
    {
        const float pull = 9f;

        FloatingShivSettings settings = thrower.GetCardController().GetSynergies().floatingShiv;
        PlayerMoveState state = thrower.GetPlayerController().GetMoveState();
        float side = state.aim.x < 0f ? 1f : -1f;
        Vector2 home = state.position + new Vector2(side * 0.55f, 0.95f + Mathf.Sin(Time.time * 4f) * 0.08f);
        Vector2 wanted = (home - body.position) * pull;
        Vector2 point = Vector2.up;
        PlayerNetworkController prey = FindPrey(state.position, settings.reach);
        if (prey != null)
        {
            wanted = ((Vector2)prey.transform.position - body.position).normalized * handling.throwSpeed;
            point = wanted;
        }

        body.linearVelocity = Vector2.ClampMagnitude(wanted, handling.throwSpeed);
        body.angularVelocity = Mathf.Clamp(Vector2.SignedAngle(transform.up, point) * 20f, -1500f, 1500f);
    }

    private PlayerNetworkController FindPrey(Vector2 middle, float reach)
    {
        PlayerNetworkController nearest = null;
        foreach (PlayerNetworkController player in PlayerNetworkController.All)
        {
            bool isResting = cutUntil.TryGetValue(player, out float until) && Time.time < until;
            float distance = Vector2.Distance(player.transform.position, middle);
            if (player == thrower || isResting || distance > reach || player.GetPlayerController().IsDead()) continue;
            if (Physics2D.Linecast(body.position, player.transform.position, handling.solidLayers).collider != null) continue;

            nearest = player;
            reach = distance;
        }

        return nearest;
    }

    // Server only. Everything that lies around rises and circles him
    public static void StartStorm(PlayerNetworkController owner)
    {
        List<DroppedWeapon> lifted = new();
        foreach (DroppedObject dropped in All)
        {
            if (dropped is DroppedWeapon weapon && !weapon.IsStuck() && !weapon.isPet && !weapon.IsInPieces()) lifted.Add(weapon);
        }

        for (int i = 0; i < lifted.Count; i++) lifted[i].JoinStorm(owner, 360f * i / lifted.Count);
    }

    private void JoinStorm(PlayerNetworkController owner, float angle)
    {
        BladeStormSettings settings = owner.GetCardController().GetSynergies().bladeStorm;
        BeDangerous(owner, 1f);
        steeredUntil = 0f;
        returnsAt = Time.time;
        stormEnds = Time.time + settings.time;
        stormAngle = angle;
        body.angularVelocity = handling.throwSpin;
    }

    private void Circle()
    {
        const float pull = 12f; // Of the way there, per second

        BladeStormSettings settings = thrower.GetCardController().GetSynergies().bladeStorm;
        stormAngle += settings.turnSpeed * Time.fixedDeltaTime;
        Vector2 place = (Vector2)thrower.transform.position + (Vector2)(Quaternion.Euler(0f, 0f, stormAngle) * Vector2.right) * settings.radius;
        body.linearVelocity = Vector2.ClampMagnitude((place - body.position) * pull, handling.throwSpeed * 1.3f);
    }

    private void FollowCursor()
    {
        const float pull = 7f;

        Vector2 way = thrower.GetPlayerController().GetAimPoint() - body.position;
        Vector2 wanted = Vector2.ClampMagnitude(way * pull, handling.throwSpeed);
        body.linearVelocity = Vector2.MoveTowards(body.linearVelocity, wanted, boomerang.pull * Time.fixedDeltaTime);
    }

    // A wall on the way out only turns it around sooner. One on the way back stops it, and it falls
    private void TurnAtWall(Collision2D collision)
    {
        const float grace = 0.15f; // Seconds, because its other end often touches the same wall

        bool isLost = IsSteered() || Time.time > returnsAt + grace && !IsStayingUp();
        if (isLost)
        {
            StopReturning();
            return;
        }

        Vector2 normal = collision.GetContact(0).normal;
        Vector2 velocity = collision.relativeVelocity; // From before it hit
        if (Vector2.Dot(velocity, normal) > 0f) velocity = -velocity;

        MaterialData metal = handling.matter.materials.Get(MaterialID.Metal);
        body.linearVelocity = Flight.Bounce(velocity, normal, metal.bounciness, metal.friction);
        body.angularVelocity = (body.angularVelocity < 0f ? -1f : 1f) * handling.throwSpin;
        returnsAt = Mathf.Min(returnsAt, Time.time);
    }

    // True once he has it again
    private bool ComeBack()
    {
        if (Time.time < returnsAt) return false;

        float latest = Mathf.Max(returnsAt, steeredUntil) + boomerang.time;
        bool isLost = !thrower.IsSpawned || thrower.GetPlayerController().IsDead() || stormEnds > 0f && !IsStorming() || Time.time > latest && !IsStayingUp();
        if (isLost)
        {
            StopReturning();
            return false;
        }

        if (isPet) Guard();
        else if (IsStorming()) Circle();
        else if (IsSteered()) FollowCursor();
        if (IsStayingUp()) return false;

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
        if (thrower.GetCardController().GetSynergyCount(SynergyID.Reassembly) > 0)
        {
            BreakRpc(thrower.NetworkObjectId, place, way, isBody, struck);
            FallApart(way);
            return;
        }

        List<Vector2Int> places = new();
        ListPixels(places);
        MatterManager.Instance.Shatter(places, way * 4f + Vector2.up * 3f, 4f);
        BreakRpc(thrower.NetworkObjectId, place, way, isBody, struck);
        NetworkObject.Despawn();
    }

    // Server only. Nothing of it gets lost
    private void FallApart(Vector2 way)
    {
        isAloft.Value = true;
        isDangerous = false;
        StopReturning();
        PlayerMoveState state = thrower.GetPlayerController().GetMoveState();
        seenShots = state.weapon.shotCount;
        seenSwings = state.melee.count;
        FallApartRpc(thrower.NetworkObjectId, body.position, body.rotation, way, UnityEngine.Random.Range(1, int.MaxValue));
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void FallApartRpc(ulong owner, Vector2 place, float angle, Vector2 way, int seed)
    {
        PlayerNetworkController thrownBy = PlayerNetworkController.All.Find(player => player.NetworkObjectId == owner);
        if (thrownBy == null) return;

        transform.SetPositionAndRotation(place, Quaternion.Euler(0f, 0f, angle));
        List<Vector2Int> places = new();
        List<Vector2Int> cells = new();
        List<Color32> colors = new();
        ListPixels(places);
        GetLook().ListPixels(false, true, state.paint, cells, colors);
        while (colors.Count < places.Count) colors.Add(new Color32(130, 130, 140, 255));

        PlayerCardController cards = thrownBy.GetCardController();
        bool isCircling = cards.GetSynergyCount(SynergyID.Circling_Pieces) > 0;
        pieces = new WeaponPieces(places, colors, way, seed, isCircling, thrownBy, cards.GetSynergies().reassembly, handling.solidLayers);
        MatterManager.Instance.AddPieces(pieces);
        pixelBody.SetVisible(false);
        body.simulated = false;
    }

    private void MovePieces()
    {
        if (IsServer && IsSpawned) StrikeWithPieces();
        pieces.Move(Time.fixedDeltaTime);
        if (!IsServer || !IsSpawned) return;

        transform.position = pieces.GetMiddle();
        bool isOwnerThere = thrower != null && thrower.IsSpawned && !thrower.GetPlayerController().IsDead();
        if (isOwnerThere) FireAlong();
        if (isOwnerThere && !pieces.IsWhole()) return;
        if (isOwnerThere && thrower.GetWeaponController().TryCatch(this)) return;

        BecomeWholeRpc(transform.position);
    }

    // One piece with everything he shoots or swings
    private void FireAlong()
    {
        PlayerMoveState state = thrower.GetPlayerController().GetMoveState();
        bool isAttacking = state.weapon.shotCount != seenShots && state.weapon.shotCount > 0 || state.melee.count != seenSwings;
        seenShots = state.weapon.shotCount;
        seenSwings = state.melee.count;
        if (isAttacking) FirePieceRpc(state.aim);
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void FirePieceRpc(Vector2 aim) { if (pieces != null) pieces.TryFire(aim); }

    // He couldn't take it, so it lies there again
    [Rpc(SendTo.ClientsAndHost)]
    private void BecomeWholeRpc(Vector2 place)
    {
        RemovePieces();
        transform.position = place;
        body.position = place;
        body.simulated = true;
        pixelBody.SetVisible(true);
    }

    private void RemovePieces()
    {
        if (pieces != null && MatterManager.Instance != null) MatterManager.Instance.RemovePieces(pieces);
        pieces = null;
    }

    public override void OnNetworkDespawn()
    {
        RemovePieces();
        base.OnNetworkDespawn();
    }

    private void StrikeWithPieces()
    {
        ReassemblySettings settings = thrower.GetCardController().GetSynergies().reassembly;
        AttackData attack = GetAttack(false);
        for (int i = 0; i < pieces.Count(); i++)
        {
            if (!pieces.TryGetStrike(i, Time.fixedDeltaTime, out Vector2 from, out Vector2 way, out float distance)) continue;

            foreach (PlayerNetworkController target in PlayerNetworkController.All)
            {
                bool isResting = cutUntil.TryGetValue(target, out float until) && Time.time < until;
                if (target == thrower || isResting || !target.TryGetPastBody(0f, out Vector2 center, out PixelPose pose)) continue;
                if (!target.GetPlayerController().GetPixelBody().TryHitPixel(pose, from - center, way, distance, attack.size.y, out float hitDistance, out BodySegment segment, out Vector2Int cell)) continue;

                cutUntil[target] = Time.time + settings.hitPause;
                SoundHitRpc(target.GetPlayerController().GetPixelBody().GetOutside(segment, cell), from + way * hitDistance, false);
                target.GetDamageController().HitBody(pose, segment, cell, way, attack, new HitForce { power = settings.power * momentum, depth = 1f, push = settings.power, isEndless = isEndless, attacker = thrower });
                break;
            }
        }
    }

    // Everyone sees the shards, but only the server's hurt
    [Rpc(SendTo.ClientsAndHost)]
    private void BreakRpc(ulong owner, Vector2 place, Vector2 way, bool isBody, ulong struck)
    {
        PlayerNetworkController thrownBy = PlayerNetworkController.All.Find(player => player.NetworkObjectId == owner);
        PlayerNetworkController hit = PlayerNetworkController.All.Find(player => player.NetworkObjectId == struck);
        if (thrownBy == null) return;

        int count = Mathf.RoundToInt(thrownBy.GetCardController().GetStat(StatID.Shards, 0f));
        hitboxPrefab.SpreadShards(count, thrownBy, place, way, isBody, hit);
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
            if (target == thrower || cutUntil.TryGetValue(target, out float until) && Time.time < until || !target.TryGetPastBody(0f, out Vector2 center, out PixelPose pose)) continue;

            PixelBody targetBody = target.GetPlayerController().GetPixelBody();
            if (!targetBody.TryHitPixel(pose, from - center, direction, distance, attack.size.y, out float hitDistance, out BodySegment segment, out Vector2Int cell)) continue;

            distance = hitDistance;
            struck = target;
            struckPose = pose;
            struckSegment = segment;
            struckCell = cell;
        }

        if (struck == null) return;

        if (IsHeldUp())
        {
            cutUntil[struck] = Time.time + (isPet ? thrower.GetCardController().GetSynergies().floatingShiv.pause : thrower.GetCardController().GetSynergies().remoteBlade.hitPause);
            MaterialID outside = struck.GetPlayerController().GetPixelBody().GetOutside(struckSegment, struckCell);
            SoundHitRpc(outside, from + direction * distance, isHandle);
            struck.GetDamageController().HitBody(struckPose, struckSegment, struckCell, direction, attack, GetForce());
            return;
        }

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
        if (!IsSpawned || !IsServer || pieces != null || !IsLevel(collision)) return;

        if (TryBounce(collision))
        {
            SoundLanding(collision);
            return;
        }

        if (isDangerous && IsBreaking())
        {
            isDangerous = false;
            ContactPoint2D wall = collision.GetContact(0);
            Break(wall.point, wall.normal, false, 0);
            return;
        }

        if (isReturning) TurnAtWall(collision);
        SoundLanding(collision);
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
        if (IsSpawned && pieces == null) ShowStuck();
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
