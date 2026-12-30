using UnityEngine;

/// <summary>
/// A word on the wall about something next to it. Pointing at that thing picks the word too, and a line goes from one to the other.
/// </summary>
public class PointingWriting : HandWriting
{
    [Header("What It's About")]
    [SerializeField] private RectInt[] areas; // Pixels from the middle of the world
    [SerializeField] private Vector2Int lineStart; // From the middle of the world as well
    [SerializeField] private Vector2Int lineEnd; // The same place means a line under the word instead

    private const int Steps = 16;

    public override bool Contains(Vector2 point)
    {
        Vector2Int pixel = Vector2Int.FloorToInt(point / PixelScale.UnitsPerPixel);
        foreach (RectInt area in areas)
        {
            if (area.Contains(pixel)) return true;
        }

        return base.Contains(point);
    }

    protected override void DrawMark(ChalkMesh chalk, Vector2 shift, float share)
    {
        if (textWidth == 0) return;
        if (lineStart == lineEnd)
        {
            base.DrawMark(chalk, shift, share);
            return;
        }

        Vector2 corner = Vector2Int.RoundToInt((Vector2)transform.position / PixelScale.UnitsPerPixel);
        for (int i = 1; i <= share * Steps; i++) chalk.DrawLine(GetPoint(i - 1) - corner, GetPoint(i) - corner, 0.5f, 0.95f);
    }

    // Not quite straight
    private Vector2 GetPoint(int step)
    {
        float share = step / (float)Steps;
        return Vector2.Lerp(lineStart, lineEnd, share) + Vector2.up * (1.5f * Mathf.Sin(share * Mathf.PI));
    }
}
