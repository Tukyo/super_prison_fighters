using UnityEngine;

// Assets and packed pixels keep these as numbers, so new ones go at the end
public enum MaterialID
{
    Metal,
    Stone,
    Wood,
    Cloth,
    Flesh,
    Bone,
    Organ,
    Shell,
    Magazine,
    Slag,
    Lead, // Bullets
    Rubber,
    Scab // Hardened blood
}

[System.Flags]
public enum MaterialTags
{
    None = 0,
    Metal = 1,
    Organic = 2,
    Corrodes = 4 // Acid eats it
}

/// <summary>
/// Everything one material is: what it weighs, how air and ground slow it down, how much it withstands, and how it comes off, lands and sounds.
/// </summary>
[CreateAssetMenu(fileName = "MaterialData", menuName = "Scriptable Objects/Matter/MaterialData")]
public class MaterialData : ScriptableObject
{
    public MaterialTags tags;

    [Header("Physics")]
    public float weight = 1f; // Compared to water. Gravity is the same for all of them
    public float airResistance = 0.06f; // Slows it down in every direction, the more the faster it is and the less it weighs
    [Range(0f, 1f)] public float bounciness = 0f;
    [Range(0f, 1f)] public float friction = 0.3f; // How much it rubs along what it bounces off
    [Range(0f, 1f)] public float slide = 0.4f; // Part of its sideways speed kept each tick on the ground
    public int toughness = 1; // Wound depth it takes to get through it in a body

    [Header("Coming Off")]
    public IntRange clumpSize = new(1, 6); // Pixels that stay together, 8 at most
    public FloatRange speed = new(1f, 5f); // Units per second
    [Range(0f, 180f)] public float spread = 40f; // Degrees to either side
    [Range(0f, 1f)] public float throughShare = 0.5f; // Part that goes along with the bullet; the rest comes back out

    [Header("Flying And Landing")]
    public int turnTicks = 0; // Ticks between quarter turns; 0 never turns
    [Min(1)] public int flowReach = 1; // Pixels it looks to the sides for a way down. Higher makes flatter heaps
    public bool isLyingDown; // Falls over instead of standing on its short side

    [Header("Being Hit")]
    public ImpactData impact; // What flies off when the level is made of it. None for what the level never is
    public CollisionSoundData sound; // When it lands on something. None is silent
}
