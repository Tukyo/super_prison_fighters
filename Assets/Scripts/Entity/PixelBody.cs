using System.Collections.Generic;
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
public class PixelBody : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PixelBodyData[] parts; // Later parts cover earlier ones

    // These match PixelBody_Shader
    private const int CanvasWidth = 34;
    private const int CanvasHeight = 50;
    public const int SegmentCount = 16;
    private const int ShadesPerRamp = 4;
    private const int PaletteSize = 64;
    private const int CanvasPixels = CanvasWidth * CanvasHeight;
    private static readonly Vector2 CanvasCenter = new(13f, 25.5f); // The body's centre on the canvas

    public const int TotalPixels = SegmentCount * CanvasPixels;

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

    private MeshRenderer meshRenderer;
    private Material material;
    private Texture2DArray canvases;
    private readonly Color32[] pixels = new Color32[TotalPixels]; // Every canvas, one after the other; the texture is a copy
    private readonly List<int> bodyPixels = new(); // The numbers of those that have something on them, without the weapon
    private MaterialPropertyBlock properties;
    private readonly PixelPose pose = new();
    private readonly byte[] damage = new byte[TotalPixels];
    private readonly int[] wholeSizes = new int[SegmentCount]; // Pixels each segment starts with
    private readonly PixelSplitter splitter = new();
    private const int CoverReach = 62; // Pixels from the middle
    private const int CoverSize = CoverReach * 2 + 1;
    private readonly bool[] cover = new bool[CoverSize * CoverSize]; // Where a body that lies still has anything, with a pixel to spare
    private bool hasCover;
    private PixelBodyData weaponData;
    private bool isWeaponShown;
    private Texture2D palette; // Not a color array, because the SRP Batcher would share one between every player

    private static readonly int CanvasesID = Shader.PropertyToID("_Canvases");
    private static readonly int PaletteID = Shader.PropertyToID("_Palette");
    private static readonly int FacingID = Shader.PropertyToID("_Facing");
    private static readonly int PosesID = Shader.PropertyToID("_Poses");
    private static readonly int HeadInFrontID = Shader.PropertyToID("_HeadInFront");
    private static readonly int OriginID = Shader.PropertyToID("_Origin");

    public void Initialize(PlayerLookConfig look, PixelColors jumpsuit)
    {
        meshRenderer = GetComponent<MeshRenderer>();
        material = meshRenderer.material;
        properties = new MaterialPropertyBlock();
        canvases = new Texture2DArray(CanvasWidth, CanvasHeight, SegmentCount, TextureFormat.RGBA32, false, true)
        {
            filterMode = FilterMode.Point
        };

        for (int i = 0; i < SegmentCount; i++)
        {
            ClearCanvas(i);
        }

        System.Array.Clear(damage, 0, damage.Length);
        foreach (PixelBodyData part in parts) DrawPart(part);
        ListBodyPixels();
        Upload();

        palette = new Texture2D(PaletteSize, 1, TextureFormat.RGBA32, false);
        for (int i = 0; i < look.ramps.Length; i++) SetRamp((PixelRamp)i, look.ramps[i]);
        SetRamp(PixelRamp.Jumpsuit, jumpsuit);
        palette.Apply(false);

        material.SetTexture(CanvasesID, canvases);
        material.SetTexture(PaletteID, palette);
    }

    void OnDestroy()
    {
        Destroy(material);
        Destroy(canvases);
        Destroy(palette);
    }

    public void SetWeapon(PixelBodyData weapon)
    {
        weaponData = weapon;
        isWeaponShown = false;
        SetWeaponShown(true);
    }

    public void SetWeaponShown(bool isShown)
    {
        if (isShown == isWeaponShown) return;

        isWeaponShown = isShown;
        ClearCanvas((int)BodySegment.Weapon);
        if (isShown) DrawPart(weaponData);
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
            if (pixels[i].r == 0) continue;
            for (int corner = 0; corner < 4; corner++) corners.Add(GetDrawnPoint(i, corner % 2, corner / 2, flat));
        }

        foreach (Vector2 corner in corners) middle += corner / corners.Count;
        for (int i = 0; i < corners.Count; i++) corners[i] -= middle;

        ShowPose(flat);
        material.SetVector(OriginID, middle / PixelScale.UnitsPerPixel);
        return GetOutline(corners);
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
        meshRenderer.SetPropertyBlock(properties);
    }

    public PixelPose GetPose() { return pose; }

    public void SetVisible(bool isVisible) { meshRenderer.enabled = isVisible; }

    #region WOUNDS
    /// <summary>
    /// Follows a bullet through the body in a given pose, to the first pixel still there. The start is in units from the body's centre,
    /// and thickness is in pixels. False when it flies past.
    /// </summary>
    public bool TryHitPixel(PixelPose from, Vector2 start, Vector2 direction, float maxDistance, int thickness, out float distance, out BodySegment segment, out Vector2Int cell)
    {
        const float step = 0.5f;
        const float bodyReach = 60f; // Nothing on the body is farther from its centre than this

        distance = 0f;
        segment = BodySegment.Torso;
        cell = default;

        Vector2 pixelStart = new Vector2(start.x * from.facing, start.y) / PixelScale.UnitsPerPixel;
        Vector2 path = new(direction.x * from.facing, direction.y);
        Vector2 across = new(-path.y, path.x);
        float length = maxDistance / PixelScale.UnitsPerPixel;

        // Skips the empty air before and after the body
        float closest = -Vector2.Dot(pixelStart, path);
        float first = Mathf.Max(0f, closest - bodyReach);
        float last = Mathf.Min(length, closest + bodyReach);
        if ((pixelStart + path * closest).magnitude > bodyReach) return false;

        for (float travelled = first; travelled <= last; travelled += step)
        {
            Vector2 middle = pixelStart + path * travelled;
            distance = travelled * PixelScale.UnitsPerPixel;
            if (TryReadPixel(from, middle, out segment, out cell)) return true;

            for (float side = 1f; side <= thickness * 0.5f; side++)
            {
                if (TryReadPixel(from, middle + across * side, out segment, out cell)) return true;
                if (TryReadPixel(from, middle - across * side, out segment, out cell)) return true;
            }
        }

        return false;
    }

    /// <summary>
    /// What a hit on this pixel gets into: the layer still showing, and the one right under it if there is one.
    /// </summary>
    public int GetSurfaces(BodySegment segment, Vector2Int cell, SurfaceID[] surfaces, Color[] colors)
    {
        Color32 pixel = pixels[GetNumber(segment, cell)];
        int found = 0;
        int layersLeft = 2;

        for (int layer = pixel.a; layer < 3 && layersLeft > 0; layer++)
        {
            int shade = layer == 0 ? pixel.r : layer == 1 ? pixel.g : pixel.b;
            if (shade == 0) continue;

            layersLeft--;
            surfaces[found] = GetSurface((PixelRamp)((shade - 1) / ShadesPerRamp));
            colors[found] = palette.GetPixel(shade, 0);
            if (found == 0 || surfaces[1] != surfaces[0]) found++;
        }

        return found;
    }

    private static SurfaceID GetSurface(PixelRamp ramp)
    {
        switch (ramp)
        {
            case PixelRamp.Jumpsuit:
            case PixelRamp.Shirt:
            case PixelRamp.Boots:
            case PixelRamp.Hair:
                return SurfaceID.Cloth;
            case PixelRamp.Skin:
            case PixelRamp.Skin_Detail:
            case PixelRamp.Muscle:
                return SurfaceID.Flesh;
            case PixelRamp.Bone:
                return SurfaceID.Bone;
            case PixelRamp.Metal:
            case PixelRamp.Grip:
                return SurfaceID.Metal;
            default:
                return SurfaceID.Organ;
        }
    }

    // Moves a canvas pixel along a direction in the world, staying on the canvas
    public Vector2Int PushCell(PixelPose from, Vector2Int cell, BodySegment segment, Vector2 direction, int distance)
    {
        Vector4 turn = from.segments[(int)segment];
        Vector2 path = new(direction.x * from.facing, direction.y);
        Vector2 drawn = new(turn.x * path.x + turn.y * path.y, turn.x * path.y - turn.y * path.x);
        Vector2Int pushed = cell + Vector2Int.RoundToInt(drawn * distance);

        return new Vector2Int(Mathf.Clamp(pushed.x, 0, CanvasWidth - 1), Mathf.Clamp(pushed.y, 0, CanvasHeight - 1));
    }

    private bool TryReadPixel(PixelPose from, Vector2 pixel, out BodySegment segment, out Vector2Int cell)
    {
        segment = BodySegment.Head;
        cell = default;
        if (hasCover && !IsCovered(pixel)) return false;
        if (from.isHeadInFront && IsPixelThere(from, pixel, segment, out cell)) return true;

        for (int i = 0; i < SegmentCount; i++)
        {
            segment = (BodySegment)i;
            if (segment != BodySegment.Weapon && IsPixelThere(from, pixel, segment, out cell)) return true;
        }

        cell = default;
        return false;
    }

    private bool IsPixelThere(PixelPose from, Vector2 pixel, BodySegment segment, out Vector2Int cell)
    {
        Vector4 turn = from.segments[(int)segment];
        Vector2 drawn = new Vector2(turn.x * pixel.x + turn.y * pixel.y, turn.x * pixel.y - turn.y * pixel.x) + new Vector2(turn.z, turn.w);
        cell = Vector2Int.FloorToInt(drawn + CanvasCenter);

        return IsOnCanvas(cell) && IsShown(pixels[GetNumber(segment, cell)]);
    }

    // Tears around the pixel it hit, and across a joint into the segment it grows into
    private void Wound(WoundData wound, GoreConfig config)
    {
        WoundSegment(wound.segment, wound, config, null);

        foreach (BodyJoint joint in Joints)
        {
            if (joint.TryGetOther(wound.segment, out BodySegment other)) WoundSegment(other, wound, config, joint);
        }
    }

    private void WoundSegment(BodySegment segment, WoundData wound, GoreConfig config, BodyJoint? across)
    {
        float radius = wound.size * 0.5f;
        int reach = Mathf.CeilToInt(radius) + 1;

        for (int y = wound.y - reach; y <= wound.y + reach; y++)
        {
            for (int x = wound.x - reach; x <= wound.x + reach; x++)
            {
                if (!IsOnCanvas(new Vector2Int(x, y))) continue;
                if (across.HasValue && !across.Value.IsNear(x, y)) continue;

                // The same on every machine, and in both segments where they overlap
                float ragged = Unity.Mathematics.math.hash(new Unity.Mathematics.int3(x, y, wound.seed)) / (float)uint.MaxValue - 0.5f;
                float distance = new Vector2(x - wound.x, y - wound.y).magnitude + ragged;
                if (distance > radius) continue;

                int torn = distance <= radius * 0.5f ? wound.depth : Mathf.Max(1, wound.depth - 1);
                int number = GetNumber(segment, new Vector2Int(x, y));
                SetDamage(number, (byte)Mathf.Min(byte.MaxValue, damage[number] + torn), config);
            }
        }
    }

    public void ClearWounds()
    {
        System.Array.Clear(damage, 0, damage.Length);
        foreach (int number in bodyPixels) pixels[number].a = 0;
        Upload();
    }

    private static bool IsOnCanvas(Vector2Int cell) { return cell.x >= 0 && cell.x < CanvasWidth && cell.y >= 0 && cell.y < CanvasHeight; }

    // Matches the shader: red is skin, green muscle, blue bone, and alpha is how many of them are gone
    private static bool IsShown(Color32 pixel)
    {
        if (pixel.r == 0) return false;
        if (pixel.a == 0) return true;
        return pixel.a == 1 ? pixel.g != 0 || pixel.b != 0 : pixel.a == 2 && pixel.b != 0;
    }
    #endregion

    #region PIECES
    // A pixel's number counts through every segment's canvas, one after the other
    public static BodySegment GetSegment(int number) { return (BodySegment)(number / CanvasPixels); }

    public bool IsShown(int number) { return number / CanvasPixels != (int)BodySegment.Weapon && IsShown(pixels[number]); }

    public bool IsBone(int number)
    {
        Color32 pixel = pixels[number];
        return pixel.r != 0 && pixel.a <= 2 && WasBone(number);
    }

    public bool WasBone(int number)
    {
        Color32 pixel = pixels[number];
        return pixel.b != 0 && (PixelRamp)((pixel.b - 1) / ShadesPerRamp) == PixelRamp.Bone;
    }

    private static int GetNumber(BodySegment segment, Vector2Int cell) { return (int)segment * CanvasPixels + cell.y * CanvasWidth + cell.x; }
    public List<int> GetBodyPixels() { return bodyPixels; }

    // The eight around it, and the same nine across any joint it is near
    public static void GetNeighbors(int number, List<int> neighbors)
    {
        neighbors.Clear();
        int segment = number / CanvasPixels;
        int x = number % CanvasPixels % CanvasWidth;
        int y = number % CanvasPixels / CanvasWidth;

        AddAround(segment, x, y, neighbors);
        foreach (BodyJoint joint in Joints)
        {
            if (joint.TryGetOther((BodySegment)segment, out BodySegment other) && joint.IsNear(x, y)) AddAround((int)other, x, y, neighbors);
        }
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
    public List<PiecePixel[]> WoundAndSplit(WoundData wound, GoreConfig config)
    {
        Wound(wound, config);
        List<PiecePixel[]> pieces = new();

        foreach (List<int> loose in splitter.FindLoosePieces(this))
        {
            PiecePixel[] piece = new PiecePixel[loose.Count];
            for (int i = 0; i < piece.Length; i++)
            {
                piece[i] = new PiecePixel { number = (ushort)loose[i], damage = damage[loose[i]] };
                SetDamage(loose[i], byte.MaxValue, config);
            }

            if (piece.Length >= config.smallestPiece) pieces.Add(piece);
        }

        Upload();
        return pieces;
    }

    private void SetDamage(int number, byte newDamage, GoreConfig config)
    {
        damage[number] = newDamage;
        pixels[number].a = (byte)config.GetLayersGone(newDamage);
    }

    public PiecePixel[] ReadPixels()
    {
        List<PiecePixel> found = new();
        foreach (int number in bodyPixels)
        {
            if (IsShown(number)) found.Add(new PiecePixel { number = (ushort)number, damage = damage[number] });
        }

        return found.ToArray();
    }

    public void KeepOnly(PiecePixel[] kept, GoreConfig config)
    {
        foreach (int number in bodyPixels) SetDamage(number, byte.MaxValue, config);
        foreach (PiecePixel pixel in kept) SetDamage(pixel.number, pixel.damage, config);
        Upload();
    }

    // How much of a segment is left, 0 to 1
    public float GetShareLeft(BodySegment segment) { return CountShown(segment) / (float)wholeSizes[(int)segment]; }

    private int CountShown(BodySegment segment)
    {
        int count = 0;
        foreach (int number in bodyPixels)
        {
            if (GetSegment(number) == segment && IsShown(number)) count++;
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
        System.Array.Clear(pixels, segment * CanvasPixels, CanvasPixels);
    }

    private void ListBodyPixels()
    {
        bodyPixels.Clear();
        System.Array.Clear(wholeSizes, 0, wholeSizes.Length);

        for (int i = 0; i < TotalPixels; i++)
        {
            if (!IsShown(i)) continue;

            bodyPixels.Add(i);
            wholeSizes[i / CanvasPixels]++;
        }
    }

    private void Upload()
    {
        for (int i = 0; i < SegmentCount; i++) canvases.SetPixelData(pixels, 0, i, i * CanvasPixels);
        canvases.Apply(false);
    }

    private void DrawPart(PixelBodyData part)
    {
        foreach (PixelBodyData.Piece piece in part.pieces)
        {
            RectInt area = piece.area;

            for (int i = 0; i < piece.pixels.Length; i++)
            {
                if (piece.pixels[i] == 0) continue;

                int x = area.x + i % area.width;
                int y = area.y + i / area.width;
                int number = GetNumber(piece.segment, new Vector2Int(x, y));
                Color32 pixel = pixels[number];
                if (piece.layer == BodyLayer.Skin) pixel.r = piece.pixels[i];
                if (piece.layer == BodyLayer.Muscle) pixel.g = piece.pixels[i];
                if (piece.layer == BodyLayer.Bone) pixel.b = piece.pixels[i];
                pixels[number] = pixel;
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
