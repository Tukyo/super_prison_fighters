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
    public float tieTime = 0.25f; // Unless it was this close; then nobody wins the round

    [Header("Pauses")]
    public float startTime = 1.5f; // Seconds before the first round, so everyone is there
    public float breakTime = 3f; // Between two rounds
    public float endTime = 5f; // After the match, before everyone goes back
}
