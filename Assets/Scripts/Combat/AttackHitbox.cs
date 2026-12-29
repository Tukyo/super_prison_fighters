using UnityEngine;

[RequireComponent(typeof(MeshRenderer))]
public class AttackHitbox : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SparkEffect sparkPrefab;

    private const float MergeDistance = 4f; // Units over which the picture moves from the drawn gun onto the real path

    private AttackData attack;
    private AttackLookData look;
    private PlayerNetworkController owner;
    private Vector2 size;
    private float rewindTicks;
    private ContactFilter2D solidFilter;

    private Vector2 position;
    private Vector2 direction;
    private float angle;
    private float age;
    private bool isStopped;
    private bool hasHitWall;
    private RaycastHit2D wallHit;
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
        lastTravelled = 0f;
        UpdateLook();
    }

    void Update()
    {
        UpdateLook();
    }

    void FixedUpdate()
    {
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
        Sweep(attack.speed * Time.fixedDeltaTime);
    }

    private void Sweep(float distance)
    {
        float nearest = distance;
        RaycastHit2D wall = default;
        PlayerNetworkController nearestTarget = null;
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

        position += direction * nearest;
        travelled += nearest;

        if (nearestTarget != null)
        {
            isStopped = true;
            nearestTarget.GetDamageController().HitBody(nearestPose, nearestSegment, nearestCell, direction, attack);
            nearestTarget.GetHealthController().TakeDamage(attack.damage);
        }
        else if (wall.collider != null)
        {
            isStopped = true;
            hasHitWall = true;
            wallHit = wall;
        }
    }

    // A tick after the hit, so the bullet is drawn all the way there first
    private void Finish()
    {
        if (hasHitWall) Instantiate(sparkPrefab).Play(look, wallHit.point, wallHit.normal);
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
