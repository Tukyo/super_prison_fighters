using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Chalk on a board of slate. It only sticks to the grain, so some of the slate always shows through.
/// </summary>
public class BoardChalk
{
    public static readonly Color32 White = new(236, 238, 234, 255);
    private const float Most = 0.95f;

    private readonly Dictionary<Vector2Int, float> pressure = new(); // 0 to 1

    // Someone's own color, as pale and bright as chalk
    public static Color32 GetColor(Color32 color)
    {
        Color.RGBToHSV(color, out float hue, out float saturation, out float brightness);
        return Color.HSVToRGB(hue, Mathf.Min(saturation, 0.62f), Mathf.Max(brightness, 0.93f));
    }

    public void Clear() { pressure.Clear(); }

    // A stroke with a round end, this many pixels to each side of the line
    public void DrawLine(Vector2 from, Vector2 to, float width)
    {
        Vector2Int min = Vector2Int.FloorToInt(Vector2.Min(from, to) - Vector2.one * (width + 1f));
        Vector2Int max = Vector2Int.CeilToInt(Vector2.Max(from, to) + Vector2.one * (width + 1f));
        Vector2 along = to - from;
        float length = Mathf.Max(0.000001f, along.sqrMagnitude);
        for (int y = min.y; y <= max.y; y++)
        {
            for (int x = min.x; x <= max.x; x++)
            {
                Vector2 pixel = new(x, y);
                float away = Vector2.Distance(pixel, from + along * Mathf.Clamp01(Vector2.Dot(pixel - from, along) / length));
                float amount = Mathf.Clamp01(width + 0.5f - away);
                if (amount <= 0.05f) continue;

                Vector2Int place = new(x, y);
                pressure.TryGetValue(place, out float before);
                pressure[place] = Mathf.Max(before, amount);
            }
        }
    }

    // Every pixel with chalk on it, and how much of it covers the slate
    public void ForEach(System.Action<Vector2Int, float> show)
    {
        foreach (KeyValuePair<Vector2Int, float> pressed in pressure)
        {
            float cover = Mathf.Clamp(pressed.Value * 1.15f - (GetGrain(pressed.Key) - 0.25f) * 1.5f, 0f, Most);
            cover = Mathf.Round(cover * 8f) / 8f;
            if (cover > 0f) show(pressed.Key, cover);
        }
    }

    // How rough the slate is there. Always the same for the same spot, or it would flicker
    public static float GetGrain(Vector2Int place)
    {
        float fine = Mathf.Repeat(Mathf.Sin(place.x * 12.9898f + place.y * 78.233f) * 43758.5453f, 1f);
        float rough = Mathf.PerlinNoise(place.x * 0.43f + 500f, place.y * 0.43f + 500f);
        return 0.5f * fine + 0.5f * rough;
    }
}
