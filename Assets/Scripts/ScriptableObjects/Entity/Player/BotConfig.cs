using UnityEngine;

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

    // 0 for bare hands, and higher is better
    public int GetValue(WeaponID id)
    {
        int place = System.Array.IndexOf(ranking, id);
        return place < 0 ? 0 : ranking.Length - place;
    }
}
