using UnityEngine;

[RequireComponent(typeof(MeshRenderer))]
public class SparkEffect : MonoBehaviour
{
    private const int MaxSparks = 16; // Matches the array in Spark_Shader
    private const float SparkRadius = 0.041667f;

    private WeaponLookData look;
    private MeshRenderer sparkRenderer;
    private MaterialPropertyBlock properties;
    private Vector2 origin;
    private float age;

    private readonly Vector2[] positions = new Vector2[MaxSparks];
    private readonly Vector2[] velocities = new Vector2[MaxSparks];
    private readonly float[] lifetimes = new float[MaxSparks];
    private readonly Vector4[] shaderSparks = new Vector4[MaxSparks]; // Offset from the origin, then 1 while alive

    private static readonly int ColorID = Shader.PropertyToID("_Color");
    private static readonly int SparksID = Shader.PropertyToID("_Sparks");
    private static readonly int CountID = Shader.PropertyToID("_Count");
    private static readonly int ProgressID = Shader.PropertyToID("_Progress");

    public void Play(WeaponLookData newLook, Vector2 point, Vector2 normal)
    {
        look = newLook;
        sparkRenderer = GetComponent<MeshRenderer>();
        properties = new MaterialPropertyBlock();
        origin = point + normal * (SparkRadius * 1.5f);

        float reach = look.sparkSpeed * look.sparkDuration + 0.5f * look.sparkGravity * look.sparkDuration * look.sparkDuration;
        transform.position = origin;
        transform.localScale = new Vector3(reach * 2f, reach * 2f, 1f);

        for (int i = 0; i < look.sparkCount; i++)
        {
            Vector2 direction = Quaternion.Euler(0f, 0f, Random.Range(-80f, 80f)) * normal;
            positions[i] = origin;
            velocities[i] = direction * (look.sparkSpeed * Random.Range(0.3f, 1f));
            lifetimes[i] = look.sparkDuration * Random.Range(0.4f, 1f);
        }

        UpdateLook();
    }

    void Update()
    {
        age += Time.deltaTime;
        if (age >= look.sparkDuration)
        {
            Destroy(gameObject);
            return;
        }

        for (int i = 0; i < look.sparkCount; i++)
        {
            MoveSpark(i, Time.deltaTime);
        }

        UpdateLook();
    }

    private void MoveSpark(int index, float deltaTime)
    {
        if (age >= lifetimes[index]) return;

        velocities[index] += Vector2.down * (look.sparkGravity * deltaTime);

        Vector2 step = velocities[index] * deltaTime;
        RaycastHit2D hit = Physics2D.CircleCast(positions[index], SparkRadius, step, step.magnitude, look.sparkBounceLayers);

        if (hit.collider == null)
        {
            positions[index] += step;
            return;
        }

        positions[index] = hit.centroid + hit.normal * 0.01f;
        velocities[index] = Vector2.Reflect(velocities[index], hit.normal) * look.sparkBounciness;
    }

    private void UpdateLook()
    {
        for (int i = 0; i < look.sparkCount; i++)
        {
            Vector2 offset = positions[i] - origin;
            shaderSparks[i] = new Vector4(offset.x, offset.y, age < lifetimes[i] ? 1f : 0f, 0f);
        }

        properties.SetColor(ColorID, look.sparkColor);
        properties.SetVectorArray(SparksID, shaderSparks);
        properties.SetFloat(CountID, look.sparkCount);
        properties.SetFloat(ProgressID, age / look.sparkDuration);
        sparkRenderer.SetPropertyBlock(properties);
    }
}
