using System.Collections.Generic;
using UnityEngine;

public enum PixelTextAlignment { Left, Center, Right }

/// <summary>
/// Text in a pixel font. Its position is the top of the first line, and it always sits on whole pixels.
/// </summary>
[ExecuteAlways]
[RequireComponent(typeof(MeshFilter))]
[RequireComponent(typeof(MeshRenderer))]
public class PixelText : MonoBehaviour
{
    [SerializeField] private PixelFontData font;
    [SerializeField] [TextArea] private string text;
    [SerializeField] [Min(1)] private int size = 1; // Game pixels for each pixel of the font
    [SerializeField] private Color color = Color.white;
    [SerializeField] private PixelTextAlignment alignment;
    [SerializeField] private int order = 100; // Higher is closer to you; the front of the arena is at 40

    private Mesh mesh;

    void OnEnable() { Rebuild(); }

    void OnDisable()
    {
        if (Application.isPlaying) Destroy(mesh);
        else DestroyImmediate(mesh);
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        UnityEditor.EditorApplication.delayCall += () =>
        {
            if (this != null && isActiveAndEnabled) Rebuild();
        };
    }

    void Update()
    {
        if (Application.isPlaying || !transform.hasChanged) return;

        transform.hasChanged = false;
        Rebuild();
    }
#endif

    public void SetText(string newText)
    {
        if (newText == text) return;

        text = newText;
        Rebuild();
    }

    // Pixels, of the longest line
    public int GetWidth()
    {
        int width = 0;
        foreach (string line in text.Split('\n')) width = Mathf.Max(width, font.GetLineWidth(line) * size);
        return width;
    }

    public void SetColor(Color newColor)
    {
        if (newColor == color) return;

        color = newColor;
        Rebuild();
    }

    private void Rebuild()
    {
        if (font == null) return;
        if (mesh == null) mesh = new Mesh { hideFlags = HideFlags.HideAndDontSave };

        Vector2 snapped = Vector2Int.RoundToInt((Vector2)transform.position / PixelScale.UnitsPerPixel);
        Vector2 offset = snapped * PixelScale.UnitsPerPixel - (Vector2)transform.position;

        List<Vector3> corners = new();
        List<Vector2> places = new(); // Pixel within the font's strip
        List<Color> colors = new();
        List<int> triangles = new();

        string[] lines = (text ?? "").Split('\n');
        for (int i = 0; i < lines.Length; i++)
        {
            int left = GetLineStart(lines[i]);
            int bottom = -(i * (font.height + font.lineSpacing) + font.height) * size;

            foreach (char character in lines[i])
            {
                PixelFontData.Letter letter = font.GetLetter(character);
                AddLetter(letter, new Vector2Int(left, bottom), offset, corners, places, triangles);
                left += (letter.width + font.letterSpacing) * size;
            }
        }

        for (int i = 0; i < corners.Count; i++) colors.Add(color);

        mesh.Clear();
        mesh.SetVertices(corners);
        mesh.SetUVs(0, places);
        mesh.SetColors(colors);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();

        GetComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer textRenderer = GetComponent<MeshRenderer>();
        textRenderer.sharedMaterial = font.GetMaterial();
        textRenderer.sortingOrder = order;
    }

    private int GetLineStart(string line)
    {
        int width = font.GetLineWidth(line) * size;
        if (alignment == PixelTextAlignment.Center) return -width / 2;
        if (alignment == PixelTextAlignment.Right) return -width;
        return 0;
    }

    private void AddLetter(PixelFontData.Letter letter, Vector2Int bottomLeft, Vector2 offset, List<Vector3> corners, List<Vector2> places, List<int> triangles)
    {
        int first = corners.Count;
        for (int i = 0; i < 4; i++)
        {
            Vector2Int corner = new(i % 2 * letter.width, i / 2 * font.height);
            corners.Add(offset + (Vector2)(bottomLeft + corner * size) * PixelScale.UnitsPerPixel);
            places.Add(new Vector2(letter.start + corner.x, corner.y));
        }

        triangles.Add(first);
        triangles.Add(first + 2);
        triangles.Add(first + 1);
        triangles.Add(first + 1);
        triangles.Add(first + 2);
        triangles.Add(first + 3);
    }
}
