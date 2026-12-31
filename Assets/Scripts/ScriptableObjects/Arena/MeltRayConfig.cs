using UnityEngine;

/// <summary>
/// The rays of light that clean up between rounds: each one melts a weapon and everything around it into slag.
/// </summary>
[CreateAssetMenu(fileName = "MeltRayConfig", menuName = "Scriptable Objects/Arena/MeltRayConfig")]
public class MeltRayConfig : ScriptableObject
{
    [Header("Ray")]
    public int radius = 15; // Pixels to each side. Everything in there melts
    public int height = 104; // Pixels above the floor where it starts, or lower when something is in the way
    public float warningTime = 0.7f; // Seconds red lines close in on the spot, so everyone can get away
    public float burnTime = 0.75f;
    public float fadeTime = 0.15f;
    public float gap = 0.22f; // Seconds between one ray and the next
    public MeltRay rayPrefab;

    [Header("Sound")]
    public SoundID sound = SoundID.None; // Starts with the warning, and its blast has to come when the warning is over

    [Header("Light")]
    public int lightRadius = 130; // Pixels
    [ColorUsage(false, true)] public Color lightColor = new(2.2f, 1.2f, 0.5f);

    [Header("Slag")]
    public Color32[] slagColors = { new(46, 42, 46, 255), new(58, 52, 55, 255), new(37, 34, 39, 255), new(70, 60, 60, 255) }; // Once it's cold
    [Range(0f, 1f)] public float bodyShare = 0.35f; // Most of a body goes up in smoke, or it would bury the floor
    public float mostDelay = 0.35f; // Seconds until the last of it drips
    public float coolTime = 4f;

    [Header("Scorch Marks")]
    public int scorchSpread = 8; // Pixels past the ray
    public int scorchDepth = 16; // Pixels into the level

    public float GetTotalTime() { return warningTime + burnTime; }
}
