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
    [SerializeField] private PixelFontData font;

    [Header("Places")]
    // Pixels from the middle of the world, where the middle of its bottom edge is
    [SerializeField] private Vector2Int floorPlace;
    [SerializeField] private Vector2Int heldPlace;

    private const string EmptyName = "NO NAME";
    private const float BlinkTime = 0.45f; // Seconds the cursor shows, then the same without it
    private const float SlideTime = 0.35f; // Seconds
    private const int SlideDistance = 64; // Pixels it comes in from the side
    private static readonly Vector2Int Size = new(34, 11); // Gets wider for a name that doesn't fit
    private const int Margin = 3; // Pixels beside the name
    private static readonly Color32 Frame = new(120, 96, 66, 255);
    private static readonly Color32 FrameLight = new(164, 134, 94, 255);
    private static readonly Color32 HoveredFrame = new(246, 242, 228, 255);
    private static readonly Color32 Board = new(26, 28, 32, 255);
    private static readonly Color32 Letters = new(238, 234, 220, 255);
    private static readonly Color32 Faint = new(112, 112, 108, 255);
    private static readonly Vector4 Light = new(0.95f, 1.6f, 0f, 0f);
    private static readonly int LightID = Shader.PropertyToID("_Light");

    private readonly PixelMesh mesh = new();
    private string shownName = "";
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
        Draw();
        StartCoroutine(Arrive());
    }

    void OnDisable() { mesh.Remove(); }

    void Update()
    {
        bool isShown = isTyping && Mathf.Repeat(Time.time, BlinkTime * 2f) < BlinkTime;
        if (isShown == isCursorShown) return;

        isCursorShown = isShown;
        Draw();
    }

    public void SetName(string newName)
    {
        shownName = newName;
        if (isActiveAndEnabled) Draw();
    }

    public void SetHovered(bool newIsHovered)
    {
        isHovered = newIsHovered;
        if (isActiveAndEnabled) Draw();
    }

    public void SetTyping(bool newIsTyping)
    {
        isTyping = newIsTyping;
        Draw();
    }

    public IEnumerator Arrive() { return Move(floorPlace + Vector2Int.right * SlideDistance, floorPlace, SlideTime); }
    public IEnumerator Leave() { return Move(floorPlace, floorPlace + Vector2Int.right * SlideDistance, SlideTime); }
    public IEnumerator PickUp(float time) { return Move(floorPlace, heldPlace, time); }
    public IEnumerator PutDown(float time) { return Move(heldPlace, floorPlace, time); }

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
        bool isEmpty = shownName.Length == 0 && !isTyping;
        string text = isEmpty ? EmptyName : shownName;
        int textWidth = font.GetLineWidth(text);
        Vector2Int size = new(Mathf.Max(Size.x, textWidth + Margin * 2), Size.y);
        Vector2Int corner = new(-size.x / 2, 0);

        mesh.Clear();
        mesh.AddBlock(corner, size, isHovered ? HoveredFrame : Frame, 1f);
        mesh.AddBlock(corner + new Vector2Int(0, size.y - 1), new Vector2Int(size.x, 1), FrameLight, 1f);
        mesh.AddBlock(corner + Vector2Int.one, size - Vector2Int.one * 2, Board, 1f);
        Write(text, -textWidth / 2, Margin, isEmpty ? Faint : Letters);
        if (isCursorShown) mesh.AddBlock(new Vector2Int(Mathf.Min(size.x / 2 - 4, (textWidth + 1) / 2 + 1), Margin), new Vector2Int(3, 1), Letters, 1f);
        mesh.Upload();
    }

    private void Write(string text, int left, int bottom, Color32 color)
    {
        foreach (char character in text)
        {
            PixelFontData.Letter letter = font.GetLetter(character);
            for (int y = 0; y < font.height; y++)
            {
                for (int x = 0; x < letter.width; x++)
                {
                    if (font.IsFilled(letter, x, y)) mesh.AddBlock(new Vector2Int(left + x, bottom + y), Vector2Int.one, color, 1f);
                }
            }

            left += letter.width + font.letterSpacing;
        }
    }
}
