using UnityEngine;

/// <summary>
/// Paints a prisoner pixel by pixel, for every photo in Customize. Goes by the same rules as PixelBody.
/// </summary>
public class PrisonerPortrait
{
    private const int CanvasPixels = PixelBody.CanvasWidth * PixelBody.CanvasHeight;
    private const float GhostAmount = 0.28f; // Matches PixelBody
    private const float BackShade = 0.73f; // Matches PixelBody_Shader

    private readonly PlayerLookConfig config;
    private readonly PixelBodyData skin; // What everyone has under their clothes
    private readonly byte[][] layers = new byte[PixelBody.SegmentCount * PixelBody.LayerCount][];
    private readonly Color32[] palette = new Color32[256];
    private readonly Color32[] remembered = new Color32[CanvasPixels * 2];
    private PrisonerLook look;
    private bool isFront;

    public PrisonerPortrait(PlayerLookConfig newConfig, PixelBodyData newSkin)
    {
        config = newConfig;
        skin = newSkin;
        for (int i = 0; i < layers.Length; i++) layers[i] = new byte[CanvasPixels];
    }

    // From the front, with what he doesn't wear see-through. The corner is on the body's canvas
    public void Paint(PrisonerLook whole, PrisonerLook worn, ShownClothes clothes, Vector2Int corner, Vector2Int size, Color32[] picture)
    {
        Compose(worn, clothes, true);
        for (int i = 0; i < picture.Length; i++) picture[i] = GetColor(GetPlace(i, corner, size), PrisonerPhoto.Background);

        Compose(whole, ShownClothes.All, true);
        for (int i = 0; i < picture.Length; i++) picture[i] = Color32.Lerp(picture[i], GetColor(GetPlace(i, corner, size), PrisonerPhoto.Background), GhostAmount);
    }

    // Every photo is well within the canvas
    private static int GetPlace(int pixel, Vector2Int corner, Vector2Int size)
    {
        return (corner.y + pixel / size.x) * PixelBody.CanvasWidth + corner.x + pixel % size.x;
    }

    // To compare others with, from the front and from the side
    public void Remember(PrisonerLook newLook, ShownClothes clothes)
    {
        for (int view = 0; view < 2; view++)
        {
            Compose(newLook, clothes, view == 0);
            for (int i = 0; i < CanvasPixels; i++) remembered[view * CanvasPixels + i] = GetColor(i, default);
        }
    }

    // How many pixels you'd see change
    public int CountChanges(PrisonerLook newLook, ShownClothes clothes)
    {
        int changes = 0;
        for (int view = 0; view < 2; view++)
        {
            Compose(newLook, clothes, view == 0);
            for (int i = 0; i < CanvasPixels; i++)
            {
                Color32 color = GetColor(i, default);
                Color32 before = remembered[view * CanvasPixels + i];
                if (color.r != before.r || color.g != before.g || color.b != before.b || color.a != before.a) changes++;
            }
        }

        return changes;
    }

    private void Compose(PrisonerLook newLook, ShownClothes clothes, bool newIsFront)
    {
        look = newLook;
        isFront = newIsFront;
        foreach (byte[] layer in layers) System.Array.Clear(layer, 0, layer.Length);

        DrawPart(skin, false, ShownClothes.All);
        for (int i = 0; i < PrisonerLook.SlotCount; i++)
        {
            BodyPartData part = GetPart((LookSlot)i);
            if (part != null) DrawPart(part, (LookSlot)i >= LookSlot.Face_Tattoo, clothes);
        }

        TuckHair();
        MixColors();
    }

    private BodyPartData GetPart(LookSlot slot)
    {
        int number = look.parts[(int)slot];
        return config.parts.Get(slot, PrisonerLook.IsRequired(slot) ? Mathf.Max(1, number) : number);
    }

    private static int GetLayer(BodySegment segment, BodyLayer layer) { return (int)segment * PixelBody.LayerCount + PixelBody.Depths[(int)layer]; }

    // Tattoos only go on bare skin
    private void DrawPart(PixelBodyData part, bool isTattoo, ShownClothes clothes)
    {
        foreach (PixelBodyData.Piece piece in isFront ? part.frontPieces : part.pieces)
        {
            if (BodyPartData.IsOff(piece, clothes)) continue;

            byte[] layer = layers[GetLayer(piece.segment, piece.layer)];
            for (int i = 0; i < piece.pixels.Length; i++)
            {
                if (piece.pixels[i] == 0) continue;

                int place = (piece.area.y + i / piece.area.width) * PixelBody.CanvasWidth + piece.area.x + i % piece.area.width;
                bool isBareSkin = layer[place] != 0 && (PixelRamp)((layer[place] - 1) / PixelBody.ShadesPerRamp) == PixelRamp.Skin;
                if (!isTattoo || isBareSkin) layer[place] = piece.pixels[i];
            }
        }
    }

    private void TuckHair()
    {
        BodyPartData hat = GetPart(LookSlot.Hair_Accessory);
        if (hat == null) return;

        byte[] hair = layers[GetLayer(BodySegment.Head, BodyLayer.Suit)];
        for (int i = hat.hiddenHairRows.Min * PixelBody.CanvasWidth; i < hat.hiddenHairRows.Max * PixelBody.CanvasWidth; i++) hair[i] = 0;
    }

    private void MixColors()
    {
        for (int i = 0; i < config.ramps.Length; i++) SetRamp((PixelRamp)i, config.ramps[i]);
        SetLookRamp(PixelRamp.Skin, LookColor.Skin);
        SetLookRamp(PixelRamp.Hair, LookColor.Hair);
        SetLookRamp(PixelRamp.Jumpsuit, LookColor.Jumpsuit);
        SetLookRamp(PixelRamp.Undergarments, LookColor.Undergarments);
        SetLookRamp(PixelRamp.Shoes, LookColor.Shoes);
        SetLookRamp(PixelRamp.Gloves, LookColor.Gloves);
        SetLookRamp(PixelRamp.Tattoos, LookColor.Tattoos);
        for (int i = 0; i <= LookColor.Hand_Accessory - LookColor.Hair_Accessory; i++) SetLookRamp(PixelRamp.Hair_Accessory + i, LookColor.Hair_Accessory + i);
    }

    private void SetLookRamp(PixelRamp ramp, LookColor color) { SetRamp(ramp, PlayerLookConfig.CreateRamp(look.colors[(int)color])); }

    private void SetRamp(PixelRamp ramp, PixelColors colors)
    {
        int first = 1 + (int)ramp * PixelBody.ShadesPerRamp;
        palette[first] = colors.dark;
        palette[first + 1] = colors.mid;
        palette[first + 2] = colors.light;
        palette[first + 3] = colors.bright;
    }

    // Whatever is closest to you
    private Color32 GetColor(int place, Color32 background)
    {
        for (int i = 0; i < PixelBody.SegmentCount; i++)
        {
            if (isFront && i >= PrisonerView.Standing.Length) break;

            BodySegment segment = isFront ? PrisonerView.Standing[i] : (BodySegment)i;
            for (int depth = 0; depth <= PixelBody.SkinDepth; depth++)
            {
                byte shade = layers[(int)segment * PixelBody.LayerCount + depth][place];
                if (shade == 0) continue;

                Color32 color = palette[shade];
                return segment >= BodySegment.Thigh_Back ? Color32.Lerp(new Color32(0, 0, 0, 255), color, BackShade) : color;
            }
        }

        return background;
    }
}
