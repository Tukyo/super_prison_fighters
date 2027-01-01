using UnityEngine;

[CreateAssetMenu(fileName = "ExplosionLookData", menuName = "Scriptable Objects/Combat/ExplosionLookData")]
public class ExplosionLookData : ScriptableObject
{
    public Explosion prefab;
    public SoundID sound = SoundID.None;

    [Header("Fire")]
    public int fireSize = 40; // Pixels from its middle to its edge
    public float coolSpeed = 2.4f; // Higher turns it into smoke sooner
    public float riseSpeed = 26f; // Pixels per second

    [Header("Smoke")]
    public float smokeTime = 1.85f; // Seconds until it's gone
    public Color[] smokeColors = { new Color32(34, 32, 40, 255), new Color32(50, 46, 53, 255), new Color32(70, 63, 68, 255) }; // Three, from thin to thick

    [Header("Burning Drops")]
    // Only for show, they don't hurt
    public int dropCount = 85;
    public FloatRange dropSpeed = new(2f, 18f); // Units per second
    public FloatRange dropTime = new(0.8f, 2.8f); // Seconds until one is cold
    public MaterialID dropMaterial = MaterialID.Metal; // How air slows them down

    [Header("Light")]
    public int lightRadius = 150; // Pixels
    [ColorUsage(false, true)] public Color lightColor = new(3.2f, 1.8f, 0.8f);
    public float lightTime = 0.14f; // Seconds until only a third of it is left
    [Range(0f, 1f)] public float dropLight = 0.2f; // How much of it the drops give while they burn

    [Header("Scorch Marks")]
    public int scorchReach = 34; // Pixels it travels. Into the level it only gets a third as far

    // The space it can fill, with its ragged edge and all the way up
    public int GetReach() { return Mathf.CeilToInt(fireSize * 1.9f + riseSpeed * smokeTime * 0.5f); }

    public float GetTotalTime() { return Mathf.Max(smokeTime, dropTime.Max); }
}
