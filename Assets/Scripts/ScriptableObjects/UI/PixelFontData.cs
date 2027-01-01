using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A font drawn in pixels. Its letters sit side by side in one strip, in the order of the characters.
/// </summary>
[CreateAssetMenu(fileName = "PixelFontData", menuName = "Scriptable Objects/UI/PixelFontData")]
public class PixelFontData : ScriptableObject
{
    public struct Letter
    {
        public int start; // Pixels from the left of the strip
        public int width;
    }

    public Shader shader;

    [Header("Drawing")]
    [HideInInspector] public string characters;
    [HideInInspector] public int[] widths; // Pixels, one for each character
    [HideInInspector] public byte[] pixels; // The strip, row by row from the bottom: 1 is filled
    public int height = 13; // Pixels, from the top of the capitals to the lowest tail

    [Header("Spacing")]
    public int letterSpacing = 1; // Pixels
    public int lineSpacing = 4;

    private const char Unknown = '?'; // Shown for a character the font doesn't have

    private Dictionary<char, Letter> lookup;
    [System.NonSerialized] private Material material;
    [System.NonSerialized] private Texture2D texture;

    private static readonly int PixelsID = Shader.PropertyToID("_Pixels");

    void OnEnable() { lookup = null; }

    void OnValidate()
    {
        lookup = null;
        material = null;
    }

    // Unity forgets them when it compiles, but nothing else would ever remove them
    void OnDisable()
    {
        DestroyImmediate(material);
        DestroyImmediate(texture);
    }

    public Letter GetLetter(char character)
    {
        if (lookup == null) BuildLookup();
        if (lookup.TryGetValue(character, out Letter letter)) return letter;

        return lookup[Unknown];
    }

    // Counted from the letter's bottom left
    public bool IsFilled(Letter letter, int x, int y) { return pixels[y * (pixels.Length / height) + letter.start + x] != 0; }

    public int GetLineWidth(string line)
    {
        int width = 0;
        foreach (char character in line) width += GetLetter(character).width + letterSpacing;
        return Mathf.Max(0, width - letterSpacing);
    }

    // Shared by every text in this font
    public Material GetMaterial()
    {
        if (material != null) return material;

        texture = new Texture2D(pixels.Length / height, height, TextureFormat.R8, false, true) { filterMode = FilterMode.Point, hideFlags = HideFlags.HideAndDontSave };
        byte[] texels = new byte[pixels.Length];
        for (int i = 0; i < pixels.Length; i++) texels[i] = pixels[i] != 0 ? byte.MaxValue : (byte)0;

        texture.SetPixelData(texels, 0);
        texture.Apply(false);

        material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        material.SetTexture(PixelsID, texture);
        return material;
    }

    private void BuildLookup()
    {
        lookup = new Dictionary<char, Letter>();

        int start = 0;
        for (int i = 0; i < characters.Length; i++)
        {
            lookup.Add(characters[i], new Letter { start = start, width = widths[i] });
            start += widths[i];
        }
    }
}
