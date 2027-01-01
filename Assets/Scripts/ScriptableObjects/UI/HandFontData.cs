using UnityEngine;

/// <summary>
/// Handwriting: every letter as the strokes of a hand, so it can be written instead of just shown. Capitals only.
/// </summary>
[CreateAssetMenu(fileName = "HandFontData", menuName = "Scriptable Objects/UI/HandFontData")]
public class HandFontData : ScriptableObject
{
    public const int Height = 10; // Pixels at full size, from the top of a letter down

    [System.Serializable]
    public struct Stroke
    {
        public Vector2[] points; // From the top left of the letter. Down is positive
        public bool isRound;
    }

    [System.Serializable]
    public struct Letter
    {
        public char letter;
        public Stroke[] strokes;
    }

    public Letter[] letters;

    [Header("Writing Sound")]
    public SoundID writeSound = SoundID.Chalk_Loop;
    public float writeFadeTime = 0.08f; // Seconds, when he stops
    public SoundID hitSound = SoundID.Chalk_Hit; // When a stroke starts
    public FloatRange hitLoudness = new(0.45f, 1f);
    public FloatRange hitPause = new(0.12f, 0.18f); // Seconds, at least. Faster strokes don't all get one, or you couldn't tell them apart
    public float sizePitch = 0.25f; // How much lower big letters sound. 0 for no difference
    [Range(0f, 1f)] public float underlineLoudness = 0.5f; // Under the word you're on, because you hear it a lot

    // No strokes for a space, or anything that was never drawn
    public Stroke[] GetStrokes(char letter)
    {
        char capital = char.ToUpperInvariant(letter);
        foreach (Letter entry in letters)
        {
            if (entry.letter == capital) return entry.strokes;
        }

        return System.Array.Empty<Stroke>();
    }
}
