using UnityEngine;

// Where the second color of a camo goes
public enum PaintPattern
{
    Plain,
    Stripes, // Slanted
    Bands, // Straight across
    Checkers,
    Scales,
    Waves,
    Speckles
}

// What makes a paint more than a color
public enum PaintFinish
{
    Flat,
    Gold, // Light sweeps over it, and it sparkles
    Holographic // The foil of the cards. Its color is only how dark each shade is then
}

/// <summary>
/// One color or camo that a part of a weapon can have.
/// </summary>
[CreateAssetMenu(fileName = "PaintData", menuName = "Scriptable Objects/Combat/PaintData")]
public class PaintData : ScriptableObject
{
    public string label;
    [Min(0)] public int price; // Cigarettes, for each part it goes on

    [Header("Look")]
    public PixelColors color;
    public PaintFinish finish;
    public PaintPattern pattern;
    public PixelColors accent; // Only with a pattern

    // Pixels from the bottom left of the part, so a pattern moves along with a slide
    public bool IsAccent(int x, int y)
    {
        switch (pattern)
        {
            case PaintPattern.Stripes: return (x + y) % 4 < 2;
            case PaintPattern.Bands: return y % 4 < 2;
            case PaintPattern.Checkers: return (x / 2 + y / 2) % 2 == 0;
            case PaintPattern.Scales: return y % 2 == 0 && (x + y / 2) % 2 == 0;
            case PaintPattern.Waves: return Mathf.Sin(y * 0.9f + Mathf.Sin(x * 1.7f) * 1.6f) > 0.25f;
            case PaintPattern.Speckles: return Mathf.Repeat(Mathf.Sin(x * 12.9898f + y * 78.233f) * 43758.5453f, 1f) < 0.3f;
            default: return false;
        }
    }
}
