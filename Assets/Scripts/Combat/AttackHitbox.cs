using UnityEngine;

[RequireComponent(typeof(MeshRenderer))]
public class AttackHitbox : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SparkEffect sparkPrefab;

    private AttackData attack;
    private AttackLookData look;
    private PlayerNetworkController owner;
    private Vector2 size;
    private float rewindTicks;
    private ContactFilter2D solidFilter;

    private Vector2 position;
    private Vector2 lastPosition;
    private Vector2 direction;
    private float angle;
    private float age;
    private float travelled; // Since leaving the muzzle
    private float lastTravelled;

    private static readonly RaycastHit2D[] hits = new RaycastHit2D[8];
    private static readonly int ColorID = Shader.PropertyToID("_Color");

    /// <summary>
    /// Starts at the shooter's shoulder and sweeps out to the muzzle first, so a gun poking through a wall still hits the wall.
    /// On the server, rewindTicks is how far in the past the shooter was seeing everyone else.
    /// </summary>
    public void Launch(AttackData newAttack, PlayerNetworkController newOwner, Vector2 start, Vector2 aim, float muzzleDistance, float newRewindTicks)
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
        lastPosition = position;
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
        age += Time.fixedDeltaTime;
        if (age >= attack.lifetime)
        {
            Destroy(gameObject);
            return;
        }

        lastPosition = position;
        lastTravelled = travelled;
        Sweep(attack.speed * Time.fixedDeltaTime);
    }

    private void Sweep(float distance)
    {
        float nearest = distance;
        bool isHit = false;
        RaycastHit2D nearestHit = default;
        HealthController nearestHealth = null;

        if (Physics2D.BoxCast(position, size, angle, direction, solidFilter, hits, distance) > 0)
        {
            isHit = true;
            nearestHit = hits[0];
            nearest = hits[0].distance;
        }

        foreach (PlayerNetworkController target in PlayerNetworkController.All)
        {
            if (target == owner) continue;
            if (!TryHitTarget(target, nearest, out RaycastHit2D targetHit)) continue;

            isHit = true;
            nearestHit = targetHit;
            nearest = targetHit.distance;
            nearestHealth = target.GetHealthController();
        }

        position += direction * nearest;
        travelled += nearest;
        if (!isHit) return;

        if (nearestHealth != null) nearestHealth.TakeDamage(attack.damage, direction * attack.knockback);
        Instantiate(sparkPrefab).Play(look, nearestHit.point, nearestHit.normal);
        Destroy(gameObject);
        enabled = false;
    }

    // Instead of moving the target back in time, casts from the same distance to where the target is now
    private bool TryHitTarget(PlayerNetworkController target, float distance, out RaycastHit2D targetHit)
    {
        targetHit = default;
        if (!target.TryGetRewindOffset(rewindTicks, out Vector2 offset)) return false;

        ContactFilter2D targetFilter = new();
        targetFilter.SetLayerMask(1 << target.gameObject.layer);
        int hitCount = Physics2D.BoxCast(position + offset, size, angle, direction, targetFilter, hits, distance);

        for (int i = 0; i < hitCount; i++)
        {
            if (hits[i].collider != target.GetBodyCollider()) continue;

            targetHit = hits[i];
            targetHit.point -= offset;
            return true;
        }

        return false;
    }

    private void UpdateLook()
    {
        float tick = Mathf.Clamp01((Time.time - Time.fixedTime) / Time.fixedDeltaTime);
        Vector2 tip = Vector2.Lerp(lastPosition, position, tick);
        float length = Mathf.Min(Mathf.Lerp(lastTravelled, travelled, tick), look.bulletSize.x * PixelScale.UnitsPerPixel); // Never reaches back past the muzzle

        transform.SetPositionAndRotation(tip - direction * (length * 0.5f), Quaternion.Euler(0f, 0f, angle));
        transform.localScale = new Vector3(length, look.bulletSize.y * PixelScale.UnitsPerPixel, 1f);
    }
}
