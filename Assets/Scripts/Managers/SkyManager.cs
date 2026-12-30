using Unity.Netcode;
using UnityEngine;

/// <summary>
/// The time of day. It follows the server's clock, so it's the same hour for everyone without sending anything.
/// </summary>
public class SkyManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SkyConfig config;

    public static SkyManager Instance { get; private set; }
    public Vector4 WindowBeam { get; private set; } // Color, then how far it slants
    public float LampStrength { get; private set; } = 1f;
    public float Brightness { get; set; } = 1f; // Of the light that gets everywhere; 0 is pitch black

    private static readonly int TopID = Shader.PropertyToID("_SkyTop");
    private static readonly int BottomID = Shader.PropertyToID("_SkyBottom");
    private static readonly int BodyID = Shader.PropertyToID("_SkyBody");
    private static readonly int BodyColorID = Shader.PropertyToID("_SkyBodyColor");
    private static readonly int AmbientID = Shader.PropertyToID("_AmbientLight");

    void Awake() { Instance = this; }
    void Update() { Show(GetHour()); }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        Shader.SetGlobalVector(AmbientID, Vector4.zero); // Unlit again in the editor
    }

    public float GetThroughBars() { return config.throughBars; }

    public float GetHour()
    {
        NetworkManager network = NetworkManager.Singleton;
        bool isOnline = network != null && network.IsListening;
        double seconds = isOnline ? network.ServerTime.Time : Time.timeAsDouble;
        return (float)((config.startHour + seconds / 60.0 * config.hoursPerMinute) % 24.0);
    }

    private void Show(float hour)
    {
        SkyHour from = config.hours[^1];
        SkyHour to = config.hours[0];
        foreach (SkyHour next in config.hours)
        {
            to = next;
            if (next.hour > hour) break;

            from = next;
            to = config.hours[0];
        }

        float length = Mathf.Repeat(to.hour - from.hour, 24f);
        float progress = length == 0f ? 0f : Mathf.Repeat(hour - from.hour, 24f) / length;
        Color ambient = Color.Lerp(from.ambient, to.ambient, progress);

        // The moon is up from 18 to 6, the sun from 6 to 18
        bool isDay = hour >= 6f && hour < 18f;
        float travelled = Mathf.Repeat(hour - (isDay ? 6f : 18f), 24f) / 12f;
        float x = Mathf.Lerp(-config.path.x, config.path.x, travelled);
        float y = config.lowest + config.path.y * Mathf.Sin(travelled * Mathf.PI);

        Shader.SetGlobalVector(TopID, Color.Lerp(from.top, to.top, progress));
        Shader.SetGlobalVector(BottomID, Color.Lerp(from.bottom, to.bottom, progress));
        Shader.SetGlobalVector(BodyID, new Vector4(x, y, isDay ? 1f : 0f, Mathf.Lerp(from.stars, to.stars, progress)));
        Shader.SetGlobalVector(BodyColorID, isDay ? config.sunColor : config.moonColor);

        // Light falls away from the sun or moon, and fades while one goes down and the other comes up
        const float fade = 0.05f; // Part of its way across the sky
        float height = Mathf.Clamp01(Mathf.Min(travelled, 1f - travelled) / fade);
        Color beam = Color.Lerp(from.beam, to.beam, progress) * height;
        WindowBeam = new Vector4(beam.r * Brightness, beam.g * Brightness, beam.b * Brightness, Mathf.Lerp(config.mostSlant, -config.mostSlant, travelled));
        LampStrength = Mathf.Lerp(from.lamps, to.lamps, progress);

        Shader.SetGlobalVector(AmbientID, new Vector4(ambient.r * Brightness, ambient.g * Brightness, ambient.b * Brightness, 1f));
    }
}
