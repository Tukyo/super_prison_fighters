using UnityEngine;

[CreateAssetMenu(fileName = "WeaponLookData", menuName = "Scriptable Objects/Combat/WeaponLookData")]
public class WeaponLookData : ScriptableObject
{
    [Header("Weapon")]
    public Color weaponColor = Color.white;
    public Color gripColor = Color.gray;
    public Vector2 barrelSize = new(0.625f, 0.1875f);
    public Vector2 gripSize = new(0.1875f, 0.25f);
    public float holdDistance = 0.25f; // From the body's centre to the grip

    [Header("Muzzle Flash")]
    [ColorUsage(false)] public Color flashColor = Color.yellow;
    public float flashDuration = 0.05f;

    [Header("Bullet")]
    public Color bulletColor = Color.yellow;
    public Vector2 bulletSize = new(1f, 0.125f);

    [Header("Sparks")]
    public Color sparkColor = Color.yellow;
    [Range(1, 16)] public int sparkCount = 10;
    public float sparkSpeed = 7f;
    public float sparkDuration = 0.6f;
    public float sparkGravity = 25f;
    [Range(0f, 1f)] public float sparkBounciness = 0.5f; // Speed kept after each bounce
    public LayerMask sparkBounceLayers;
}
