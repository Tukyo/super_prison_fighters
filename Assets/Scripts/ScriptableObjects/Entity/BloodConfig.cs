using UnityEngine;

[CreateAssetMenu(fileName = "BloodConfig", menuName = "Scriptable Objects/Entity/BloodConfig")]
public class BloodConfig : ScriptableObject
{
    [Header("References")]
    public MatterConfig matter; // How everything flies

    [Header("Body")]
    public int bodyVolume = 5000; // Milliliters, like every volume here
    [Range(0.05f, 1f)] public float lethalLoss = 0.4f; // Part of his blood he can't live without

    [Header("Wounds")]
    // What each torn pixel bleeds in total, by the deepest thing the hit opened there
    public float fleshBleeding = 22f;
    public float organBleeding = 150f;
    public float heartBleeding = 300f;
    public float severedBleeding = 3f; // For each pixel that was cut off, from both sides of the cut
    public float bleedDuration = 3f; // Seconds until a wound stops by itself

    public int clothSoak = 4; // What each scrap of clothes takes along, out of what the wound bleeds

    [Header("Burst")]
    // The first spray, along with the bullet
    [Range(0f, 1f)] public float burstShare = 0.35f; // Part of the wound's blood
    public FloatRange burstSpeed = new(5f, 14f); // Units per second
    [Range(0f, 1f)] public float burstSpread = 0.35f; // Sideways, as part of its speed

    [Header("Blunt Hits")]
    public FloatRange spitSpeed = new(2.5f, 6f); // Units per second, out of his mouth or an open wound

    [Header("Spurts")]
    // The rest, back out of the wound
    public FloatRange heartRate = new(130f, 200f); // Beats per minute, from full of blood to almost dead
    public FloatRange spurtSpeed = new(2f, 9f); // Without a heartbeat it's always the lowest
    [Range(0f, 1f)] public float spurtSpread = 0.15f;
    public int runLength = 4; // Pixels that gather before they run out of the dead, and out of loose pieces

    [Header("Drops")]
    public int dropVolume = 10; // One flying pixel

    [Header("Strands")]
    // Blood leaves as one strand, which stretches until it snaps into drops of one to four pixels
    public int strandLength = 14; // Pixels, before stretching
    [Range(0, 100)] public int strandStretch = 7; // Percent slower the end is than the front
    [Range(0, 100)] public int strandBend = 4; // Percent of its speed parts of it can stray sideways
    public int gatherTicks = 14; // Until a drop pulls itself together from a line into a block

    [Header("Splashes")]
    // A lot of blood at once, like from a blood rocket
    public SoundID splashSound = SoundID.None;
    public int loudSplash = 3000; // Pixels of blood. With less it's quieter

    [Header("Stains")]
    // The level, loose matter, bodies and guns all take blood the same way
    public int pixelCapacity = 5; // What a pixel of the level holds before blood pushes on
    public int matterCapacity = 12; // The same for loose matter, so it keeps more of its own color
    public int bodyCapacity = 12; // And for bodies and guns
    public int soakSteps = 64; // Pixels it can push on; past that the last one takes the rest
    [Range(0, 100)] public int soakWander = 35; // Percent of those steps that stray from the way it was flying

    [Header("Dripping")]
    // From the underside of the level, once it holds more than it can soak up
    public FloatRange dripDelay = new(0.3f, 2.5f); // Seconds between two drops from the same pixel

    [Header("Look")]
    public Color darkColor = new(0.36f, 0.03f, 0.06f);
    public Color brightColor = new(0.62f, 0.06f, 0.09f);
    public Color[] acidColors = { new Color32(38, 179, 26, 255), new Color32(51, 199, 38, 255), new Color32(64, 217, 51, 255), new Color32(77, 230, 64, 255) }; // The four of SaltPeter's acid, from dark to bright
    public Color[] poisonColors = { new Color32(74, 20, 110, 255), new Color32(108, 32, 158, 255), new Color32(146, 52, 204, 255), new Color32(186, 84, 238, 255) }; // Of someone with the plague
    [Range(0f, 1f)] public float thinStain = 0.5f; // How strong the color is in a pixel that holds almost nothing

    // What a pixel takes of the blood pushing into it. After the last step it takes everything
    public int GetTaken(int held, int volume, uint step, int capacity)
    {
        if (step >= soakSteps) return Mathf.Min(volume, BloodAmount.Most - held);
        return Mathf.Clamp(capacity - held, 0, volume);
    }
}
