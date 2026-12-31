using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// How a hand wipes a board: the eraser held at a slant, long strokes down to the right and short pulls back, only as wide as the writing
/// and never twice the same. A prisoner does it, so whatever he misses stays. Everything in pixels of slate, from the bottom left.
/// </summary>
public class BoardEraser
{
    public static readonly Vector2 Size = new(76f, 30f); // Of its back

    private const float Slant = -47f; // Degrees. It points up to the right, across its long strokes
    private const float RowHeight = 88f; // Pixels from one long stroke to the next, at the most
    private const float FirstDrop = 0.4f; // How far down a long stroke goes, as a part of that
    private const float DropGrowth = 0.55f; // For each one after it
    private const float MostDrop = 1.5f;
    private const float FlatWriting = 60f; // One line that is lower than this needs no rows

    private readonly List<Vector2> points = new(); // Where it turns around
    private readonly List<Vector2> bends = new(); // What each stroke curves toward, one less
    private readonly List<float> times = new(); // When it gets to each point, from 0 to 1
    private float length;
    private float wobble;

    public Vector2 GetStart() { return points[0]; }
    public Vector2 GetEnd() { return points[^1]; }
    public float GetLength() { return length; }

    public void Plan(Rect writing, ScoreBoard board)
    {
        points.Clear();
        if (writing.height < FlatWriting) PlanLine(writing);
        else PlanRows(writing, board);
        Finish();
    }

    // Down to the right, back up a bit to the left, and down again. It starts almost level, or the end of the title would stay
    private void PlanRows(Rect writing, ScoreBoard board)
    {
        float top = writing.yMax - 14f;
        float last = writing.yMin + 46f; // Where the last stroke starts
        int rows = Mathf.Max(1, Mathf.CeilToInt((top - last) / RowHeight));
        float step = (top - last) / rows;
        for (int i = 0; i <= rows; i++)
        {
            float left = top - step * i + Random.Range(-4f, 4f);
            float right = left - step * Mathf.Min(FirstDrop + DropGrowth * i, MostDrop) + Random.Range(-4f, 4f);
            right = Mathf.Max(right, writing.yMin + Random.Range(-4f, 8f));
            points.Add(new Vector2(FindSide(writing, board, left, false), left));
            points.Add(new Vector2(FindSide(writing, board, right, true), right));
        }
    }

    // Where the writing around that height ends
    private static float FindSide(Rect writing, ScoreBoard board, float y, bool isRight)
    {
        const float reach = 34f; // Pixels up and down that the eraser covers there

        Rect band = Rect.MinMaxRect(0f, y - reach, ScoreBoard.Size.x, y + reach);
        if (!board.TryFindWriting(band, out Rect here)) here = writing;
        return isRight ? here.xMax + Random.Range(-6f, 10f) : here.xMin + Random.Range(-4f, 8f);
    }

    // There and back from the right, where no card is in the way
    private void PlanLine(Rect writing)
    {
        float y = writing.center.y;
        points.Add(new Vector2(writing.xMax + Random.Range(8f, 20f), y + Random.Range(0f, 8f)));
        points.Add(new Vector2(writing.xMin - Random.Range(0f, 14f), y + Random.Range(-4f, 6f)));
        points.Add(new Vector2(writing.xMax + Random.Range(0f, 16f), y - Random.Range(2f, 10f)));
    }

    // Long strokes are faster than short ones, and each bends a little
    private void Finish()
    {
        const float bow = 0.09f; // Of its length

        bends.Clear();
        times.Clear();
        times.Add(0f);
        length = 0f;
        wobble = Random.Range(0f, 100f);
        for (int i = 1; i < points.Count; i++)
        {
            Vector2 way = points[i] - points[i - 1];
            float bent = way.x > 0f ? bow * Random.Range(0.6f, 1.5f) : bow * Random.Range(-0.3f, 0.5f);
            bends.Add((points[i - 1] + points[i]) * 0.5f + new Vector2(-way.y, way.x) * bent);
            length += way.magnitude;
            times.Add(times[i - 1] + Mathf.Pow(way.magnitude + 10f, 0.7f) * Random.Range(0.85f, 1.2f));
        }

        float total = times[^1];
        for (int i = 0; i < times.Count; i++) times[i] /= total;
    }

    // It hardly slows down where it turns around
    public Vector2 GetPlace(float share)
    {
        int next = 1;
        while (next < points.Count - 1 && share >= times[next]) next++;

        float part = Mathf.InverseLerp(times[next - 1], times[next], share);
        part = Mathf.Lerp(part, Mathf.SmoothStep(0f, 1f, part), 0.6f);
        Vector2 first = Vector2.Lerp(points[next - 1], bends[next - 1], part);
        Vector2 second = Vector2.Lerp(bends[next - 1], points[next], part);
        return Vector2.Lerp(first, second, part);
    }

    // The wrist gives a little. In degrees, positive turns it clockwise
    public float GetAngle(float share) { return Slant + (Mathf.PerlinNoise(share * 4f, wobble) - 0.5f) * 18f; }
}
