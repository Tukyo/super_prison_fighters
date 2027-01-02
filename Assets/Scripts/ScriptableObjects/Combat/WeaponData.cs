using UnityEngine;

public enum WeaponID
{
    Pistol,
    Fists,
    Shiv,
    Pipe,
    Brass_Knuckles,
    Baseball_Bat,
    Machete,
    Fire_Axe,
    Katana,
    AK,
    SMG,
    Shotgun,
    Grenade,
    Sniper,
    Minigun,
    RPG
}

public enum WeaponClass
{
    Melee,
    Light,
    Heavy,
    Special,
    Tool // On his belt, and thrown
}

public enum FireMode
{
    Automatic, // Hold to keep firing
    Semi_Automatic, // One shot per press
    Burst // A set number of shots per press
}

[CreateAssetMenu(fileName = "WeaponData", menuName = "Scriptable Objects/Combat/WeaponData")]
public class WeaponData : ScriptableObject
{
    public WeaponClass weaponClass;
    public ArenaPieceData icon; // On the sign

    [Header("Parts")]
    public MeleeData melee; // Hits with this instead of firing. The rest is only for guns then
    public ToolData tool; // Goes on his belt, and never into his hands like a weapon. Nothing below but the look counts then
    public AttackData attack;
    public RocketData rocket; // Flies instead of bullets, which the attack is for
    public WeaponLookData look;
    public MagazineData magazine;
    public AttackData thrown; // What it does to someone it's thrown at
    public bool isSticking; // Then it stays in him, if it hits with the blade
    [Range(0f, 180f)] public float stickAngle = 120f; // Degrees the blade can point away from where it flies. Further than that, the handle hits
    public AttackData thrownHandle; // What the handle does

    [Header("Holding")]
    [Range(0, 2)] public int handsNeeded = 1; // Any hand it doesn't need can do something else

    [Header("Firing")]
    public FireMode fireMode = FireMode.Semi_Automatic;
    public float fireInterval = 0.15f; // Seconds between shots, or between bursts
    public int bulletsPerShot = 1;
    public float spread = 2f; // Degrees, across the whole cone
    public float kick = 1.5f; // Speed the shooter is pushed back by
    public float steadyPush; // Speed he is shoved back with for as long as it fires, whatever his feet do. For one that never stops

    [Header("Spinning")]
    public float spinUpTime; // Seconds of holding the trigger until the first shot. 0 for anything without spinning barrels

    [Header("Weight")]
    [Range(0.1f, 1f)] public float carriedSpeed = 1f; // How fast he still runs with it in his hands

    [Header("Reloading")]
    public float reloadTime = 1.2f; // Seconds
    public bool isAlwaysReloadable; // Even a special one. Those only have what they come with otherwise

    [Header("Burst Only")]
    public int burstCount = 3;
    public float burstInterval = 0.05f;

    public bool IsReloadable() { return weaponClass != WeaponClass.Special || isAlwaysReloadable; }
}
