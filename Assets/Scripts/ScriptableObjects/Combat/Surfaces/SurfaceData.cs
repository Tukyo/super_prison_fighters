using UnityEngine;

public enum SurfaceID
{
    Metal,
    Stone,
    Wood,
    Cloth,
    Flesh,
    Bone,
    Organ
}

/// <summary>
/// What flies off when something hits this. The attack only decides how hard.
/// </summary>
[CreateAssetMenu(fileName = "SurfaceData", menuName = "Scriptable Objects/Combat/SurfaceData")]
public class SurfaceData : ScriptableObject
{
    [Header("Look")]
    public Color[] colors = { Color.gray }; // Each piece picks one
    public bool usesHitColor = false; // Takes the color of the pixel that was hit instead, like a jumpsuit's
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
