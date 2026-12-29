using UnityEngine;

[CreateAssetMenu(fileName = "MatterConfig", menuName = "Scriptable Objects/Matter/MatterConfig")]
public class MatterConfig : ScriptableObject
{
    [Header("References")]
    public MatterRegistry materials;
    public PlayerLookConfig look; // The colors matter comes in

    [Header("Shot Around")]
    // What a bullet does to matter lying in its way. It isn't stopped by it
    public int pathRadius = 1; // Pixels around the bullet's path
    public int hitRadius = 4; // Pixels around where it stops
    public FloatRange knockSpeed = new(3f, 11f); // Units per second
    [Range(0f, 2f)] public float knockLift = 0.7f; // How much of that also goes up
}
