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
    private MatterConfig matter;
    private MaterialData material;
    private float momentum; // Times the damage, for how fast the shooter was
    private float homing; // Degrees per second it turns toward what the shooter points at
    private int shards; // It breaks into when it hits something
    private bool isEndless; // Its wounds never stop bleeding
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
    }

    private static readonly RaycastHit2D[] hits = new RaycastHit2D[8];
    private static readonly int ColorID = Shader.PropertyToID("_Color");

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

        SetColor(look.bulletColor);
        mergeDistance = PixelScale.UnitsPerPixel;
        PlayerCardController cards = owner.GetCardController();
        matter = BloodManager.Instance.GetConfig().matter;
        material = materials.Get(cards.Count(CardID.Rubber_Bullets) > 0 ? MaterialID.Rubber : attack.material);
    }

    public void ShowAsBlood()
    {
        BloodConfig blood = BloodManager.Instance.GetConfig();
        SetColor(BloodManager.IsAcid(owner) ? blood.acidColors[^1] : blood.brightColor);
    }

    private void SetColor(Color color)
    {
        MaterialPropertyBlock properties = new();
        properties.SetColor(ColorID, color);
        GetComponent<MeshRenderer>().SetPropertyBlock(properties);
    }

    /// <summary>
    /// Shrapnel out of something that hit a wall or someone. Through a body it flies on, off a wall it comes back. Works on the prefab.
    /// </summary>
    public void SpreadShards(PlayerNetworkController newOwner, Vector2 place, Vector2 way, bool isBody, PlayerNetworkController struck)
    {
        const float spread = 65f; // Degrees to either side

        int count = Mathf.RoundToInt(newOwner.GetCardController().GetStat(StatID.Shards, 0f));
        for (int i = 0; i < count; i++)
        {
            Vector2 direction = Quaternion.Euler(0f, 0f, Random.Range(-spread, spread)) * way;
            Instantiate(this).LaunchShard(newOwner.GetCardController().GetConfig().shrapnel.attack, newOwner, place, direction, isBody, struck, 1f);
        }
    }

    // The same with bone. Works on the prefab too
    public void SpreadBones(AttackData bone, PlayerNetworkController newOwner, Vector2 place, Vector2 way, float spread, int count, float power, PlayerNetworkController from)
    {
        for (int i = 0; i < count; i++)
        {
            Vector2 direction = Quaternion.Euler(0f, 0f, Random.Range(-spread, spread)) * way;
            Instantiate(this).LaunchShard(bone, newOwner, place, direction, true, from, power);
        }
    }

    private void LaunchShard(AttackData shardAttack, PlayerNetworkController newOwner, Vector2 place, Vector2 way, bool isBody, PlayerNetworkController struck, float power)
    {
        Prepare(shardAttack, newOwner);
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
        Fall();
        Steer();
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

        Vector2 wanted = owner.GetPlayerController().GetAimPoint() - position;
        float turn = Vector2.SignedAngle(direction, wanted);
        if (wanted.magnitude < 0.7f || Mathf.Abs(turn) > 100f) return;

        float most = homing * Time.fixedDeltaTime;
        Turn(Quaternion.Euler(0f, 0f, Mathf.Clamp(turn, -most, most)) * direction);
    }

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
        float share = speed / attack.speed;
        return new HitForce { power = wound * share * momentum, depth = share * share, push = 1f, isEndless = isEndless, attacker = owner };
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

        Vector2 start = position;
        if (NetworkManager.Singleton.IsServer && canHurt) Graze(nearest);
        position += direction * nearest;
        travelled += nearest;
        if (hasLeftGun) speed *= Flight.GetSpeedLeft(material, isInBlood ? matter.bloodDensity : 1f, nearest);
        if (hasLeftGun) AddCorner(position);
        Vector2 way = direction;

        if (nearestPiece != null)
        {
            isStopped = true;
            SoundHit(nearestPiece.GetPixelBody().GetOutside(nearestSegment, nearestCell), position);
            nearestPiece.Hit(nearestSegment, nearestCell, position, direction, attack, GetForce());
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
        else if (wall.collider != null)
        {
            isStopped = true;
            hitNormal = wall.normal;
            hitPoint = wall.point;
            travelled += Mathf.Max(0f, Vector2.Dot(hitPoint - position, direction)); // Drawn all the way to it
            if (hasLeftGun) AddCorner(hitPoint);
            HitWall(wall.collider);
            if (shards > 0 && canHurt) SpreadShards(owner, hitPoint, hitNormal, false, null);
            if (wall.collider.TryGetComponent(out DroppedObject dropped)) dropped.Hit(wall.point, direction);
        }

        MatterManager.Instance.Knock(start, position, way, isStopped);
        return nearest;
    }

    // Stops in him, unless it can still go through someone
    private void GoThrough(PlayerNetworkController target)
    {
        float speedLeft = Flight.GetSpeedAfterBody(speed, material, matter);
        if (piercesLeft == 0 || speedLeft <= 0f)
        {
            isStopped = true;
            if (shards > 0) SpreadShards(owner, position, direction, true, target);
            return;
        }

        piercesLeft--;
        pierced.Add(target);
        clearAt = travelled + BodyWidth * PixelScale.UnitsPerPixel;
        speed = speedLeft;
    }

    private bool CanBounce(Collider2D wall) { return bouncesLeft > 0 && hasLeftGun && !wall.TryGetComponent(out DroppedObject _); }

    private void Bounce(RaycastHit2D wall)
    {
        HitWall(wall.collider);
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
        speed = Mathf.Max(0.01f, velocity.magnitude);
        Turn(velocity / speed);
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
        if (hitSurface != null) PlayImpact(hitSurface, hitPoint, hitNormal, direction, speed / attack.speed);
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
            if (attack.hitSounds != null) AudioManager.Instance.PlayAt(attack.hitSounds.ricochet, ricochet.wall.point, 1f);
        }
    }

    #region LOOK
    private void UpdateLook()
    {
        float tick = Mathf.Clamp01((Time.time - Time.fixedTime) / Time.fixedDeltaTime);
        float tipDistance = Mathf.Lerp(lastTravelled, travelled, tick);
        float tailDistance = Mathf.Max(0f, tipDistance - look.bulletSize.x * PixelScale.UnitsPerPixel); // Never reaches back past the muzzle
        if (tipDistance >= lastBounce) tailDistance = Mathf.Max(tailDistance, lastBounce); // Or around a corner
        ShowRicochets(tipDistance);

        Vector2 tip = GetDrawnPoint(tipDistance);
        Vector2 tail = GetDrawnPoint(tailDistance);
        Vector2 streak = tip - tail;
        float drawnAngle = streak == Vector2.zero ? angle : Mathf.Atan2(streak.y, streak.x) * Mathf.Rad2Deg;

        transform.SetPositionAndRotation((tip + tail) * 0.5f, Quaternion.Euler(0f, 0f, drawnAngle));
        transform.localScale = new Vector3(streak.magnitude, look.bulletSize.y * PixelScale.UnitsPerPixel, 1f);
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
