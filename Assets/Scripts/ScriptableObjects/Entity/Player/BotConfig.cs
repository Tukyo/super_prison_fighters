using UnityEngine;

// How he fights with one kind of gun
[System.Serializable]
public struct GunHabit
{
    public WeaponID weapon;
    public FloatRange distance; // Units he likes to be away. Closer he backs off, further he comes
    public float reach; // He doesn't fire from further than this
    public FloatRange burst; // Seconds he holds the trigger of an automatic one
}

/// <summary>
/// How good a bot is. An easier or harder one is another asset.
/// </summary>
[CreateAssetMenu(fileName = "BotConfig", menuName = "Scriptable Objects/Entity/Player/BotConfig")]
public class BotConfig : ScriptableObject
{
    [Header("Senses")]
    public FloatRange reactionTime = new(0.1f, 0.22f); // Seconds until he does something about an attack
    public float aimError = 5f; // Degrees, at most
    [Range(0f, 1f)] public float headChance = 0.3f; // Aims there instead of at the body

    [Header("Fighting")]
    public FloatRange attackPause = new(0.02f, 0.22f); // Seconds between two swings, on top of what the weapon needs
    public FloatRange shotPause = new(0.12f, 0.4f);
    [Range(0f, 1f)] public float dodgeChance = 0.6f; // Of getting out of the way of a swing
    [Range(0f, 1f)] public float dashDodgeChance = 0.55f; // Dashes out of the way instead of jumping
    [Range(0f, 1f)] public float dashInChance = 0.9f; // Each second he could dash at someone
    [Range(0f, 1f)] public float mostTired = 0.6f; // How tired he can be and still dash, or he has nothing left to run with
    [Range(0f, 1f)] public float backOffChance = 0.45f; // After his own swing
    [Range(0f, 1f)] public float jumpAttackChance = 0.2f;
    [Range(0f, 1f)] public float kickChance = 0.2f;
    [Range(0f, 1f)] public float sprintAttackChance = 0.55f; // Every time he has the run-up for it
    [Range(0f, 1f)] public float throwChance = 0.12f; // Each second he could

    [Header("Weapons")]
    public WeaponID[] ranking = { WeaponID.Katana, WeaponID.Fire_Axe, WeaponID.Machete, WeaponID.Pistol, WeaponID.Baseball_Bat, WeaponID.Pipe, WeaponID.Shiv, WeaponID.Brass_Knuckles }; // Best first
    public float detour = 9f; // Units he goes out of his way for one, at most
    public float detourPerRank = 3f; // And this much further for every place it's better. With bare hands or an empty gun he goes anywhere
    public float patience = 6f; // Seconds until he gives up on one he can't get to
    public GunHabit[] guns =
    {
        new() { weapon = WeaponID.Pistol, distance = new FloatRange(3f, 9f), reach = 30f },
        new() { weapon = WeaponID.SMG, distance = new FloatRange(2f, 5f), reach = 9f, burst = new FloatRange(0.3f, 0.7f) },
        new() { weapon = WeaponID.AK, distance = new FloatRange(4f, 10f), reach = 30f, burst = new FloatRange(0.3f, 0.6f) },
        new() { weapon = WeaponID.Shotgun, distance = new FloatRange(1f, 2.5f), reach = 4.5f },
        new() { weapon = WeaponID.Sniper, distance = new FloatRange(8f, 18f), reach = 40f },
        new() { weapon = WeaponID.Minigun, distance = new FloatRange(3f, 10f), reach = 20f, burst = new FloatRange(1.5f, 3f) }
    };

    [Header("Grenades")]
    [Range(0f, 1f)] public float grenadeChance = 0.5f; // Each second he could throw one
    public FloatRange grenadeDistance = new(5f, 14f); // Units to whoever it's for. Any closer and it gets him too
    public FloatRange grenadeLeft = new(0.05f, 0.4f); // Seconds the fuse still has when it gets there
    public float grenadeMiss = 1.3f; // Units it may land off and still be worth it

    [Header("Moving")]
    [Range(0f, 1f)] public float slideChance = 0.5f; // Each second he could slide at someone, and under every shot he dodges
    public float longestHang = 1f; // Seconds on a ledge he can't climb, until he lets go

    // The first one for a gun that isn't in there
    public GunHabit GetHabit(WeaponID id)
    {
        int place = System.Array.FindIndex(guns, habit => habit.weapon == id);
        return guns[Mathf.Max(0, place)];
    }

    // 0 for bare hands, and higher is better
    public int GetValue(WeaponID id)
    {
        int place = System.Array.IndexOf(ranking, id);
        return place < 0 ? 0 : ranking.Length - place;
    }
}
