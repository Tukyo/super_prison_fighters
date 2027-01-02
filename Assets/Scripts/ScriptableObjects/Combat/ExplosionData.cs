using UnityEngine;

/// <summary>
/// What one kind of explosion does. It gets weaker the farther it has to travel, and it travels around corners but never through a wall.
/// </summary>
[CreateAssetMenu(fileName = "ExplosionData", menuName = "Scriptable Objects/Combat/ExplosionData")]
public class ExplosionData : ScriptableObject
{
    public ExplosionLookData look; // None for a push without fire

    [Header("Blast")]
    public int reach = 80; // Pixels it travels until nothing is left of it
    public float push = 24f; // Speed it gives to something as heavy as water right next to it. Heavy things get less, light things more
    [Range(0f, 1f)] public float lift = 0.35f; // How much of that also goes up
    public FloatRange spin = new(-500f, 500f); // Degrees per second, for weapons and bodies
    public float launchTime = 0.7f; // Seconds someone right next to it can barely steer

    [Header("Shrapnel")]
    public FloatRange shrapnelSpeed = new(13f, 29f); // Of every pixel of what blew up. They land glowing, and then have its paint

    [Header("Tearing")]
    public int tearReach = 46; // Pixels it travels until it can't tear anything
    public int holes = 8; // In someone right next to it. Fewer farther away
    public IntRange holeSize = new(5, 12); // Pixels across, at the end of its reach and right next to it
    public IntRange holeDepth = new(2, 5); // The same, in layers
}
