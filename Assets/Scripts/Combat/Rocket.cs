using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// A rocket on its way. The server moves it. Nothing bounces off it: whatever it touches, or whatever hits it, sets it off. Its owner's
/// cards can change that.
/// </summary>
public class Rocket : DroppedObject
{
    [SerializeField] private WeaponRegistry weapons;

    private const int HistorySize = 32; // Ticks
    private const float SwarmSight = 1.9f; // Units ahead where it notices a wall
    private const float LeaveTime = 0.25f; // Seconds. Blood can be the last he had, and then his body and launcher fall right behind it

    private static readonly List<Rocket> Flying = new();

    private WeaponID launcher;
    private uint paint;
    private RocketData data;
    private float tipDistance; // Units from its middle
    private float tailDistance;
    private SmokeTrail smoke;
    private AudioSource sound; // Of its flight
    private AudioSource bloodSound;
    private float loudness;
    private float heardSpeed; // Units per second, a bit smoother than it is
    private Vector2 heardPlace;
    private float age; // On every machine
    private byte bloodSize; // Pixels from its middle to its edge. 0 when it's a real one
    private bool isAcid;
    private BloodBlob blob;

    // Server only
    private PlayerNetworkController owner;
    private PlayerNetworkController bleeder; // Whose blood it is, also when someone kicks it
    private BloodRocketSettings blood;
    private Vector2 direction;
    private float speed;
    private bool isSetOff;
    private bool isBouncing; // Its own small blast doesn't set it off
    private int bouncesLeft;
    private float returnsAt; // Infinity for never
    private float opensAt = float.PositiveInfinity; // With Buckshot
    private Rocket[] others; // That came out of the same one. They don't set each other off
    private float turnSide; // The way with more room to turn around in. 0 until it does
    private float checkedTail; // Units behind its middle that count for hits. Grows again after a turn, or its tail would be in the wall
    private readonly List<Vector2> pastPlaces = new(); // Newest last

    private static readonly RaycastHit2D[] hits = new RaycastHit2D[8];

    protected override ItemLookData GetLook() { return data.look; }
    protected override ItemDrawing GetDrawing() { return data.look.GetDrawing(false, true, paint); }
    protected override ItemDrawing GetShape() { return data.look.GetShape(); }
    protected override uint GetPaint() { return paint; }
    protected override bool IsGlinting() { return false; }
    protected override SoundID GetDropSound() { return SoundID.None; }
    protected override float GetDropPitch() { return 1f; }

    /// <summary>
    /// Server only. The reach is how far its tip is from the shoulder when it starts.
    /// </summary>
    public static void Spawn(WeaponID launcher, RocketData data, uint paint, Vector2 shoulder, Vector2 aim, float reach, PlayerNetworkController owner, bool isBlood)
    {
        float facing = aim.x < 0f ? -1f : 1f;
        Rocket rocket = Instantiate(data.prefab, shoulder, Quaternion.Euler(0f, 0f, GetTurn(aim, facing)));
        rocket.launcher = launcher;
        rocket.paint = paint;
        rocket.data = data;
        rocket.owner = owner;
        rocket.direction = aim;
        if (isBlood) rocket.BecomeBlood();
        rocket.speed = owner.GetCardController().GetStat(StatID.Bullet_Speed, isBlood ? rocket.blood.speed : data.launchSpeed);
        rocket.Measure();
        rocket.checkedTail = rocket.tailDistance;
        rocket.UseCards();

        // A tube that pokes through a wall still hits the wall
        bool isBlocked = rocket.TryFindHit(shoulder, reach, out float free, out _);
        rocket.transform.position = shoulder + aim * ((isBlocked ? free : reach) - rocket.tipDistance);
        rocket.isSetOff = isBlocked;
        rocket.Launch(facing, aim * rocket.speed, 0f, new uint[PixelBody.TotalPixels]);
    }

    private void BecomeBlood()
    {
        bleeder = owner;
        blood = owner.GetCardController().GetSynergies().bloodRocket;
        bloodSize = (byte)blood.size;
        isAcid = BloodManager.IsAcid(bleeder);
    }

    private bool IsBlood() { return bloodSize > 0; }
    private int GetThickness() { return IsBlood() ? bloodSize * 3 / 2 : data.thickness; }

    // Everything is drawn pointing right, or left when it's mirrored
    private static float GetTurn(Vector2 way, float facing) { return Mathf.Atan2(way.y * facing, way.x * facing) * Mathf.Rad2Deg; }

    private void Measure()
    {
        tipDistance = tailDistance = bloodSize * PixelScale.UnitsPerPixel;
        if (IsBlood()) return;

        ItemDrawing shape = GetShape();
        tipDistance = (shape.bounds.xMax - shape.GetBalance().x) * PixelScale.UnitsPerPixel;
        tailDistance = (shape.GetBalance().x - shape.bounds.xMin) * PixelScale.UnitsPerPixel;
    }

    protected override void OnSynchronize<T>(ref BufferSerializer<T> serializer)
    {
        base.OnSynchronize(ref serializer);
        serializer.SerializeValue(ref launcher);
        serializer.SerializeValue(ref paint);
        serializer.SerializeValue(ref age);
        serializer.SerializeValue(ref bloodSize);
        serializer.SerializeValue(ref isAcid);
    }

    public override void OnNetworkSpawn()
    {
        data = weapons.Get(launcher).rocket;
        Measure();
        base.OnNetworkSpawn();

        // It finds what it hits by itself, before it's in it
        GetComponent<PolygonCollider2D>().enabled = false;
        body.gravityScale = 0f;
        body.angularDamping = 0f;
        Flying.Add(this);
        sound = AudioManager.Instance.StartSilentLoop(data.flySound);
        heardSpeed = data.launchSpeed;
        heardPlace = transform.position;
        if (IsBlood())
        {
            pixelBody.SetVisible(false);
            blob = new BloodBlob { radius = bloodSize, isAcid = isAcid, place = transform.position, way = GetWay() };
            BloodManager.Instance.AddBlob(blob);
            bloodSound = AudioManager.Instance.StartSilentLoop(data.bloodSound);
            return;
        }

        smoke = Instantiate(data.smokePrefab);
        smoke.Begin(data, GetTail());
    }

    public override void OnNetworkDespawn()
    {
        Stop();
        base.OnNetworkDespawn();
    }

    public override void OnDestroy()
    {
        Stop();
        base.OnDestroy();
    }

    private void Stop()
    {
        const float fadeTime = 0.05f;

        Flying.Remove(this);
        if (blob != null && BloodManager.Instance != null) BloodManager.Instance.RemoveBlob(blob);
        if (smoke != null) smoke.End();
        if (sound != null && AudioManager.Instance != null) AudioManager.Instance.StopOne(sound, fadeTime);
        if (bloodSound != null && AudioManager.Instance != null) AudioManager.Instance.StopOne(bloodSound, fadeTime);
        smoke = null;
        sound = null;
        bloodSound = null;
    }

    private Vector2 GetWay() { return transform.right * (GetFacing() < 0f ? -1f : 1f); }
    private Vector2 GetTail() { return (Vector2)transform.position - GetWay() * tailDistance; }

    /// <summary>
    /// The first one in the way of something that flies. The ticks are how far in the past the shooter saw it, and the distance gets
    /// shorter when there is one.
    /// </summary>
    public static Rocket FindHit(Vector2 start, Vector2 way, float thickness, float rewindTicks, Rocket ignored, ref float distance)
    {
        Rocket nearest = null;
        foreach (Rocket rocket in Flying)
        {
            if (rocket == ignored || ignored != null && ignored.IsWithMe(rocket) || !rocket.TryGetHit(start, way, thickness, rewindTicks, distance, out float hitDistance)) continue;

            nearest = rocket;
            distance = hitDistance;
        }

        return nearest;
    }

    // Against a box as long and as thick as it is
    private bool TryGetHit(Vector2 start, Vector2 way, float thickness, float rewindTicks, float mostDistance, out float distance)
    {
        Vector2 right = GetWay();
        Vector2 up = Vector2.Perpendicular(right);
        Vector2 away = start - GetPastPlace(rewindTicks);
        float halfHeight = (GetThickness() * PixelScale.UnitsPerPixel + thickness) * 0.5f;
        float enter = 0f;
        float leave = mostDistance;
        distance = 0f;
        bool isCrossing = Narrow(Vector2.Dot(away, right), Vector2.Dot(way, right), -tailDistance, tipDistance, ref enter, ref leave)
            && Narrow(Vector2.Dot(away, up), Vector2.Dot(way, up), -halfHeight, halfHeight, ref enter, ref leave);
        if (!isCrossing) return false;

        distance = enter;
        return true;
    }

    // The part of the way on which it's between the two. False for none
    private static bool Narrow(float place, float way, float min, float max, ref float enter, ref float leave)
    {
        if (Mathf.Abs(way) < 0.0001f) return place >= min && place <= max;

        float first = (min - place) / way;
        float second = (max - place) / way;
        enter = Mathf.Max(enter, Mathf.Min(first, second));
        leave = Mathf.Min(leave, Mathf.Max(first, second));
        return enter <= leave;
    }

    private Vector2 GetPastPlace(float ticks)
    {
        int index = pastPlaces.Count - 1 - Mathf.RoundToInt(ticks);
        return index < 0 || ticks <= 0f ? transform.position : pastPlaces[index];
    }

    #region SERVER
    // At the end of the tick, because whoever calls this may be going through a list it's on
    public void SetOff() { if (IsServer) isSetOff = true; }

    // Only Field Goal does that. Now it's his
    public override void KickAway(PlayerNetworkController kicker, Vector2 velocity, float momentum)
    {
        owner = kicker;
        direction = velocity.normalized;
        speed = Mathf.Max(speed, velocity.magnitude);
        checkedTail = 0f;
        UseCards();
    }

    protected override void TakeBlast(Vector2 velocity, float spin, PlayerNetworkController from)
    {
        bool isOwnCluster = others != null && from == owner;
        if (!isBouncing && !isOwnCluster) SetOff();
    }

    // The closest one someone could kick. Null for none
    public static Rocket FindNear(Vector2 center, float reach)
    {
        Rocket nearest = null;
        foreach (Rocket rocket in Flying)
        {
            float distance = rocket.GetDistance(center);
            if (distance > reach) continue;

            nearest = rocket;
            reach = distance;
        }

        return nearest;
    }

    private void UseCards()
    {
        PlayerCardController cards = owner.GetCardController();
        bool isBomb = cards.GetSynergyCount(SynergyID.Bouncing_Bomb) > 0;
        bool isComingBack = cards.GetSynergyCount(SynergyID.Return_To_Sender) > 0;
        bouncesLeft = isBomb ? Mathf.RoundToInt(cards.GetStat(StatID.Bullet_Bounces, 0f)) : 0;
        returnsAt = isComingBack ? Time.time + cards.GetSynergies().returnToSender.delay : float.PositiveInfinity;
        turnSide = 0f;
        if (others == null && cards.GetSynergyCount(SynergyID.Cluster) > 0) opensAt = Time.time + cards.GetSynergies().cluster.delay;
    }

    #region CLUSTER
    private void OpenUp()
    {
        ClusterSettings settings = owner.GetCardController().GetSynergies().cluster;
        Vector2 place = body.position;
        NetworkObject.Despawn();
        Rocket[] parts = new Rocket[settings.parts];
        for (int i = 0; i < parts.Length; i++)
        {
            float angle = settings.spread * (i / (parts.Length - 1f) - 0.5f);
            parts[i] = SpawnPart(place, Quaternion.Euler(0f, 0f, angle) * direction, parts);
        }
    }

    private Rocket SpawnPart(Vector2 place, Vector2 way, Rocket[] parts)
    {
        float facing = way.x < 0f ? -1f : 1f;
        Rocket part = Instantiate(data.prefab, place, Quaternion.Euler(0f, 0f, GetTurn(way, facing)));
        part.launcher = launcher;
        part.paint = paint;
        part.data = data;
        part.owner = owner;
        part.bleeder = bleeder;
        part.blood = blood;
        part.bloodSize = (byte)(bloodSize * 2 / 3);
        part.isAcid = isAcid;
        part.direction = way;
        part.speed = speed;
        part.age = age;
        part.others = parts;
        part.Measure();
        part.UseCards();
        part.Launch(facing, way * speed, 0f, new uint[PixelBody.TotalPixels]);
        return part;
    }

    private bool IsSwarm() { return others != null && owner != null && owner.IsSpawned && owner.GetCardController().Count(CardID.Spatial_Targeting) > 0 && Time.time < returnsAt; }

    // Around and around where he points, until they hit something or their time is up
    private void FollowCursor()
    {
        ClusterSettings settings = owner.GetCardController().GetSynergies().cluster;
        speed = Mathf.MoveTowards(speed, settings.swarmSpeed, 260f * Time.fixedDeltaTime);
        float most = settings.swarmTurn * Time.fixedDeltaTime;
        Vector2 point = owner.GetPlayerController().GetAimPoint();
        Vector2 wanted = point - body.position;
        RaycastHit2D wall = Physics2D.Raycast(body.position, direction, SwarmSight, handling.solidLayers);
        bool isMeantForIt = wall.collider != null && Vector2.Distance(wall.point, point) < 1f;
        if (wall.collider != null && !isMeantForIt) wanted = Vector2.Reflect(direction, wall.normal) + wall.normal;
        float turn = Vector2.SignedAngle(direction, wanted);
        direction = Quaternion.Euler(0f, 0f, Mathf.Clamp(turn, -most, most)) * direction;
        if (age > settings.swarmTime) SetOff();
    }

    private bool IsWithMe(Rocket other) { return others != null && System.Array.IndexOf(others, other) >= 0; }

    // Out of each other's way, or the first one would set off the rest
    private void KeepDistance()
    {
        float space = owner.GetCardController().GetSynergies().cluster.distance;
        foreach (Rocket other in others)
        {
            if (other == null || other == this || !other.IsSpawned) continue;

            Vector2 away = body.position - other.body.position;
            if (away.magnitude < space) direction = (direction + away.normalized * (0.25f * (1f - away.magnitude / space))).normalized;
        }
    }
    #endregion

    void FixedUpdate()
    {
        if (!IsSpawned || !IsServer) return;

        Vector2 tip = body.position + direction * tipDistance;
        if (isSetOff)
        {
            if (IsBlood()) Splash(tip, Vector2.zero);
            else Explode(tip);
            return;
        }

        if (IsOutside())
        {
            NetworkObject.Despawn();
            return;
        }

        pastPlaces.Add(body.position);
        if (pastPlaces.Count > HistorySize) pastPlaces.RemoveAt(0);

        if (Time.time >= opensAt && owner != null && owner.IsSpawned)
        {
            OpenUp();
            return;
        }

        if (TryComeBack()) return;

        SpeedUp();
        if (others != null && owner != null && owner.IsSpawned) KeepDistance();
        tip = body.position + direction * tipDistance;
        float distance = speed * Time.fixedDeltaTime;
        float length = checkedTail + tipDistance;
        if (TryFindHit(tip - direction * length, length + distance, out float free, out RaycastHit2D wall))
        {
            Vector2 place = tip + direction * Mathf.Max(0f, free - length);
            bool canBounce = bouncesLeft > 0 && wall.collider != null && owner != null && owner.IsSpawned;
            if (canBounce) Bounce(place, wall.normal);
            else if (IsBlood()) Splash(place, wall.normal);
            else Explode(place);
            return;
        }

        checkedTail = Mathf.Min(tailDistance, checkedTail + distance);
        body.linearVelocity = direction * speed;
        body.SetRotation(GetTurn(direction, GetFacing()));
        if (IsBlood()) Drip();
    }

    private bool IsOutside()
    {
        LevelPixels level = LevelManager.GetPixels();
        Vector2 cell = body.position / PixelScale.UnitsPerPixel - level.origin;
        return cell.x < 0f || cell.y < 0f || cell.x >= level.width || cell.y >= level.height;
    }

    // Falls like everything else, only less, and with the Homing card it turns to where its owner points
    private void SpeedUp()
    {
        if (IsTurningAround()) Brake();
        else if (IsBlood() && Time.time >= returnsAt) speed = GetStat(StatID.Bullet_Speed, blood.speed);
        else if (!IsBlood() && age > data.engineDelay) speed = Mathf.MoveTowards(speed, GetStat(StatID.Bullet_Speed, data.topSpeed), data.acceleration * Time.fixedDeltaTime);
        float fallShare = IsBlood() ? blood.fallShare : data.fallShare;
        if (IsBlood() && !float.IsPositiveInfinity(returnsAt)) fallShare = 0f; // What comes back doesn't fall, like a thrown weapon
        Vector2 velocity = Flight.Fall(direction * speed, handling.matter, fallShare, Time.fixedDeltaTime);
        direction = velocity.normalized;
        if (IsBlood()) speed = velocity.magnitude; // No engine keeps it at one

        if (IsSwarm())
        {
            FollowCursor();
            return;
        }

        float most = GetStat(StatID.Homing, 0f) * Time.fixedDeltaTime;
        if (most <= 0f || owner == null || !owner.IsSpawned || Time.time >= returnsAt) return;

        float turn = Vector2.SignedAngle(direction, owner.GetPlayerController().GetAimPoint() - body.position);
        if (Mathf.Abs(turn) < 100f) direction = Quaternion.Euler(0f, 0f, Mathf.Clamp(turn, -most, most)) * direction;
    }

    #region COMING BACK
    private bool IsTurningAround() { return Time.time >= returnsAt && Vector2.Dot(direction, GetWayBack()) < 0f; }
    private void Brake()
    {
        ReturnToSenderSettings settings = owner.GetCardController().GetSynergies().returnToSender;
        speed = Mathf.MoveTowards(speed, settings.turningSpeed, settings.brake * Time.fixedDeltaTime);
    }

    private Vector2 GetWayBack() { return (Vector2)owner.transform.position - body.position; }

    // Just far enough ahead to still turn around. Closer than that it's too late, and it can have that wall
    private bool IsWallComing()
    {
        const float space = 1.2f; // Units, for the turn itself

        if (bouncesLeft > 0) return false;

        ReturnToSenderSettings settings = owner.GetCardController().GetSynergies().returnToSender;
        float needed = Mathf.Max(0f, speed * speed - settings.turningSpeed * settings.turningSpeed) / (2f * settings.brake) + space;
        float late = speed * Time.fixedDeltaTime * 4f;
        RaycastHit2D wall = Physics2D.Raycast(body.position + direction * tipDistance, direction, needed + late, handling.solidLayers);
        return wall.collider != null && wall.distance >= needed;
    }

    // True once it's in its launcher again
    private bool TryComeBack()
    {
        if (float.IsPositiveInfinity(returnsAt)) return false;

        bool isLost = owner == null || !owner.IsSpawned || owner.GetPlayerController().IsDead();
        if (isLost)
        {
            returnsAt = float.PositiveInfinity;
            return false;
        }

        if (Time.time < returnsAt && !IsWallComing()) return false;

        returnsAt = Mathf.Min(returnsAt, Time.time);
        ReturnToSenderSettings settings = owner.GetCardController().GetSynergies().returnToSender;
        Vector2 way = GetWayBack();
        if (Time.time > returnsAt + settings.time)
        {
            returnsAt = float.PositiveInfinity;
            return false;
        }

        if (way.magnitude <= settings.catchReach)
        {
            returnsAt = float.PositiveInfinity; // Caught, or past him for good
            if (IsBlood()) owner.GetDamageController().RegainHealth(blood.healthShare);
            else if (!owner.GetWeaponController().TryCatchRocket(launcher)) return false;

            NetworkObject.Despawn();
            return true;
        }

        bool isTooFast = IsTurningAround() && speed > settings.turningSpeed;
        if (!isTooFast) TurnBack(way, settings.turnSpeed * Time.fixedDeltaTime);
        return false;
    }

    private void TurnBack(Vector2 way, float most)
    {
        if (turnSide == 0f) turnSide = FindTurnSide();
        float turn = Vector2.SignedAngle(direction, way);
        if (IsTurningAround()) turn = Mathf.Abs(turn) * turnSide;
        direction = Quaternion.Euler(0f, 0f, Mathf.Clamp(turn, -most, most)) * direction;
    }

    // 1 to its left, -1 to its right
    private float FindTurnSide()
    {
        const float farthest = 10f; // Units

        Vector2 left = Vector2.Perpendicular(direction);
        RaycastHit2D onLeft = Physics2D.Raycast(body.position, left, farthest, handling.solidLayers);
        RaycastHit2D onRight = Physics2D.Raycast(body.position, -left, farthest, handling.solidLayers);
        float leftRoom = onLeft.collider == null ? farthest : onLeft.distance;
        float rightRoom = onRight.collider == null ? farthest : onRight.distance;
        return leftRoom >= rightRoom ? 1f : -1f;
    }
    #endregion

    // Off a wall like a rubber bullet, with a small blast
    private void Bounce(Vector2 tip, Vector2 normal)
    {
        const float away = 2f; // Pixels, like in Explode

        bouncesLeft--;
        body.position = tip - direction * tipDistance;
        MaterialData rubber = handling.matter.materials.Get(MaterialID.Rubber);
        Vector2 velocity = Flight.Bounce(direction * speed, normal, rubber.bounciness, rubber.friction);
        speed = Mathf.Max(0.01f, velocity.magnitude);
        direction = velocity / speed;
        checkedTail = 0f;
        turnSide = 0f;
        body.linearVelocity = Vector2.zero; // On its way again in the next tick
        body.SetRotation(GetTurn(direction, GetFacing()));

        isBouncing = true;
        Vector2 place = tip + normal * (away * PixelScale.UnitsPerPixel);
        if (IsBlood()) BloodManager.Instance.AddSplash(place, normal, Mathf.RoundToInt(blood.pixels * blood.bounceShare), blood.reach * 0.5f, GetOrigin());
        else ExplosionManager.Instance.Explode(owner.GetCardController().GetSynergies().bouncingBomb.explosion, place, owner);
        isBouncing = false;
    }

    private float GetStat(StatID stat, float normal) { return owner == null || !owner.IsSpawned ? normal : owner.GetCardController().GetStat(stat, normal); }

    /// <summary>
    /// From its tail on, so it also finds what comes at it from the side: the level, things lying around or thrown, people, pieces of
    /// them, other rockets, and loose matter in the air that's big enough.
    /// </summary>
    private bool TryFindHit(Vector2 start, float distance, out float free, out RaycastHit2D wall)
    {
        free = distance;
        wall = default; // Only when that's the first thing in its way
        float thickness = GetThickness() * PixelScale.UnitsPerPixel;
        bool isLeaving = IsBlood() && age < LeaveTime;
        int gear = isLeaving ? 0 : 1 << data.prefab.gameObject.layer;
        ContactFilter2D filter = new();
        filter.SetLayerMask(handling.solidLayers | gear);
        bool isHit = false;
        if (Physics2D.CircleCast(start, thickness * 0.5f, direction, filter, hits, distance) > 0)
        {
            free = hits[0].distance;
            isHit = true;
            if (!hits[0].collider.TryGetComponent(out DroppedObject _)) wall = hits[0];
        }

        float wallDistance = free;

        foreach (PlayerNetworkController target in PlayerNetworkController.All)
        {
            if (target == owner || !target.TryGetPastBody(0f, out Vector2 center, out PixelPose pose)) continue;
            if (!target.GetPlayerController().GetPixelBody().TryHitPixel(pose, start - center, direction, free, GetThickness(), out float bodyDistance, out _, out _)) continue;

            free = bodyDistance;
            isHit = true;
        }

        foreach (SeveredPiece piece in SeveredPiece.All)
        {
            if (isLeaving || !piece.TryHitPixel(start, direction, free, GetThickness(), out float pieceDistance, out _, out _)) continue;

            free = pieceDistance;
            isHit = true;
        }

        isHit |= FindHit(start, direction, thickness, 0f, this, ref free) != null;
        isHit |= MatterManager.Instance.IsInTheWay(start, direction, thickness * 0.5f, data.smallestHit, ref free);
        if (free < wallDistance) wall = default;
        return isHit;
    }

    #region BLOOD
    private BloodOrigin GetOrigin() { return new BloodOrigin { bleeder = bleeder, isMadeUp = true }; }

    // It loses some on the way, and that lands like all blood
    private void Drip()
    {
        const int longest = 4; // Pixels
        const float carried = 0.2f; // Of its speed

        if (Random.value > blood.dripChance) return;

        Vector2 place = body.position + Random.insideUnitCircle * (bloodSize * 0.6f * PixelScale.UnitsPerPixel);
        BloodManager.Instance.AddSpurt(place, direction * (speed * carried), Random.Range(1, longest), GetOrigin());
    }

    // Everyone around is thrown, and every drop of it stains what it lands on
    private void Splash(Vector2 tip, Vector2 normal)
    {
        const float away = 3f; // Pixels

        Vector2 place = tip + (normal - direction) * (away * PixelScale.UnitsPerPixel);
        NetworkObject.Despawn();
        ExplosionManager.Instance.ExplodeLater(blood.explosion, place, owner, blood.pushDelay);
        bool isHardening = bleeder != null && bleeder.IsSpawned && bleeder.GetCardController().GetSynergyCount(SynergyID.Scabs) > 0;
        float part = others != null && bleeder != null && bleeder.IsSpawned ? bleeder.GetCardController().GetSynergies().cluster.blood : 1f;
        float liquid = part * (isHardening ? bleeder.GetCardController().GetSynergies().scabs.rocketLiquid : 1f);
        BloodManager.Instance.AddSplash(place, normal, Mathf.RoundToInt(blood.pixels * liquid), blood.reach, GetOrigin());
        if (isHardening) bleeder.GetDamageController().BurstIntoNeedles(place, normal);
    }
    #endregion

    private void Explode(Vector2 tip)
    {
        const float away = 2f; // Pixels, so it goes off in front of a wall and not in it

        Vector2 place = tip - direction * (away * PixelScale.UnitsPerPixel);
        EndRpc(tip - direction * (tipDistance + tailDistance));
        NetworkObject.Despawn(); // First, or its own blast would find it
        ExplosionID explosion = others != null && owner != null && owner.IsSpawned ? owner.GetCardController().GetSynergies().cluster.explosion : data.explosion;
        ExplosionManager.Instance.ExplodeItem(explosion, data.look, paint, place, owner);
    }

    // Others see it a bit late, so its smoke still has to get there
    [Rpc(SendTo.ClientsAndHost)]
    private void EndRpc(Vector2 tail) { if (smoke != null) smoke.Move(tail, GetWay(), age > data.engineDelay); }
    #endregion

    void LateUpdate()
    {
        if (blob != null)
        {
            blob.place = transform.position;
            blob.way = GetWay();
        }

        if (!IsSpawned) return;

        SoundFlight();
        age += Time.deltaTime;
        if (smoke != null) smoke.Move(GetTail(), GetWay(), age > data.engineDelay);
    }

    // From where it is on the screen, so every machine hears it speed up, turn around and slow down
    private void SoundFlight()
    {
        const float follow = 12f; // Per second

        if (Time.deltaTime <= 0f) return;

        Vector2 place = transform.position;
        heardSpeed = Mathf.Lerp(heardSpeed, Vector2.Distance(place, heardPlace) / Time.deltaTime, 1f - Mathf.Exp(-follow * Time.deltaTime));
        heardPlace = place;

        loudness = Mathf.MoveTowards(loudness, 1f, Time.deltaTime / data.flyFadeTime);
        float share = Mathf.InverseLerp(data.launchSpeed, data.topSpeed, heardSpeed);
        float flyLoudness = IsBlood() ? loudness * data.bloodFlyLoudness : loudness;
        if (sound != null) AudioManager.Instance.SetLoop(sound, place, flyLoudness, Mathf.Lerp(data.flyPitch.Min, data.flyPitch.Max, share));
        if (bloodSound != null) AudioManager.Instance.SetLoop(bloodSound, place, loudness, 1f);
    }
}
