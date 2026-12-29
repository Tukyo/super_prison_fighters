using UnityEngine;

[CreateAssetMenu(fileName = "WeaponLookData", menuName = "Scriptable Objects/Combat/WeaponLookData")]
public class WeaponLookData : ScriptableObject
{
    [Header("Weapon")]
    public PixelBodyData body; // Its pixels, placed in the hands
    public int muzzleDistance = 21; // Pixels from the shoulder

    [Header("Recoil")]
    public IntRange recoilPush = new(2, 3); // Pixels the arms are pushed back
    public FloatRange recoilRise = new(6f, 11f); // Degrees the gun kicks up
    public float recoilRecoverSpeed = 16f; // Higher settles sooner

    [Header("Muzzle Flash")]
    [ColorUsage(false)] public Color flashColor = Color.yellow;
    public IntRange flashLength = new(8, 12); // Pixels
    public IntRange flashHeight = new(5, 8); // Pixels
    public float flashDuration = 0.05f;
}
