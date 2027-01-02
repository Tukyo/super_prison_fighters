using UnityEngine;

[CreateAssetMenu(fileName = "WeaponLookData", menuName = "Scriptable Objects/Combat/WeaponLookData")]
public class WeaponLookData : ItemLookData
{
    public ItemLookData floorLook; // Only if it's drawn differently when nobody holds it

    [Header("In His Fist")]
    // Only for melee weapons. They are drawn pointing up; a gun is drawn where both hands hold it
    public Vector2 grip = new(17f, 10f); // On the canvas, where his fist closes around it
    public float restAngle = 40f; // Degrees between his forearm and the weapon, while his arm hangs
    public float runAngle = 40f; // While he runs with his arms bent
    public bool isTrailing; // Sprinting, he bends low with both arms straight back, like a ninja
    public float guardAngle = 70f; // For a moment after a swing
    public int secondGrip = 5; // Pixels from the first hand down to the second, if it takes two

    [Header("Gun")]
    public float slideDelay; // Seconds after a shot before the slide goes back. For a pump, which he works himself
    public float slideTime = 0.07f; // Seconds it stays back
    public int muzzleDistance = 21; // Pixels from the shoulder
    public Vector2 magazinePoint = new(24f, 28f); // On the canvas, where a magazine goes in and falls out
    public bool isLong; // Held in two places, and not with both hands on the grip
    public Vector2 hangShift; // Pixels from his shoulder to where it turns, for one he holds at his hip
    public int heldForward; // Pixels he holds it further out than it's drawn, for one that's longer than the canvas allows
    public Vector2 frontHold; // On the canvas, only for a long one
    public Vector2 backHold;

    [Header("Sound")]
    public SoundID shotSound = SoundID.None;
    public SoundID pumpSound = SoundID.None; // Starts when the slide goes back
    public SoundID emptySound = SoundID.None; // Pulling the trigger with nothing in it
    public SoundID reloadStartSound = SoundID.None;
    public SoundID reloadEndSound = SoundID.None; // Also a rocket that goes into its launcher
    [Min(0f)] public float reloadEndEarly; // Seconds it starts before he can shoot again, so its clack comes right then
    public SoundID dropSound = SoundID.None; // Each time it hits the level
    [Range(0.5f, 2f)] public float dropPitch = 1f; // So a small one sounds smaller with the same takes
    public SoundID spinSound = SoundID.None; // A loop at full speed, for spinning barrels
    public FloatRange spinPitch = new(0.4f, 1f); // From when they start turning to full speed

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
    public ItemDrawing GetStateDrawing(WeaponState state, bool isFiring)
    {
        return GetDrawing(isFiring || (state.isLoaded && !state.isChambered), state.hasMagazine || !state.isLoaded, state.paint);
    }
}
