using UnityEngine;

public enum SurfaceID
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
    Slag
}

/// <summary>
/// What flies off the level when something hits it. The attack only decides how hard. Bodies lose their real pixels instead, see MatterData.
/// </summary>
[CreateAssetMenu(fileName = "SurfaceData", menuName = "Scriptable Objects/Combat/SurfaceData")]
public class SurfaceData : ScriptableObject
{
    [Header("Look")]
    public Color[] colors = { Color.gray }; // Each piece picks one
    [Range(0f, 1f)] public float heat = 0f; // How white-hot pieces start

    [Header("Pieces")]
    public IntRange count = new(6, 10); // Per hit, 32 at most
    public IntRange size = new(1, 2); // Pixels
    public FloatRange speed = new(2f, 6f);
    public FloatRange duration = new(0.3f, 0.7f);
    [Range(0f, 180f)] public float spread = 80f; // Degrees to either side
    [Range(0f, 1f)] public float throughShare = 0f; // Part that keeps going the way the bullet went; the rest comes back out

    [Header("Falling")]
    public float gravity = 25f;
    public FloatRange bounciness = new(0.2f, 0.4f); // Part of its speed kept after each bounce
    public LayerMask bounceLayers;
}
