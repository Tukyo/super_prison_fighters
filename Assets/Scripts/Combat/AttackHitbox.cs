using Unity.Netcode;
using UnityEngine;

[RequireComponent(typeof(MeshRenderer))]
public class AttackHitbox : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private ImpactEffect impactPrefab;
    [SerializeField] private MaterialRegistry materials;

    private const float MergeDistance = 4f; // Units over which the picture moves from the drawn gun onto the real path

    private AttackData attack;
    private AttackLookData look;
    private PlayerNetworkController owner;
    private float wound; // Times the size of its holes
    private float airResistance;
    private float muzzleSpeed;
    private float speed;
    private Vector2 size;
    private float rewindTicks;
    private ContactFilter2D solidFilter;

    private Vector2 position;
    private Vector2 direction;
    private float angle;
    private float age;
    private bool isStopped;
    private bool hasLeftGun;
    private Vector2 hitNormal;
    private Vector2 hitPoint; // On the wall itself, not where the middle of the bullet was
    private Surface hitSurface; // Null when it hit a body
    private float travelled; // Since leaving the muzzle
    private float lastTravelled;
    private Vector2 muzzle;
    private Vector2 drawnOffset; // From the real muzzle to where the gun is drawn

    private static readonly RaycastHit2D[] hits = new RaycastHit2D[8];
    private static readonly int ColorID = Shader.PropertyToID("_Color");

    /// <summary>
    /// Starts at the shooter's shoulder and sweeps out to the muzzle first, so a gun poking through a wall still hits the wall.
    /// On the server, rewindTicks is how far in the past the shooter was seeing everyone else.
    /// </summary>
    public void Launch(AttackData newAttack, PlayerNetworkController newOwner, Vector2 start, Vector2 aim, float muzzleDistance, Vector2 drawnMuzzle, float newRewindTicks)
    {
        attack = newAttack;
        look = attack.look;
        size = (Vector2)attack.size * PixelScale.UnitsPerPixel;
        owner = newOwner;
        PlayerCardController cards = owner.GetCardController();
        wound = cards.GetStat(StatID.Bullet_Wound, 1f);
        airResistance = cards.GetStat(StatID.Bullet_Air_Resistance, attack.airResistance);
        muzzleSpeed = cards.GetStat(StatID.Bullet_Speed, attack.speed);
        speed = muzzleSpeed;
        rewindTicks = newRewindTicks;
        direction = aim;
        angle = Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg;
        position = start;

        solidFilter = new ContactFilter2D();
        solidFilter.SetLayerMask(attack.solidLayers);

        MaterialPropertyBlock properties = new();
        properties.SetColor(ColorID, look.bulletColor);
        GetComponent<MeshRenderer>().SetPropertyBlock(properties);

        Sweep(muzzleDistance);
        muzzle = start + aim * muzzleDistance;
        drawnOffset = drawnMuzzle - muzzle;
        travelled = 0f;
        hasLeftGun = true;
        lastTravelled = 0f;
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

        age += Time.fixedDeltaTime;
        if (age >= attack.lifetime)
        {
            Destroy(gameObject);
            return;
        }

        lastTravelled = travelled;
        Sweep(speed * Time.fixedDeltaTime);
    }

    // How fast it still is after flying that far, as a part of what it left the gun with
    private float GetSpeedLeft(float distance) { return Mathf.Exp(-airResistance * distance); }

    // Twice the speed is four times the energy. The hole gets as much bigger as it's faster, and it goes in as far as its energy takes it
    private HitForce GetForce()
    {
        float share = speed / attack.speed;
        return new HitForce { power = wound * share, depth = share * share, push = 1f };
    }

    private void Sweep(float distance)
    {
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
            if (target == owner) continue;
            if (!target.TryGetPastBody(rewindTicks, out Vector2 center, out PixelPose pose)) continue;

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
            if (!piece.TryHitPixel(position, direction, nearest, attack.size.y, out float pieceDistance, out BodySegment segment, out Vector2Int cell)) continue;

            nearest = pieceDistance;
            nearestTarget = null;
            nearestPiece = piece;
            nearestSegment = segment;
            nearestCell = cell;
        }

        Vector2 start = position;
        if (NetworkManager.Singleton.IsServer) Graze(nearest);
        position += direction * nearest;
        travelled += nearest;
        if (hasLeftGun) speed = muzzleSpeed * GetSpeedLeft(travelled);

        if (nearestPiece != null)
        {
            isStopped = true;
            nearestPiece.Hit(nearestSegment, nearestCell, position, direction, attack, GetForce());
        }
        else if (nearestTarget != null)
        {
            isStopped = true;
            nearestTarget.GetDamageController().HitBody(nearestPose, nearestSegment, nearestCell, direction, attack, GetForce());
        }
        else if (wall.collider != null)
        {
            isStopped = true;
            hitNormal = wall.normal;
            hitPoint = wall.point;
            travelled += Mathf.Max(0f, Vector2.Dot(hitPoint - position, direction)); // Drawn all the way to it
            HitWall(wall.collider);
            if (wall.collider.TryGetComponent(out DroppedObject dropped)) dropped.Hit(wall.point, direction);
        }

        MatterManager.Instance.Knock(start, position, direction, isStopped);
    }

    // Looks never stop a bullet: whatever sticks out past a body comes off on the way
    private void Graze(float distance)
    {
        foreach (PlayerNetworkController target in PlayerNetworkController.All)
        {
            if (target == owner || !target.TryGetPastBody(rewindTicks, out Vector2 center, out PixelPose pose)) continue;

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
        if (hitSurface != null) Instantiate(impactPrefab).Play(materials.Get(hitSurface.GetID()).impact, look.impactStrength * speed / attack.speed, hitPoint, hitNormal, direction);
        Destroy(gameObject);
    }

    private void UpdateLook()
    {
        float tick = Mathf.Clamp01((Time.time - Time.fixedTime) / Time.fixedDeltaTime);
        float tipDistance = Mathf.Lerp(lastTravelled, travelled, tick);
        float tailDistance = Mathf.Max(0f, tipDistance - look.bulletSize.x * PixelScale.UnitsPerPixel); // Never reaches back past the muzzle

        Vector2 tip = GetDrawnPoint(tipDistance);
        Vector2 tail = GetDrawnPoint(tailDistance);
        Vector2 streak = tip - tail;
        float drawnAngle = streak == Vector2.zero ? angle : Mathf.Atan2(streak.y, streak.x) * Mathf.Rad2Deg;

        transform.SetPositionAndRotation((tip + tail) * 0.5f, Quaternion.Euler(0f, 0f, drawnAngle));
        transform.localScale = new Vector3(streak.magnitude, look.bulletSize.y * PixelScale.UnitsPerPixel, 1f);
    }

    private Vector2 GetDrawnPoint(float distance)
    {
        float merged = Mathf.Clamp01(distance / MergeDistance);
        return muzzle + direction * distance + drawnOffset * (1f - merged);
    }
}
