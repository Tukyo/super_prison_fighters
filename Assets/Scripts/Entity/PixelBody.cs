using Unity.Collections;
using UnityEngine;

/// <summary>
/// Puts a body together from its parts and draws it. The shader reads one canvas per segment, so a segment can turn without redrawing.
/// </summary>
[RequireComponent(typeof(MeshRenderer))]
public class PixelBody : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PixelBodyData[] parts; // Later parts cover earlier ones

    // These match PixelBody_Shader
    private const int CanvasWidth = 34;
    private const int CanvasHeight = 50;
    private const int SegmentCount = 16;
    private const int ShadesPerRamp = 4;
    private const int PaletteSize = 64;

    private MeshRenderer meshRenderer;
    private Material material;
    private Texture2DArray canvases;
    private Texture2D palette; // Not a color array, because the SRP Batcher would share one between every player

    private static readonly int CanvasesID = Shader.PropertyToID("_Canvases");
    private static readonly int PaletteID = Shader.PropertyToID("_Palette");
    private static readonly int FacingID = Shader.PropertyToID("_Facing");
    private static readonly int AimAngleID = Shader.PropertyToID("_AimAngle");
    private static readonly int ShoulderHeightID = Shader.PropertyToID("_ShoulderHeight");

    public void Initialize(PlayerLookConfig look, PixelColors jumpsuit)
    {
        meshRenderer = GetComponent<MeshRenderer>();
        material = meshRenderer.material;
        canvases = new Texture2DArray(CanvasWidth, CanvasHeight, SegmentCount, TextureFormat.R8, false, true)
        {
            filterMode = FilterMode.Point
        };

        for (int i = 0; i < SegmentCount; i++)
        {
            NativeArray<byte> canvas = canvases.GetPixelData<byte>(0, i);
            for (int j = 0; j < canvas.Length; j++) canvas[j] = 0;
        }

        foreach (PixelBodyData part in parts) DrawPart(part);
        canvases.Apply(false);

        palette = new Texture2D(PaletteSize, 1, TextureFormat.RGBA32, false);
        for (int i = 0; i < look.ramps.Length; i++) SetRamp((PixelRamp)i, look.ramps[i]);
        SetRamp(PixelRamp.Jumpsuit, jumpsuit);
        palette.Apply(false);

        material.SetTexture(CanvasesID, canvases);
        material.SetTexture(PaletteID, palette);
        material.SetFloat(ShoulderHeightID, look.shoulderHeight);
    }

    void OnDestroy()
    {
        Destroy(material);
        Destroy(canvases);
        Destroy(palette);
    }

    public void SetWeapon(PixelBodyData weapon)
    {
        NativeArray<byte> canvas = canvases.GetPixelData<byte>(0, (int)BodySegment.Weapon);
        for (int i = 0; i < canvas.Length; i++) canvas[i] = 0;

        DrawPart(weapon);
        canvases.Apply(false);
    }

    public void SetAim(Vector2 aim)
    {
        material.SetFloat(FacingID, aim.x < 0f ? -1f : 1f);
        material.SetFloat(AimAngleID, Mathf.Atan2(aim.y, Mathf.Abs(aim.x)));
    }

    public void SetVisible(bool isVisible) { meshRenderer.enabled = isVisible; }

    private void DrawPart(PixelBodyData part)
    {
        foreach (PixelBodyData.Piece piece in part.pieces)
        {
            NativeArray<byte> canvas = canvases.GetPixelData<byte>(0, (int)piece.segment);
            RectInt area = piece.area;

            for (int i = 0; i < piece.pixels.Length; i++)
            {
                if (piece.pixels[i] == 0) continue;

                int x = area.x + i % area.width;
                int y = area.y + i / area.width;
                canvas[y * CanvasWidth + x] = piece.pixels[i];
            }
        }
    }

    private void SetRamp(PixelRamp ramp, PixelColors colors)
    {
        int first = 1 + (int)ramp * ShadesPerRamp;

        palette.SetPixel(first, 0, colors.dark);
        palette.SetPixel(first + 1, 0, colors.mid);
        palette.SetPixel(first + 2, 0, colors.light);
        palette.SetPixel(first + 3, 0, colors.bright);
    }
}
