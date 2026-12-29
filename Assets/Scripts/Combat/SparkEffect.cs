using UnityEngine;

[RequireComponent(typeof(MeshRenderer))]
public class SparkEffect : MonoBehaviour
{
    private const int MaxSparks = 16; // Matches the array in Spark_Shader

    private AttackLookData look;
    private MeshRenderer sparkRenderer;
    private MaterialPropertyBlock properties;
    private Vector2 origin;
    private int count;
    private float age;

    private readonly Vector2[] positions = new Vector2[MaxSparks];
    private readonly Vector2[] velocities = new Vector2[MaxSparks];
    private readonly float[] lifetimes = new float[MaxSparks];
    private readonly float[] radii = new float[MaxSparks];
    private readonly Vector4[] shaderSparks = new Vector4[MaxSparks]; // Offset from the origin, 1 while alive, radius

    private static readonly int ColorID = Shader.PropertyToID("_Color");
    private static readonly int SparksID = Shader.PropertyToID("_Sparks");
    private static readonly int CountID = Shader.PropertyToID("_Count");
    private static readonly int ProgressID = Shader.PropertyToID("_Progress");

    public void Play(AttackLookData newLook, Vector2 point, Vector2 normal)
    {
        look = newLook;
        count = Mathf.Min(look.sparkCount.GetRandom(), MaxSparks);
        sparkRenderer = GetComponent<MeshRenderer>();
        properties = new MaterialPropertyBlock();
        origin = point + normal * PixelScale.UnitsPerPixel;

        float duration = look.sparkDuration.Max;
        float reach = look.sparkSpeed.Max * duration + 0.5f * look.sparkGravity * duration * duration;
        transform.position = origin;
        transform.localScale = new Vector3(reach * 2f, reach * 2f, 1f);

        for (int i = 0; i < count; i++)
        {
            Vector2 direction = Quaternion.Euler(0f, 0f, Random.Range(-80f, 80f)) * normal;
            positions[i] = origin;
            velocities[i] = direction * look.sparkSpeed.GetRandom();
            lifetimes[i] = look.sparkDuration.GetRandom();
            radii[i] = look.sparkSize.GetRandom() * PixelScale.UnitsPerPixel * 0.5f;
        }

        UpdateLook();
    }

    void Update()
    {
        age += Time.deltaTime;
        if (age >= look.sparkDuration.Max)
        {
            Destroy(gameObject);
            return;
        }

        for (int i = 0; i < count; i++)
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
        RaycastHit2D hit = Physics2D.CircleCast(positions[index], radii[index], step, step.magnitude, look.sparkBounceLayers);

        if (hit.collider == null)
        {
            positions[index] += step;
            return;
        }

        positions[index] = hit.centroid + hit.normal * 0.01f;
        velocities[index] = Vector2.Reflect(velocities[index], hit.normal) * look.sparkBounciness.GetRandom();
    }

    private void UpdateLook()
    {
        for (int i = 0; i < count; i++)
        {
            Vector2 offset = positions[i] - origin;
            shaderSparks[i] = new Vector4(offset.x, offset.y, age < lifetimes[i] ? 1f : 0f, radii[i]);
        }

        properties.SetColor(ColorID, look.sparkColor);
        properties.SetVectorArray(SparksID, shaderSparks);
        properties.SetFloat(CountID, count);
        properties.SetFloat(ProgressID, age / look.sparkDuration.Max);
        sparkRenderer.SetPropertyBlock(properties);
    }
}
