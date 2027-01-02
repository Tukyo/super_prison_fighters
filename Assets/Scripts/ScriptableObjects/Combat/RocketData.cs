using UnityEngine;

/// <summary>
/// What a launcher sends off instead of a bullet. It goes off at the first thing it touches, and when anything hits it.
/// </summary>
[CreateAssetMenu(fileName = "RocketData", menuName = "Scriptable Objects/Combat/RocketData")]
public class RocketData : ScriptableObject
{
    public Rocket prefab;
    public ItemLookData look; // Drawn pointing right, with the same colors and zones as its launcher, so it keeps its paint
    public ExplosionID explosion;

    [Header("Flight")]
    public float launchSpeed = 12f; // Units per second, out of the tube
    public float engineDelay = 0.12f; // Seconds until its engine burns
    public float topSpeed = 28f;
    public float acceleration = 72f;
    [Range(0f, 1f)] public float fallShare = 0.03f; // How much of gravity it feels
    public int thickness = 6; // Pixels
    [Min(1)] public int smallestHit = 4; // Pixels loose matter in the air needs to have to set it off. What lies around never does

    [Header("Smoke")]
    public SmokeTrail smokePrefab;
    public float puffDistance = 5f; // Pixels from one to the next
    public FloatRange puffSize = new(2.6f, 4.6f); // Pixels from its middle to its edge
    public FloatRange puffTime = new(0.7f, 1.3f); // Seconds until it's gone

    [Header("Behind the Tube")]
    // Only for show
    public int blastDistance = 12; // Pixels from where it lies on his shoulder in the drawing back to its end
    public int blastPuffs = 13;
    public FloatRange blastSize = new(4f, 8f);
    public FloatRange blastTime = new(0.5f, 1.1f);
    public FloatRange blastSpeed = new(1f, 9f); // Units per second
    public float blastSpread = 25f; // Degrees to either side

    [Header("Flame")]
    public IntRange flameLength = new(9, 15); // Pixels
    public int lightRadius = 60; // Pixels
    [ColorUsage(false, true)] public Color lightColor = new(1.6f, 0.9f, 0.4f);

    [Header("Sound")]
    public SoundID flySound = SoundID.None; // A loop
    [Min(0.01f)] public float flyFadeTime = 0.1f; // Seconds until it's as loud as it gets, so it takes over from the shot
    public FloatRange flyPitch = new(0.8f, 1f); // From the speed it leaves the tube with to its top speed
    public SoundID bloodSound = SoundID.None; // A loop, from when an empty launcher drinks his blood until that hits something
    [Range(1f, 3f)] public float drinkPitch = 1.8f; // At first. Once it has all of it, it sounds normal
    [Range(0f, 1f)] public float bloodFlyLoudness = 0.15f; // How loud the flight of a real one is behind a blood rocket
}
