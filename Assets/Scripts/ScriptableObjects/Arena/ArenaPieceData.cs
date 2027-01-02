using UnityEngine;

/// <summary>
/// One building block of an arena: a wall, a bunk, a railing. Anything bigger is put together from these.
/// </summary>
[CreateAssetMenu(fileName = "ArenaPieceData", menuName = "Scriptable Objects/Arena/ArenaPieceData")]
public class ArenaPieceData : ScriptableObject
{
    public const byte Glass = 255; // The sky shows here
    public const byte Gold = 192; // The alpha of a color that shines
    public const byte FirstShade = 250; // This and the next three only darken what's behind, less and less
    private static readonly byte[] Shades = { 148, 76, 40, 18 };

    [Header("Drawing")]
    public Vector2Int size; // Pixels
    public Color32[] colors;
    [HideInInspector] public byte[] pixels; // Row by row from the bottom, frame after frame: 0 is empty, otherwise 1 + the color
    public int frames = 1;
    public float framesPerSecond;

    [Header("Stretching")]
    // Pixels at each side that stay as they are when a piece is made longer. What's between repeats
    public Vector2Int leftAndRight;
    public Vector2Int bottomAndTop;

    [Header("Place")]
    public int order; // Higher is closer to you; players are at 10
    public bool isSolid; // Part of the level, so it shows the blood in it

    [Header("Light")]
    public float lampReach = 1f; // How much of the lamps' light gets to it
    public float ambient = 1f; // How much of all other light

    [Header("Swaying")]
    public Vector2 sway; // Pixels: sideways from the top down, and up and down in the middle

    [System.NonSerialized] private Material material;
    [System.NonSerialized] private Texture2D texture;

    private static readonly int PixelsID = Shader.PropertyToID("_Pixels");
    private static readonly int SizeID = Shader.PropertyToID("_Size");
    private static readonly int BordersID = Shader.PropertyToID("_Borders");
    private static readonly int LightID = Shader.PropertyToID("_Light");
    private static readonly int MotionID = Shader.PropertyToID("_Motion");
    private static readonly int SolidID = Shader.PropertyToID("_IsSolid");
    private static readonly int GoldID = Shader.PropertyToID("_Gold");

    void OnValidate() { material = null; }

    // Unity forgets them when it compiles, but nothing else would ever remove them
    void OnDisable()
    {
        DestroyImmediate(material);
        DestroyImmediate(texture);
    }

    // Shared by every copy of the piece
    public Material GetMaterial(Shader shader)
    {
        if (material != null) return material;

        texture = new Texture2D(size.x, size.y * frames, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, hideFlags = HideFlags.HideAndDontSave };
        Color32[] texels = new Color32[pixels.Length];
        for (int i = 0; i < pixels.Length; i++)
        {
            if (pixels[i] == Glass) texels[i] = new Color32(0, 0, 0, 128);
            else if (pixels[i] >= FirstShade) texels[i] = new Color32(Shades[pixels[i] - FirstShade], 0, 0, 64);
            else if (pixels[i] != 0) texels[i] = colors[pixels[i] - 1];
        }

        texture.SetPixels32(texels);
        texture.Apply(false);

        material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        material.SetTexture(PixelsID, texture);
        material.SetVector(SizeID, new Vector4(size.x, size.y, frames, framesPerSecond));
        material.SetVector(BordersID, new Vector4(leftAndRight.x, leftAndRight.y, bottomAndTop.x, bottomAndTop.y));
        material.SetVector(LightID, new Vector4(lampReach, ambient, 0f, 0f));
        material.SetVector(MotionID, sway);
        material.SetFloat(SolidID, isSolid ? 1f : 0f);
        material.SetFloat(GoldID, CountGold());
        return material;
    }

    public int CountGold()
    {
        int count = 0;
        foreach (byte pixel in pixels)
        {
            bool isColor = pixel != 0 && pixel < FirstShade;
            if (isColor && colors[pixel - 1].a == Gold) count++;
        }

        return count;
    }
}
