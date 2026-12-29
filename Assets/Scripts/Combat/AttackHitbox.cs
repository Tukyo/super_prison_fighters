using UnityEngine;

[RequireComponent(typeof(MeshRenderer))]
public class AttackHitbox : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SparkEffect sparkPrefab;

    private AttackData attack;
    private WeaponLookData look;
    private GameObject owner;
    private ContactFilter2D hitFilter;

    private Vector2 position;
    private Vector2 lastPosition;
    private Vector2 direction;
    private float angle;
    private float age;
    private float travelled;

    private static readonly RaycastHit2D[] hits = new RaycastHit2D[8];
    private static readonly int ColorID = Shader.PropertyToID("_Color");

    /// <summary>
    /// Starts at the owner's centre and sweeps out to the muzzle first, so a gun poking through a wall still hits the wall.
    /// </summary>
    public void Launch(AttackData newAttack, WeaponLookData newLook, GameObject newOwner, Vector2 aim, float muzzleDistance)
    {
        attack = newAttack;
        look = newLook;
        owner = newOwner;
        direction = aim;
        angle = Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg;
        position = owner.transform.position;

        hitFilter = new ContactFilter2D();
        hitFilter.SetLayerMask(attack.hitLayers);

        MaterialPropertyBlock properties = new();
        properties.SetColor(ColorID, look.bulletColor);
        GetComponent<MeshRenderer>().SetPropertyBlock(properties);

        Sweep(muzzleDistance);
        lastPosition = position;
        travelled = 0f;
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
        Sweep(attack.speed * Time.fixedDeltaTime);
    }

    private void Sweep(float distance)
    {
        int hitCount = Physics2D.BoxCast(position, attack.size, angle, direction, hitFilter, hits, distance);

        for (int i = 0; i < hitCount; i++) // Sorted nearest first
        {
            if (hits[i].collider.gameObject == owner) continue;

            Hit(hits[i]);
            return;
        }

        position += direction * distance;
        travelled += distance;
    }

    private void Hit(RaycastHit2D hit)
    {
        if (hit.collider.TryGetComponent(out HealthController health))
        {
            health.TakeDamage(attack.damage, direction * attack.knockback);
        }

        Instantiate(sparkPrefab).Play(look, hit.point, hit.normal);
        Destroy(gameObject);
        enabled = false;
    }

    private void UpdateLook()
    {
        float tick = Mathf.Clamp01((Time.time - Time.fixedTime) / Time.fixedDeltaTime);
        Vector2 tip = Vector2.Lerp(lastPosition, position, tick);
        float length = Mathf.Clamp(travelled, attack.size.x, look.bulletSize.x);

        transform.SetPositionAndRotation(tip - direction * (length * 0.5f), Quaternion.Euler(0f, 0f, angle));
        transform.localScale = new Vector3(length, look.bulletSize.y, 1f);
    }
}
