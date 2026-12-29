using UnityEngine;

[CreateAssetMenu(fileName = "WeaponLookData", menuName = "Scriptable Objects/Combat/WeaponLookData")]
public class WeaponLookData : ScriptableObject
{
    [Header("Weapon")]
    public PixelBodyData body; // Its pixels, placed in the hands
    public int muzzleDistance = 21; // Pixels from the shoulder

    [Header("Muzzle Flash")]
    [ColorUsage(false)] public Color flashColor = Color.yellow;
    public IntRange flashLength = new(8, 12); // Pixels
    public IntRange flashHeight = new(5, 8); // Pixels
    public float flashDuration = 0.05f;
}
