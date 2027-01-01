using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Where the chalk goes to write something by hand, stroke by stroke. Whoever uses it does the drawing.
/// </summary>
public class HandLettering
{
    private struct Line
    {
        public Vector2[] points; // Pixels from the bottom left
        public float start; // How far the chalk has gone before it, in pixels
        public float length;
    }

    private const float LiftLength = 3f; // Pixels the chalk could have written while it moves to the next stroke
    private const int SpaceWidth = 3;

    private readonly List<Line> lines = new();
    private readonly List<float> letterStarts = new(); // How far the chalk has gone before each letter

    public int Width { get; private set; }
    public float TotalLength { get; private set; }

    // Where the chalk starts with that letter, or stops after the last one
    public float GetStart(int letter) { return letter < letterStarts.Count ? letterStarts[letter] : TotalLength; }

    // Which one the chalk is at
    public int GetStroke(float written)
    {
        int stroke = 0;
        while (stroke < lines.Count - 1 && lines[stroke + 1].start <= written) stroke++;

        return stroke;
    }

    public void Plan(HandFontData font, string text, float size, float width, int gap)
    {
        lines.Clear();
        letterStarts.Clear();
        TotalLength = 0f;
        Width = 0;

        int left = 0;
        for (int i = 0; i < text.Length; i++)
        {
            letterStarts.Add(TotalLength);
            HandFontData.Stroke[] strokes = font.GetStrokes(text[i]);
            if (strokes.Length == 0)
            {
                left += Mathf.RoundToInt(SpaceWidth * Mathf.Max(1f, size));
                continue;
            }

            int top = Mathf.RoundToInt(HandFontData.Height * size) + (GetRandom(i, text[i]) < 0.5f ? 1 : 0);
            left += AddLetter(strokes, left, top, size, width) + gap;
            Width = left - gap + 1;
        }
    }

    // Returns how wide it is. Strokes start and end on whole pixels, so small letters stay sharp
    private int AddLetter(HandFontData.Stroke[] strokes, int left, int top, float size, float width)
    {
        int right = 0;
        foreach (HandFontData.Stroke stroke in strokes)
        {
            List<Vector2> points = new();
            foreach (Vector2 point in stroke.points)
            {
                Vector2 snapped = new(Mathf.Round(point.x * width * size), Mathf.Round(point.y * size));
                right = Mathf.Max(right, (int)snapped.x);
                points.Add(new Vector2(left + snapped.x, top - snapped.y));
            }

            if (stroke.isRound) points = Smooth(Smooth(points));
            float length = 0f;
            for (int i = 1; i < points.Count; i++) length += Vector2.Distance(points[i - 1], points[i]);
            lines.Add(new Line { points = points.ToArray(), start = TotalLength, length = length });
            TotalLength += length + LiftLength;
        }

        return right;
    }

    // Cuts off the corners
    private static List<Vector2> Smooth(List<Vector2> points)
    {
        List<Vector2> smooth = new() { points[0] };
        for (int i = 1; i < points.Count; i++)
        {
            smooth.Add(Vector2.Lerp(points[i - 1], points[i], 0.25f));
            smooth.Add(Vector2.Lerp(points[i - 1], points[i], 0.75f));
        }

        smooth.Add(points[^1]);
        return smooth;
    }

    // As far as the chalk has come
    public void Draw(float written, System.Action<Vector2, Vector2> drawLine)
    {
        foreach (Line line in lines)
        {
            float left = written - line.start;
            for (int i = 1; i < line.points.Length && left > 0f; i++)
            {
                Vector2 from = line.points[i - 1];
                float length = Vector2.Distance(from, line.points[i]);
                drawLine(from, length > left ? Vector2.Lerp(from, line.points[i], left / length) : line.points[i]);
                left -= length;
            }
        }
    }

    // The same letter in the same place always looks the same, also while you type more
    private static float GetRandom(int x, int y) { return Mathf.Repeat(Mathf.Sin(x * 12.9898f + y * 78.233f) * 43758.5453f, 1f); }
}
