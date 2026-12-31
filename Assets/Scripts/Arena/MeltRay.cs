using UnityEngine;

/// <summary>
/// One ray of light: the warning, then the burning column. Only for show, so every machine has its own.
/// </summary>
[RequireComponent(typeof(MeshRenderer))]
public class MeltRay : MonoBehaviour
{
    private const int Margin = 24; // Pixels around it for the warning and the sparks

    private MeltRayConfig config;
    private MeltRayData ray;
    private MeshRenderer rayRenderer;
    private MaterialPropertyBlock properties;
    private float age;

    private static readonly int PlaceID = Shader.PropertyToID("_Place");
    private static readonly int TimesID = Shader.PropertyToID("_Times");

    public void Play(MeltRayConfig newConfig, MeltRayData newRay)
    {
        config = newConfig;
        ray = newRay;
        rayRenderer = GetComponent<MeshRenderer>();
        properties = new MaterialPropertyBlock();

        Vector2 size = new(config.radius * 2 + 1 + Margin * 2, ray.top - ray.floor + Margin);
        Vector2 bottom = new(ray.x + 0.5f, ray.floor);
        transform.position = (bottom + Vector2.up * (size.y * 0.5f - 2f)) * PixelScale.UnitsPerPixel;
        transform.localScale = new Vector3(size.x, size.y, 1f) * PixelScale.UnitsPerPixel;
        properties.SetVector(PlaceID, new Vector4(ray.x, ray.floor, config.radius, ray.top));
        UpdateLook();
        AudioManager.Instance.PlayAt(config.sound, transform.position, 1f);
    }

    void Update()
    {
        age += Time.deltaTime;
        if (age >= config.GetTotalTime() + config.fadeTime)
        {
            Destroy(gameObject);
            return;
        }

        UpdateLook();
    }

    private void UpdateLook()
    {
        properties.SetVector(TimesID, new Vector4(age, config.warningTime, config.burnTime, config.fadeTime));
        rayRenderer.SetPropertyBlock(properties);
        if (age < config.warningTime) return;

        float left = Mathf.Clamp01((config.GetTotalTime() + config.fadeTime - age) / config.fadeTime);
        Vector2 middle = new Vector2(ray.x, ray.floor + 12) * PixelScale.UnitsPerPixel;
        LightManager.Instance.AddGlow(middle, config.lightRadius, config.lightColor * (left * Random.Range(0.85f, 1f)));
    }
}
