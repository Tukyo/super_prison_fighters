using UnityEngine;

// Whether what's on a photo is his
public enum PriceState { Owned, Affordable, Too_Expensive, Asking }

/// <summary>
/// A photo taped to the wall: him with one of the things he could wear, or anything else you can buy.
/// </summary>
[RequireComponent(typeof(MeshFilter))]
[RequireComponent(typeof(MeshRenderer))]
public class PrisonerPhoto : MenuOption
{
    [SerializeField] private PixelFontData priceFont;
    [SerializeField] private Vector2Int pictureSize = new(12, 15); // Pixels

    public static readonly Color32 Background = new(70, 78, 92, 255);

    private static readonly Vector2Int Border = new(2, 3); // More white at the bottom
    private static readonly Color32 Paper = new(158, 154, 142, 255);
    private static readonly Color32 HoveredPaper = new(246, 242, 228, 255);
    private static readonly Color32 WornPaper = new(255, 146, 56, 255);
    private static readonly Color32 Shadow = new(14, 16, 20, 255);
    private static readonly Color32 Tape = new(196, 184, 140, 255);
    private static readonly Color32 TagPaper = new(24, 23, 26, 255);
    private static readonly Color32 BuyPaper = new(38, 92, 44, 255);
    private static readonly Color32 ExpensiveInk = new(160, 34, 30, 255);
    private static readonly Vector4 Light = new(0.95f, 1.5f, 0f, 0f);
    private static readonly int LightID = Shader.PropertyToID("_Light");

    private readonly PixelMesh mesh = new();
    private Color32[] picture = System.Array.Empty<Color32>();
    private bool isWorn;
    private PriceState priceState;
    private int price;
    private bool isMore; // Not a photo, but the way to the next ones
    private int page;
    private int pages;

    // Paint the next one in here, then Show it
    public Color32[] GetPicture()
    {
        int count = pictureSize.x * pictureSize.y;
        if (picture.Length != count) picture = new Color32[count];
        return picture;
    }

    public Vector2Int GetPictureSize() { return pictureSize; }
    public override Vector2Int GetSize() { return pictureSize + Border; }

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

    public void Show(bool newIsWorn, PriceState newPriceState, int newPrice)
    {
        priceState = newPriceState;
        price = newPrice;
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
        Vector2Int size = GetSize();
        Vector2Int lift = isSelected ? Vector2Int.up : Vector2Int.zero;
        Color32 paper = isWorn ? WornPaper : isSelected ? HoveredPaper : Paper;

        mesh.Clear();
        if (isMore)
        {
            DrawMore(lift);
            return;
        }

        mesh.AddBlock(isSelected ? new Vector2Int(1, -1) : Vector2Int.zero, size, Shadow, 1f);
        mesh.AddBlock(lift, size, paper, 1f);
        for (int i = 0; i < picture.Length; i++)
        {
            Vector2Int pixel = new(1 + i % pictureSize.x, 2 + i / pictureSize.x);
            mesh.AddBlock(pixel + lift, Vector2Int.one, picture[i], 1f);
        }

        mesh.AddBlock(new Vector2Int((size.x - 4) / 2, size.y - 1) + lift, new Vector2Int(4, 1), Tape, 1f);
        if (priceState != PriceState.Owned) DrawPrice(lift);
        mesh.Upload();
    }

    // In the bottom right corner, and a bit over the edge. The question is as wide as the photo
    private void DrawPrice(Vector2Int lift)
    {
        bool isAsking = priceState == PriceState.Asking;
        string text = isAsking ? "BUY" : price.ToString();
        int photoWidth = GetSize().x;
        int width = isAsking ? photoWidth : priceFont.GetLineWidth(text) + 2;
        Vector2Int corner = new Vector2Int(isAsking ? 0 : photoWidth + 1 - width, -1) + lift;
        mesh.AddBlock(corner + Vector2Int.down, new Vector2Int(width, 1), Shadow, 1f);
        mesh.AddBlock(corner, new Vector2Int(width, priceFont.height + 2), isAsking ? BuyPaper : TagPaper, 1f);

        Color32 ink = priceState == PriceState.Too_Expensive ? ExpensiveInk : isAsking ? HoveredPaper : Paper;
        int left = corner.x + (width - priceFont.GetLineWidth(text)) / 2;
        foreach (char character in text)
        {
            PixelFontData.Letter letter = priceFont.GetLetter(character);
            for (int i = 0; i < letter.width * priceFont.height; i++)
            {
                Vector2Int pixel = new(i % letter.width, i / letter.width);
                if (priceFont.IsFilled(letter, pixel.x, pixel.y)) mesh.AddBlock(new Vector2Int(left, corner.y + 1) + pixel, Vector2Int.one, ink, 1f);
            }

            left += letter.width + priceFont.letterSpacing;
        }
    }

    // An arrow, and a dot for each page
    private void DrawMore(Vector2Int lift)
    {
        Vector2Int size = GetSize();
        Color32 ink = isSelected ? HoveredPaper : Paper;
        mesh.AddBlock(isSelected ? new Vector2Int(1, -1) : Vector2Int.zero, size, Shadow, 1f);
        mesh.AddBlock(lift, size, ink, 1f);
        mesh.AddBlock(Vector2Int.one + lift, size - Vector2Int.one * 2, Background, 1f);

        mesh.AddBlock(new Vector2Int(3, 10) + lift, new Vector2Int(5, 2), ink, 1f);
        for (int i = 0; i < 4; i++) mesh.AddBlock(new Vector2Int(8 + i, 7 + i) + lift, new Vector2Int(1, 8 - i * 2), ink, 1f);

        int left = (size.x - pages * 3 + 1) / 2;
        for (int i = 0; i < pages; i++) mesh.AddBlock(new Vector2Int(left + i * 3, 3) + lift, new Vector2Int(2, 2), i == page ? WornPaper : Shadow, 1f);
        mesh.Upload();
    }
}
