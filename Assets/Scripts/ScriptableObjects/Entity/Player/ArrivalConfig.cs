using UnityEngine;

/// <summary>
/// How someone appears at the start of a round. He can't do anything until it's over.
/// </summary>
[CreateAssetMenu(fileName = "ArrivalConfig", menuName = "Scriptable Objects/Entity/Player/ArrivalConfig")]
public class ArrivalConfig : ScriptableObject
{
    public float appearTime = 0.9f; // Seconds until all of him is there. Everyone sees that
    public float vanishTime = 0.6f; // The same backward, for whoever is left after a round
    public float flashTime = 0.9f; // After that your own one flashes, only for you, so you know where you are
    [Min(1)] public int flashes = 2;
    public SoundID sound = SoundID.None; // Once for everyone who arrives together. It should be at its loudest when all of him is there
    [ColorUsage(false)] public Color color = new(0.55f, 0.95f, 1f);

    public float GetTotalTime() { return appearTime + flashTime; }
}
