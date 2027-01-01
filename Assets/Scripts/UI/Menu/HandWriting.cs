using UnityEngine;

/// <summary>
/// Words someone writes on the wall by hand, stroke by stroke. The one you're on gets a quick line under it.
/// </summary>
[ExecuteAlways]
[RequireComponent(typeof(MeshFilter))]
[RequireComponent(typeof(MeshRenderer))]
public class HandWriting : MenuOption
{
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
    private const float UnderlineTime = 0.26f; // Seconds, there and back
    private const int UnderlineSteps = 40;

    private readonly HandLettering lettering = new();
    private readonly ChalkSound sound = new();
    private ChalkMesh chalk;
    protected int textWidth;
    private float written;
    private float underline; // 0 to 1

    private int LetterHeight { get { return Mathf.RoundToInt(HandFontData.Height * size); } }

    // One pixel more, because some letters sit lower
    public override Vector2Int GetSize() { return new Vector2Int(Mathf.Max(8, textWidth), LetterHeight + 2); }

    void OnEnable()
    {
        chalk = new ChalkMesh(GetComponent<MeshFilter>(), wall);
        PlanLines();
        written = Application.isPlaying ? 0f : lettering.TotalLength;
        underline = 0f;
        Rebuild();
    }

    void OnDisable()
    {
        isSelected = false;
        sound.Stop(font);
        chalk.Remove();
        chalk = null;
    }

    public int GetTextWidth() { return textWidth; }

    // Letters it already had in the same place stay
    public void SetText(string newText)
    {
        int same = 0;
        while (text != null && same < text.Length && same < newText.Length && text[same] == newText[same]) same++;

        text = newText;
        PlanLines();
        written = Mathf.Min(written, lettering.GetStart(same));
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

        if (written < lettering.TotalLength)
        {
            written += Time.deltaTime * writingSpeed;
            sound.Follow(font, lettering.GetStroke(written), transform.position, size, 1f);
        }
        else if (isSelected && underline < 1f)
        {
            underline = Mathf.MoveTowards(underline, 1f, Time.deltaTime / UnderlineTime);
            sound.Follow(font, -1, transform.position, size, font.underlineLoudness);
        }
        else
        {
            sound.Stop(font);
            return;
        }

        Rebuild();
    }

    private void PlanLines()
    {
        if (font == null || text == null) return;

        lettering.Plan(font, text, size, width, gap);
        textWidth = lettering.Width;
    }

    #region DRAWING
    private void Rebuild()
    {
        if (chalk == null) return;

        chalk.Clear();
        Vector2 shift = isCentered ? Vector2.left * (textWidth / 2) : Vector2.zero;
        float amount = isSelected ? 1f : strength;
        lettering.Draw(written, (from, to) => chalk.DrawLine(from + shift, to + shift, LineWidth, amount));
        if (underline > 0f) DrawMark(chalk, shift, underline);
        chalk.Upload();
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
}
