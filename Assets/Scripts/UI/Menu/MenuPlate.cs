using UnityEngine;

/// <summary>
/// A steel plate with a word on it and a small lamp above, which lights up while you're on it.
/// </summary>
[ExecuteAlways]
[RequireComponent(typeof(MeshFilter))]
[RequireComponent(typeof(MeshRenderer))]
public class MenuPlate : MenuOption
{
    [Header("References")]
    [SerializeField] private ArenaPieceData plate;
    [SerializeField] private ArenaPieceData lampOff;
    [SerializeField] private ArenaPieceData lampOn;
    [SerializeField] private PixelFontData font;
    [SerializeField] private ArenaLight glow; // The same lamp's light on what's around the plate

    [Header("Settings")]
    [SerializeField] private string label;
    [SerializeField] private Color32 dimColor = new(168, 158, 132, 255);
    [SerializeField] private Color32 litColor = new(226, 211, 172, 255);

    [Header("Sounds")]
    [SerializeField] private SoundID hoverSound = SoundID.Plate_Hover;
    [SerializeField] private SoundID clickSound = SoundID.Plate_Click;

    private const float SignAmbient = 2.6f; // Matches Sign_Shader
    private const float LightTime = 0.08f; // Seconds
    private const float PressTime = 0.14f;
    private const int LampGap = 1; // Pixels
    private const float LampReach = 52f;

    private readonly PixelMesh mesh = new();
    private string shownLabel;
    private float brightness; // 0 is off, 1 is on
    private float pressedUntil;
    private bool wasPressed;
    private bool isDrawn; // Its page can change it just before it shows

    public override Vector2Int GetSize() { return plate.size; }

    void OnEnable()
    {
        mesh.Create(GetComponent<MeshFilter>());
        if (string.IsNullOrEmpty(shownLabel)) shownLabel = label;
        brightness = 0f;
        if (glow != null) glow.enabled = isSelected;
        isDrawn = true;
        Rebuild();
    }

    void OnDisable()
    {
        isDrawn = false;
        isSelected = false;
        mesh.Remove();
    }

    // Another word on the same plate. The one from the Inspector comes back when this is null
    public void SetLabel(string newLabel)
    {
        shownLabel = newLabel ?? label;
        Rebuild();
    }

    protected override void ShowSelected() { glow.enabled = isSelected; }
    public override void SoundSelected() { AudioManager.Instance.PlayAt(hoverSound, GetMiddle(), 1f); }

    protected override void ShowPressed()
    {
        pressedUntil = Time.time + PressTime;
        AudioManager.Instance.PlayAt(clickSound, GetMiddle(), 1f);
    }

    void Update()
    {
        if (!Application.isPlaying) return;

        float wanted = isSelected ? 1f : 0f;
        bool isPressed = Time.time < pressedUntil;
        if (brightness == wanted && isPressed == wasPressed) return;

        brightness = Mathf.MoveTowards(brightness, wanted, Time.deltaTime / LightTime);
        wasPressed = isPressed;
        Rebuild();
    }

    private void Rebuild()
    {
        if (plate == null || font == null || !isDrawn) return;

        mesh.Clear();
        int push = wasPressed ? -1 : 0; // Pushed in, so it sits a pixel lower
        for (int y = 0; y < plate.size.y; y++)
        {
            for (int x = 0; x < plate.size.x; x++)
            {
                byte color = plate.pixels[y * plate.size.x + x];
                if (color != 0) AddPixel(x, y + push, plate.colors[color - 1], plate.ambient, GetLampLight(x, y));
            }
        }

        AddLabel(push);
        AddLamp();
        mesh.Upload();
    }

    private void AddLabel(int push)
    {
        int left = (plate.size.x - font.GetLineWidth(shownLabel)) / 2;
        int bottom = plate.size.y - 2 - font.height + push;
        Color32 color = Color32.Lerp(dimColor, litColor, brightness);

        foreach (char character in shownLabel)
        {
            PixelFontData.Letter letter = font.GetLetter(character);
            for (int y = 0; y < font.height; y++)
            {
                for (int x = 0; x < letter.width; x++)
                {
                    if (font.IsFilled(letter, x, y)) AddPixel(left + x, bottom + y, color, plate.ambient, GetLampLight(left + x, bottom + y));
                }
            }

            left += letter.width + font.letterSpacing;
        }
    }

    private void AddLamp()
    {
        ArenaPieceData lamp = brightness > 0.5f ? lampOn : lampOff;
        int left = (plate.size.x - lamp.size.x) / 2;
        for (int i = 0; i < lamp.pixels.Length; i++)
        {
            if (lamp.pixels[i] == 0) continue;
            AddPixel(left + i % lamp.size.x, plate.size.y + LampGap + i / lamp.size.x, lamp.colors[lamp.pixels[i] - 1], lamp.ambient, 0f);
        }
    }

    // In steps with a checkered edge, like all other light
    private float GetLampLight(int x, int y)
    {
        if (brightness == 0f) return 0f;

        Vector2 lamp = new(plate.size.x * 0.5f, plate.size.y + 8f);
        float left = Mathf.Clamp01(1f - (new Vector2(x, y) - lamp).magnitude / LampReach);
        float strength = Mathf.Pow(left, 1.3f) * brightness * (wasPressed ? 1.9f : 1.35f);
        return Mathf.Floor(strength * 14f + ((x + y) & 1) * 0.5f) / 14f;
    }

    // The shader has one strength for the light that gets everywhere, so darker things get a darker color and more of the lamp
    private void AddPixel(int x, int y, Color32 color, float ambient, float lampLight)
    {
        float share = ambient / SignAmbient;
        Color32 shade = Color32.Lerp(new Color32(0, 0, 0, 255), color, share);
        mesh.AddBlock(new Vector2Int(x, y), Vector2Int.one, shade, lampLight / share);
    }
}
