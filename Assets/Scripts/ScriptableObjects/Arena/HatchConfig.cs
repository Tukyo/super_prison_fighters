using UnityEngine;

public enum HatchItem
{
    Weapon,
    Magazine,
    Tool
}

// One thing that can come out of a hatch
[System.Serializable]
public struct HatchEntry
{
    public HatchItem item;
    public WeaponID weapon; // For a weapon or a tool
    public MagazineKind magazine; // For a magazine
    [Min(0)] public int count; // How many of it are in the pool

    public readonly bool IsSame(HatchEntry other) { return item == other.item && (item == HatchItem.Magazine ? magazine == other.magazine : weapon == other.weapon); }
}

// What comes out in one round
[System.Serializable]
public struct HatchPool
{
    public HatchEntry[] entries;
}

[CreateAssetMenu(fileName = "HatchConfig", menuName = "Scriptable Objects/Arena/HatchConfig")]
public class HatchConfig : ScriptableObject
{
    // A pool is shuffled and comes out one by one, and when it's empty nothing more comes
    public HatchEntry[] entries; // For opening them from the Inspector before there was a round
    public HatchPool[] rounds; // One for each round. Any after that get the last one

    [Header("Timing")]
    public FloatRange interval = new(10f, 20f); // Seconds between two
    public float warningTime = 2f; // Its two lights take turns flashing before it opens, faster and faster
    public float slowFlash = 0.45f; // Seconds one flash takes at first, until it's dark again
    public float fastFlash = 0.14f; // And right before it opens
    [Range(0f, 1f)] public float openLight = 0.35f; // How bright both stay while it's open, next to a flash
    public float openingTime = 0.35f;
    public float openTime = 0.9f;
    public float closingTime = 0.5f;

    [Range(0f, 1f)] public float releasePoint = 0.6f; // How far the doors are when it comes out

    [Header("Sound")]
    public SoundID warningSound = SoundID.None; // One beep; it plays with every flash
    public SoundID openSound = SoundID.None;
    public SoundID closeSound = SoundID.None;
    public SoundID dispenseSound = SoundID.None;
    public float dispenseLead = 0.07f; // Seconds until it's loudest; it starts this much earlier

    [Header("Coming Out")]
    public FloatRange speed = new(8f, 13f); // Units per second
    public float spread = 14f; // Degrees to either side
    public float spin = 700f; // Degrees per second at most, either way

    public HatchEntry[] GetRound(int round) { return rounds[Mathf.Min(round, rounds.Length) - 1].entries; }
    public float GetReleaseTime() { return warningTime + openingTime * releasePoint; }

    // How many flashes there were by then. The part after the dot is how far it is into the next one
    public float CountFlashes(float time)
    {
        float slow = 1f / slowFlash;
        float fast = 1f / fastFlash;
        return slow * time + (fast - slow) * time * time / (2f * warningTime);
    }
}
