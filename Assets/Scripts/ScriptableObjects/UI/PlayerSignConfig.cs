using UnityEngine;

// The colors of a charge, from this much of it downward
[System.Serializable]
public struct ChargeColors
{
    [Range(0f, 1f)] public float below;
    public Color32 bright; // Its edge and the light on it
    public Color32 light;
    public Color32 mid;
    public Color32 dark;
}

/// <summary>
/// The sign at the top: how his blood moves in its tube, and how his battery looks.
/// </summary>
[CreateAssetMenu(fileName = "PlayerSignConfig", menuName = "Scriptable Objects/UI/PlayerSignConfig")]
public class PlayerSignConfig : ScriptableObject
{
    [Header("Drawings")]
    public ArenaPieceData plate;
    public ArenaPieceData tube; // Empty
    public ArenaPieceData battery;
    [Range(0f, 1f)] public float dimmed = 0.38f; // Magazines that don't fit, or that he doesn't have
    public Color textColor = new(0.91f, 0.89f, 0.82f);
    public Color dimmedTextColor = new(0.33f, 0.35f, 0.38f);
    public Color emptyTextColor = new(0.84f, 0.23f, 0.19f);

    [Header("Blood")]
    public Color32 bloodTop = new(196, 28, 40, 255);
    public Color32 bloodLight = new(168, 23, 34, 255);
    public Color32 bloodMid = new(143, 17, 28, 255);
    public Color32 bloodBottom = new(92, 10, 18, 255);
    public Color32 bloodFront = new(216, 50, 58, 255);
    public Color32 bubbleColor = new(224, 96, 92, 255);
    public float bloodSpeed = 6f; // How fast it follows what he really has; higher is faster

    [Header("Sloshing")]
    public float sloshPush = 0.14f; // How far a change in his speed tilts it
    public float hitPush = 9f; // And being hit
    public float stiffness = 60f; // Higher swings back faster
    public float calming = 4f; // Higher stops sooner

    [Header("Battery")]
    public ChargeColors[] charges; // The lowest first
    [Range(0f, 1f)] public float blinksBelow = 0.25f;
    public float blinkSpeed = 5f; // Changes per second
    public Color32 sparkColor = new(255, 210, 60, 255);
    public Color32 brightSparkColor = new(255, 246, 207, 255);

    public ChargeColors GetCharge(float share)
    {
        foreach (ChargeColors charge in charges)
        {
            if (share <= charge.below) return charge;
        }

        return charges[^1];
    }
}
