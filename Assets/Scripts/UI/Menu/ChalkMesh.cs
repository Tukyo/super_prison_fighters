using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Chalk on a wall, pixel by pixel. It sticks to what stands out, hardly gets into the joints, and leaves some dust around it.
/// </summary>
public class ChalkMesh
{
    private const float Joint = 0.88f; // Darker than this share of the wall around it is a joint
    private const float DustAmount = 0.16f;
    private const int DustReach = 2; // Pixels
    private const float DustWidth = 1.5f;
    private const float Most = 0.94f; // Some of the wall always shows
    private static readonly Color32 White = new(226, 228, 226, 255);
    private static readonly int LightID = Shader.PropertyToID("_Light");
    private static readonly Vector2Int[] Around = { new(4, 0), new(-4, 0), new(0, 4), new(0, -4) };

    private readonly PixelMesh mesh = new();
    private readonly Dictionary<Vector2Int, float> pressure = new(); // 0 to 1
    private readonly Dictionary<Vector2Int, float> dust = new();
    private readonly ArenaPiece wall;
    private readonly MeshRenderer meshRenderer;

    public ChalkMesh(MeshFilter filter, ArenaPiece newWall)
    {
        wall = newWall;
        meshRenderer = filter.GetComponent<MeshRenderer>();
        mesh.Create(filter);
    }

    public void Remove() { mesh.Remove(); }

    public void Clear()
    {
        mesh.Clear();
        pressure.Clear();
    }

    public void Press(Vector2Int pixel, float amount)
    {
        if (amount <= 0.05f) return;

        pressure.TryGetValue(pixel, out float before);
        pressure[pixel] = Mathf.Max(before, amount);
    }

    // A stroke with a round end, this many pixels to each side of the line
    public void DrawLine(Vector2 from, Vector2 to, float width, float amount)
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
                float share = Mathf.Clamp01(Vector2.Dot(pixel - from, along) / length);
                float away = Vector2.Distance(pixel, from + along * share);
                Press(new Vector2Int(x, y), amount * Mathf.Clamp01(width + 0.5f - away));
            }
        }
    }

    public void Upload()
    {
        SpreadDust();
        Vector2Int origin = Vector2Int.RoundToInt((Vector2)meshRenderer.transform.position / PixelScale.UnitsPerPixel);
        foreach (KeyValuePair<Vector2Int, float> grain in dust)
        {
            pressure.TryGetValue(grain.Key, out float pressed);
            float cover = GetCover(grain.Key + origin, pressed, grain.Value);
            cover = Mathf.Round(cover * 8f) / 8f;
            if (cover <= 0f) continue;

            Color32 color = White;
            color.a = (byte)(cover * 255f);
            mesh.AddBlock(grain.Key, Vector2Int.one, color, 0f);
        }

        mesh.Upload();

        // Lit like the wall it's on
        MaterialPropertyBlock block = new();
        block.SetVector(LightID, new Vector4(wall.GetData().lampReach, wall.GetData().ambient, 0f, 0f));
        meshRenderer.SetPropertyBlock(block);
    }

    private void SpreadDust()
    {
        dust.Clear();
        foreach (KeyValuePair<Vector2Int, float> pressed in pressure)
        {
            for (int y = -DustReach; y <= DustReach; y++)
            {
                for (int x = -DustReach; x <= DustReach; x++)
                {
                    float share = Mathf.Exp(-(x * x + y * y) / (2f * DustWidth * DustWidth)) / (2f * Mathf.PI * DustWidth * DustWidth);
                    Vector2Int pixel = pressed.Key + new Vector2Int(x, y);
                    dust.TryGetValue(pixel, out float before);
                    dust[pixel] = before + pressed.Value * share * DustAmount;
                }
            }
        }
    }

    private float GetCover(Vector2Int place, float pressed, float dusty)
    {
        float grain = GetGrain(place);
        float cover = 0f;
        if (pressed > 0f) cover = Mathf.Clamp(pressed * 1.3f - (grain - 0.35f) * 0.7f, 0f, Most);
        if (IsJoint(place)) cover *= 0.35f;
        return Mathf.Max(cover, grain > 0.45f ? dusty : 0f);
    }

    private bool IsJoint(Vector2Int place)
    {
        float around = 0f;
        foreach (Vector2Int way in Around) around = Mathf.Max(around, GetBrightness(place + way));
        return GetBrightness(place) < around * Joint;
    }

    private float GetBrightness(Vector2Int place)
    {
        Color32 color = wall.GetColor(place);
        return color.r * 0.3f + color.g * 0.59f + color.b * 0.11f;
    }

    // How rough the wall is there. Always the same for the same spot, or it would flicker
    private static float GetGrain(Vector2Int place)
    {
        float fine = Mathf.Repeat(Mathf.Sin(place.x * 12.9898f + place.y * 78.233f) * 43758.5453f, 1f);
        float rough = Mathf.PerlinNoise(place.x * 0.43f + 500f, place.y * 0.43f + 500f);
        return 0.45f * fine + 0.55f * rough;
    }
}
