using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Words someone writes on the wall by hand, stroke by stroke. The one you're on gets a quick line under it.
/// </summary>
[ExecuteAlways]
[RequireComponent(typeof(MeshFilter))]
[RequireComponent(typeof(MeshRenderer))]
public class HandWriting : MenuOption
{
    private struct Line
    {
        public Vector2[] points; // Pixels from the bottom left
        public float start; // How far the chalk has gone before it, in pixels
        public float length;
    }

    [Header("References")]
    [SerializeField] private HandFontData font;
    [SerializeField] private ArenaPiece wall; // What it's written on

    [Header("Settings")]
    [SerializeField] private string text;
    [SerializeField] private float size = 0.8f; // Of the letters as they were drawn
    [SerializeField] private float width = 1f; // Below 1 is narrower
    [SerializeField] private int gap = 2; // Pixels between letters
    [SerializeField] private bool isCentered; // On its position, for words that change
    [SerializeField] [Range(0f, 1f)] private float strength = 0.82f; // How hard he pressed. The one you're on is always at 1
    [SerializeField] private float writingSpeed = 330f; // Pixels per second

    private const float LineWidth = 0.5f; // Pixels to each side
    private const float LiftLength = 3f; // Pixels the chalk could have written while it moves to the next stroke
    private const int SpaceWidth = 3;
    private const float UnderlineTime = 0.26f; // Seconds, there and back
    private const int UnderlineSteps = 40;

    private readonly List<Line> lines = new();
    private readonly List<float> letterStarts = new(); // How far the chalk has gone before each letter
    private ChalkMesh chalk;
    protected int textWidth;
    private float totalLength;
    private float written;
    private float underline; // 0 to 1

    private int LetterHeight { get { return Mathf.RoundToInt(HandFontData.Height * size); } }

    // One pixel more, because some letters sit lower
    public override Vector2Int GetSize() { return new Vector2Int(Mathf.Max(8, textWidth), LetterHeight + 2); }

    void OnEnable()
    {
        chalk = new ChalkMesh(GetComponent<MeshFilter>(), wall);
        PlanLines();
        written = Application.isPlaying ? 0f : totalLength;
        underline = 0f;
        Rebuild();
    }

    void OnDisable()
    {
        isSelected = false;
        chalk.Remove();
        chalk = null;
    }

    // Letters it already had in the same place stay
    public void SetText(string newText)
    {
        int same = 0;
        while (text != null && same < text.Length && same < newText.Length && text[same] == newText[same]) same++;

        text = newText;
        PlanLines();
        written = Mathf.Min(written, same < letterStarts.Count ? letterStarts[same] : totalLength);
        Rebuild();
    }

    public void SetStrength(float newStrength)
    {
        if (newStrength == strength) return;

        strength = newStrength;
        Rebuild();
    }

    protected override void ShowSelected()
    {
        underline = 0f;
        Rebuild();
    }

    protected override void ShowPressed() { }

    void Update()
    {
        if (!Application.isPlaying) return;

        if (written < totalLength) written += Time.deltaTime * writingSpeed;
        else if (isSelected && underline < 1f) underline = Mathf.MoveTowards(underline, 1f, Time.deltaTime / UnderlineTime);
        else return;

        Rebuild();
    }

    #region PLANNING
    // Where the chalk goes, in order
    private void PlanLines()
    {
        lines.Clear();
        letterStarts.Clear();
        totalLength = 0f;
        textWidth = 0;
        if (font == null || text == null) return;

        int left = 0;
        for (int i = 0; i < text.Length; i++)
        {
            letterStarts.Add(totalLength);
            HandFontData.Stroke[] strokes = font.GetStrokes(text[i]);
            if (strokes.Length == 0)
            {
                left += SpaceWidth;
                continue;
            }

            left += AddLetter(strokes, left, GetRandom(i, text[i]) < 0.5f ? 0 : 1) + gap;
            textWidth = left - gap + 1;
        }
    }

    // Returns how wide it is. Strokes start and end on whole pixels, so small letters stay sharp
    private int AddLetter(HandFontData.Stroke[] strokes, int left, int lower)
    {
        int right = 0;
        foreach (HandFontData.Stroke stroke in strokes)
        {
            List<Vector2> points = new();
            foreach (Vector2 point in stroke.points)
            {
                Vector2 snapped = new(Mathf.Round(point.x * width * size), Mathf.Round(point.y * size));
                right = Mathf.Max(right, (int)snapped.x);
                points.Add(new Vector2(left + snapped.x, LetterHeight + 1 - lower - snapped.y));
            }

            if (stroke.isRound) points = Smooth(Smooth(points));
            float length = 0f;
            for (int i = 1; i < points.Count; i++) length += Vector2.Distance(points[i - 1], points[i]);
            lines.Add(new Line { points = points.ToArray(), start = totalLength, length = length });
            totalLength += length + LiftLength;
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
    #endregion

    #region DRAWING
    private void Rebuild()
    {
        if (chalk == null) return;

        chalk.Clear();
        Vector2 shift = isCentered ? Vector2.left * (textWidth / 2) : Vector2.zero;
        float amount = isSelected ? 1f : strength;
        foreach (Line line in lines) DrawLine(line, shift, amount);
        if (underline > 0f) DrawMark(chalk, shift, underline);
        chalk.Upload();
    }

    // As far as the chalk has come
    private void DrawLine(Line line, Vector2 shift, float amount)
    {
        float left = written - line.start;
        for (int i = 1; i < line.points.Length && left > 0f; i++)
        {
            Vector2 from = line.points[i - 1];
            float length = Vector2.Distance(from, line.points[i]);
            Vector2 to = length > left ? Vector2.Lerp(from, line.points[i], left / length) : line.points[i];
            chalk.DrawLine(from + shift, to + shift, LineWidth, amount);
            left -= length;
        }
    }

    // One stroke to the right, and without lifting the chalk, a sloppier one back
    protected virtual void DrawMark(ChalkMesh chalk, Vector2 shift, float share)
    {
        float way = share * 2f * UnderlineSteps;
        for (int i = 1; i < way && i < UnderlineSteps; i++) chalk.DrawLine(GetFirst(i - 1) + shift, GetFirst(i) + shift, 0.55f, 1f);
        for (int i = 1; i < way - UnderlineSteps && i < UnderlineSteps; i++) chalk.DrawLine(GetSecond(i - 1) + shift, GetSecond(i) + shift, 0.4f, 0.85f);
    }

    private Vector2 GetFirst(int step)
    {
        float share = step / (UnderlineSteps - 1f);
        return new Vector2(Mathf.Lerp(-2f, textWidth + 2f, share), -2.5f + 1.6f * share - 0.5f * Mathf.Sin(step * 0.35f));
    }

    private Vector2 GetSecond(int step)
    {
        float share = step / (UnderlineSteps - 1f);
        return new Vector2(Mathf.Lerp(textWidth + 2f, 4f, share), -1.5f - 2.6f * share - 0.5f * Mathf.Sin(step * 0.3f + 1f));
    }
    #endregion

    // The same letter in the same place always looks the same, also while you type more
    private static float GetRandom(int x, int y) { return Mathf.Repeat(Mathf.Sin(x * 12.9898f + y * 78.233f) * 43758.5453f, 1f); }
}
