using UnityEngine;

/// <summary>
/// The pieces that fly off one hit. Only for show, so every machine throws its own.
/// </summary>
[RequireComponent(typeof(MeshRenderer))]
public class ImpactEffect : MonoBehaviour
{
    private const int MaxPieces = 32; // Matches the arrays in Impact_Shader

    private ImpactData impact;
    private MeshRenderer pieceRenderer;
    private MaterialPropertyBlock properties;
    private int count;
    private float age;

    private readonly Vector2[] positions = new Vector2[MaxPieces];
    private readonly Vector2[] velocities = new Vector2[MaxPieces];
    private readonly float[] lifetimes = new float[MaxPieces];
    private readonly float[] radii = new float[MaxPieces];
    private readonly Vector4[] shaderPieces = new Vector4[MaxPieces]; // Offset from the middle, 1 while alive, radius
    private readonly Vector4[] shaderColors = new Vector4[MaxPieces];

    private static readonly int PiecesID = Shader.PropertyToID("_Pieces");
    private static readonly int ColorsID = Shader.PropertyToID("_PieceColors");
    private static readonly int CountID = Shader.PropertyToID("_Count");
    private static readonly int HeatID = Shader.PropertyToID("_Heat");

    /// <summary>
    /// Direction is the way the bullet was going, and normal points out of what it hit.
    /// </summary>
    public void Play(ImpactData newImpact, float strength, Vector2 point, Vector2 normal, Vector2 direction)
    {
        impact = newImpact;
        pieceRenderer = GetComponent<MeshRenderer>();
        properties = new MaterialPropertyBlock();
        count = Mathf.Clamp(Mathf.RoundToInt(impact.count.GetRandom() * strength), 1, MaxPieces);

        for (int i = 0; i < count; i++)
        {
            Vector2 way = Random.value < impact.throughShare ? direction : normal;
            Vector2 thrown = Quaternion.Euler(0f, 0f, Random.Range(-impact.spread, impact.spread)) * way;
            Color color = impact.colors[Random.Range(0, impact.colors.Length)];

            positions[i] = point + normal * PixelScale.UnitsPerPixel;
            velocities[i] = thrown * (impact.speed.GetRandom() * strength);
            lifetimes[i] = impact.duration.GetRandom();
            radii[i] = impact.size.GetRandom() * PixelScale.UnitsPerPixel * 0.5f;
            shaderColors[i] = color.linear;
        }

        UpdateLook();
    }

    void Update()
    {
        age += Time.deltaTime;
        if (age >= impact.duration.Max)
        {
            Destroy(gameObject);
            return;
        }

        for (int i = 0; i < count; i++)
        {
            MovePiece(i, Time.deltaTime);
        }

        UpdateLook();
    }

    private void MovePiece(int index, float deltaTime)
    {
        if (age >= lifetimes[index]) return;

        velocities[index] = Flight.Fall(velocities[index], BloodManager.Instance.GetConfig().matter, 1f, deltaTime);

        Vector2 step = velocities[index] * deltaTime;
        RaycastHit2D hit = Physics2D.CircleCast(positions[index], radii[index], step, step.magnitude, impact.bounceLayers);

        if (hit.collider == null)
        {
            positions[index] += step;
            return;
        }

        positions[index] = hit.centroid + hit.normal * 0.01f;
        velocities[index] = Flight.Bounce(velocities[index], hit.normal, impact.bounciness.GetRandom(), impact.friction);
    }

    // The quad only covers the pieces still alive, so an impact never costs more than the space it fills
    private void UpdateLook()
    {
        Bounds bounds = new(positions[0], Vector3.zero);
        bool hasAny = false;

        for (int i = 0; i < count; i++)
        {
            if (age >= lifetimes[i]) continue;
            if (!hasAny) bounds = new Bounds(positions[i], Vector3.zero);

            hasAny = true;
            bounds.Encapsulate(new Bounds(positions[i], Vector3.one * (radii[i] * 2f + PixelScale.UnitsPerPixel)));
        }

        pieceRenderer.enabled = hasAny;
        transform.position = (Vector2)bounds.center;
        transform.localScale = new Vector3(bounds.size.x, bounds.size.y, 1f);

        for (int i = 0; i < count; i++)
        {
            Vector2 offset = positions[i] - (Vector2)bounds.center;
            shaderPieces[i] = new Vector4(offset.x, offset.y, age < lifetimes[i] ? 1f : 0f, radii[i]);
        }

        properties.SetVectorArray(PiecesID, shaderPieces);
        properties.SetVectorArray(ColorsID, shaderColors);
        properties.SetFloat(CountID, count);
        properties.SetFloat(HeatID, impact.heat * (1f - Mathf.Clamp01(age / impact.duration.Max * 4f)));
        pieceRenderer.SetPropertyBlock(properties);
    }
}
