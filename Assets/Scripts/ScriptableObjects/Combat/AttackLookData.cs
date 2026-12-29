using UnityEngine;

[CreateAssetMenu(fileName = "AttackLookData", menuName = "Scriptable Objects/Combat/AttackLookData")]
public class AttackLookData : ScriptableObject
{
    [Header("Bullet")]
    public Color bulletColor = Color.yellow;
    public Vector2Int bulletSize = new(18, 2); // Pixels: length, thickness

    [Header("Sparks")]
    public Color sparkColor = Color.yellow;
    public IntRange sparkCount = new(8, 12); // Per hit, 16 at most
    public IntRange sparkSize = new(1, 1); // Pixels
    public FloatRange sparkSpeed = new(2.1f, 7f);
    public FloatRange sparkDuration = new(0.24f, 0.6f);
    public float sparkGravity = 25f;
    public FloatRange sparkBounciness = new(0.3f, 0.6f); // Part of its speed kept after each bounce
    public LayerMask sparkBounceLayers;
}
