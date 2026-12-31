using UnityEngine;

/// <summary>
/// How a match goes. What comes out of the hatches each round is on HatchConfig.
/// </summary>
[CreateAssetMenu(fileName = "RoundConfig", menuName = "Scriptable Objects/Arena/RoundConfig")]
public class RoundConfig : ScriptableObject
{
    [Min(1)] public int roundsToWin = 5;

    [Header("Who Won")]
    public float settleTime = 2f; // Seconds the last one has to stay alive. If he dies in that time he still wins, because he died last
    public float tieTime = 0.25f; // Unless it was this close; then only those come back and fight on for it

    [Header("The Winner")]
    public bool isWinnerKeeping = true; // His weapon and belt, if he's still alive. Everyone else starts over

    [Header("Pauses")]
    public float startTime = 1.5f; // Seconds before the first round, so everyone is there
    public float aloneTime = 6f; // How long someone waits for the others before he can play around alone
    public float breakTime = 5f; // Between two rounds, the longest the rays can take to clean up
    public float afterCleaningTime = 0.6f; // Once they're done
    public float quietBreakTime = 2f; // When there's nothing to clean up
    public float suddenDeathTime = 1.5f; // Before the ones who tied come back
    public float endTime = 5f; // After the match, before everyone goes back
}
