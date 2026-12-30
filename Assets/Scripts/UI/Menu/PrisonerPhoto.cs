using UnityEngine;

/// <summary>
/// A photo taped to the wall: him with one of the things he could wear.
/// </summary>
[RequireComponent(typeof(MeshFilter))]
[RequireComponent(typeof(MeshRenderer))]
public class PrisonerPhoto : MenuOption
{
    public static readonly Vector2Int PictureSize = new(12, 15); // Pixels
    public static readonly Color32 Background = new(70, 78, 92, 255);

    private static readonly Vector2Int Size = new(14, 18); // More white at the bottom
    private static readonly Color32 Paper = new(158, 154, 142, 255);
    private static readonly Color32 HoveredPaper = new(246, 242, 228, 255);
    private static readonly Color32 WornPaper = new(255, 146, 56, 255);
    private static readonly Color32 Shadow = new(14, 16, 20, 255);
    private static readonly Color32 Tape = new(196, 184, 140, 255);
    private static readonly Vector4 Light = new(0.95f, 1.5f, 0f, 0f);
    private static readonly int LightID = Shader.PropertyToID("_Light");

    private readonly PixelMesh mesh = new();
    private readonly Color32[] picture = new Color32[PictureSize.x * PictureSize.y];
    private bool isWorn;
    private bool isMore; // Not a photo, but the way to the next ones
    private int page;
    private int pages;

    // Paint the next one in here, then Show it
    public Color32[] GetPicture() { return picture; }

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

    public void Show(bool newIsWorn)
    {
        isWorn = newIsWorn;
        isMore = false;
        Appear();
    }

    public void ShowMore(int newPage, int newPages)
    {
        isWorn = false;
        isMore = true;
        page = newPage;
        pages = newPages;
        Appear();
    }

    private void Appear()
    {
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

    // The one you're on comes off the wall a little
    private void Draw()
    {
        Vector2Int lift = isSelected ? Vector2Int.up : Vector2Int.zero;
        Color32 paper = isWorn ? WornPaper : isSelected ? HoveredPaper : Paper;

        mesh.Clear();
        if (isMore)
        {
            DrawMore(lift);
            return;
        }

        mesh.AddBlock(isSelected ? new Vector2Int(1, -1) : Vector2Int.zero, Size, Shadow, 1f);
        mesh.AddBlock(lift, Size, paper, 1f);
        for (int i = 0; i < picture.Length; i++)
        {
            Vector2Int pixel = new(1 + i % PictureSize.x, 2 + i / PictureSize.x);
            mesh.AddBlock(pixel + lift, Vector2Int.one, picture[i], 1f);
        }

        mesh.AddBlock(new Vector2Int(5, Size.y - 1) + lift, new Vector2Int(4, 1), Tape, 1f);
        mesh.Upload();
    }

    // An arrow, and a dot for each page
    private void DrawMore(Vector2Int lift)
    {
        Color32 ink = isSelected ? HoveredPaper : Paper;
        mesh.AddBlock(isSelected ? new Vector2Int(1, -1) : Vector2Int.zero, Size, Shadow, 1f);
        mesh.AddBlock(lift, Size, ink, 1f);
        mesh.AddBlock(Vector2Int.one + lift, Size - Vector2Int.one * 2, Background, 1f);

        mesh.AddBlock(new Vector2Int(3, 10) + lift, new Vector2Int(5, 2), ink, 1f);
        for (int i = 0; i < 4; i++) mesh.AddBlock(new Vector2Int(8 + i, 7 + i) + lift, new Vector2Int(1, 8 - i * 2), ink, 1f);

        int left = (Size.x - pages * 3 + 1) / 2;
        for (int i = 0; i < pages; i++) mesh.AddBlock(new Vector2Int(left + i * 3, 3) + lift, new Vector2Int(2, 2), i == page ? WornPaper : Shadow, 1f);
        mesh.Upload();
    }
}
