using UnityEngine;

/// <summary>
/// A picture that is drawn again whenever it changes. Pixels count from the bottom left.
/// </summary>
public class PixelCanvas
{
    public readonly int width;
    public readonly int height;

    private readonly Color32[] pixels;
    private readonly Texture2D texture;

    public PixelCanvas(Vector2Int size)
    {
        width = size.x;
        height = size.y;
        pixels = new Color32[width * height];
        texture = new Texture2D(width, height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, hideFlags = HideFlags.HideAndDontSave };
    }

    public Texture2D GetTexture() { return texture; }
    public void Remove() { Object.Destroy(texture); }

    public void Set(int x, int y, Color32 color)
    {
        if (x >= 0 && x < width && y >= 0 && y < height) pixels[y * width + x] = color;
    }

    // Never more of it than this
    public void Fade(int x, int y, byte most)
    {
        if (x < 0 || x >= width || y < 0 || y >= height) return;

        int place = y * width + x;
        if (pixels[place].a > most) pixels[place].a = most;
    }

    // Around everything within an area that covers at least that much
    public bool TryFindVisible(byte least, Rect within, out Rect area)
    {
        Vector2Int min = new(width, height);
        Vector2Int max = new(-1, -1);
        for (int i = 0; i < pixels.Length; i++)
        {
            Vector2Int place = new(i % width, i / width);
            if (pixels[i].a < least || !within.Contains((Vector2)place)) continue;

            min = Vector2Int.Min(min, place);
            max = Vector2Int.Max(max, place);
        }

        area = Rect.MinMaxRect(min.x, min.y, max.x + 1, max.y + 1);
        return max.x >= 0;
    }

    public void Clear() { System.Array.Clear(pixels, 0, pixels.Length); }

    public void Fill(int x, int y, int fillWidth, int fillHeight, Color32 color)
    {
        for (int i = 0; i < fillWidth * fillHeight; i++) Set(x + i % fillWidth, y + i / fillWidth, color);
    }

    // Brightness 1 is as it was drawn
    public void Draw(ArenaPieceData piece, int x, int y, float brightness)
    {
        for (int i = 0; i < piece.size.x * piece.size.y; i++)
        {
            byte number = piece.pixels[i];
            if (number != 0) Set(x + i % piece.size.x, y + i / piece.size.x, Shade(piece.colors[number - 1], brightness));
        }
    }

    public static Color32 Shade(Color32 color, float brightness)
    {
        return new Color32((byte)Mathf.Min(255f, color.r * brightness), (byte)Mathf.Min(255f, color.g * brightness), (byte)Mathf.Min(255f, color.b * brightness), 255);
    }

    public void Upload()
    {
        texture.SetPixels32(pixels);
        texture.Apply(false);
    }
}
