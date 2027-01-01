using UnityEngine;

/// <summary>
/// A big photo on the wall that leads to one part of Customize, with a word under it. Darker while there's nothing behind it yet.
/// </summary>
[RequireComponent(typeof(MeshFilter))]
[RequireComponent(typeof(MeshRenderer))]
public class CustomizeCard : MenuOption
{
    [Header("References")]
    [SerializeField] private HandWriting word;
    [SerializeField] private ArenaPieceData drawing; // None for a picture that is painted while playing

    public static readonly Vector2Int PictureSize = new(23, 32); // Pixels

    private const float ClosedBrightness = 0.35f;
    private const float ClosedStrength = 0.45f; // Of the chalk
    private const float OpenStrength = 0.95f;
    private static readonly Vector2Int Size = new(27, 40); // More white at the bottom
    private static readonly Color32 Paper = new(150, 143, 129, 255);
    private static readonly Color32 HoveredPaper = new(246, 242, 228, 255);
    private static readonly Color32 Shadow = new(10, 11, 15, 255);
    private static readonly Color32 Tape = new(150, 140, 106, 255);
    private static readonly Vector4 Light = new(0.95f, 1.5f, 0f, 0f); // The same as the small photos
    private static readonly int LightID = Shader.PropertyToID("_Light");

    private readonly PixelMesh mesh = new();
    private readonly Color32[] picture = new Color32[PictureSize.x * PictureSize.y];

    // Paint in here before it shows
    public Color32[] GetPicture() { return picture; }

    public override Vector2Int GetSize() { return Size; }

    void OnEnable()
    {
        mesh.Create(GetComponent<MeshFilter>());
        MaterialPropertyBlock block = new();
        block.SetVector(LightID, Light);
        GetComponent<MeshRenderer>().SetPropertyBlock(block);
        if (drawing != null) CopyDrawing();
        word.SetStrength(IsEnabled() ? OpenStrength : ClosedStrength);
        Draw();
    }

    void OnDisable()
    {
        isSelected = false;
        mesh.Remove();
    }

    private void CopyDrawing()
    {
        for (int i = 0; i < picture.Length; i++) picture[i] = drawing.pixels[i] == 0 ? PrisonerPhoto.Background : drawing.colors[drawing.pixels[i] - 1];
    }

    protected override void ShowSelected()
    {
        if (!isActiveAndEnabled) return;

        word.SetSelected(isSelected);
        Draw();
    }

    protected override void ShowPressed() { }

    // The one you're on comes off the wall
    private void Draw()
    {
        Vector2Int lift = isSelected ? new Vector2Int(0, 2) : Vector2Int.zero;
        float brightness = IsEnabled() ? 1f : ClosedBrightness;

        mesh.Clear();
        mesh.AddBlock(isSelected ? new Vector2Int(2, -1) : new Vector2Int(1, -1), Size, Shadow, 1f);
        mesh.AddBlock(lift, Size, PixelCanvas.Shade(isSelected ? HoveredPaper : Paper, brightness), 1f);
        for (int i = 0; i < picture.Length; i++)
        {
            Vector2Int pixel = new(2 + i % PictureSize.x, 6 + i / PictureSize.x);
            mesh.AddBlock(pixel + lift, Vector2Int.one, PixelCanvas.Shade(picture[i], brightness), 1f);
        }

        mesh.AddBlock(new Vector2Int(10, Size.y - 1) + lift, new Vector2Int(7, 2), PixelCanvas.Shade(Tape, brightness), 1f);
        mesh.Upload();
    }
}
