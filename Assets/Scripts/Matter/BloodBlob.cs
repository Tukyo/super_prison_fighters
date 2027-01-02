using UnityEngine;

/// <summary>
/// A lump of blood that holds together in the air and wobbles. Whoever has one moves it, and BloodManager draws it.
/// </summary>
public class BloodBlob
{
    public Vector2 place; // Units
    public Vector2 way = Vector2.right; // It's stretched along that
    public float radius; // Pixels. 0 hides it
    public BloodKind kind;

    // Blood running into it, while it grows
    public Vector2 source;
    public float drunk; // 0 to 1, and 0 for nothing

    private const int StreamDrops = 70;

    public void Draw(PixelMesh mesh)
    {
        if (drunk > 0f) DrawStream(mesh);
        if (radius <= 0f) return;

        Vector2 middle = place / PixelScale.UnitsPerPixel;
        int reach = Mathf.CeilToInt(radius * 1.6f);
        Vector2Int center = Vector2Int.FloorToInt(middle);
        for (int y = -reach; y <= reach; y++)
        {
            for (int x = -reach; x <= reach; x++)
            {
                Vector2Int pixel = center + new Vector2Int(x, y);
                Vector2 away = pixel + Vector2.one * 0.5f - middle;
                float depth = GetDepth(away);
                if (depth <= 1f) AddPixel(mesh, pixel, GetShade(away, depth));
            }
        }
    }

    // 0 in the middle, 1 at its edge
    private float GetDepth(Vector2 away)
    {
        const float wobble = 0.17f;

        float along = Vector2.Dot(away, way);
        float across = Vector2.Dot(away, Vector2.Perpendicular(way));
        float angle = Mathf.Atan2(across, along);
        float time = Time.time;
        float wave = 0.5f * Mathf.Sin(angle * 3f + time * 9f) + 0.3f * Mathf.Sin(angle * 5f - time * 14f) + 0.2f * Mathf.Sin(angle * 8f + time * 21f);
        return new Vector2(along / 1.25f, across / 0.88f).magnitude / (radius * (1f + wobble * wave));
    }

    // Lit from the upper left, with a dark rim
    private float GetShade(Vector2 away, float depth)
    {
        float light = (away.y - away.x * 0.5f) / radius;
        if (depth > 0.84f) return BloodWave.Rim;
        if (light > 0.48f && depth < 0.72f && away.x < 0f) return BloodWave.Shine;
        if (light > 0.2f) return BloodWave.Light;
        return light > -0.35f ? BloodWave.Middle : BloodWave.Dark;
    }

    // Around in curves, each drop on its own way
    private void DrawStream(PixelMesh mesh)
    {
        const float rounds = 2.2f; // How often each drop makes the way while it grows
        const int length = 3;

        Vector2 from = source / PixelScale.UnitsPerPixel;
        Vector2 to = place / PixelScale.UnitsPerPixel;
        for (int i = 0; i < StreamDrops; i++)
        {
            float share = Mathf.Repeat(Spread(i, 1) + drunk * rounds, 1f);
            if (drunk * rounds < share) continue; // Hasn't left him yet

            Vector2 start = from + new Vector2(Spread(i, 2) - 0.5f, Spread(i, 3) - 0.5f) * 10f;
            float swing = Mathf.Lerp(16f, -20f, Spread(i, 4));
            Vector2 bend = (start + to) * 0.5f + Vector2.Perpendicular(way) * swing;
            for (int k = 0; k < length; k++)
            {
                float reached = Mathf.Max(0f, share - k * 0.025f);
                Vector2 spot = Vector2.Lerp(Vector2.Lerp(start, bend, reached), Vector2.Lerp(bend, to, reached), reached);
                AddPixel(mesh, Vector2Int.FloorToInt(spot), k == 0 ? BloodWave.Light : BloodWave.Middle);
            }
        }
    }

    // The same number for the same drop, from 0 to 1
    private static float Spread(int drop, int kind) { return Mathf.Repeat(Mathf.Sin(drop * 12.99f + kind * 78.23f) * 4375.85f, 1f); }

    private void AddPixel(PixelMesh mesh, Vector2Int pixel, float shade) { mesh.AddBlock(pixel, Vector2Int.one, default, BloodManager.GetShade(shade, kind)); }
}
