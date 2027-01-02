using System.Collections.Generic;
using Unity.Mathematics;
using Unity.Netcode;
using UnityEngine;

// How a body is bent at one moment, so the server can look back at an earlier one
public class PixelPose
{
    public readonly Vector4[] segments = new Vector4[PixelBody.SegmentCount]; // Cosine and sine of the turn, then an offset
    public float facing = 1f;
    public bool isHeadInFront;

    public void CopyFrom(PixelPose other)
    {
        other.segments.CopyTo(segments, 0);
        facing = other.facing;
        isHeadInFront = other.isHeadInFront;
    }

    // Degrees a segment is turned from how it was drawn
    public float GetAngle(BodySegment segment)
    {
        Vector4 turn = segments[(int)segment];
        return Mathf.Atan2(turn.y, turn.x) * Mathf.Rad2Deg;
    }

    /// <summary>
    /// Takes a segment as another pose has it, turns it around a point and moves that point somewhere else. Points are in units, the way
    /// they look in the world.
    /// </summary>
    public void MoveSegment(PixelPose from, BodySegment segment, Vector2 point, Vector2 newPoint, float degrees)
    {
        Vector4 turn = from.segments[(int)segment];
        Vector2 a = new Vector2(point.x * from.facing, point.y) / PixelScale.UnitsPerPixel;
        Vector2 b = new Vector2(newPoint.x * from.facing, newPoint.y) / PixelScale.UnitsPerPixel;
        float angle = Mathf.Atan2(turn.y, turn.x) + degrees * from.facing * Mathf.Deg2Rad;
        float cos = Mathf.Cos(angle);
        float sin = Mathf.Sin(angle);

        // Where the point sits in the drawing stays the same
        float drawnX = turn.x * a.x + turn.y * a.y + turn.z;
        float drawnY = turn.x * a.y - turn.y * a.x + turn.w;
        segments[(int)segment] = new Vector4(cos, sin, drawnX - (cos * b.x + sin * b.y), drawnY - (cos * b.y - sin * b.x));
    }
}

// What one hit opened, by the deepest thing it got to at each pixel, and everything it tore off
public class TornPixels
{
    public int flesh;
    public int organs;
    public int heart;
    public readonly List<MatterPixel> pixels = new(); // Colored by the body's own shades
}

// Where two segments grow into each other, on the canvas
public readonly struct BodyJoint
{
    public readonly BodySegment first;
    public readonly BodySegment second;
    private readonly Vector2 middle;
    private readonly float reach;

    public BodyJoint(BodySegment newFirst, BodySegment newSecond, float x, float y, float newReach)
    {
        first = newFirst;
        second = newSecond;
        middle = new Vector2(x, y);
        reach = newReach;
    }

    public bool IsNear(int x, int y) { return (new Vector2(x + 0.5f, y + 0.5f) - middle).sqrMagnitude <= reach * reach; }

    public bool TryGetOther(BodySegment segment, out BodySegment other)
    {
        other = segment == first ? second : first;
        return segment == first || segment == second;
    }
}

/// <summary>
/// Puts a body together from its parts and draws it. The shader reads one canvas per segment, so a segment can turn without redrawing.
/// </summary>
[RequireComponent(typeof(MeshRenderer))]
[DefaultExecutionOrder(1000)] // After everything that changes it
public class PixelBody : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PixelBodyData[] parts; // What everyone has: skin, muscle and bone
    [SerializeField] private MeshRenderer closeRenderer; // Draws some segments again in front of something else. Null for fighters

    [Header("Settings")]
    [SerializeField] private bool isFrontView;

    // These match PixelBody_Shader
    public const int CanvasWidth = 34;
    public const int CanvasHeight = 58;
    public const int SegmentCount = 16;
    public const int ShadesPerRamp = 4;
    private const int PaletteSize = 256;
    private const int FirstScabShade = 121; // Crust first, then needles
    public const int FirstItemShade = 129; // The colors of what he holds, after everything of his own
    private const int CanvasPixels = CanvasWidth * CanvasHeight;
    public static readonly Vector2 CanvasCenter = new(13f, 25.5f); // The body's centre on the canvas

    public const int TotalPixels = SegmentCount * CanvasPixels;

    // From the outside in: accessories, suit, undergarments, skin, muscle, bone
    public const int LayerCount = 6;
    public const int SkinDepth = 3;
    private const int SuitDepth = 1;
    public static readonly int[] Depths = { 3, 4, 5, 0, 1, 2 }; // By BodyLayer
    private const float ClothTear = 0.3f; // Pixels that clothes tear beyond the wound
    private const int HairAccessoryGroup = -1; // Fly off in one piece
    private const int FaceAccessoryGroup = -2;

    private static readonly BodyJoint[] Joints =
    {
        new(BodySegment.Torso, BodySegment.Neck, 12.8f, 37.8f, 3f),
        new(BodySegment.Neck, BodySegment.Head, 13.2f, 40f, 3f),
        new(BodySegment.Torso, BodySegment.Upper_Arm_Front, 12.4f, 35.4f, 3.2f),
        new(BodySegment.Upper_Arm_Front, BodySegment.Forearm_Front, 16.2f, 30.2f, 3.4f),
        new(BodySegment.Forearm_Front, BodySegment.Hand_Front, 22.9f, 33f, 3f),
        new(BodySegment.Torso, BodySegment.Upper_Arm_Back, 14.8f, 35.6f, 3.2f),
        new(BodySegment.Upper_Arm_Back, BodySegment.Forearm_Back, 19.4f, 32.3f, 3.2f),
        new(BodySegment.Forearm_Back, BodySegment.Hand_Back, 23.4f, 33.6f, 3f),
        new(BodySegment.Torso, BodySegment.Thigh_Front, 13.9f, 23.5f, 3.6f),
        new(BodySegment.Thigh_Front, BodySegment.Shin_Front, 16.6f, 15.2f, 3.6f),
        new(BodySegment.Shin_Front, BodySegment.Foot_Front, 15.6f, 6.2f, 3.2f),
        new(BodySegment.Torso, BodySegment.Thigh_Back, 11.8f, 23.5f, 3.6f),
        new(BodySegment.Thigh_Back, BodySegment.Shin_Back, 10.4f, 14.8f, 3.4f),
        new(BodySegment.Shin_Back, BodySegment.Foot_Back, 7.6f, 6.2f, 3.2f)
    };

    public static readonly List<PixelBody> All = new();

    private MeshRenderer meshRenderer;
    private Material material;
    private Texture2DArray canvases;
    // Every canvas, one after the other
    private readonly byte[][] layers = new byte[LayerCount][];
    private readonly byte[] gone = new byte[TotalPixels]; // Layers each pixel lost
    private readonly byte[] shown = new byte[TotalPixels]; // The shade on top; the texture is a copy
    private readonly bool[] isBody = new bool[TotalPixels]; // Has skin, muscle or bone left. Only these stop a bullet
    private readonly byte[] scabs = new byte[TotalPixels]; // Hardened blood on top: 0 for none, 1 to 4 for crust, 5 to 8 for a needle
    private readonly List<int> reached = new();
    private readonly List<int> grown = new();
    private static readonly Vector2Int[] Sides = { Vector2Int.left, Vector2Int.right, Vector2Int.up, Vector2Int.down };
    private readonly HashSet<int> holding = new();
    private readonly byte[] tuckedHair = new byte[TotalPixels]; // Inside his hat
    private readonly MaterialID[] accessoryMaterials = new MaterialID[SegmentCount];
    private readonly RectInt[] segmentAreas = new RectInt[SegmentCount];
    private bool areAreasOld = true;
    private readonly Vector4[] boundsPose = new Vector4[SegmentCount]; // What the bounds below were worked out for
    private Rect posedBounds;
    private bool hasMetalBones;
    private PixelColors metalBones;
    private bool isStripped; // Only bones
    private bool hasClaws;
    private readonly Vector2Int[] clawTips = new Vector2Int[6]; // Three of the front hand, then the back one
    private readonly HashSet<int> claws = new(); // Only for show, because every machine shows them at its own moment. Nothing hits or stains them
    private bool isTaken; // By a ray, or on another piece. Not even metal stays then
    private readonly Color32[] paletteColors = new Color32[PaletteSize];
    private PlayerLookConfig config;
    private ShownClothes clothes;
    private Texture2DArray ghostCanvases; // Only once something was taken off in the menu
    private PrisonerLook look;
    private bool hasLook;
    private int emberNumber = -1; // The pixel of the head that glows
    private bool isHeadgearOff;
    private readonly List<int> bodyPixels = new(); // The numbers of those that have something on them, without the weapon
    private MaterialPropertyBlock properties;
    private static readonly int[][] knownNeighbors = new int[TotalPixels][];
    private const float MostReach = 62f; // Pixels. Nothing on a body is farther from its middle
    private const float FarAway = CanvasWidth + CanvasHeight; // Pixels. More than that, however he's bent
    private bool hasWeaponShape;
    private bool isCanvasOld; // Not on the graphics card yet
    private bool areStainsOld;
    private readonly float[] order = new float[SegmentCount]; // Closest to you first, -1 for none
    private readonly float[] closeOrder = new float[SegmentCount];
    private readonly PixelPose pose = new();
    private readonly byte[] damage = new byte[TotalPixels];
    private readonly int[] wholeSizes = new int[SegmentCount]; // Pixels each segment starts with
    private readonly PixelSplitter splitter = new();
    private const int CoverReach = 62; // Pixels from the middle
    private const int CoverSize = CoverReach * 2 + 1;
    private readonly bool[] cover = new bool[CoverSize * CoverSize]; // Where a body that lies still has anything, with a pixel to spare
    private bool hasCover;
    private ItemDrawing weaponDrawing;
    private bool isWeaponShown;
    private readonly bool[] weaponShape = new bool[CanvasPixels]; // At rest
    private readonly uint[] stains = new uint[TotalPixels]; // Milliliters of blood that landed on each pixel, not his own
    private readonly byte[] stainShares = new byte[TotalPixels];
    private Texture2DArray stainCanvases;
    private Vector2 origin; // In pixels; where the middle of a gun lying around is on its canvas
    private Texture2D palette; // Not a color array, because the SRP Batcher would share one between every player

    private static readonly int CanvasesID = Shader.PropertyToID("_Canvases");
    private static readonly int PaletteID = Shader.PropertyToID("_Palette");
    private static readonly int FacingID = Shader.PropertyToID("_Facing");
    private static readonly int LineID = Shader.PropertyToID("_Line");
    private static readonly int GlintID = Shader.PropertyToID("_Glint");
    private const byte GoldMark = 128;
    private static readonly int GoldID = Shader.PropertyToID("_Gold");
    private static readonly int GleamID = Shader.PropertyToID("_Gleam");
    private static readonly int ArrivalID = Shader.PropertyToID("_Arrival");
    private static readonly int FlashID = Shader.PropertyToID("_Flash");
    private static readonly int ArrivalColorID = Shader.PropertyToID("_ArrivalColor");
    private static readonly int BladeID = Shader.PropertyToID("_Blade");
    private static readonly int PosesID = Shader.PropertyToID("_Poses");
    private static readonly int FadeID = Shader.PropertyToID("_Fade");
    private static readonly int GhostID = Shader.PropertyToID("_Ghost");
    private static readonly int GhostCanvasesID = Shader.PropertyToID("_GhostCanvases");
    private static readonly int GlowsID = Shader.PropertyToID("_Glows");
    private static readonly int HeadInFrontID = Shader.PropertyToID("_HeadInFront");
    private static readonly int StainsID = Shader.PropertyToID("_StainCanvases");
    private static readonly int SmokeID = Shader.PropertyToID("_Smoke");
    private static readonly int EmberID = Shader.PropertyToID("_EmberShade");
    private static readonly int OrderID = Shader.PropertyToID("_Order");
    private static readonly int OriginID = Shader.PropertyToID("_Origin");

    /// <summary>
    /// Everything it takes to draw a body or a gun. A body still needs a look.
    /// </summary>
    public void Initialize(PlayerLookConfig newConfig)
    {
        config = newConfig;
        meshRenderer = GetComponent<MeshRenderer>();
        material = meshRenderer.material;
        properties = new MaterialPropertyBlock();
        for (int i = 0; i < SegmentCount; i++) order[i] = i;
        if (closeRenderer != null) closeRenderer.sharedMaterial = material;
        for (int i = 0; i < LayerCount; i++) layers[i] = new byte[TotalPixels];

        canvases = new Texture2DArray(CanvasWidth, CanvasHeight, SegmentCount, TextureFormat.R8, false, true) { filterMode = FilterMode.Point };
        stainCanvases = new Texture2DArray(CanvasWidth, CanvasHeight, SegmentCount, TextureFormat.R8, false, true) { filterMode = FilterMode.Point };
        palette = new Texture2D(PaletteSize, 1, TextureFormat.RGBA32, false);
        for (int i = 0; i < config.ramps.Length; i++) SetRamp((PixelRamp)i, config.ramps[i]);
        SetShades(FirstScabShade, config.crust);
        SetShades(FirstScabShade + ShadesPerRamp, config.needle);
        UploadPalette();
        UploadStains();
        Upload();

        material.SetTexture(CanvasesID, canvases);
        material.SetTexture(PaletteID, palette);
        material.SetTexture(StainsID, stainCanvases);
        material.SetFloat(EmberID, config.emberShade);
        Owner = GetComponentInParent<NetworkObject>();
        All.Add(this);
    }

    #region LOOK
    /// <summary>
    /// For the menu: he only wears a part of it, and you can faintly see everything else.
    /// </summary>
    public void DressPartly(PrisonerLook whole, PrisonerLook worn, ShownClothes wornClothes)
    {
        const float ghostAmount = 0.28f; // Matches PrisonerPortrait

        Dress(whole);
        if (ghostCanvases == null)
        {
            ghostCanvases = new Texture2DArray(CanvasWidth, CanvasHeight, SegmentCount, TextureFormat.R8, false, true) { filterMode = FilterMode.Point };
            material.SetTexture(GhostCanvasesID, ghostCanvases);
        }

        for (int i = 0; i < SegmentCount; i++) ghostCanvases.SetPixelData(shown, 0, i, i * CanvasPixels);
        ghostCanvases.Apply(false);

        clothes = wornClothes;
        Dress(worn);
        clothes = ShownClothes.All;
        material.SetFloat(GhostID, ghostAmount);
    }

    /// <summary>
    /// Puts a prisoner's clothes, hair, face and colors on. Wounds stay where they are.
    /// </summary>
    public void Dress(PrisonerLook newLook)
    {
        look = newLook;
        hasLook = true;
        hasClaws = false;
        claws.Clear();
        material.SetFloat(GhostID, 0f);
        for (int i = 0; i < SegmentCount; i++)
        {
            if (i != (int)BodySegment.Weapon) ClearCanvas(i);
        }

        foreach (PixelBodyData part in parts) DrawPart(part, false, ShownClothes.All);
        for (int i = 0; i < PrisonerLook.SlotCount; i++) DrawSlot((LookSlot)i);

        ListBodyPixels();
        if (!isHeadgearOff) TuckHair();
        foreach (int number in bodyPixels) Refresh(number);
        CountWholeSizes();

        SetLookRamp(PixelRamp.Skin, LookColor.Skin);
        SetLookRamp(PixelRamp.Hair, LookColor.Hair);
        SetLookRamp(PixelRamp.Jumpsuit, LookColor.Jumpsuit);
        SetLookRamp(PixelRamp.Undergarments, LookColor.Undergarments);
        SetLookRamp(PixelRamp.Shoes, LookColor.Shoes);
        SetLookRamp(PixelRamp.Gloves, LookColor.Gloves);
        SetLookRamp(PixelRamp.Tattoos, LookColor.Tattoos);
        for (int i = 0; i <= LookColor.Hand_Accessory - LookColor.Hair_Accessory; i++) SetLookRamp(PixelRamp.Hair_Accessory + i, LookColor.Hair_Accessory + i);
        UploadPalette();
        Upload();
    }

    private BodyPartData GetPart(LookSlot slot)
    {
        int number = look.parts[(int)slot];
        return config.parts.Get(slot, PrisonerLook.IsRequired(slot) ? Mathf.Max(1, number) : number);
    }

    private void DrawSlot(LookSlot slot)
    {
        bool isHeadgear = slot == LookSlot.Hair_Accessory || slot == LookSlot.Face_Accessory;
        if (isHeadgear && isHeadgearOff) return;

        BodyPartData part = GetPart(slot);
        if (part == null) return;

        DrawPart(part, slot >= LookSlot.Face_Tattoo, clothes);
        foreach (PixelBodyData.Piece piece in isFrontView ? part.frontPieces : part.pieces)
        {
            if (piece.layer == BodyLayer.Accessory) accessoryMaterials[(int)piece.segment] = part.material;
        }
    }

    private void SetLookRamp(PixelRamp ramp, LookColor color) { SetRamp(ramp, PlayerLookConfig.CreateRamp(look.colors[(int)color])); }

    private void TuckHair()
    {
        BodyPartData hat = GetPart(LookSlot.Hair_Accessory);
        if (hat == null) return;

        int head = (int)BodySegment.Head * CanvasPixels;
        for (int i = head + hat.hiddenHairRows.Min * CanvasWidth; i < head + hat.hiddenHairRows.Max * CanvasWidth; i++)
        {
            tuckedHair[i] = layers[SuitDepth][i];
            layers[SuitDepth][i] = 0;
        }
    }

    // Any hit to the head: hat and mask fly off, each in one piece, and the hair springs back out
    private void KnockHeadgearOff(TornPixels torn)
    {
        if (isHeadgearOff) return;

        isHeadgearOff = true;
        BodyPartData hat = GetPart(LookSlot.Hair_Accessory);
        BodyPartData mask = GetPart(LookSlot.Face_Accessory);
        int head = (int)BodySegment.Head * CanvasPixels;

        for (int i = head; i < head + CanvasPixels; i++)
        {
            byte shade = layers[0][i];
            if (shade != 0 && gone[i] == 0)
            {
                bool isHat = hat != null && IsDrawn(hat, i - head); // The hat goes over the mask
                AddTorn(i, shade, isHat ? HairAccessoryGroup : FaceAccessoryGroup, isHat ? hat.material : mask.material, torn);
            }

            layers[0][i] = 0;
            if (tuckedHair[i] != 0) layers[SuitDepth][i] = tuckedHair[i];
            tuckedHair[i] = 0;
            Refresh(i);
        }
    }

    private static bool IsDrawn(PixelBodyData part, int place)
    {
        Vector2Int cell = new(place % CanvasWidth, place / CanvasWidth);
        foreach (PixelBodyData.Piece piece in part.pieces)
        {
            if (!piece.area.Contains(cell)) continue;
            if (piece.pixels[(cell.y - piece.area.y) * piece.area.width + cell.x - piece.area.x] != 0) return true;
        }

        return false;
    }

    public bool IsHeadgearOff() { return isHeadgearOff; }
    #endregion

    void OnDestroy()
    {
        All.Remove(this);
        Destroy(material);
        Destroy(stainCanvases);
        Destroy(canvases);
        Destroy(ghostCanvases);
        Destroy(palette);
    }

    public void SetWeapon(ItemLookData weapon, ItemDrawing drawing, uint paint)
    {
        weaponDrawing = drawing;
        for (int i = 0; i < weapon.colors.Length; i++) SetShades(FirstItemShade + i * ShadesPerRamp, weapon.colors[i]);
        for (int i = 0; i < weapon.zones.Length; i++)
        {
            PaintData painted = weapon.GetPaint(paint, i);
            if (painted == null) continue;

            SetShades(FirstItemShade + weapon.GetPaintedColor(i, false) * ShadesPerRamp, painted.color);
            SetShades(FirstItemShade + weapon.GetPaintedColor(i, true) * ShadesPerRamp, painted.accent);
            MarkFinish(FirstItemShade + weapon.GetPaintedColor(i, false) * ShadesPerRamp, painted.finish);
        }

        material.SetFloat(GoldID, CountGold(drawing));

        UploadPalette();
        RectInt blade = weapon.GetArea(ItemPartID.Blade);
        material.SetVector(BladeID, new Vector3(blade.yMin, blade.yMax, blade.center.x));
        isWeaponShown = false;
        SetWeaponShown(true);
    }

    // The same weapon looking different, such as with its slide back. The blood on it stays
    public void ChangeWeaponLook(ItemDrawing drawing)
    {
        if (drawing == weaponDrawing) return;

        weaponDrawing = drawing;
        if (!isWeaponShown) return;

        ClearCanvas((int)BodySegment.Weapon);
        DrawWeapon();
        RefreshWeapon();
        Upload();
    }

    // The blood on it is separate, because it changes hands before everyone sees it
    public void SetWeaponShown(bool isShown)
    {
        if (isShown == isWeaponShown) return;

        isWeaponShown = isShown;
        ClearCanvas((int)BodySegment.Weapon);
        if (isShown) DrawWeapon();
        RefreshWeapon();
        Upload();
    }

    // For a body that something else is bending
    public void ShowPose(PixelPose newPose)
    {
        pose.CopyFrom(newPose);
        material.SetFloat(FacingID, pose.facing);
        material.SetFloat(HeadInFrontID, 0f);
        ApplyPose();
        hasCover = false;
    }

    /// <summary>
    /// For a body that won't bend for a while. Bullets then only look closer where it really lies.
    /// </summary>
    public void MarkCover()
    {
        System.Array.Clear(cover, 0, cover.Length);
        foreach (int number in bodyPixels)
        {
            if (!IsShown(number)) continue;

            Vector2 drawn = GetDrawnPoint(number, 0.5f, 0.5f, pose) / PixelScale.UnitsPerPixel;
            Vector2Int cell = Vector2Int.FloorToInt(new Vector2(drawn.x * pose.facing, drawn.y));
            for (int y = cell.y - 1; y <= cell.y + 1; y++)
            {
                for (int x = cell.x - 1; x <= cell.x + 1; x++)
                {
                    if (Mathf.Abs(x) <= CoverReach && Mathf.Abs(y) <= CoverReach) cover[(y + CoverReach) * CoverSize + x + CoverReach] = true;
                }
            }
        }

        hasCover = true;
    }

    private bool IsCovered(Vector2 pixel)
    {
        int x = Mathf.FloorToInt(pixel.x);
        int y = Mathf.FloorToInt(pixel.y);
        return Mathf.Abs(x) <= CoverReach && Mathf.Abs(y) <= CoverReach && cover[(y + CoverReach) * CoverSize + x + CoverReach];
    }

    /// <summary>
    /// Centers the held weapon on this object, for one lying around. Returns its outline.
    /// </summary>
    public Vector2[] ShowWeaponAlone(float facing)
    {
        PixelPose flat = new() { facing = facing };
        for (int i = 0; i < SegmentCount; i++) flat.segments[i] = new Vector4(1f, 0f, 0f, 0f);

        List<Vector2> corners = new();
        Vector2 middle = Vector2.zero;
        int first = (int)BodySegment.Weapon * CanvasPixels;
        for (int i = first; i < first + CanvasPixels; i++)
        {
            if (shown[i] == 0) continue;
            for (int corner = 0; corner < 4; corner++) corners.Add(GetDrawnPoint(i, corner % 2, corner / 2, flat));
        }

        foreach (Vector2 corner in corners) middle += corner / corners.Count;
        for (int i = 0; i < corners.Count; i++) corners[i] -= middle;

        ShowPose(flat);
        origin = middle / PixelScale.UnitsPerPixel;
        material.SetVector(OriginID, origin);
        return GetOutline(corners);
    }

    // A thin line around it, and a glint. Both from 0 to 1, and only on this screen
    public void SetPickUpLook(float line, float glint)
    {
        material.SetFloat(LineID, line);
        material.SetFloat(GlintID, glint);
    }

    // Light on the blade: how far down it (0 to 1), how many pixels to each side, how bright (0 to 1), and how many pixels its star sticks out
    public void SetGleam(float place, float reach, float strength, float star) { material.SetVector(GleamID, new Vector4(place, reach, strength, star)); }

    // How much of him is there (0 to 1) while he appears, and how bright he flashes
    public void SetArrival(float share, float flash, Color color)
    {
        material.SetFloat(ArrivalID, share);
        material.SetFloat(FlashID, flash);
        material.SetColor(ArrivalColorID, color);
    }

    public void SetFacing(float newFacing)
    {
        pose.facing = newFacing;
        material.SetFloat(FacingID, newFacing);
    }

    public void SetHeadInFront(bool isInFront)
    {
        pose.isHeadInFront = isInFront;
        material.SetFloat(HeadInFrontID, isInFront ? 1f : 0f);
    }

    /// <summary>
    /// Turns a segment around a joint, and moves that joint to where the pose puts it. Pixels from the body's centre.
    /// </summary>
    public void SetSegment(BodySegment segment, float degrees, Vector2 joint, Vector2 posedJoint)
    {
        // Stored backwards, because the shader goes from a pixel on screen to a pixel in the drawing
        float sin = Mathf.Sin(degrees * Mathf.Deg2Rad);
        float cos = Mathf.Cos(degrees * Mathf.Deg2Rad);
        float offsetX = joint.x - (cos * posedJoint.x + sin * posedJoint.y);
        float offsetY = joint.y - (cos * posedJoint.y - sin * posedJoint.x);
        pose.segments[(int)segment] = new Vector4(cos, sin, offsetX, offsetY);
    }

    public void ApplyPose()
    {
        properties.SetVectorArray(PosesID, pose.segments);
        properties.SetVector(SmokeID, FindSmoke());
        properties.SetFloatArray(OrderID, order);
        meshRenderer.SetPropertyBlock(properties);
        if (closeRenderer == null || !closeRenderer.enabled) return;

        properties.SetFloatArray(OrderID, closeOrder);
        closeRenderer.SetPropertyBlock(properties);
    }

    // How he looks right now, for something that stays behind
    public void CopyLook(Material copy, MaterialPropertyBlock copiedPose)
    {
        copy.CopyPropertiesFromMaterial(material);
        copy.SetFloat(FlashID, 0f);
        copy.SetFloat(LineID, 0f);
        copy.SetVector(GleamID, Vector4.zero);
        copiedPose.SetVectorArray(PosesID, pose.segments);
        copiedPose.SetVector(SmokeID, Vector4.zero);
        copiedPose.SetFloatArray(OrderID, order);
    }

    public static void SetFade(Material copy, float left) { copy.SetFloat(FadeID, left); }

    /// <summary>
    /// Which segments show, closest to you first, and which of them once more in front of what he stands behind.
    /// </summary>
    public void SetOrder(BodySegment[] shownSegments, BodySegment[] closeSegments)
    {
        for (int i = 0; i < SegmentCount; i++)
        {
            order[i] = i < shownSegments.Length ? (float)shownSegments[i] : -1f;
            closeOrder[i] = closeSegments != null && i < closeSegments.Length ? (float)closeSegments[i] : -1f;
        }

        closeRenderer.enabled = closeSegments != null;
    }

    // Where a lit cigarette smokes, in pixels from the middle, facing right
    private Vector4 FindSmoke()
    {
        if (!hasLook || isHeadgearOff || emberNumber < 0 || shown[emberNumber] != config.emberShade) return Vector4.zero;

        Vector2 point = GetDrawnPoint(emberNumber, 0.5f, 0.5f, pose) / PixelScale.UnitsPerPixel;
        return new Vector4(point.x * pose.facing, point.y, 1f, 0f);
    }

    public PixelPose GetPose() { return pose; }
    public NetworkObject Owner { get; private set; }
    public MeshRenderer GetRenderer() { return meshRenderer; }
    public const int MaskPass = 1; // Of its shader: only the outline
    public bool IsVisible() { return meshRenderer.enabled; }

    public void SetVisible(bool isVisible) { meshRenderer.enabled = isVisible; }

    // Lights these up, and nothing else. Shows with the next pose
    public void SetGlow(BodySegment[] segments)
    {
        float[] glows = new float[SegmentCount];
        foreach (BodySegment segment in segments) glows[(int)segment] = 1f;
        properties.SetFloatArray(GlowsID, glows);
    }

    #region WOUNDS
    /// <summary>
    /// Follows a bullet through the body in a given pose, to the first pixel of his body. What he wears never stops it. The start is in
    /// units from the body's centre, and thickness is in pixels. False when it flies past.
    /// </summary>
    public bool TryHitPixel(PixelPose from, Vector2 start, Vector2 direction, float maxDistance, int thickness, out float distance, out BodySegment segment, out Vector2Int cell)
    {
        return TryFollow(from, start, direction, maxDistance, thickness, false, out distance, out segment, out cell);
    }

    /// <summary>
    /// The first thing sticking out past his body that a bullet goes through on its way, like a mohawk or a cigarette.
    /// </summary>
    public bool TryGraze(PixelPose from, Vector2 start, Vector2 direction, float maxDistance, int thickness, out BodySegment segment, out Vector2Int cell)
    {
        return TryFollow(from, start, direction, maxDistance, thickness, true, out _, out segment, out cell);
    }

    private bool TryFollow(PixelPose from, Vector2 start, Vector2 direction, float maxDistance, int thickness, bool isGraze, out float distance, out BodySegment segment, out Vector2Int cell)
    {
        const float step = 0.5f;

        distance = 0f;
        segment = BodySegment.Torso;
        cell = default;

        Vector2 pixelStart = new Vector2(start.x * from.facing, start.y) / PixelScale.UnitsPerPixel;
        Vector2 path = new(direction.x * from.facing, direction.y);
        Vector2 across = new(-path.y, path.x);
        float length = maxDistance / PixelScale.UnitsPerPixel;
        float passing = Mathf.Clamp(-Vector2.Dot(pixelStart, path), 0f, length);
        if ((pixelStart + path * passing).magnitude > CanvasWidth + CanvasHeight) return false; // Nothing of him is ever that far from his middle

        // Skips the empty air before and after what's left of the body
        if (!TryFindStretch(FindBounds(from, thickness * 0.5f + 1f), pixelStart, path, length, out float first, out float last)) return false;

        first = Mathf.Floor(first / step) * step; // Always looks at the same spots, however little there is left

        for (float travelled = first; travelled <= last; travelled += step)
        {
            Vector2 middle = pixelStart + path * travelled;
            distance = travelled * PixelScale.UnitsPerPixel;
            if (TryReadPixel(from, middle, isGraze, out segment, out cell)) return true;

            for (float side = 1f; side <= thickness * 0.5f; side++)
            {
                if (TryReadPixel(from, middle + across * side, isGraze, out segment, out cell)) return true;
                if (TryReadPixel(from, middle - across * side, isGraze, out segment, out cell)) return true;
            }
        }

        return false;
    }

    // Where on its canvas each segment still has pixels. Only changes along with them
    private void UpdateSegmentAreas()
    {
        areAreasOld = false;
        for (int i = 0; i < SegmentCount; i++)
        {
            Vector2Int min = new(CanvasWidth, CanvasHeight);
            Vector2Int max = new(-1, -1);
            for (int place = 0; place < CanvasPixels; place++)
            {
                if (shown[i * CanvasPixels + place] == 0) continue;

                Vector2Int pixel = new(place % CanvasWidth, place / CanvasWidth);
                min = Vector2Int.Min(min, pixel);
                max = Vector2Int.Max(max, pixel);
            }

            segmentAreas[i] = max.x < 0 ? default : new RectInt(min, max - min + Vector2Int.one);
        }
    }

    // Around all of it as it's posed, but what he holds. In pixels from its middle, with some space
    private Rect FindBounds(PixelPose from, float space)
    {
        bool isOld = areAreasOld;
        if (areAreasOld) UpdateSegmentAreas();
        for (int i = 0; i < SegmentCount && !isOld; i++) isOld = !boundsPose[i].Equals(from.segments[i]);

        // Every bullet in a tick asks for the same one
        if (isOld)
        {
            System.Array.Copy(from.segments, boundsPose, SegmentCount);
            posedBounds = MeasureBounds(from);
        }

        if (posedBounds.width <= 0f) return Rect.zero;
        return Rect.MinMaxRect(posedBounds.xMin - space, posedBounds.yMin - space, posedBounds.xMax + space, posedBounds.yMax + space);
    }

    private Rect MeasureBounds(PixelPose from)
    {
        Vector2 min = Vector2.one * float.MaxValue;
        Vector2 max = Vector2.one * float.MinValue;
        for (int i = 0; i < SegmentCount; i++)
        {
            RectInt area = segmentAreas[i];
            if (i == (int)BodySegment.Weapon || area.width == 0) continue;

            Vector4 turn = from.segments[i];
            for (int corner = 0; corner < 4; corner++)
            {
                Vector2 drawn = new Vector2(area.xMin + corner % 2 * area.width, area.yMin + corner / 2 * area.height) - CanvasCenter - new Vector2(turn.z, turn.w);
                Vector2 posed = new(turn.x * drawn.x - turn.y * drawn.y, turn.y * drawn.x + turn.x * drawn.y); // The other way around than IsPixelThere
                min = Vector2.Min(min, posed);
                max = Vector2.Max(max, posed);
            }
        }

        if (min.x > max.x) return Rect.zero;
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    // The part of a straight path that's inside an area. False if it goes past
    private static bool TryFindStretch(Rect area, Vector2 start, Vector2 path, float length, out float first, out float last)
    {
        first = 0f;
        last = length;
        for (int axis = 0; axis < 2; axis++)
        {
            float low = area.min[axis] - start[axis];
            float high = area.max[axis] - start[axis];
            if (Mathf.Abs(path[axis]) < 0.0001f)
            {
                if (low > 0f || high < 0f) return false;
                continue;
            }

            float one = low / path[axis];
            float other = high / path[axis];
            first = Mathf.Max(first, Mathf.Min(one, other));
            last = Mathf.Min(last, Mathf.Max(one, other));
        }

        return first <= last;
    }

    // Moves a canvas pixel along a direction in the world, staying on the canvas
    public Vector2Int PushCell(PixelPose from, Vector2Int cell, BodySegment segment, Vector2 direction, int distance)
    {
        Vector2Int pushed = cell + Vector2Int.RoundToInt(TurnIntoDrawing(from, segment, direction) * distance);

        return new Vector2Int(Mathf.Clamp(pushed.x, 0, CanvasWidth - 1), Mathf.Clamp(pushed.y, 0, CanvasHeight - 1));
    }

    // A direction in the world, as it is in the drawing of a segment
    public static Vector2 TurnIntoDrawing(PixelPose from, BodySegment segment, Vector2 direction)
    {
        Vector4 turn = from.segments[(int)segment];
        Vector2 path = new(direction.x * from.facing, direction.y);
        return new Vector2(turn.x * path.x + turn.y * path.y, turn.x * path.y - turn.y * path.x);
    }

    // And back
    public static Vector2 TurnFromDrawing(PixelPose from, BodySegment segment, Vector2 drawn)
    {
        Vector4 turn = from.segments[(int)segment];
        return new Vector2((turn.x * drawn.x - turn.y * drawn.y) * from.facing, turn.y * drawn.x + turn.x * drawn.y);
    }

    private bool TryReadPixel(PixelPose from, Vector2 pixel, bool isGraze, out BodySegment segment, out Vector2Int cell)
    {
        segment = BodySegment.Head;
        cell = default;
        if (hasCover && !IsCovered(pixel)) return false;

        for (int i = from.isHeadInFront ? -1 : 0; i < SegmentCount; i++)
        {
            segment = i < 0 ? BodySegment.Head : (BodySegment)i;
            if (segment == BodySegment.Weapon || !IsPixelThere(from, pixel, segment, out cell)) continue;
            int number = GetNumber(segment, cell);
            if ((isBody[number] || IsCrusted(number)) != isGraze) return true;
        }

        cell = default;
        return false;
    }

    private bool IsPixelThere(PixelPose from, Vector2 pixel, BodySegment segment, out Vector2Int cell)
    {
        Vector4 turn = from.segments[(int)segment];
        Vector2 drawn = new Vector2(turn.x * pixel.x + turn.y * pixel.y, turn.x * pixel.y - turn.y * pixel.x) + new Vector2(turn.z, turn.w);
        cell = Vector2Int.FloorToInt(drawn + CanvasCenter);

        return IsOnCanvas(cell) && shown[GetNumber(segment, cell)] != 0 && !claws.Contains(GetNumber(segment, cell));
    }

    // What a hit there sounds like: whatever is left on the outside. Hair and hats don't count
    public MaterialID GetOutside(BodySegment segment, Vector2Int cell)
    {
        if (segment == BodySegment.Head) return MaterialID.Flesh;

        int number = GetNumber(segment, cell);
        for (int depth = Mathf.Max(SuitDepth, gone[number]); depth < SkinDepth; depth++)
        {
            if (layers[depth][number] != 0) return MaterialID.Cloth;
        }

        if (hasMetalBones && gone[number] == LayerCount - 1 && WasBone(number)) return MaterialID.Metal;

        return MaterialID.Flesh;
    }

    // His skin is gone somewhere within a few pixels
    public bool IsOpenNear(BodySegment segment, Vector2Int cell, int reach)
    {
        for (int y = cell.y - reach; y <= cell.y + reach; y++)
        {
            for (int x = cell.x - reach; x <= cell.x + reach; x++)
            {
                Vector2Int near = new(x, y);
                if (!IsOnCanvas(near)) continue;

                int number = GetNumber(segment, near);
                if (gone[number] > SkinDepth && layers[SkinDepth][number] != 0) return true;
            }
        }

        return false;
    }

    // How much of him a wound would tear, in pixels. Nothing happens to him
    public int CountFlesh(WoundData wound)
    {
        int reach = Mathf.CeilToInt(Mathf.Max(wound.GetRadius(), wound.size * 0.5f));
        int count = 0;
        for (int y = wound.y - reach; y <= wound.y + reach; y++)
        {
            for (int x = wound.x - reach; x <= wound.x + reach; x++)
            {
                Vector2Int cell = new(x, y);
                if (IsOnCanvas(cell) && wound.GetDistance(x, y) <= wound.GetRadius() && isBody[GetNumber(wound.segment, cell)]) count++;
            }
        }

        return count;
    }

    // Until only his bones are left. Metal ones get red eyes
    private void StripFlesh(GoreConfig config, TornPixels torn)
    {
        KnockHeadgearOff(torn);
        byte onlyBone = GetBoneDamage(config);
        foreach (int number in bodyPixels)
        {
            int goneBefore = gone[number];
            TakeScab(number, torn);
            SetDamage(number, WasBone(number) ? onlyBone : byte.MaxValue, config);
            TakeLayers(number, goneBefore, gone[number], torn);
        }

        System.Array.Clear(stains, 0, stains.Length);
        ShowBones();
        foreach (int number in skullPixels) SetDamage(number, onlyBone, config);
        if (hasMetalBones) LightEyes();
        Upload();
        UploadStains();
    }

    // Bullets ricochet off it
    public bool IsBareMetal() { return isStripped && hasMetalBones; }

    // What takes everything down to the bone
    private static byte GetBoneDamage(GoreConfig config)
    {
        byte damage = 0;
        while (config.GetLayersGone(damage, MaterialID.Bone) < LayerCount - 1) damage++;
        return damage;
    }

    // Blood runs off bare metal, and his own off any bones. The server lets it fall on
    public bool IsSlick(BloodKind kind, bool isOwn) { return isStripped && (isOwn || hasMetalBones && kind != BloodKind.Acid); }

    // With his brain gone there would be a hole, so he gets a whole skull. Metal ones turn to shiny silver
    private void ShowBones()
    {
        isStripped = true;
        DrawSkull();
        if (!hasMetalBones) return;

        const byte silverMark = 80; // For the shader, in the alpha of the palette

        int first = 1 + (int)PixelRamp.Bone * ShadesPerRamp;
        PixelColors silver = new() { dark = new Color32(64, 72, 88, 255), mid = new Color32(104, 115, 134, 255), light = new Color32(148, 160, 180, 255), bright = new Color32(196, 208, 226, 255) };
        SetShades(first, silver);
        for (int i = first; i < first + ShadesPerRamp; i++) paletteColors[i].a = silverMark;
        UploadPalette();
    }

    // Looking right. D, M, L and B are shades of bone, and K is a hole in it
    private static readonly string[] Skull =
    {
        "..LBBBL...",
        ".LBBBBBL..",
        "MLBBBBBBL.",
        "MLBBBBBBB.",
        "MLLBKKBKK.",
        "MMLBKKBKK.",
        "DMLLBBKBB.",
        ".DMLLBBBB.",
        "..DKLKLKL.",
        "...MLLLLL.",
        "....DMMM.."
    };

    private readonly List<int> skullPixels = new();
    private readonly List<int> skullEyes = new();

    private void DrawSkull()
    {
        int head = (int)BodySegment.Head * CanvasPixels;
        Vector2Int min = new(CanvasWidth, CanvasHeight);
        Vector2Int max = new(-1, -1);
        for (int i = 0; i < CanvasPixels; i++)
        {
            if (!WasBone(head + i)) continue;

            min = Vector2Int.Min(min, new Vector2Int(i % CanvasWidth, i / CanvasWidth));
            max = Vector2Int.Max(max, new Vector2Int(i % CanvasWidth, i / CanvasWidth));
        }

        if (max.x < 0) return;

        skullPixels.Clear();
        skullEyes.Clear();
        for (int i = head; i < head + CanvasPixels; i++) layers[LayerCount - 1][i] = 0;

        int left = (min.x + max.x + 1) / 2 - Skull[0].Length / 2 + 1;
        int bone = 1 + (int)PixelRamp.Bone * ShadesPerRamp;
        for (int row = 0; row < Skull.Length; row++)
        {
            for (int column = 0; column < Skull[row].Length; column++)
            {
                char pixel = Skull[row][column];
                Vector2Int cell = new(left + column, max.y + 1 - row);
                if (pixel == '.' || !IsOnCanvas(cell)) continue;

                int number = GetNumber(BodySegment.Head, cell);
                layers[LayerCount - 1][number] = pixel == 'K' ? (byte)FirstScabShade : (byte)(bone + "DMLB".IndexOf(pixel));
                skullPixels.Add(number);
                if (pixel == 'K' && row < 6) skullEyes.Add(number);
                if (!bodyPixels.Contains(number)) bodyPixels.Add(number);
            }
        }
    }

    private void LightEyes()
    {
        const int glowingRed = ShadesPerRamp * 2; // The brightest of a needle

        foreach (int number in skullEyes) SetScab(number, glowingRed);
    }

    #region SCABS
    private bool IsCrusted(int number) { return scabs[number] > 0 && scabs[number] <= ShadesPerRamp; }
    public bool IsCrust(BodySegment segment, Vector2Int cell) { return IsCrusted(GetNumber(segment, cell)); }

    private void SetScab(int number, int scab)
    {
        bool isNew = scabs[number] == 0 && shown[number] == 0;
        scabs[number] = (byte)scab;
        if (isNew && !bodyPixels.Contains(number)) bodyPixels.Add(number);
        Refresh(number);
    }

    // Closes a wound: everything open, the edge around it, and it sticks out of him a little
    private void GrowCrust(WoundData wound)
    {
        GrowCrustIn(wound.segment, wound, null);
        foreach (BodyJoint joint in Joints)
        {
            if (joint.TryGetOther(wound.segment, out BodySegment other)) GrowCrustIn(other, wound, joint);
        }

        DropFloating();
    }

    private void GrowCrustIn(BodySegment segment, WoundData wound, BodyJoint? across)
    {
        const float rim = 1.5f; // Pixels

        float radius = wound.GetRadius();
        int reach = Mathf.CeilToInt(Mathf.Max(radius, wound.size * 0.5f) + rim) + 1;
        grown.Clear();
        for (int y = wound.y - reach; y <= wound.y + reach; y++)
        {
            for (int x = wound.x - reach; x <= wound.x + reach; x++)
            {
                Vector2Int cell = new(x, y);
                if (!IsOnCanvas(cell) || across.HasValue && !across.Value.IsNear(x, y)) continue;

                uint random = math.hash(new int3(x, y, wound.seed + 1));
                float distance = wound.GetDistance(x, y) + (random & 255) / 255f - 0.5f;
                int number = GetNumber(segment, cell);
                if (distance > radius + rim || scabs[number] != 0) continue;
                int away = WasBody(number) ? 0 : GetDistanceToBody(segment, cell, wound.depth);
                bool isLump = away <= 1 || (random >> 8 & 3) != 0; // Ragged on the outside
                if (away > wound.depth || !isLump) continue;

                grown.Add(number);
                stains[number] = 0; // That's what it's made of
            }
        }

        foreach (int number in grown) SetScab(number, 2);
        foreach (int number in bodyPixels)
        {
            if (number / CanvasPixels == (int)segment && IsCrusted(number)) SetScab(number, GetCrustShade(segment, GetCell(number)));
        }
    }

    // Lit from above, dark underneath, and lumpy in between
    private int GetCrustShade(BodySegment segment, Vector2Int cell)
    {
        uint lump = math.hash(new int3(cell.x / 2, cell.y / 2, (int)segment)) & 7;
        if (!IsCrustAt(segment, cell + Vector2Int.up)) return lump < 5 ? 4 : 3;
        if (!IsCrustAt(segment, cell + Vector2Int.down)) return 1;
        return lump < 2 ? 1 : lump < 4 ? 2 : lump < 7 ? 3 : 4;
    }

    private bool IsCrustAt(BodySegment segment, Vector2Int cell) { return IsOnCanvas(cell) && IsCrusted(GetNumber(segment, cell)); }

    private bool WasBody(int number)
    {
        for (int depth = SkinDepth; depth < LayerCount; depth++)
        {
            if (layers[depth][number] != 0) return true;
        }

        return false;
    }

    // In pixels, straight up, down or to a side. One more than the most when it's farther
    private int GetDistanceToBody(BodySegment segment, Vector2Int cell, int most)
    {
        for (int away = 1; away <= most; away++)
        {
            for (int side = 0; side < 4; side++)
            {
                Vector2Int next = cell + Sides[side] * away;
                if (IsOnCanvas(next) && WasBody(GetNumber(segment, next))) return away;
            }
        }

        return most + 1;
    }

    // Lodged where it went in, and its end sticks out the way it came from
    private void StickNeedle(WoundData wound)
    {
        float angle = wound.sliceAngle / 256f * Mathf.PI * 2f;
        Vector2 way = new(Mathf.Cos(angle), Mathf.Sin(angle));
        for (int i = -wound.size; i <= wound.depth; i++)
        {
            Vector2Int cell = Vector2Int.FloorToInt(new Vector2(wound.x + 0.5f, wound.y + 0.5f) + way * i);
            if (!IsOnCanvas(cell)) continue;

            int number = GetNumber(wound.segment, cell);
            if (scabs[number] != 0 || i > 1 && isBody[number]) continue;

            int shade = i <= 1 - wound.size ? 4 : i < -wound.size / 2 ? 3 : 2;
            SetScab(number, ShadesPerRamp + shade);
        }

        DropFloating();
    }

    // Nothing grows in the air where an arm used to be
    private void DropFloating()
    {
        reached.Clear();
        holding.Clear();
        foreach (int number in bodyPixels)
        {
            if (isBody[number]) reached.Add(number);
        }

        for (int i = 0; i < reached.Count; i++)
        {
            foreach (int neighbor in GetNeighbors(reached[i]))
            {
                if (scabs[neighbor] != 0 && !isBody[neighbor] && holding.Add(neighbor)) reached.Add(neighbor);
            }
        }

        foreach (int number in bodyPixels)
        {
            if (scabs[number] != 0 && !isBody[number] && !holding.Contains(number)) SetScab(number, 0);
        }
    }

    private void TakeScab(int number, TornPixels torn)
    {
        if (scabs[number] == 0) return;

        AddTorn(number, (byte)(FirstScabShade + scabs[number] - 1), number / CanvasPixels * LayerCount, MaterialID.Scab, torn);
        SetScab(number, 0);
    }
    #endregion

    // Tears around the pixel it hit, and across a joint into the segment it grows into
    private TornPixels Wound(WoundData wound, GoreConfig config)
    {
        TornPixels torn = new();
        if (wound.segment == BodySegment.Head && wound.kind == WoundKind.Tear) KnockHeadgearOff(torn);
        WoundSegment(wound.segment, wound, config, null, torn);

        foreach (BodyJoint joint in Joints)
        {
            if (joint.TryGetOther(wound.segment, out BodySegment other)) WoundSegment(other, wound, config, joint, torn);
        }

        return torn;
    }

    private void WoundSegment(BodySegment segment, WoundData wound, GoreConfig config, BodyJoint? across, TornPixels torn)
    {
        float radius = wound.GetRadius();
        float raggedness = wound.sliceWidth == 0 ? 1f : 0.4f; // A blade leaves a cleaner edge
        int reach = Mathf.CeilToInt(Mathf.Max(radius, wound.size * 0.5f) + ClothTear) + 1;
        bool isGraze = wound.depth == 0;

        for (int y = wound.y - reach; y <= wound.y + reach; y++)
        {
            for (int x = wound.x - reach; x <= wound.x + reach; x++)
            {
                if (!IsOnCanvas(new Vector2Int(x, y))) continue;
                if (across.HasValue && !across.Value.IsNear(x, y)) continue;

                // The same on every machine, and in both segments where they overlap
                float ragged = math.hash(new int3(x, y, wound.seed)) / (float)uint.MaxValue - 0.5f;
                float distance = wound.GetDistance(x, y) + ragged * raggedness;
                if (distance > radius + (isGraze ? 0f : ClothTear)) continue;

                int number = GetNumber(segment, new Vector2Int(x, y));
                if (isGraze && (isBody[number] || IsCrusted(number))) continue;

                // Crust breaks instead of what's under it
                bool isShielded = IsCrusted(number) || wound.kind == WoundKind.Chip;
                TakeScab(number, torn);
                if (isShielded) continue;

                // Clothes tear a little farther than what's under them
                int depth = distance <= radius * 0.5f ? wound.depth : Mathf.Max(1, wound.depth - 1);
                if (isGraze || distance > radius) depth = 0;
                Tear(number, (byte)Mathf.Min(byte.MaxValue, Mathf.Max(1, (int)damage[number]) + depth), config, torn);
            }
        }
    }

    // Every layer is a pixel of its own, so several can come off one spot
    private void TakeLayers(int number, int first, int end, TornPixels torn)
    {
        for (int depth = first; depth < end; depth++)
        {
            byte shade = layers[depth][number];
            if (shade != 0) AddTorn(number, shade, number / CanvasPixels * LayerCount + depth, GetMaterial(number, depth), torn);
        }
    }

    private void AddTorn(int number, byte shade, int group, MaterialID surface, TornPixels torn)
    {
        int place = number % CanvasPixels;
        torn.pixels.Add(new MatterPixel
        {
            group = group,
            cell = new Vector2Int(place % CanvasWidth, place / CanvasWidth),
            color = MatterColors.Pack(paletteColors[shade], surface),
            blood = (ushort)stains[number] // On the outside, so the first layer takes it
        });
        stains[number] = 0;
    }

    private MaterialID GetMaterial(int number, int depth)
    {
        if (depth == 0) return accessoryMaterials[number / CanvasPixels];
        if (depth < SkinDepth) return MaterialID.Cloth;
        if (depth < LayerCount - 1) return MaterialID.Flesh;
        if (WasBone(number)) return hasMetalBones ? MaterialID.Metal : MaterialID.Bone;
        return MaterialID.Organ;
    }

    public static BodySegment GetGroupSegment(int group) { return group < 0 ? BodySegment.Head : (BodySegment)(group / LayerCount); }

    private void Tear(int number, byte newDamage, GoreConfig config, TornPixels torn)
    {
        bool wasShown = shown[number] != 0;
        bool wasBody = isBody[number];
        int goneBefore = gone[number];
        SetDamage(number, newDamage, config);
        if (!wasShown || gone[number] <= goneBefore) return;

        if (wasBody && gone[number] > SkinDepth) CountTorn(number, torn);
        TakeLayers(number, goneBefore, gone[number], torn);
    }

    private void CountTorn(int number, TornPixels torn)
    {
        byte bone = layers[LayerCount - 1][number];
        PixelRamp inside = (PixelRamp)((bone - 1) / ShadesPerRamp);
        bool isInsideOpen = bone != 0 && (gone[number] >= LayerCount - 1 || layers[SkinDepth + 1][number] == 0);

        if (!isInsideOpen || inside == PixelRamp.Bone) torn.flesh++;
        else if (inside == PixelRamp.Heart) torn.heart++;
        else torn.organs++;
    }

    public void ClearWounds()
    {
        System.Array.Clear(damage, 0, damage.Length);
        System.Array.Clear(gone, 0, gone.Length);
        System.Array.Clear(scabs, 0, scabs.Length);
        if (isStripped && hasMetalBones) SetRamp(PixelRamp.Bone, metalBones);
        isStripped = false;
        System.Array.Clear(stains, 0, stains.Length);
        isHeadgearOff = false;
        UploadStains();
        Dress(look);
    }

    /// <summary>
    /// How far from its middle a drop can still hit it, as it's posed right now. Most pieces are small.
    /// </summary>
    public float GetCatchReach()
    {
        if (hasWeaponShape) return MostReach;

        Rect bounds = FindBounds(pose, 1f);
        float farX = Mathf.Max(Mathf.Abs(bounds.xMin), Mathf.Abs(bounds.xMax));
        float farY = Mathf.Max(Mathf.Abs(bounds.yMin), Mathf.Abs(bounds.yMax));
        return Mathf.Min(MostReach, new Vector2(farX, farY).magnitude + origin.magnitude);
    }

    private static bool IsOnCanvas(Vector2Int cell) { return cell.x >= 0 && cell.x < CanvasWidth && cell.y >= 0 && cell.y < CanvasHeight; }

    #endregion

    #region BLOOD ON IT
    /// <summary>
    /// The pixel at a spot in the world, a held or dropped gun included. In pixels from this object, however it is turned.
    /// </summary>
    public bool TryCatch(Vector2 away, out int number)
    {
        number = 0;
        if (away.sqrMagnitude > MostReach * MostReach) return false;

        Vector2 spot = new((away.x + origin.x) * pose.facing, away.y + origin.y);
        if (hasCover && !IsCovered(spot)) return false;

        for (int i = pose.isHeadInFront ? -1 : 0; i < SegmentCount; i++)
        {
            BodySegment segment = i < 0 ? BodySegment.Head : (BodySegment)i;
            if (!IsPixelThere(pose, spot, segment, out Vector2Int cell)) continue;

            number = GetNumber(segment, cell);
            return true;
        }

        return false;
    }

    /// <summary>
    /// Like on the level: fills the pixel, then pushes on through the ones already full. The speed is as in the drawing.
    /// </summary>
    public void Soak(int number, int velocityX, int velocityY, uint seed, int volume, BloodKind kind, BloodConfig config)
    {
        for (uint step = 0; volume > 0; step++)
        {
            int taken = config.GetTaken(BloodAmount.GetVolume(stains[number]), volume, step, config.bodyCapacity);
            if (taken > 0) stains[number] = BloodAmount.Add(stains[number], taken, kind);
            volume -= taken;

            int place = number % CanvasPixels;
            Vector2Int way = BloodStains.PushOn(velocityX, velocityY, math.hash(new uint2(seed, step)), config.soakWander);
            Vector2Int cell = new Vector2Int(place % CanvasWidth, place / CanvasWidth) + way;
            if (!IsOnCanvas(cell)) continue;

            int next = GetNumber(GetSegment(number), cell);
            if (IsSoaking(next)) number = next;
        }
    }

    // A gun is shown, and its slide moves, at its own moment on every machine. So blood goes by the one he really holds, at rest
    private bool IsSoaking(int number)
    {
        if (number / CanvasPixels != (int)BodySegment.Weapon) return shown[number] != 0 && !claws.Contains(number);
        return weaponShape[number % CanvasPixels];
    }

    public void UploadStains()
    {
        areStainsOld = true;
        if (!Application.isPlaying) UploadChanges();
    }

    // Once before it's drawn, however often it was torn or stained in this frame
    void LateUpdate() { UploadChanges(); }

    private void UploadChanges()
    {
        if (isCanvasOld) SendCanvas();
        if (areStainsOld) SendStains();
        isCanvasOld = false;
        areStainsOld = false;
    }

    private void SendStains()
    {
        BloodConfig config = BloodManager.Instance.GetConfig();
        for (int i = 0; i < TotalPixels; i++) stainShares[i] = BloodAmount.GetShare(stains[i], config.bodyCapacity);
        for (int i = 0; i < SegmentCount; i++) stainCanvases.SetPixelData(stainShares, 0, i, i * CanvasPixels);
        stainCanvases.Apply(false);
    }

    // For a gun that leaves the body it was on, and for someone who joins late
    public uint[] ReadStains() { return (uint[])stains.Clone(); }

    public void SetStains(uint[] newStains)
    {
        newStains.CopyTo(stains, 0);
        UploadStains();
    }

    // Null for no weapon
    public void SetWeaponShape(ItemDrawing drawing)
    {
        hasWeaponShape = drawing != null;
        for (int i = 0; i < CanvasPixels; i++) weaponShape[i] = drawing != null && drawing.pixels[i] != 0;
    }

    public void SetWeaponStains(uint[] from)
    {
        int first = (int)BodySegment.Weapon * CanvasPixels;
        System.Array.Copy(from, first, stains, first, CanvasPixels);
        UploadStains();
    }

    public static uint[] OnlyWeapon(uint[] from)
    {
        uint[] kept = new uint[TotalPixels];
        int first = (int)BodySegment.Weapon * CanvasPixels;
        System.Array.Copy(from, first, kept, first, CanvasPixels);
        return kept;
    }
    #endregion

    #region PIECES
    // A pixel's number counts through every segment's canvas, one after the other
    public static BodySegment GetSegment(int number) { return (BodySegment)(number / CanvasPixels); }

    public bool IsShown(int number) { return number / CanvasPixels != (int)BodySegment.Weapon && shown[number] != 0 && !claws.Contains(number); }

    public bool IsBone(int number) { return gone[number] < LayerCount && WasBone(number); }

    public bool WasBone(int number)
    {
        byte bone = layers[LayerCount - 1][number];
        return bone != 0 && (PixelRamp)((bone - 1) / ShadesPerRamp) == PixelRamp.Bone;
    }

    /// <summary>
    /// Bones nothing can break, for the Adamantium card. The same on every machine, and before any wounds are torn.
    /// </summary>
    public void SetMetalBones(bool isMetal, PixelColors metal)
    {
        if (hasMetalBones == isMetal) return;

        hasMetalBones = isMetal;
        metalBones = metal;
        SetRamp(PixelRamp.Bone, isMetal ? metal : config.ramps[(int)PixelRamp.Bone]);
        UploadPalette();
    }

    public bool HasMetalBones() { return hasMetalBones; }

    // Three blades out of the knuckles of each hand
    public void SetClaws(bool isOut)
    {
        if (hasClaws == isOut || !hasLook) return;

        hasClaws = isOut;
        DrawClaws(BodySegment.Hand_Front);
        DrawClaws(BodySegment.Hand_Back);
        Upload();
    }

    // In the world, where he's drawn. The first three are the front hand's
    public Vector2 GetClawTip(int index)
    {
        BodySegment hand = index < clawTips.Length / 2 ? BodySegment.Hand_Front : BodySegment.Hand_Back;
        return (Vector2)transform.position + GetDrawnPoint(hand, clawTips[index] + Vector2.one * 0.5f, pose);
    }

    private void DrawClaws(BodySegment hand)
    {
        const int blades = 3;
        const int length = 8; // Pixels

        int right = -1;
        int low = CanvasHeight;
        int high = -1;
        for (int i = 0; i < CanvasPixels; i++)
        {
            int number = (int)hand * CanvasPixels + i;
            if (!WasBody(number)) continue;

            right = Mathf.Max(right, i % CanvasWidth);
            low = Mathf.Min(low, i / CanvasWidth);
            high = Mathf.Max(high, i / CanvasWidth);
        }

        if (right < 0) return;

        int metal = 1 + (int)PixelRamp.Metal * ShadesPerRamp;
        int middle = (low + high + 1) / 2;
        for (int blade = 0; blade < blades; blade++)
        {
            clawTips[(hand == BodySegment.Hand_Front ? 0 : blades) + blade] = new Vector2Int(Mathf.Min(right + length, CanvasWidth - 1), middle + (blade - 1) * 2);
            for (int x = right; x <= Mathf.Min(right + length, CanvasWidth - 1); x++)
            {
                Vector2Int cell = new(x, middle + (blade - 1) * 2);
                int number = GetNumber(hand, cell);
                if (WasBody(number) || !claws.Contains(number) && shown[number] != 0) continue;

                layers[0][number] = hasClaws ? (byte)(metal + (x > right + length - 3 ? 3 : 2)) : (byte)0;
                if (hasClaws) claws.Add(number);
                else claws.Remove(number);
                Refresh(number);
            }
        }
    }

    public static Vector2Int GetCell(int number) { return new Vector2Int(number % CanvasPixels % CanvasWidth, number % CanvasPixels / CanvasWidth); }
    private static int GetNumber(BodySegment segment, Vector2Int cell) { return (int)segment * CanvasPixels + cell.y * CanvasWidth + cell.x; }
    public List<int> GetBodyPixels() { return bodyPixels; }

    // The eight around it, and the same nine across any joint it is near. Worked out once for each pixel, because it never changes
    public static int[] GetNeighbors(int number) { return knownNeighbors[number] ??= FindNeighbors(number); }

    private static int[] FindNeighbors(int number)
    {
        List<int> neighbors = new();
        int segment = number / CanvasPixels;
        int x = number % CanvasPixels % CanvasWidth;
        int y = number % CanvasPixels / CanvasWidth;

        AddAround(segment, x, y, neighbors);
        foreach (BodyJoint joint in Joints)
        {
            if (joint.TryGetOther((BodySegment)segment, out BodySegment other) && joint.IsNear(x, y)) AddAround((int)other, x, y, neighbors);
        }

        return neighbors.ToArray();
    }

    private static void AddAround(int segment, int x, int y, List<int> neighbors)
    {
        for (int i = -1; i <= 1; i++)
        {
            for (int j = -1; j <= 1; j++)
            {
                if (IsOnCanvas(new Vector2Int(x + j, y + i))) neighbors.Add(segment * CanvasPixels + (y + i) * CanvasWidth + x + j);
            }
        }
    }

    /// <summary>
    /// Tears a wound, then takes off everything that no longer holds on and returns it.
    /// </summary>
    public List<PiecePixel[]> WoundAndSplit(WoundData wound, GoreConfig config, out TornPixels torn)
    {
        if (wound.kind == WoundKind.Strip)
        {
            torn = new TornPixels();
            StripFlesh(config, torn);
            return new List<PiecePixel[]>();
        }

        if (wound.kind == WoundKind.Crust || wound.kind == WoundKind.Needle)
        {
            torn = new TornPixels();
            if (wound.kind == WoundKind.Crust) GrowCrust(wound);
            else StickNeedle(wound);

            Upload();
            UploadStains();
            return new List<PiecePixel[]>();
        }

        torn = Wound(wound, config);
        return Split(config, torn);
    }

    /// <summary>
    /// Those are gone for good, with everything under them. Returns what no longer holds on.
    /// </summary>
    public List<PiecePixel[]> MeltAndSplit(ushort[] numbers, GoreConfig config, out TornPixels crumbs)
    {
        crumbs = new TornPixels();
        isTaken = true;
        foreach (ushort number in numbers)
        {
            stains[number] = 0;
            SetDamage(number, byte.MaxValue, config);
        }

        isTaken = false;

        return Split(config, crumbs);
    }

    // Which of its pixels are in an area right now, and where, in pixels from the middle of the world
    public ushort[] FindInside(PixelPose from, RectInt area, List<Vector2Int> places)
    {
        places.Clear();
        Vector2 middle = transform.position / PixelScale.UnitsPerPixel;
        bool isFarAway = middle.x < area.xMin - FarAway || middle.x > area.xMax + FarAway || middle.y < area.yMin - FarAway || middle.y > area.yMax + FarAway;
        if (isFarAway) return System.Array.Empty<ushort>();

        List<ushort> found = new();
        foreach (int number in bodyPixels)
        {
            if (!IsShown(number)) continue;

            int place = number % CanvasPixels;
            Vector2 drawn = new(place % CanvasWidth + 0.5f, place / CanvasWidth + 0.5f);
            Vector2Int pixel = Vector2Int.FloorToInt(((Vector2)transform.position + GetDrawnPoint(GetSegment(number), drawn, from)) / PixelScale.UnitsPerPixel);
            if (!area.Contains(pixel)) continue;

            found.Add((ushort)number);
            places.Add(pixel);
        }

        return found.ToArray();
    }

    // The same for a beam at any angle. Everything in pixels
    public ushort[] FindAlong(PixelPose from, Vector2 start, Vector2 way, float length, float radius, List<Vector2Int> places)
    {
        places.Clear();
        Vector2 middle = (Vector2)transform.position / PixelScale.UnitsPerPixel - start;
        float middleAlong = Vector2.Dot(middle, way);
        bool isFarAway = middleAlong < -FarAway || middleAlong > length + FarAway || Mathf.Abs(Vector2.Dot(middle, Vector2.Perpendicular(way))) > radius + FarAway;
        if (isFarAway) return System.Array.Empty<ushort>();

        List<ushort> found = new();
        foreach (int number in bodyPixels)
        {
            if (!IsShown(number)) continue;

            int place = number % CanvasPixels;
            Vector2 drawn = new(place % CanvasWidth + 0.5f, place / CanvasWidth + 0.5f);
            Vector2 pixel = ((Vector2)transform.position + GetDrawnPoint(GetSegment(number), drawn, from)) / PixelScale.UnitsPerPixel;
            float along = Vector2.Dot(pixel - start, way);
            if (along < 0f || along > length || Mathf.Abs(Vector2.Dot(pixel - start, Vector2.Perpendicular(way))) > radius) continue;

            found.Add((ushort)number);
            places.Add(Vector2Int.FloorToInt(pixel));
        }

        return found.ToArray();
    }

    private List<PiecePixel[]> Split(GoreConfig config, TornPixels torn)
    {
        List<PiecePixel[]> pieces = new();

        foreach (List<int> loose in splitter.FindLoosePieces(this))
        {
            bool isCrumb = loose.Count < config.smallestPiece;
            PiecePixel[] piece = new PiecePixel[loose.Count];
            for (int i = 0; i < piece.Length; i++)
            {
                if (isCrumb) TakeScab(loose[i], torn);
                if (isCrumb) TakeLayers(loose[i], gone[loose[i]], LayerCount, torn);
                piece[i] = new PiecePixel { number = (ushort)loose[i], damage = damage[loose[i]], blood = (ushort)stains[loose[i]], scab = scabs[loose[i]] };
                stains[loose[i]] = 0;
                isTaken = true;
                SetDamage(loose[i], byte.MaxValue, config);
                isTaken = false;
            }

            if (!isCrumb) pieces.Add(piece);
        }

        Upload();
        UploadStains();
        return pieces;
    }

    private void Refresh(int number)
    {
        shown[number] = 0;
        isBody[number] = false;
        for (int depth = LayerCount - 1; depth >= gone[number]; depth--)
        {
            if (layers[depth][number] == 0) continue;

            shown[number] = layers[depth][number];
            isBody[number] |= depth >= SkinDepth;
        }

        if (scabs[number] != 0) shown[number] = (byte)(FirstScabShade + scabs[number] - 1);
    }

    private void SetDamage(int number, byte newDamage, GoreConfig config)
    {
        damage[number] = newDamage;
        if (isTaken) scabs[number] = 0;
        gone[number] = (byte)config.GetLayersGone(newDamage, WasBone(number) ? MaterialID.Bone : MaterialID.Organ);
        bool isHolding = hasMetalBones && WasBone(number) && !isTaken;
        if (isHolding) gone[number] = (byte)Mathf.Min(gone[number], LayerCount - 1);
        Refresh(number);
    }

    public PiecePixel[] ReadPixels()
    {
        List<PiecePixel> found = new();
        foreach (int number in bodyPixels)
        {
            if (IsShown(number)) found.Add(new PiecePixel { number = (ushort)number, damage = damage[number], blood = (ushort)stains[number], scab = scabs[number] });
        }

        return found.ToArray();
    }

    public void KeepOnly(PiecePixel[] kept, bool hasLostHeadgear, GoreConfig config)
    {
        if (hasLostHeadgear)
        {
            isHeadgearOff = true;
            Dress(look);
        }

        // Someone who was only bones stays like that
        byte onlyBone = GetBoneDamage(config);
        int bones = 0;
        foreach (PiecePixel pixel in kept) bones += pixel.damage == onlyBone ? 1 : 0;
        if (bones > kept.Length * 3 / 4) ShowBones();

        isTaken = true;
        foreach (int number in bodyPixels) SetDamage(number, byte.MaxValue, config);
        isTaken = false;
        foreach (PiecePixel pixel in kept)
        {
            SetDamage(pixel.number, pixel.damage, config);
            stains[pixel.number] = pixel.blood;
            if (pixel.scab != 0) SetScab(pixel.number, pixel.scab);
        }

        Upload();
        UploadStains();
    }

    public int CountAllShown()
    {
        int count = 0;
        foreach (int number in bodyPixels)
        {
            if (IsShown(number)) count++;
        }

        return count;
    }

    /// <summary>
    /// The pixel closest to a spot that is still there: in the same segment if it can be, or else in one that grows into it, or else
    /// anywhere. False when nothing is left at all.
    /// </summary>
    public bool TryFindNearest(BodySegment segment, Vector2Int cell, out BodySegment foundSegment, out Vector2Int foundCell)
    {
        const int farther = 1000000; // More than any distance on the canvas

        foundSegment = segment;
        foundCell = cell;
        int nearest = int.MaxValue;

        foreach (int number in bodyPixels)
        {
            if (!isBody[number]) continue;

            BodySegment other = GetSegment(number);
            int place = number % CanvasPixels;
            Vector2Int at = new(place % CanvasWidth, place / CanvasWidth);
            int distance = (at - cell).sqrMagnitude;
            if (other != segment) distance += AreJoined(segment, other) ? farther : farther * 2;
            if (distance >= nearest) continue;

            nearest = distance;
            foundSegment = other;
            foundCell = at;
        }

        return nearest != int.MaxValue;
    }

    private static bool AreJoined(BodySegment first, BodySegment second)
    {
        foreach (BodyJoint joint in Joints)
        {
            if (joint.TryGetOther(first, out BodySegment other) && other == second) return true;
        }

        return false;
    }

    // How much of a segment's body is left, 0 to 1
    public float GetShareLeft(BodySegment segment) { return CountBody(segment) / (float)wholeSizes[(int)segment]; }

    // The same, without what's only bone anymore
    public float GetFleshLeft(BodySegment segment)
    {
        int count = 0;
        foreach (int number in bodyPixels)
        {
            if (GetSegment(number) == segment && isBody[number] && gone[number] < LayerCount - 1) count++;
        }

        return count / (float)wholeSizes[(int)segment];
    }

    private int CountBody(BodySegment segment)
    {
        int count = 0;
        foreach (int number in bodyPixels)
        {
            if (GetSegment(number) == segment && isBody[number]) count++;
        }

        return count;
    }

    // Where a corner of a pixel is drawn in a pose, in units from the body's centre
    private static Vector2 GetDrawnPoint(int number, float cornerX, float cornerY, PixelPose from)
    {
        int place = number % CanvasPixels;
        return GetDrawnPoint(GetSegment(number), new Vector2(place % CanvasWidth + cornerX, place / CanvasWidth + cornerY), from);
    }

    public static Vector2 GetDrawnPoint(BodySegment segment, Vector2 canvasPoint, PixelPose from)
    {
        Vector4 turn = from.segments[(int)segment];
        Vector2 turned = canvasPoint - CanvasCenter - new Vector2(turn.z, turn.w);
        Vector2 drawn = new(turn.x * turned.x - turn.y * turned.y, turn.y * turned.x + turn.x * turned.y);
        return new Vector2(drawn.x * from.facing, drawn.y) * PixelScale.UnitsPerPixel;
    }

    private static bool IsIn(int number, int segmentMask) { return (segmentMask & (1 << (number / CanvasPixels))) != 0; }

    public int CountShownIn(int segmentMask)
    {
        int count = 0;
        foreach (int number in bodyPixels)
        {
            if (IsIn(number, segmentMask) && IsShown(number)) count++;
        }

        return count;
    }

    // Of the pixels in some segments
    public static Vector2 GetMiddle(PiecePixel[] from, PixelPose posed, int segmentMask)
    {
        Vector2 sum = Vector2.zero;
        int count = 0;
        foreach (PiecePixel pixel in from)
        {
            if (!IsIn(pixel.number, segmentMask)) continue;

            sum += GetDrawnPoint(pixel.number, 0.5f, 0.5f, posed);
            count++;
        }

        return count == 0 ? Vector2.zero : sum / count;
    }

    /// <summary>
    /// The smallest shape without dents that holds every pixel of some segments, for them to land and roll on.
    /// </summary>
    public Vector2[] GetOutline(PixelPose from, Vector2 origin, int segmentMask)
    {
        List<Vector2> corners = new();
        foreach (int number in bodyPixels)
        {
            if (!IsIn(number, segmentMask) || !IsShown(number)) continue;
            for (int i = 0; i < 4; i++) corners.Add(GetDrawnPoint(number, i % 2, i / 2, from) - origin);
        }

        return GetOutline(corners);
    }

    private static Vector2[] GetOutline(List<Vector2> corners)
    {
        corners.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
        List<Vector2> outline = new();
        AddHalf(corners, outline);
        corners.Reverse();
        AddHalf(corners, outline);
        return outline.ToArray();
    }

    private static void AddHalf(List<Vector2> corners, List<Vector2> outline)
    {
        int first = outline.Count;
        foreach (Vector2 corner in corners)
        {
            while (outline.Count >= first + 2 && !IsLeftTurn(outline[^2], outline[^1], corner)) outline.RemoveAt(outline.Count - 1);
            outline.Add(corner);
        }

        outline.RemoveAt(outline.Count - 1); // The other half starts with it
    }

    private static bool IsLeftTurn(Vector2 a, Vector2 b, Vector2 c) { return (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x) > 0.00001f; }
    #endregion

    private void ClearCanvas(int segment)
    {
        foreach (byte[] layer in layers) System.Array.Clear(layer, segment * CanvasPixels, CanvasPixels);
        System.Array.Clear(shown, segment * CanvasPixels, CanvasPixels);
        System.Array.Clear(isBody, segment * CanvasPixels, CanvasPixels);
        System.Array.Clear(tuckedHair, segment * CanvasPixels, CanvasPixels);
    }

    private void DrawWeapon() { weaponDrawing.pixels.CopyTo(layers[SkinDepth], (int)BodySegment.Weapon * CanvasPixels); }

    private void RefreshWeapon()
    {
        int first = (int)BodySegment.Weapon * CanvasPixels;
        for (int i = first; i < first + CanvasPixels; i++) Refresh(i);
    }

    private void ListBodyPixels()
    {
        bodyPixels.Clear();
        emberNumber = -1;
        for (int i = 0; i < TotalPixels; i++)
        {
            if (i / CanvasPixels == (int)BodySegment.Weapon) continue;

            bool hasAny = false;
            foreach (byte[] layer in layers) hasAny |= layer[i] != 0;
            hasAny |= scabs[i] != 0;
            if (hasAny) bodyPixels.Add(i);
            if (layers[0][i] == config.emberShade) emberNumber = i;
        }

        foreach (int number in bodyPixels) GetNeighbors(number); // Now, and not in the middle of the first fight
    }

    // As if he had no wounds
    private void CountWholeSizes()
    {
        System.Array.Clear(wholeSizes, 0, wholeSizes.Length);
        foreach (int number in bodyPixels)
        {
            bool isWholeBody = layers[SkinDepth][number] != 0 || layers[SkinDepth + 1][number] != 0 || layers[LayerCount - 1][number] != 0;
            if (isWholeBody) wholeSizes[number / CanvasPixels]++;
        }
    }

    private void Upload()
    {
        areAreasOld = true;
        isCanvasOld = true;
        if (!Application.isPlaying) UploadChanges();
    }

    private void SendCanvas()
    {
        for (int i = 0; i < SegmentCount; i++) canvases.SetPixelData(shown, 0, i, i * CanvasPixels);
        canvases.Apply(false);
    }

    private void UploadPalette()
    {
        palette.SetPixels32(paletteColors);
        palette.Apply(false);
    }

    private void DrawPart(PixelBodyData part, bool isTattoo, ShownClothes shownClothes)
    {
        foreach (PixelBodyData.Piece piece in isFrontView ? part.frontPieces : part.pieces)
        {
            if (BodyPartData.IsOff(piece, shownClothes)) continue;

            RectInt area = piece.area;
            byte[] layer = layers[Depths[(int)piece.layer]];

            for (int i = 0; i < piece.pixels.Length; i++)
            {
                if (piece.pixels[i] == 0) continue;

                int number = GetNumber(piece.segment, new Vector2Int(area.x + i % area.width, area.y + i / area.width));
                bool isBareSkin = layer[number] != 0 && (PixelRamp)((layer[number] - 1) / ShadesPerRamp) == PixelRamp.Skin;
                if (!isTattoo || isBareSkin) layer[number] = piece.pixels[i];
            }
        }
    }

    private void SetRamp(PixelRamp ramp, PixelColors colors) { SetShades(1 + (int)ramp * ShadesPerRamp, colors); }

    // The shader finds it in the alpha of the palette
    private void MarkFinish(int first, PaintFinish finish)
    {
        byte mark = finish == PaintFinish.Holographic ? (byte)0 : finish == PaintFinish.Gold ? GoldMark : byte.MaxValue;
        for (int i = first; i < first + ShadesPerRamp; i++) paletteColors[i].a = mark;
    }

    // Pixels of it, so a little gold sparkles as often as a lot
    private int CountGold(ItemDrawing drawing)
    {
        int count = 0;
        foreach (byte shade in drawing.pixels)
        {
            if (shade != 0 && paletteColors[shade].a == GoldMark) count++;
        }

        return count;
    }

    private void SetShades(int first, PixelColors colors)
    {
        paletteColors[first] = colors.dark;
        paletteColors[first + 1] = colors.mid;
        paletteColors[first + 2] = colors.light;
        paletteColors[first + 3] = colors.bright;
    }
}
