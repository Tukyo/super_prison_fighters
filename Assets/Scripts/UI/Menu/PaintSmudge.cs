using UnityEngine;

/// <summary>
/// A bit of paint on the wall, to pick a color with.
/// </summary>
[RequireComponent(typeof(MeshFilter))]
[RequireComponent(typeof(MeshRenderer))]
public class PaintSmudge : MenuOption
{
    private static readonly Vector2Int Size = new(3, 4); // Pixels
    private static readonly Color32 Mark = new(236, 236, 230, 255);
    private static readonly Vector4 Light = new(0.95f, 1.6f, 0f, 0f);
    private static readonly int LightID = Shader.PropertyToID("_Light");

    private readonly PixelMesh mesh = new();
    private Color32 color;
    private bool isWorn;

    public Color32 GetColor() { return color; }
    public override Vector2Int GetSize() { return Size; }

    void OnEnable()
    {
        mesh.Create(GetComponent<MeshFilter>());
        MaterialPropertyBlock block = new();
        block.SetVector(LightID, Light);
        GetComponent<MeshRenderer>().SetPropertyBlock(block);
        Draw();
    }

    void OnDisable()
    {
        isSelected = false;
        mesh.Remove();
    }

    // The mouse can't miss the gaps between them
    public override bool Contains(Vector2 point)
    {
        Vector2 pixel = (point - (Vector2)transform.position) / PixelScale.UnitsPerPixel;
        return pixel.x >= -0.5f && pixel.x < Size.x + 0.5f && pixel.y >= -3f && pixel.y < Size.y + 1f;
    }

    public void Show(Color32 newColor, bool newIsWorn)
    {
        color = newColor;
        isWorn = newIsWorn;
        SetEnabled(true);
        if (isActiveAndEnabled) Draw();
        else gameObject.SetActive(true);
    }

    public void Hide()
    {
        SetEnabled(false);
        gameObject.SetActive(false);
    }

    protected override void ShowSelected()
    {
        if (isActiveAndEnabled) Draw();
    }

    protected override void ShowPressed() { }

    // The one you're on is a bigger blob, and the one he has is marked
    private void Draw()
    {
        Color32 dark = Color32.Lerp(new Color32(0, 0, 0, 255), color, 0.7f);
        mesh.Clear();
        if (isSelected)
        {
            mesh.AddBlock(new Vector2Int(-1, 0), new Vector2Int(5, 4), color, 1f);
            mesh.AddBlock(new Vector2Int(0, 4), new Vector2Int(3, 1), color, 1f);
        }

        mesh.AddBlock(Vector2Int.zero, Size, color, 1f);
        mesh.AddBlock(new Vector2Int(0, 0), new Vector2Int(2, 1), dark, 1f);
        mesh.AddBlock(new Vector2Int(1, -1), Vector2Int.one, dark, 1f); // It ran a bit
        if (isWorn) mesh.AddBlock(new Vector2Int(0, -3), new Vector2Int(3, 1), Mark, 1f);
        mesh.Upload();
    }
}
