using UnityEngine;

/// <summary>
/// The foil of Foil_Include for pictures that are painted once, like the photos in the menu. It doesn't move there.
/// </summary>
public static class FoilPicture
{
    private const float Fold = 9f; // Pixels of a card
    private const float CardPixels = 4.5f; // For each pixel of a weapon, as in PixelBody_Shader

    private static readonly Color[] Hues =
    {
        new(1f, 0.561f, 0.659f), new(1f, 0.753f, 0.478f), new(0.965f, 0.933f, 0.557f), new(0.596f, 0.918f, 0.627f),
        new(0.561f, 0.863f, 0.949f), new(0.639f, 0.682f, 1f), new(0.878f, 0.627f, 1f)
    };

    public static Color Get(Vector2Int pixel)
    {
        Vector2 place = (pixel + new Vector2(0.5f, 0.5f)) * CardPixels;
        Vector3 fold = FindFold(place);
        float along = (place.x * 0.35f + fold.x * 0.65f) * 0.0085f - place.y * 0.0062f + (fold.z - 0.5f) * 0.1f;
        Color hue = Hues[Mathf.Min(Hues.Length - 1, (int)(Mathf.Repeat(along, 1f) * Hues.Length))];
        float shine = Mathf.Repeat(fold.z * 2.7f, 1f);
        if (shine > 0.9f) return Color.white;
        if (shine > 0.62f) return hue * 0.55f + new Color(0.393f, 0.402f, 0.42f);
        if (shine > 0.24f) return hue * 0.85f + new Color(0.087f, 0.089f, 0.093f);
        return hue * 0.62f + new Color(0.075f, 0.082f, 0.098f);
    }

    private static Vector3 FindFold(Vector2 place)
    {
        Vector2Int cell = Vector2Int.FloorToInt(place / Fold);
        float nearest = float.MaxValue;
        Vector3 fold = Vector3.zero;
        for (int i = 0; i < 9; i++)
        {
            Vector2 around = cell + new Vector2(i % 3 - 1, i / 3 - 1);
            Vector3 random = Hash(around);
            Vector2 middle = (around + (Vector2)random) * Fold;
            float distance = (place - middle).sqrMagnitude;
            if (distance >= nearest) continue;

            nearest = distance;
            fold = new Vector3(middle.x, middle.y, random.z);
        }

        return fold;
    }

    private static Vector3 Hash(Vector2 cell)
    {
        Vector3 p = new(Mathf.Repeat(cell.x * 0.1031f, 1f), Mathf.Repeat(cell.y * 0.1030f, 1f), Mathf.Repeat(cell.x * 0.0973f, 1f));
        p += Vector3.one * (p.x * (p.y + 33.33f) + p.y * (p.z + 33.33f) + p.z * (p.x + 33.33f));
        return new Vector3(Mathf.Repeat((p.x + p.y) * p.z, 1f), Mathf.Repeat((p.x + p.z) * p.y, 1f), Mathf.Repeat((p.y + p.z) * p.x, 1f));
    }
}
