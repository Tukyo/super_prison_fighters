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
