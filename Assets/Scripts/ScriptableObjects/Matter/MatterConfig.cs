using UnityEngine;

[CreateAssetMenu(fileName = "MatterConfig", menuName = "Scriptable Objects/Matter/MatterConfig")]
public class MatterConfig : ScriptableObject
{
    [Header("References")]
    public MaterialRegistry materials;

    [Header("Flying")]
    public float gravity = 45f; // For everything
    public float bloodDensity = 800f; // Compared to air, for whatever flies through a wall of it
    public float bodyEnergy = 24000f; // What it takes to get all the way through someone: speed times speed times weight
    public float bloodWeight = 2.5f; // What it adds to the weight of something soaked with it

    [Header("Shrapnel")]
    public float glowTime = 0.9f; // Seconds until hot metal has its own color again

    [Header("Torn Off")]
    public FloatRange lift = new(0f, 9f); // Speed up that comes on top, so bits fly in arcs

    [Header("Shot Around")]
    // What a bullet does to matter lying in its way. It isn't stopped by it
    public int pathRadius = 1; // Pixels around the bullet's path
    public int hitRadius = 4; // Pixels around where it stops
    public FloatRange knockSpeed = new(3f, 11f); // Units per second
    [Range(0f, 2f)] public float knockLift = 0.7f; // How much of that also goes up
}
