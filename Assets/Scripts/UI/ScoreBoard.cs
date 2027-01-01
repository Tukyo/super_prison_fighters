using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

// One line of the score
public struct ScoreData : INetworkSerializable
{
    public FixedString32Bytes name;
    public Color32 color; // Of his jumpsuit
    public byte wins;
    public bool isWinner; // Of this round

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref name);
        serializer.SerializeValue(ref color);
        serializer.SerializeValue(ref wins);
        serializer.SerializeValue(ref isWinner);
    }
}

/// <summary>
/// What is chalked on the board between rounds: everyone's name, and a mark for each round they won. Up to 8 names fit.
/// </summary>
public class ScoreBoard
{
    public static readonly Vector2Int Size = new(442, 274); // Pixels of slate, as in the gate's shader

    private const int NameRight = 196; // Where names end
    private const int MostNameWidth = 184;
    private const int MarksLeft = 230;
    private const int RowsTop = 224;
    private const int RowsHeight = 212;
    private const int MostSpacing = 52;
    private const float MostLetterSize = 2.35f; // Of the letters as they were drawn
    public const float TitleSize = 1.3f;
    private const int MarksInGroup = 5; // The last one goes across the others

    private readonly HandFontData font;
    private readonly PixelCanvas canvas = new(Size);
    private readonly BoardChalk chalk = new();
    private readonly HandLettering lettering = new();

    private Vector2 titleStart;
    private float titleLength;
    private readonly List<Vector4> nameLines = new(); // Where to strike through each name, from and to

    // The mark that is still missing
    private Vector2 markFrom;
    private Vector2 markTo;
    private float markWidth;
    private bool hasMark;

    public ScoreBoard(HandFontData newFont) { font = newFont; }

    public Texture2D GetTexture() { return canvas.GetTexture(); }
    public void Remove() { canvas.Remove(); }
    public Vector2 GetMarkPoint(float share) { return Vector2.Lerp(markFrom, markTo, share); }
    public bool HasMark() { return hasMark; }

    // The best on top, and everything but the winner's new mark
    public void Write(ScoreData[] scores, string title)
    {
        canvas.Clear();
        hasMark = false;
        int titleWidth = WriteText(title, Size.x / 2, Size.y - 30, TitleSize, BoardChalk.White, 0.5f);
        chalk.Clear();
        chalk.DrawLine(new Vector2((Size.x - titleWidth) / 2 - 6, Size.y - 37), new Vector2((Size.x + titleWidth) / 2 + 7, Size.y - 35), 0.6f);
        Show(BoardChalk.White);

        float spacing = Mathf.Min(MostSpacing, RowsHeight / (float)scores.Length);
        float letterSize = Mathf.Min(MostLetterSize, spacing * 0.066f);
        float top = RowsTop - (RowsHeight - spacing * scores.Length) * 0.35f;
        for (int i = 0; i < scores.Length; i++)
        {
            int bottom = Mathf.RoundToInt(top - spacing * (i + 1) + (spacing - HandFontData.Height * letterSize) * 0.5f);
            Color32 color = BoardChalk.GetColor(scores[i].color);
            WriteText(scores[i].name.ToString(), NameRight, bottom, letterSize, color, 1f, MostNameWidth);
            DrawMarks(scores[i], bottom, letterSize, color);
        }

        canvas.Upload();
    }

    // Anchor 1 ends at that place, 0.5 is centered on it. Too wide and the letters get narrower. Returns how wide it is
    private int WriteText(string text, int place, int bottom, float size, Color32 color, float anchor, int most = int.MaxValue)
    {
        int gap = Mathf.RoundToInt(2.2f * size);
        lettering.Plan(font, text, size, 1f, gap);
        if (lettering.Width > most) lettering.Plan(font, text, size, (most - gap * text.Length) / (float)(lettering.Width - gap * text.Length), gap);
        Vector2 start = new(place - Mathf.RoundToInt(lettering.Width * anchor), bottom);
        chalk.Clear();
        lettering.Draw(lettering.TotalLength, (from, to) => chalk.DrawLine(start + from, start + to, size * 0.52f));
        Show(color);
        return lettering.Width;
    }

    private void DrawMarks(ScoreData score, int bottom, float letterSize, Color32 color)
    {
        float height = HandFontData.Height * letterSize * 1.2f;
        float gap = letterSize * 5.5f;
        chalk.Clear();
        for (int i = 0; i < score.wins; i++)
        {
            float left = MarksLeft + i / MarksInGroup * gap * 6f;
            int place = i % MarksInGroup;
            float x = left + place * gap;
            Vector2 from = new(x + GetRandom(i, bottom) * 2f, bottom + height * 0.92f);
            Vector2 to = new(x - GetRandom(bottom, i) * 2f, bottom - height * 0.08f);
            if (place == MarksInGroup - 1)
            {
                from = new Vector2(left - gap * 0.7f, bottom + height * 0.1f);
                to = new Vector2(left + gap * 3.7f, bottom + height * 0.75f);
            }

            bool isNew = score.isWinner && i == score.wins - 1;
            if (!isNew)
            {
                chalk.DrawLine(from, to, letterSize * 0.68f);
                continue;
            }

            hasMark = true;
            markFrom = from;
            markTo = to;
            markWidth = letterSize * 0.85f;
        }

        Show(color);
    }

    // From 0 to 1
    public void DrawMark(float share)
    {
        chalk.Clear();
        chalk.DrawLine(markFrom, GetMarkPoint(share), markWidth);
        Show(BoardChalk.White);
        canvas.Upload();
    }

    #region PICKING
    /// <summary>
    /// The eraser goes over it, from one place to another. A trace always stays, like on a real board. The angle is in degrees.
    /// </summary>
    public void Wipe(Vector2 from, Vector2 to, float angle)
    {
        const float mostTrace = 34f; // Out of 255
        const float step = 3f;

        Vector2 along = Quaternion.Euler(0f, 0f, -angle) * Vector2.right;
        Vector2 half = BoardEraser.Size * 0.5f + Vector2.one * 18f; // Wipes a bit more than it looks like, or some chalk stays
        int reach = Mathf.CeilToInt(half.magnitude);
        int steps = Mathf.CeilToInt(Vector2.Distance(from, to) / step) + 1;
        for (int i = 1; i <= steps; i++)
        {
            Vector2Int middle = Vector2Int.RoundToInt(Vector2.Lerp(from, to, i / (float)steps));
            for (int y = -reach; y <= reach; y++)
            {
                for (int x = -reach; x <= reach; x++)
                {
                    bool isUnder = Mathf.Abs(x * along.x + y * along.y) <= half.x && Mathf.Abs(y * along.x - x * along.y) <= half.y;
                    if (!isUnder) continue;

                    Vector2Int place = middle + new Vector2Int(x, y);
                    float streak = GetRandom(place.x / 2, place.y / 24);
                    canvas.Fade(place.x, place.y, (byte)(streak * streak * mostTrace));
                }
            }
        }

        canvas.Upload();
    }

    public static Rect GetArea() { return new Rect(Vector2.zero, Size); }
    public static Rect GetTitleArea() { return new Rect(0f, Size.y - 42f, Size.x, 42f); }

    // What can still be read in an area. False when nothing can
    public bool TryFindWriting(Rect within, out Rect writing) { return canvas.TryFindVisible(70, within, out writing); }

    public void PlanTitle(string title)
    {
        lettering.Plan(font, title, TitleSize, 1f, Mathf.RoundToInt(2.2f * TitleSize));
        titleStart = new Vector2((Size.x - lettering.Width) / 2, Size.y - 30);
        titleLength = lettering.TotalLength;
    }

    // From 0 to 1
    public void WriteTitle(float share)
    {
        chalk.Clear();
        lettering.Draw(titleLength * share, (from, to) => chalk.DrawLine(titleStart + from, titleStart + to, TitleSize * 0.52f));
        Show(BoardChalk.White);
        canvas.Upload();
    }

    public int GetTitleStroke(float share) { return lettering.GetStroke(titleLength * share); }

    // Everyone who still has to pick
    public void WriteNames(ScoreData[] names)
    {
        const float most = 34f;

        nameLines.Clear();
        float spacing = Mathf.Min(most, RowsHeight / (float)Mathf.Max(1, names.Length));
        float letterSize = Mathf.Min(1.7f, spacing * 0.066f);
        for (int i = 0; i < names.Length; i++)
        {
            int bottom = Mathf.RoundToInt(RowsTop - (RowsHeight - spacing * names.Length) * 0.4f - spacing * (i + 1));
            float half = WriteText(names[i].name.ToString(), Size.x / 2, bottom, letterSize, BoardChalk.GetColor(names[i].color), 0.5f) * 0.5f + 5f;
            float middle = bottom + HandFontData.Height * letterSize * 0.5f;
            nameLines.Add(new Vector4(Size.x / 2 - half, middle - 1f, Size.x / 2 + half, middle + 2f));
        }

        canvas.Upload();
    }

    // From 0 to 1
    public void StrikeName(int place, float share)
    {
        Vector4 line = nameLines[place];
        chalk.Clear();
        chalk.DrawLine(new Vector2(line.x, line.y), Vector2.Lerp(new Vector2(line.x, line.y), new Vector2(line.z, line.w), share), 1f);
        Show(BoardChalk.White);
        canvas.Upload();
    }
    #endregion

    private void Show(Color32 color)
    {
        chalk.ForEach((pixel, cover) => canvas.Set(pixel.x, pixel.y, new Color32(color.r, color.g, color.b, (byte)(cover * 255f))));
    }

    private static float GetRandom(int x, int y) { return Mathf.Repeat(Mathf.Sin(x * 12.9898f + y * 78.233f) * 43758.5453f, 1f); }
}
