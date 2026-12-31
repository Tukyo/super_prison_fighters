using UnityEngine;

/// <summary>
/// How one material comes off a body and flies: what makes bone snap away and organs slump out.
/// </summary>
[CreateAssetMenu(fileName = "MatterData", menuName = "Scriptable Objects/Matter/MatterData")]
public class MatterData : ScriptableObject
{
    [Header("Coming Off")]
    public IntRange clumpSize = new(1, 6); // Pixels that stay together, 8 at most
    public FloatRange speed = new(1f, 5f); // Units per second
    [Range(0f, 180f)] public float spread = 40f; // Degrees to either side
    [Range(0f, 1f)] public float throughShare = 0.5f; // Part that goes along with the bullet; the rest comes back out

    [Header("Flying")]
    public float gravity = 45f;
    public float fallSpeed = 30f; // As fast as it can fall
    [Range(0f, 1f)] public float drag = 0f; // Part of its sideways speed lost each tick
    public int turnTicks = 0; // Ticks between quarter turns; 0 never turns

    [Header("Landing")]
    [Range(0f, 1f)] public float bounciness = 0f;
    [Range(0f, 1f)] public float slide = 0.4f; // Part of its sideways speed kept each time it touches the ground
    [Min(1)] public int flowReach = 1; // Pixels it looks to the sides for a way down. Higher makes flatter heaps
    public bool isLyingDown; // Falls over instead of standing on its short side
    public CollisionSoundData sound; // None is silent
}
