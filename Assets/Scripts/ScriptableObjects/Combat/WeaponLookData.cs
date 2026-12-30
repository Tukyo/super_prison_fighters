using UnityEngine;

[CreateAssetMenu(fileName = "WeaponLookData", menuName = "Scriptable Objects/Combat/WeaponLookData")]
public class WeaponLookData : ScriptableObject
{
    [Header("Weapon")]
    public PixelBodyData body; // Its pixels, placed in the hands
    public PixelBodyData openBody; // With the slide back
    public PixelBodyData bodyWithoutMagazine;
    public PixelBodyData openBodyWithoutMagazine;
    public float slideTime = 0.07f; // Seconds the slide stays back after a shot
    public int muzzleDistance = 21; // Pixels from the shoulder

    [Header("Sound")]
    public SoundID shotSound = SoundID.None;
    public SoundID emptySound = SoundID.None; // Pulling the trigger with nothing in it
    public SoundID reloadStartSound = SoundID.None;
    public SoundID reloadEndSound = SoundID.None;

    [Header("Shells")]
    public LoosePieceData shell;
    public int shellDistance = 15; // Pixels from the shoulder to where they come out
    public FloatRange shellSpeed = new(5f, 12f); // Units per second
    public float shellTilt = 25f; // Degrees back from straight up out of the gun
    public float shellSpread = 35f; // Degrees to either side of that

    [Header("Recoil")]
    public IntRange recoilPush = new(2, 3); // Pixels the arms are pushed back
    public FloatRange recoilRise = new(6f, 11f); // Degrees the gun kicks up
    public float recoilRecoverSpeed = 16f; // Higher settles sooner

    [Header("Muzzle Flash")]
    [ColorUsage(false)] public Color flashColor = Color.yellow;
    public IntRange flashLength = new(8, 12); // Pixels
    public IntRange flashHeight = new(5, 8); // Pixels
    public float flashDuration = 0.05f;

    // The slide stays back when it's empty, and the grip is open without a magazine
    public PixelBodyData GetBody(WeaponState state, bool isFiring)
    {
        bool isOpen = isFiring || (state.isLoaded && !state.isChambered);
        if (state.hasMagazine || !state.isLoaded) return isOpen ? openBody : body;
        return isOpen ? openBodyWithoutMagazine : bodyWithoutMagazine;
    }
}
