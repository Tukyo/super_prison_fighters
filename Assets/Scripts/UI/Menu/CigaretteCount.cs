using UnityEngine;

/// <summary>
/// How many cigarettes you have: a lit one, and the number in chalk next to it. Its position is the bottom of the number.
/// </summary>
[RequireComponent(typeof(MeshFilter))]
[RequireComponent(typeof(MeshRenderer))]
public class CigaretteCount : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private HandWriting number;

    [Header("Settings")]
    [SerializeField] private bool isRightAligned; // Ends at its position instead of starting there

    private const int Width = 2; // Pixels
    private const int Gap = 2; // Between the cigarette and the number
    private const int SmokeHeight = 4;
    private const int Thousand = 1000;
    private const int Million = 1000000;
    private static readonly Color32 Smoke = new(78, 78, 84, 255);
    private static readonly Vector4 Light = new(0.95f, 1.5f, 0f, 0f); // The same as the photos
    private static readonly int LightID = Shader.PropertyToID("_Light");

    // From the filter up, its left and its right side
    private static readonly Color32[] Drawing =
    {
        new(128, 86, 44, 255), new(86, 52, 24, 255),
        new(128, 86, 44, 255), new(86, 52, 24, 255),
        new(160, 120, 36, 255), new(104, 72, 24, 255),
        new(158, 154, 142, 255), new(122, 117, 106, 255),
        new(158, 154, 142, 255), new(122, 117, 106, 255),
        new(158, 154, 142, 255), new(122, 117, 106, 255),
        new(158, 154, 142, 255), new(122, 117, 106, 255),
        new(190, 72, 16, 255), new(126, 30, 14, 255),
        new(110, 108, 114, 255), new(50, 49, 56, 255)
    };

    private readonly PixelMesh mesh = new();
    private int left; // Of the cigarette, in pixels from its position

    void OnEnable()
    {
        mesh.Create(GetComponent<MeshFilter>());
        MaterialPropertyBlock block = new();
        block.SetVector(LightID, Light);
        GetComponent<MeshRenderer>().SetPropertyBlock(block);
        CigaretteManager.OnChanged += Refresh;
        Refresh();
    }

    void OnDisable()
    {
        CigaretteManager.OnChanged -= Refresh;
        mesh.Remove();
    }

    private void Refresh()
    {
        // The chalk zero has a line through it, for join codes, and looks like an 8 here
        number.SetText(Shorten(CigaretteManager.Instance.GetOwned()).Replace('0', 'O'));
        left = isRightAligned ? -number.GetTextWidth() - Gap - Width : 0;
        number.transform.localPosition = new Vector3((left + Width + Gap) * PixelScale.UnitsPerPixel, 0f);
    }

    // At most four characters, or it runs into the photos: 5.8K, 58K, 1.2M. Cut off and not rounded, so it never shows more than you have
    private static string Shorten(int amount)
    {
        if (amount < Thousand) return amount.ToString();

        int unit = amount < Million ? Thousand : Million;
        int whole = amount / unit;
        int tenths = amount / (unit / 10) % 10;
        string letter = unit == Thousand ? "K" : "M";
        return whole < 10 && tenths > 0 ? whole + "." + tenths + letter : whole + letter;
    }

    // It hangs a pixel lower than the number
    void Update()
    {
        mesh.Clear();
        for (int i = 0; i < Drawing.Length; i++) mesh.AddBlock(new Vector2Int(left + i % Width, i / Width - 1), Vector2Int.one, Drawing[i], 1f);

        int top = Drawing.Length / Width - 1;
        for (int y = 0; y < SmokeHeight; y++)
        {
            if (Mathf.Repeat(y - Time.time * 4f, SmokeHeight) < 1.5f) continue; // Broken up, and rising

            int aside = Mathf.Sin(y * 1.3f - Time.time * 2f) > 0f ? 1 : 0;
            mesh.AddBlock(new Vector2Int(left + aside, top + y), Vector2Int.one, Smoke, 1f);
        }

        mesh.Upload();
    }
}
