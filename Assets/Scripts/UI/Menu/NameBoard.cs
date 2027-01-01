using System.Collections;
using UnityEngine;

/// <summary>
/// The board with his name, as in a mugshot. It leans against his bed, and he only holds it while you type.
/// </summary>
[RequireComponent(typeof(MeshFilter))]
[RequireComponent(typeof(MeshRenderer))]
public class NameBoard : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private HandFontData font;

    [Header("Places")]
    // Pixels from the middle of the world, where the middle of its bottom edge is
    [SerializeField] private Vector2Int floorPlace;
    [SerializeField] private Vector2Int heldPlace;

    private const string EmptyName = "NO NAME";
    private const float BlinkTime = 0.45f; // Seconds the cursor shows, then the same without it
    private const float SlideTime = 0.35f; // Seconds
    private const int SlideDistance = 64; // Pixels it comes in from the side
    private static readonly Vector2Int Size = new(42, 17); // Gets wider for a name that doesn't fit
    private const int Edge = 2; // Pixels of steel around the slate
    private const int Margin = 5; // Pixels beside the name
    private const int MostNameWidth = 50; // Pixels. Any wider and the letters get a bit narrower, as long as they can still be read
    private const int RightEnd = -109; // Pixels from the middle of the world. On the floor, a longer board grows to the left from here
    private const int NameHeight = 4; // Pixels from the bottom
    private const float LetterSize = 0.8f;
    private const float ChalkWidth = 0.5f; // Pixels to each side
    private const float WritingSpeed = 140f; // Pixels per second
    private static readonly Color32 Steel = new(82, 88, 102, 255);
    private static readonly Color32 SteelLight = new(150, 158, 174, 255);
    private static readonly Color32 SteelDark = new(42, 46, 56, 255);
    private static readonly Color32 Rust = new(143, 74, 40, 255);
    private static readonly Color32 HoveredSteel = new(246, 242, 228, 255);
    private static readonly Color32 Slate = new(35, 43, 43, 255);
    private static readonly Color32 Smudge = new(70, 78, 77, 255);
    private static readonly Color32 Faint = new(112, 116, 114, 255);
    private static readonly Vector4 Light = new(0.95f, 1.6f, 0f, 0f);
    private static readonly int LightID = Shader.PropertyToID("_Light");

    private readonly PixelMesh mesh = new();
    private readonly HandLettering lettering = new();
    private readonly BoardChalk chalk = new();
    private readonly ChalkSound sound = new();
    private string shownName = "";
    private float written; // How far the chalk has come, in pixels
    private bool isTyping;
    private bool isHovered;
    private bool isCursorShown;

    void OnEnable()
    {
        mesh.Create(GetComponent<MeshFilter>());
        MaterialPropertyBlock block = new();
        block.SetVector(LightID, Light);
        GetComponent<MeshRenderer>().SetPropertyBlock(block);
        isTyping = false;
        PlanName();
        written = lettering.TotalLength;
        Draw();
        StartCoroutine(Arrive());
    }

    void OnDisable()
    {
        sound.Stop(font);
        mesh.Remove();
    }

    void Update()
    {
        bool isShown = isTyping && Mathf.Repeat(Time.time, BlinkTime * 2f) < BlinkTime;
        bool isWriting = written < lettering.TotalLength;
        if (!isWriting) sound.Stop(font);
        if (isShown == isCursorShown && !isWriting) return;

        isCursorShown = isShown;
        if (isWriting)
        {
            written += Time.deltaTime * WritingSpeed;
            sound.Follow(font, lettering.GetStroke(written), transform.position, LetterSize, 1f);
        }

        Draw();
    }

    public void SetName(string newName)
    {
        int same = 0;
        while (same < shownName.Length && same < newName.Length && shownName[same] == newName[same]) same++;

        shownName = newName;
        PlanName();
        written = Mathf.Min(written, lettering.GetStart(same)); // Letters it already had stay
        if (isActiveAndEnabled) Draw();
    }

    private bool IsEmpty() { return shownName.Length == 0 && !isTyping; }

    private void PlanName()
    {
        const float narrowest = 0.8f;
        const float step = 0.05f;

        string text = IsEmpty() ? EmptyName : shownName;
        float width = 1f;
        lettering.Plan(font, text, LetterSize, width, 2);
        while (lettering.Width > MostNameWidth && width > narrowest)
        {
            width -= step;
            lettering.Plan(font, text, LetterSize, width, 2);
        }
    }

    public void SetHovered(bool newIsHovered)
    {
        isHovered = newIsHovered;
        if (isActiveAndEnabled) Draw();
    }

    public void SetTyping(bool newIsTyping)
    {
        isTyping = newIsTyping;
        PlanName();
        written = lettering.TotalLength;
        Draw();
    }

    public IEnumerator Arrive() { return Move(GetFloorPlace() + Vector2Int.right * SlideDistance, GetFloorPlace(), SlideTime); }
    public IEnumerator Leave() { return Move(GetFloorPlace(), GetFloorPlace() + Vector2Int.right * SlideDistance, SlideTime); }
    public IEnumerator PickUp(float time) { return Move(GetFloorPlace(), heldPlace, time); }
    public IEnumerator PutDown(float time) { return Move(heldPlace, GetFloorPlace(), time); }

    private int GetWidth() { return Mathf.Max(Size.x, lettering.Width + (Edge + Margin) * 2); }
    private Vector2Int GetFloorPlace() { return new Vector2Int(Mathf.Min(floorPlace.x, RightEnd - GetWidth() / 2), floorPlace.y); }

    private IEnumerator Move(Vector2Int from, Vector2Int to, float time)
    {
        for (float passed = 0f; passed < time; passed += Time.deltaTime)
        {
            SetPlace(Vector2.Lerp(from, to, Mathf.SmoothStep(0f, 1f, passed / time)));
            yield return null;
        }

        SetPlace(to);
    }

    private void SetPlace(Vector2 place) { transform.position = (Vector2)Vector2Int.RoundToInt(place) * PixelScale.UnitsPerPixel; }

    private void Draw()
    {
        int nameWidth = lettering.Width;
        Vector2Int size = new(GetWidth(), Size.y);
        Vector2Int corner = new(-size.x / 2, 0);

        mesh.Clear();
        DrawFrame(corner, size);
        DrawSlate(corner, size);

        Color32 color = IsEmpty() ? Faint : BoardChalk.White;
        Vector2Int start = new(-nameWidth / 2, NameHeight);
        chalk.Clear();
        lettering.Draw(written, (from, to) => chalk.DrawLine(from, to, ChalkWidth));
        chalk.ForEach((pixel, cover) => mesh.AddBlock(start + pixel, Vector2Int.one, Color32.Lerp(Slate, color, cover), 1f));
        if (isCursorShown) mesh.AddBlock(new Vector2Int(Mathf.Min(size.x / 2 - Edge - 4, start.x + nameWidth + 2), NameHeight), new Vector2Int(3, 1), color, 1f);
        mesh.Upload();
    }

    // Steel, lit from above, with a bolt in each corner
    private void DrawFrame(Vector2Int corner, Vector2Int size)
    {
        mesh.AddBlock(corner, size, isHovered ? HoveredSteel : Steel, 1f);
        mesh.AddBlock(corner + new Vector2Int(0, size.y - 1), new Vector2Int(size.x, 1), SteelLight, 1f);
        mesh.AddBlock(corner, new Vector2Int(size.x, 1), SteelDark, 1f);
        if (!isHovered) DrawRust(corner, size);

        for (int i = 0; i < 4; i++)
        {
            Vector2Int bolt = corner + new Vector2Int(i % 2 * (size.x - Edge), i / 2 * (size.y - Edge));
            mesh.AddBlock(bolt, Vector2Int.one * Edge, SteelDark, 1f);
            mesh.AddBlock(bolt + Vector2Int.up, Vector2Int.one, SteelLight, 1f);
        }
    }

    private void DrawRust(Vector2Int corner, Vector2Int size)
    {
        for (int i = 0; i < size.x * size.y; i++)
        {
            Vector2Int pixel = new(i % size.x, i / size.x);
            bool isInside = pixel.x >= Edge && pixel.y >= Edge && pixel.x < size.x - Edge && pixel.y < size.y - Edge;
            bool isRusty = Mathf.PerlinNoise(pixel.x * 0.16f + 12f, pixel.y * 0.16f + 12f) > 0.56f && BoardChalk.GetGrain(pixel) > 0.42f; // In patches
            if (!isInside && isRusty) mesh.AddBlock(corner + pixel, Vector2Int.one, Rust, 1f);
        }
    }

    // Never wiped quite clean
    private void DrawSlate(Vector2Int corner, Vector2Int size)
    {
        mesh.AddBlock(corner + Vector2Int.one * Edge, size - Vector2Int.one * Edge * 2, Slate, 1f);
        mesh.AddBlock(corner + new Vector2Int(Edge, size.y - Edge - 1), new Vector2Int(size.x - Edge * 2, 1), PixelCanvas.Shade(Slate, 0.65f), 1f);
        for (int y = Edge + 1; y < size.y - Edge - 1; y++)
        {
            for (int x = Edge; x < size.x - Edge; x++)
            {
                float wiped = Mathf.PerlinNoise(x * 0.09f + 40f, y * 0.45f + 40f);
                float amount = Mathf.Round(Mathf.Clamp01((wiped - 0.5f) * 2.2f) * 4f) / 4f;
                if (amount > 0f) mesh.AddBlock(corner + new Vector2Int(x, y), Vector2Int.one, Color32.Lerp(Slate, Smudge, amount), 1f);
            }
        }

        mesh.AddBlock(new Vector2Int(corner.x + size.x - 12, Edge - 1), new Vector2Int(4, 1), BoardChalk.White, 1f); // On the frame
        mesh.AddBlock(new Vector2Int(corner.x + size.x - 7, Edge - 1), new Vector2Int(2, 1), BoardChalk.White, 1f);
    }
}
