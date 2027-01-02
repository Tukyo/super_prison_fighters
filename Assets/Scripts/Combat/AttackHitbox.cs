using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

[RequireComponent(typeof(MeshRenderer))]
public class AttackHitbox : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private ImpactEffect impactPrefab;
    [SerializeField] private MaterialRegistry materials;

    private const int MostLegs = 8; // Bounces and bodies in one tick
    private const float BodyWidth = 24f; // Pixels until it's out of whoever it went through
    private const int OutsideMargin = 200; // Pixels past the level where it's gone for good
    private const float MergeDistance = 4f; // Units over which the picture moves from the drawn gun onto the real path

    private AttackData attack;
    private AttackLookData look;
    private PlayerNetworkController owner;
    private float wound; // Times the size of its holes
    private float mass = 1f; // Pellets melted into it
    private bool isBlood;
    private bool isOwnBlood; // It cost him some, because his gun was empty
    private bool isReturning; // His own blood, on its way back into him
    private bool isArtery;
    private bool isGathering; // On its way to where he pointed
    private Vector2 gatherPoint;
    private bool isLaser; // Light: nothing slows it down and it never falls
    private int laserLength; // Pixels
    private float shownTip; // How far it had flown
    private float shownTail;
    private int ringSize; // Pixels. 0 when it isn't one
    private bool isDonut; // Stays out and follows his cursor
    private float endsAt;
    private float nextCut;
    public static readonly List<AttackHitbox> Rings = new();
    private bool isHanging; // In the air, until he sends it off
    private float hangsAfter; // Units it flies first
    private bool isWaitingForShot; // Otherwise for the trigger
    private int hangNumber;
    private static readonly Dictionary<PlayerNetworkController, (int number, float time)> lastShots = new();
    private float strikesAt;
    private MatterConfig matter;
    private MaterialData material;
    private float momentum; // Times the damage, for how fast the shooter was
    private float homing; // Degrees per second it turns toward what the shooter points at
    private int shards; // It breaks into when it hits something
    private bool isShard;
    private bool isNeedle; // Of hardened blood. It sticks in people and crumbles on walls
    private bool isEndless; // Its wounds never stop bleeding
    private bool isMinion; // A bone that circles the cursor of whoever shot it out of someone
    private float minionAngle;
    private float minionStarts;
    private static readonly List<AttackHitbox> Minions = new();
    private float speed;
    private Vector2 size;
    private float rewindTicks;
    private ContactFilter2D solidFilter;

    private Vector2 position;
    private Vector2 direction;
    private float angle;
    private bool isStopped;
    private bool hasLeftGun;
    private Vector2 hitNormal;
    private Vector2 hitPoint; // On the wall itself, not where the middle of the bullet was
    private Surface hitSurface; // Null when it hit a body
    private float travelled; // Since leaving the muzzle
    private float lastTravelled;
    private int bouncesLeft;
    private int piercesLeft;
    private bool hasBounced; // Now it can hit the shooter too
    private float clearAt; // How far it has flown when it's out of the last body. That may be a piece by now
    private readonly HashSet<PlayerNetworkController> pierced = new(); // Since the last bounce
    private readonly List<Vector2> corners = new(); // Its path since the muzzle
    private readonly List<float> cornerDistances = new();
    private readonly List<Ricochet> ricochets = new(); // It isn't drawn there yet
    private float mergeDistance;
    private float lastBounce; // How far it had flown
    private Vector2 drawnOffset; // From the real muzzle to where the gun is drawn

    private struct Ricochet
    {
        public float distance; // It had flown
        public RaycastHit2D wall;
        public Vector2 way;
        public float strength;
        public Surface surface;
        public bool isBone; // Of a metal skeleton
    }

    private static int flyingShards; // Of everyone, bones too
    private static readonly RaycastHit2D[] hits = new RaycastHit2D[8];
    private static readonly int ColorID = Shader.PropertyToID("_Color");
    private static readonly int TipColorID = Shader.PropertyToID("_TipColor");

    /// <summary>
    /// Starts at the shooter's shoulder and sweeps out to the muzzle first, so a gun poking through a wall still hits the wall.
    /// On the server, rewindTicks is how far in the past the shooter was seeing everyone else.
    /// </summary>
    public void Launch(AttackData newAttack, PlayerNetworkController newOwner, Vector2 start, Vector2 aim, float muzzleDistance, Vector2 drawnMuzzle, float newRewindTicks)
    {
        Prepare(newAttack, newOwner);
        PlayerCardController cards = owner.GetCardController();
        wound = cards.GetStat(StatID.Bullet_Wound, 1f);
        speed = cards.GetStat(StatID.Bullet_Speed, attack.speed);
        bouncesLeft = Mathf.RoundToInt(cards.GetStat(StatID.Bullet_Bounces, 0f));
        piercesLeft = Mathf.RoundToInt(cards.GetStat(StatID.Bullet_Pierces, attack.pierces));
        momentum = owner.GetPlayerController().GetMomentum();
        homing = cards.GetStat(StatID.Homing, 0f);
        shards = Mathf.RoundToInt(cards.GetStat(StatID.Shards, 0f));
        rewindTicks = newRewindTicks;
        direction = aim;
        angle = Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg;
        position = start;

        Sweep(muzzleDistance);
        Vector2 muzzle = start + aim * muzzleDistance;
        drawnOffset = drawnMuzzle - muzzle;
        RaycastHit2D wall = Physics2D.Raycast(muzzle, aim, MergeDistance, attack.solidLayers);
        mergeDistance = Mathf.Max(PixelScale.UnitsPerPixel, wall.collider == null ? MergeDistance : wall.distance); // On its real path before it hits anything
        clearAt -= travelled;
        travelled = 0f;
        AddCorner(muzzle);
        hasLeftGun = true;
        lastTravelled = 0f;
        UpdateLook();
    }

    private void Prepare(AttackData newAttack, PlayerNetworkController newOwner)
    {
        attack = newAttack;
        owner = newOwner;
        look = attack.look;
        size = (Vector2)attack.size * PixelScale.UnitsPerPixel;
        isEndless = owner.GetCardController().Count(CardID.Blood_Moon) > 0;

        solidFilter = new ContactFilter2D();
        solidFilter.SetLayerMask(attack.solidLayers);

        isNeedle = attack.material == MaterialID.Scab;
        SetColor(look.bulletColor);
        mergeDistance = PixelScale.UnitsPerPixel;
        PlayerCardController cards = owner.GetCardController();
        matter = BloodManager.Instance.GetConfig().matter;
        material = materials.Get(cards.Count(CardID.Rubber_Bullets) > 0 ? MaterialID.Rubber : attack.material);
    }

    public void ShowAsBlood()
    {
        BloodConfig blood = BloodManager.Instance.GetConfig();
        BloodKind kind = BloodManager.GetKind(owner);
        SetColor(kind == BloodKind.Acid ? blood.acidColors[^1] : kind == BloodKind.Poison ? blood.poisonColors[^1] : blood.brightColor);
    }

    // Right after it's out of the gun, like the ones below
    public void BecomeBlood(bool newIsArtery, bool newIsOwn)
    {
        isBlood = true;
        isOwnBlood = newIsOwn;
        if (newIsArtery) GetComponent<MeshRenderer>().enabled = false; // The stream is what you see
        isArtery = newIsArtery;
        ShowAsBlood();
    }

    // As heavy as all the pellets it's made of
    public void BecomeSlug(int pellets)
    {
        mass = pellets;
        speed *= owner.GetCardController().GetSynergies().slug.speed;
    }

    public void BecomeLaser(int newMass)
    {
        LaserSettings settings = owner.GetCardController().GetSynergies().laser;
        isLaser = true;
        laserLength = settings.length;
        mass = newMass;
        speed *= settings.speed;
        wound *= settings.wound;
        piercesLeft = int.MaxValue;
        GetComponent<MeshRenderer>().enabled = false; // PlayerLaserSight draws it
        Rings.Add(this);
        SetColor(settings.color);
    }

    public void BecomeRing(bool newIsDonut)
    {
        LaserSettings settings = owner.GetCardController().GetSynergies().laser;
        BecomeLaser(1);
        isDonut = newIsDonut;
        ringSize = isDonut ? settings.donutSize : settings.ringSize;
        speed = settings.ringSpeed;
        wound = 1f / settings.wound;
        size = Vector2.one * (ringSize * 2 * PixelScale.UnitsPerPixel);
        endsAt = Time.time + settings.donutTime * 2f;
        if (isDonut) solidFilter.SetLayerMask(0);
    }

    // Each bullet feeds the one that's out already. False when there's none
    public static bool TryFeedDonut(PlayerNetworkController player)
    {
        AttackHitbox donut = Rings.Find(ring => ring.isDonut && ring.owner == player);
        if (donut == null) return false;

        donut.endsAt += player.GetCardController().GetSynergies().laser.donutTime;
        return true;
    }

    public bool IsRingOf(PlayerNetworkController player) { return owner == player; }
    public int GetRingSize() { return ringSize; }

    // Every pixel of a straight one, from its end to its tip and around corners
    public void ListPath(List<Vector2> points)
    {
        points.Clear();
        for (float distance = shownTail; distance <= shownTip; distance += PixelScale.UnitsPerPixel) points.Add(GetDrawnPoint(distance));
    }

    public Vector2 GetShownPlace() { return Vector2.Lerp(position - direction * (speed * Time.fixedDeltaTime), position, (Time.time - Time.fixedTime) / Time.fixedDeltaTime); }

    // False when it's out of light
    private bool TryFollow()
    {
        if (Time.time >= endsAt || owner == null || !owner.IsSpawned)
        {
            Destroy(gameObject);
            return false;
        }

        const float pull = 7f; // Of the way there, per second

        LaserSettings settings = owner.GetCardController().GetSynergies().laser;
        Vector2 way = owner.GetPlayerController().GetAimPoint() - position;
        speed = Mathf.Clamp(way.magnitude * pull, 0.5f, settings.ringSpeed);
        Turn(way == Vector2.zero ? Vector2.right : way.normalized);
        if (Time.time < nextCut) return true;

        nextCut = Time.time + settings.donutPause;
        pierced.Clear();
        return true;
    }

    // Stays there until his next shot, or until an automatic gun stops
    public void Hang(int shotNumber, bool isAutomatic)
    {
        HangingShotsSettings settings = owner.GetCardController().GetSynergies().hangingShots;
        isHanging = true;
        hangsAfter = settings.distance + Random.Range(-settings.spread, settings.spread);
        isWaitingForShot = !isAutomatic;
        hangNumber = shotNumber;
        lastShots[owner] = (shotNumber, Time.time);
    }

    // True while it stays
    private bool IsStillHanging()
    {
        const float pause = 0.2f; // Seconds without a shot, and he has let go

        if (!IsOwnerAlive() || !lastShots.TryGetValue(owner, out (int number, float time) last)) return false;
        return isWaitingForShot ? last.number == hangNumber : Time.time - last.time < pause;
    }

    public void Gather()
    {
        isGathering = true;
        speed *= 0.6f; // Or it couldn't turn in time
        gatherPoint = owner.GetPlayerController().GetAimPoint();
        strikesAt = Time.time + owner.GetCardController().GetSynergies().gathering.time;
    }

    public void HardenBlood()
    {
        isNeedle = true;
        SetColor(owner.GetCardController().GetSynergies().scabs.needle.look.bulletColor);
        if (owner.GetCardController().Count(CardID.Rubber_Bullets) == 0) material = materials.Get(MaterialID.Scab);
    }

    // Out of a wave of blood, from around where it burst. Works on the prefab
    public void SpreadNeedles(ScabSettings settings, PlayerNetworkController newOwner, Vector2 place, Vector2 normal)
    {
        const float spread = 100f; // Degrees to either side of a wall. In the air they go everywhere

        int count = Merge(settings.rocketNeedles, newOwner, out float power);
        for (int i = 0; i < count; i++)
        {
            float most = normal == Vector2.zero ? 180f : spread;
            Vector2 way = Quaternion.Euler(0f, 0f, Mathf.Lerp(-most, most, (i + Random.value) / count)) * (normal == Vector2.zero ? Vector2.up : normal);
            float distance = Random.Range(0f, settings.rocketStart) * PixelScale.UnitsPerPixel;
            RaycastHit2D wall = Physics2D.Raycast(place, way, distance, settings.needle.solidLayers);
            if (wall.collider != null) distance = 0f;
            Instantiate(this).LaunchShard(settings.needle, newOwner, place + way * distance, way, false, null, power);
        }
    }

    private void SetColor(Color color)
    {
        MaterialPropertyBlock properties = new();
        properties.SetColor(ColorID, color);
        properties.SetColor(TipColorID, isNeedle || isBlood || isLaser ? color : Color.white); // Only metal is hot
        GetComponent<MeshRenderer>().SetPropertyBlock(properties);
    }

    /// <summary>
    /// Shrapnel out of something that hit a wall or someone. Through a body it flies on, off a wall it comes back. Works on the prefab.
    /// </summary>
    public void SpreadShards(int count, PlayerNetworkController newOwner, Vector2 place, Vector2 way, bool isBody, PlayerNetworkController struck)
    {
        const float spread = 65f; // Degrees to either side

        count = Merge(count, newOwner, out float power);
        for (int i = 0; i < count; i++)
        {
            Vector2 direction = Quaternion.Euler(0f, 0f, Random.Range(-spread, spread)) * way;
            Instantiate(this).LaunchShard(newOwner.GetCardController().GetConfig().shrapnel.attack, newOwner, place, direction, isBody, struck, power);
        }
    }

    // The same with bone. Works on the prefab too
    public void SpreadBones(AttackData bone, PlayerNetworkController newOwner, Vector2 place, Vector2 way, float spread, int count, float power, int pierces, PlayerNetworkController from)
    {
        count = Merge(count, newOwner, out float merged);
        power *= merged;
        for (int i = 0; i < count; i++)
        {
            Vector2 direction = Quaternion.Euler(0f, 0f, Random.Range(-spread, spread)) * way;
            AttackHitbox shard = Instantiate(this);
            shard.LaunchShard(bone, newOwner, place, direction, true, from, power);
            shard.piercesLeft = pierces;
            if (newOwner.GetCardController().GetSynergyCount(SynergyID.Bone_Swarm) > 0) shard.JoinSwarm();
        }
    }

    // With too many in the air already, fewer and bigger ones fly. Together they tear just as much
    private static int Merge(int count, PlayerNetworkController newOwner, out float power)
    {
        int room = newOwner.GetCardController().GetConfig().shrapnel.mostFlying - flyingShards;
        int shown = Mathf.Clamp(room, Mathf.Min(1, count), count);
        power = shown == 0 ? 1f : Mathf.Sqrt(count / (float)shown); // The area of a hole
        return shown;
    }

    private void LaunchShard(AttackData shardAttack, PlayerNetworkController newOwner, Vector2 place, Vector2 way, bool isBody, PlayerNetworkController struck, float power)
    {
        Prepare(shardAttack, newOwner);
        isShard = true;
        flyingShards++;
        wound = power;
        momentum = 1f;
        speed = attack.speed * Random.Range(0.7f, 1f);
        bouncesLeft = Mathf.RoundToInt(newOwner.GetCardController().GetStat(StatID.Bullet_Bounces, 0f));
        if (struck != null) pierced.Add(struck);
        if (isBody) clearAt = BodyWidth * PixelScale.UnitsPerPixel; // He may have died of it

        Turn(way);
        position = place + way * (size.x * 0.5f + PixelScale.UnitsPerPixel);
        hasLeftGun = true;
        AddCorner(position);
        UpdateLook();
    }

    void OnDestroy()
    {
        if (isShard) flyingShards--;
        if (isLaser) Rings.Remove(this);
        Minions.Remove(this);
    }

    void Update()
    {
        UpdateLook();
    }

    void FixedUpdate()
    {
        if (NetworkManager.Singleton == null) return; // The game is closing

        if (isStopped)
        {
            Finish();
            return;
        }

        if (IsOutside())
        {
            Destroy(gameObject);
            return;
        }

        lastTravelled = travelled;
        if (isReturning && !TryFlyHome()) return;
        if (isGathering && !TryGather()) return;
        if (isHanging && travelled >= hangsAfter)
        {
            if (IsStillHanging()) return;

            isHanging = false;
            if (IsOwnerAlive()) Turn((owner.GetPlayerController().GetAimPoint() - position).normalized);
        }

        TryBePunched();

        if (isDonut && !TryFollow()) return;
        if (ringSize > 0 && !IsOwnerAlive())
        {
            Destroy(gameObject);
            return;
        }

        if (ringSize > 0 && !isDonut && !isReturning && travelled > owner.GetCardController().GetSynergies().laser.ringDistance)
        {
            isReturning = true;
            pierced.Clear();
        }

        if (isMinion) Swarm();
        if (!isReturning && !isGathering && !isLaser && !isMinion) Fall();
        if (!isReturning && !isGathering && !isDonut && !isMinion) Steer();
        Sweep(speed * Time.fixedDeltaTime);
    }

    private bool IsOutside()
    {
        LevelPixels level = LevelManager.GetPixels();
        Vector2 cell = position / PixelScale.UnitsPerPixel - level.origin;
        return cell.x < -OutsideMargin || cell.y < -OutsideMargin || cell.x > level.width + OutsideMargin || cell.y > level.height + OutsideMargin;
    }

    private void Fall()
    {
        Vector2 velocity = Flight.Fall(direction * speed, matter, attack.fallShare, Time.fixedDeltaTime);
        speed = velocity.magnitude;
        Turn(velocity / speed);
    }

    // Too slow to make even a hole of one pixel
    private bool CanHurt() { return GetForce().power * attack.woundSize.Max >= 1f; }

    // Toward what he points at now, until it's past that
    private void Steer()
    {
        if (homing <= 0f || owner == null || !owner.IsSpawned) return;
        if (!hasBounced && !isShard && Has(SynergyID.Bent_Laser))
        {
            FollowBend();
            return;
        }

        Vector2 wanted = owner.GetPlayerController().GetAimPoint() - position;
        float turn = Vector2.SignedAngle(direction, wanted);
        if (wanted.magnitude < 0.7f || Mathf.Abs(turn) > 100f) return;

        float most = homing * Time.fixedDeltaTime;
        Turn(Quaternion.Euler(0f, 0f, Mathf.Clamp(turn, -most, most)) * direction);
    }

    #region SYNERGIES
    // Along the line he sees, also while it swings
    private void FollowBend()
    {
        const float farthest = 40f; // Units
        const float ahead = 0.6f;

        Vector2 aim = owner.GetPlayerController().GetMoveState().aim;
        Vector2 shoulder = owner.GetPlayerController().GetMoveState().position + owner.GetPlayerController().GetShoulderOffset();
        List<Vector2> line = owner.GetWeaponController().ListBend(shoulder, aim, farthest);
        if (line != null && LaserBend.TryFindWay(line, position, speed * Time.fixedDeltaTime + ahead, out Vector2 way)) Turn(way);
    }

    // With the Bone Swarm synergy. It flies off like any other bone first
    private void JoinSwarm()
    {
        const float goldenAngle = 137.5f;
        const float flyOffTime = 0.18f; // Seconds

        int count = 0;
        foreach (AttackHitbox minion in Minions) count += minion.owner == owner ? 1 : 0;
        if (count >= owner.GetCardController().GetSynergies().boneSwarm.most) return;

        isMinion = true;
        minionAngle = count * goldenAngle;
        minionStarts = Time.time + flyOffTime;
        Minions.Add(this);
    }

    // Around the cursor, and along walls instead of into them. Out of time it's a falling bone again
    private void Swarm()
    {
        const float pull = 7f; // Of the way there, per second
        const float space = 0.12f; // Units it keeps from a wall

        if (Time.time < minionStarts) return;

        BoneSwarmSettings settings = owner.GetCardController().GetSynergies().boneSwarm;
        if (!IsOwnerAlive() || Time.time > minionStarts + settings.time)
        {
            isMinion = false;
            speed = Mathf.Min(speed, 4f);
            return;
        }

        pierced.Clear(); // Also the one it came out of
        minionAngle += settings.turnSpeed * Time.fixedDeltaTime;
        Vector2 wanted = owner.GetPlayerController().GetAimPoint() + (Vector2)(Quaternion.Euler(0f, 0f, minionAngle) * Vector2.right) * settings.radius - position;
        Vector2 velocity = Vector2.Lerp(direction * speed, Vector2.ClampMagnitude(wanted * pull, settings.speed), 0.25f);
        for (int i = 0; i < 2; i++)
        {
            RaycastHit2D wall = Physics2D.Raycast(position, velocity, velocity.magnitude * Time.fixedDeltaTime + space, attack.solidLayers);
            if (wall.collider != null) velocity -= wall.normal * Mathf.Min(0f, Vector2.Dot(velocity, wall.normal));
        }

        speed = Mathf.Max(0.01f, velocity.magnitude);
        Turn(velocity / speed);
        ForgetCorners();
    }

    // It stays in the air for a long time, and only the last of its path is drawn
    private void ForgetCorners()
    {
        const int most = 40;
        if (corners.Count <= most) return;

        corners.RemoveRange(0, most / 2);
        cornerDistances.RemoveRange(0, most / 2);
    }

    private bool IsOwnerAlive() { return owner != null && owner.IsSpawned && !owner.GetPlayerController().IsDead(); }
    private bool Has(SynergyID id) { return owner != null && owner.IsSpawned && owner.GetCardController().GetSynergyCount(id) > 0; }

    // Off the wall and straight back. False once he has it again
    private bool TryFlyHome()
    {
        const float reach = 0.6f; // Units
        const float slowest = 24f;

        if (!IsOwnerAlive())
        {
            isReturning = false;
            if (ringSize == 0) return true;

            Destroy(gameObject);
            return false;
        }

        Vector2 way = (Vector2)owner.transform.position - position;
        if (way.magnitude > reach)
        {
            speed = Mathf.Max(speed, slowest);
            Turn(way.normalized);
            return true;
        }

        if (isOwnBlood && NetworkManager.Singleton.IsServer) owner.GetWeaponController().TakeBloodBack();
        Destroy(gameObject);
        return false;
    }

    private void TurnHome(RaycastHit2D wall)
    {
        HitWall(wall.collider);
        travelled += Mathf.Max(0f, Vector2.Dot(wall.point - position, direction));
        AddCorner(wall.point);
        lastBounce = travelled;
        hitSurface = null;
        isReturning = true;
        pierced.Clear();
        size = Vector2.one * size.y;
        position = wall.point + wall.normal * size.y;
        Turn(((Vector2)owner.transform.position - position).normalized);
    }

    // To the cursor, where they wait for each other. True while it moves
    private bool TryGather()
    {
        const float reach = 0.35f; // Units

        if (owner == null || !owner.IsSpawned) isGathering = false;
        if (!isGathering) return true;

        Vector2 way = gatherPoint - position;
        if (Time.time >= strikesAt)
        {
            Vector2 wanted = owner.GetPlayerController().GetAimPoint() - position;
            bool isElsewhere = wanted.magnitude > 1f;
            Turn(isElsewhere ? wanted.normalized : (gatherPoint - (Vector2)owner.transform.position).normalized);
            isGathering = false;
            homing = 0f;
            speed = attack.speed;
            return true;
        }

        if (way.magnitude < Mathf.Max(reach, speed * Time.fixedDeltaTime))
        {
            position = gatherPoint + Random.insideUnitCircle * 0.16f; // They buzz around each other
            corners[^1] = position;
            return false;
        }

        float most = owner.GetCardController().GetSynergies().gathering.turnSpeed * Time.fixedDeltaTime;
        Turn(Quaternion.Euler(0f, 0f, Mathf.Clamp(Vector2.SignedAngle(direction, way), -most, most)) * direction);
        return true;
    }

    // A metal fist sends it back to where he points
    private void TryBePunched()
    {
        foreach (PlayerNetworkController player in PlayerNetworkController.All)
        {
            if (player == owner || player.GetCardController().GetSynergyCount(SynergyID.Metal_Fists) == 0) continue;

            MetalFistsSettings settings = player.GetCardController().GetSynergies().metalFists;
            MeleeState melee = player.GetPlayerController().GetMoveState().melee;
            bool isPunching = melee.move == MeleeMove.Punch && melee.time <= settings.time && !player.GetWeaponController().HasWeapon();
            if (!isPunching || Vector2.Distance(position, player.transform.position) > settings.reach + speed * Time.fixedDeltaTime) continue;

            owner = player;
            pierced.Clear();
            rewindTicks = 0f;
            homing = 0f;
            isReturning = false;
            position = (Vector2)player.transform.position + player.GetPlayerController().GetShoulderOffset();
            AddCorner(position);
            lastBounce = travelled;
            Turn((player.GetPlayerController().GetAimPoint() - position).normalized);
            return;
        }
    }

    // Server only. His blood floats out of the wound, and then into whoever shot him
    private void DrawBlood(PlayerNetworkController struck)
    {
        LeechSettings settings = owner.GetCardController().GetSynergies().leech;
        BloodManager.Instance.AddStream(position, -direction, owner, settings.drops, settings.volume, BloodManager.GetKind(struck));
    }

    // Server only
    private void SpillAcid(Vector2 place, Vector2 normal)
    {
        AcidGunSettings settings = owner.GetCardController().GetSynergies().acidGun;
        BloodManager.Instance.AddSplash(place, normal, settings.pixels, settings.reach, new BloodOrigin { bleeder = owner, isMadeUp = true });
    }

    // What a shot of blood does where it ends
    private void SpendBlood(Vector2 place, Vector2 normal, PlayerNetworkController struck)
    {
        if (!isBlood || !NetworkManager.Singleton.IsServer) return;

        if (Has(SynergyID.Acid_Gun)) SpillAcid(place, normal);
        if (struck != null && Has(SynergyID.Leech)) DrawBlood(struck);
        if (isArtery && struck != null) struck.GetPlayerController().TakeHit(direction * owner.GetCardController().GetSynergies().artery.push, false);
    }

    // Around between his bones, and out somewhere else
    private void RattleIn(PlayerNetworkController target)
    {
        RattleSettings settings = owner.GetCardController().GetSynergies().rattle;
        if (NetworkManager.Singleton.IsServer) target.GetDamageController().Rattle(settings.holes, attack, GetForce());
        Turn(Quaternion.Euler(0f, 0f, Random.Range(-settings.exitSpread, settings.exitSpread)) * direction);
    }
    #endregion

    private void Turn(Vector2 newDirection)
    {
        direction = newDirection;
        angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
    }

    private void AddCorner(Vector2 corner)
    {
        corners.Add(corner);
        cornerDistances.Add(travelled);
    }

    // Twice the speed is four times the energy. The hole gets as much bigger as it's faster, and it goes in as far as its energy takes it
    private HitForce GetForce()
    {
        float share = ringSize > 0 ? 1f : isMinion ? owner.GetCardController().GetSynergies().boneSwarm.power : speed / attack.speed;
        return new HitForce { power = wound * share * momentum * Mathf.Sqrt(mass), depth = share * share * mass * (isNeedle ? owner.GetCardController().GetSynergies().scabs.depth : 1f), push = 1f, isEndless = isEndless, attacker = owner, isNeedle = isNeedle, isSkewer = !isLaser && Has(SynergyID.Skewer) };
    }

    // Every bounce and every body it goes through starts a new leg, with the speed it has left
    private void Sweep(float distance)
    {
        for (int i = 0; i < MostLegs && distance > 0.001f && !isStopped; i++)
        {
            float before = speed;
            distance -= FlyLeg(distance);
            distance *= speed / before;
        }
    }

    // Returns how far it got
    private float FlyLeg(float distance)
    {
        HangingBlood hanging = BloodManager.Instance.GetHanging();
        bool isInBlood = hasLeftGun && hanging.Contains(position);
        if (isInBlood) distance = Mathf.Min(distance, PixelScale.UnitsPerPixel);
        else if (hasLeftGun) distance = hanging.GetDistance(position, direction, distance);

        bool canHurt = CanHurt();
        float nearest = distance;
        RaycastHit2D wall = default;
        PlayerNetworkController nearestTarget = null;
        SeveredPiece nearestPiece = null;
        PixelPose nearestPose = null;
        BodySegment nearestSegment = default;
        Vector2Int nearestCell = default;

        if (Physics2D.BoxCast(position, size, angle, direction, solidFilter, hits, distance) > 0)
        {
            wall = hits[0];
            nearest = wall.distance;
        }

        foreach (PlayerNetworkController target in PlayerNetworkController.All)
        {
            bool isOwner = target == owner;
            if (!canHurt || isOwner && !hasBounced || pierced.Contains(target)) continue;
            if (!target.TryGetPastBody(isOwner ? 0f : rewindTicks, out Vector2 center, out PixelPose pose)) continue;

            PixelBody body = target.GetPlayerController().GetPixelBody();
            if (!body.TryHitPixel(pose, position - center, direction, nearest, attack.size.y, out float bodyDistance, out BodySegment segment, out Vector2Int cell)) continue;

            nearest = bodyDistance;
            nearestTarget = target;
            nearestPose = pose;
            nearestSegment = segment;
            nearestCell = cell;
        }

        foreach (SeveredPiece piece in SeveredPiece.All)
        {
            if (!canHurt || travelled < clearAt) break;
            if (!piece.TryHitPixel(position, direction, nearest, attack.size.y, out float pieceDistance, out BodySegment segment, out Vector2Int cell)) continue;

            nearest = pieceDistance;
            nearestTarget = null;
            nearestPiece = piece;
            nearestSegment = segment;
            nearestCell = cell;
        }

        Rocket nearestRocket = Rocket.FindHit(position, direction, size.y, rewindTicks, null, ref nearest);
        Vector2 start = position;
        if (NetworkManager.Singleton.IsServer && canHurt) Graze(nearest);
        position += direction * nearest;
        travelled += nearest;
        if (hasLeftGun && !isLaser) speed *= Flight.GetSpeedLeft(material, isInBlood ? matter.bloodDensity : 1f, nearest);
        if (hasLeftGun) AddCorner(position);
        Vector2 way = direction;

        if (nearestRocket != null)
        {
            isStopped = true;
            nearestRocket.SetOff();
        }
        else if (nearestPiece != null)
        {
            isStopped = true;
            SoundHit(nearestPiece.GetPixelBody().GetOutside(nearestSegment, nearestCell), position);
            nearestPiece.Hit(nearestSegment, nearestCell, position, direction, attack, GetForce());
        }
        else if (nearestTarget != null && nearestTarget.GetPlayerController().GetPixelBody().IsBareMetal())
        {
            BounceOffBones(nearestTarget);
        }
        else if (nearestTarget != null)
        {
            MaterialID outside = nearestTarget.GetPlayerController().GetPixelBody().GetOutside(nearestSegment, nearestCell); // Before it's torn off
            bool isHit = nearestTarget.GetDamageController().HitBody(nearestPose, nearestSegment, nearestCell, direction, attack, GetForce());
            if (isHit) SoundHit(outside, position);
            if (isHit) GoThrough(nearestTarget);
            else pierced.Add(nearestTarget); // As if he wasn't there
        }
        else if (wall.collider != null && CanBounce(wall.collider))
        {
            Bounce(wall);
        }
        else if (wall.collider != null && !isReturning && hasLeftGun && IsOwnerAlive() && (ringSize > 0 || isBlood && Has(SynergyID.Blood_Return)))
        {
            TurnHome(wall);
        }
        else if (wall.collider != null)
        {
            isStopped = true;
            hitNormal = wall.normal;
            hitPoint = wall.point;
            travelled += Mathf.Max(0f, Vector2.Dot(hitPoint - position, direction)); // Drawn all the way to it
            if (hasLeftGun) AddCorner(hitPoint);
            HitWall(wall.collider);
            if (isNeedle && hasLeftGun) Crumble();
            SpendBlood(hitPoint, hitNormal, null);
            if (shards > 0 && canHurt) SpreadShards(shards, owner, hitPoint, hitNormal, false, null);
            if (wall.collider.TryGetComponent(out DroppedObject dropped)) dropped.Hit(wall.point, direction);
        }

        MatterManager.Instance.Knock(start, position, way, isStopped);
        return nearest;
    }

    // What's left of it lies there
    private void Crumble()
    {
        if (NetworkManager.Singleton.IsServer) MatterManager.Instance.Crumble(hitPoint, hitNormal, owner.GetCardController().GetSynergies().scabs);
    }

    // Stops in him, unless it can still go through someone
    private void GoThrough(PlayerNetworkController target)
    {
        SpendBlood(position, Vector2.zero, target);
        float speedLeft = isLaser ? speed : Flight.GetSpeedAfterBody(speed, material, matter);
        if (piercesLeft == 0 || speedLeft <= 0f)
        {
            isStopped = true;
            if (shards > 0) SpreadShards(shards, owner, position, direction, true, target);
            return;
        }

        piercesLeft--;
        pierced.Add(target);
        clearAt = travelled + BodyWidth * PixelScale.UnitsPerPixel;
        speed = speedLeft;
        if (Has(SynergyID.Rattle)) RattleIn(target);
    }

    private bool CanBounce(Collider2D wall)
    {
        bool isSpent = isShard && !CanHurt();
        return bouncesLeft > 0 && !isSpent && hasLeftGun && !wall.TryGetComponent(out DroppedObject _);
    }

    private void Bounce(RaycastHit2D wall)
    {
        HitWall(wall.collider);
        bool isOwnerHere = owner != null && owner.IsSpawned;
        if (shards > 0 && isOwnerHere && CanHurt()) ShedShards(wall);
        travelled += Mathf.Max(0f, Vector2.Dot(wall.point - position, direction)); // Drawn all the way to it
        AddCorner(wall.point);
        lastBounce = travelled;
        ricochets.Add(new Ricochet { distance = travelled, wall = wall, way = direction, strength = speed / attack.speed, surface = hitSurface });
        hitSurface = null;

        bouncesLeft--;
        hasBounced = true;
        pierced.Clear();
        size = Vector2.one * size.y; // Its length would still be in the wall once it turns
        position = wall.point + wall.normal * size.y;
        Vector2 velocity = Flight.Bounce(direction * speed, wall.normal, material.bounciness, material.friction);
        if (isLaser) velocity = Vector2.Reflect(direction, wall.normal) * speed;
        speed = Mathf.Max(0.01f, velocity.magnitude);
        Turn(isOwnerHere && TryAimBounce(wall.normal, out Vector2 way) ? way : velocity / speed);
    }

    // Off a metal skeleton, up or down by where it hit him. Now it can hit anyone else, the shooter too
    private void BounceOffBones(PlayerNetworkController target)
    {
        const float keptSpeed = 0.75f;
        const float halfHeight = 0.6f; // Units
        const float steepest = 38f; // Degrees the bones are turned away at his head and his feet

        float height = Mathf.Clamp((position.y - target.transform.position.y) / halfHeight, -1f, 1f);
        float side = direction.x < 0f ? 1f : -1f;
        float tilt = (height * steepest + Random.Range(-14f, 14f)) * side;
        RaycastHit2D bone = new() { point = position, normal = Quaternion.Euler(0f, 0f, tilt) * (Vector2.right * side) };
        lastBounce = travelled;
        ricochets.Add(new Ricochet { distance = travelled, wall = bone, way = direction, strength = speed / attack.speed, isBone = true });

        pierced.Clear();
        pierced.Add(target);
        hasBounced = true;
        homing = 0f;
        size = Vector2.one * size.y;
        if (!isLaser) speed *= keptSpeed;
        Vector2 way = Vector2.Reflect(direction, bone.normal);
        Turn(way.x * side > 0.1f ? way : bone.normal); // Never on through him
    }

    // A few at each wall. The rest comes at the end
    private void ShedShards(RaycastHit2D wall)
    {
        PlayerCardController cards = owner.GetCardController();
        if (cards.GetSynergyCount(SynergyID.Bounce_Shrapnel) == 0) return;

        int count = cards.GetSynergies().bounceShrapnel.pieces * cards.Count(CardID.Shrapnel);
        SpreadShards(count, owner, wall.point, wall.normal, false, null);
    }

    // Straight at the one the Snitch marked, unless something is in between
    private bool TryAimBounce(Vector2 normal, out Vector2 way)
    {
        way = default;
        PlayerCardController cards = owner.GetCardController();
        if (cards.GetSynergyCount(SynergyID.Aimed_Bounce) == 0 || !cards.TryGetMarked(out PlayerNetworkController marked)) return false;
        if (marked.GetPlayerController().IsDead()) return false;

        Vector2 wanted = (Vector2)marked.transform.position - position;
        if (Vector2.Dot(wanted, normal) <= 0f) return false;
        if (Physics2D.Raycast(position, wanted, wanted.magnitude, attack.solidLayers).collider != null) return false;

        way = wanted.normalized;
        return true;
    }

    // Looks never stop a bullet: whatever sticks out past a body comes off on the way
    private void Graze(float distance)
    {
        foreach (PlayerNetworkController target in PlayerNetworkController.All)
        {
            bool isOwner = target == owner;
            if (isOwner && !hasBounced || !target.TryGetPastBody(isOwner ? 0f : rewindTicks, out Vector2 center, out PixelPose pose)) continue;

            PixelBody body = target.GetPlayerController().GetPixelBody();
            if (body.TryGraze(pose, position - center, direction, distance, attack.size.y, out BodySegment segment, out Vector2Int cell)) target.GetDamageController().Graze(segment, cell, direction);
        }

        for (int i = SeveredPiece.All.Count - 1; i >= 0; i--)
        {
            SeveredPiece piece = SeveredPiece.All[i];
            if (piece.TryGraze(position, direction, distance, attack.size.y, out BodySegment segment, out Vector2Int cell)) piece.Graze(segment, cell, direction);
        }
    }

    private void HitWall(Collider2D wall)
    {
        if (!wall.TryGetComponent(out hitSurface)) Debug.LogError($"'{wall.name}' has no Surface, so nothing flies off it.", wall);
    }

    // A tick after the hit, so the bullet is drawn all the way there first
    private void Finish()
    {
        ShowRicochets(float.MaxValue);
        if (hitSurface != null && !isNeedle) PlayImpact(hitSurface, hitPoint, hitNormal, direction, speed / attack.speed);
        if (hitSurface != null && CanHurt()) SoundHit(hitSurface.GetID(), hitPoint);
        Destroy(gameObject);
    }

    // Every machine hears its own bullets. Shards and anything else without sounds are silent
    private void SoundHit(MaterialID surface, Vector2 place)
    {
        if (attack.hitSounds != null) AudioManager.Instance.PlayAt(attack.hitSounds.Get(surface), place, 1f);
    }

    private void PlayImpact(Surface surface, Vector2 point, Vector2 normal, Vector2 way, float strength)
    {
        Instantiate(impactPrefab).Play(materials.Get(surface.GetID()).impact, look.impactStrength * strength, point, normal, way);
    }

    // Sparks and sound come when it's seen there
    private void ShowRicochets(float shownDistance)
    {
        while (ricochets.Count > 0 && ricochets[0].distance <= shownDistance)
        {
            Ricochet ricochet = ricochets[0];
            ricochets.RemoveAt(0);
            if (ricochet.surface != null) PlayImpact(ricochet.surface, ricochet.wall.point, ricochet.wall.normal, ricochet.way, ricochet.strength);
            if (ricochet.isBone) Instantiate(impactPrefab).Play(materials.Get(MaterialID.Metal).impact, look.impactStrength * ricochet.strength, ricochet.wall.point, ricochet.wall.normal, ricochet.way);
            if (attack.hitSounds != null) AudioManager.Instance.PlayAt(attack.hitSounds.ricochet, ricochet.wall.point, 1f);
        }
    }

    #region LOOK
    private void UpdateLook()
    {
        float tick = Mathf.Clamp01((Time.time - Time.fixedTime) / Time.fixedDeltaTime);
        float tipDistance = Mathf.Lerp(lastTravelled, travelled, tick);
        float tailDistance = Mathf.Max(0f, tipDistance - (isLaser ? laserLength : look.bulletSize.x) * PixelScale.UnitsPerPixel); // Never reaches back past the muzzle
        if (tipDistance >= lastBounce && !isLaser) tailDistance = Mathf.Max(tailDistance, lastBounce); // Or around a corner
        ShowRicochets(tipDistance);
        shownTip = tipDistance;
        shownTail = tailDistance;

        Vector2 tip = GetDrawnPoint(tipDistance);
        Vector2 tail = GetDrawnPoint(tailDistance);
        Vector2 streak = tip - tail;
        float drawnAngle = streak == Vector2.zero ? angle : Mathf.Atan2(streak.y, streak.x) * Mathf.Rad2Deg;

        transform.SetPositionAndRotation((tip + tail) * 0.5f, Quaternion.Euler(0f, 0f, drawnAngle));
        transform.localScale = new Vector3(isGathering || isHanging ? Mathf.Max(streak.magnitude, 4f * PixelScale.UnitsPerPixel) : streak.magnitude, look.bulletSize.y * Mathf.Sqrt(mass) * PixelScale.UnitsPerPixel, 1f);
    }

    private Vector2 GetDrawnPoint(float distance)
    {
        Vector2 offset = drawnOffset * (1f - Mathf.Clamp01(distance / mergeDistance));
        int next = cornerDistances.FindIndex(reached => reached > distance);
        if (next < 0) return corners[^1] + offset;
        if (next == 0) return corners[0] + offset;

        float share = Mathf.InverseLerp(cornerDistances[next - 1], cornerDistances[next], distance);
        return Vector2.Lerp(corners[next - 1], corners[next], share) + offset;
    }
    #endregion
}
