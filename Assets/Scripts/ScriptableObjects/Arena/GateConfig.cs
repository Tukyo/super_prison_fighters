using UnityEngine;

/// <summary>
/// The gate between two rounds: how long each part of it takes, and what it sounds like.
/// </summary>
[CreateAssetMenu(fileName = "GateConfig", menuName = "Scriptable Objects/Arena/GateConfig")]
public class GateConfig : ScriptableObject
{
    [Header("Before It")]
    public float vanishTime = 0.7f; // Seconds until whoever is left is gone
    public float emptyTime = 0.25f; // Nobody is there

    [Header("Closing")]
    public float closeTime = 0.62f; // The slam in its sound
    public float boardDelay = 0.3f;
    public float dropTime = 0.4f;

    [Header("The Score")]
    public float markDelay = 0.75f; // Once the board hangs
    public float markTime = 0.22f;
    public float readTime = 1.1f;
    public float finalReadTime = 3.5f; // When someone won the match

    [Header("Picking Cards")]
    public float wipeSpeed = 1400f; // Pixels per second
    public float wipeTime = 0.85f; // A lot to wipe just goes faster, so it never takes longer than this
    public float eraserTime = 0.24f; // To get it out of the tray, and to put it back
    public float writeTime = 0.9f;
    public float strikeTime = 0.16f; // To cross out a name
    public float afterPickTime = 1.7f; // Once the last one has picked. Long enough to wipe the title and write the next
    public float putAwayTime = 0.35f; // The cards, before the board goes up

    [Header("Opening")]
    public float liftTime = 0.35f;
    public float openTime = 2.27f; // The last hit in its sound

    [Header("Feel")]
    public float swing = 2.4f; // Degrees, when the board stops
    public float bounce = 8f; // Pixels
    public Vector2Int slamDust = new(9, 7); // Puffs along the seam, and how much in each

    [Header("Sounds")]
    public SoundID closeSound = SoundID.None;
    public SoundID boardSound = SoundID.None;
    public SoundID wipeSound = SoundID.None; // A loop
    public FloatRange wipeLoudness = new(0.3f, 1f); // Slow to fast
    public FloatRange wipePitch = new(0.9f, 1.08f);
    public float wipeFadeTime = 0.1f; // Seconds, when he stops
    public SoundID liftSound = SoundID.None;
    public SoundID openSound = SoundID.None;

    public float GetBoardTime() { return closeTime + boardDelay + dropTime; }
    public float GetOpeningTime() { return liftTime + openTime; } // The board goes up first
    public float GetScoreTime(bool isFinal) { return GetBoardTime() + markDelay + markTime + (isFinal ? finalReadTime : readTime); }
}
