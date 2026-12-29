using Unity.Collections;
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

    // Which segments grow into each other
    private static readonly BodySegment[,] Links =
    {
        { BodySegment.Torso, BodySegment.Neck }, { BodySegment.Neck, BodySegment.Head },
        { BodySegment.Torso, BodySegment.Upper_Arm_Front }, { BodySegment.Upper_Arm_Front, BodySegment.Forearm_Front }, { BodySegment.Forearm_Front, BodySegment.Hand_Front },
        { BodySegment.Torso, BodySegment.Upper_Arm_Back }, { BodySegment.Upper_Arm_Back, BodySegment.Forearm_Back }, { BodySegment.Forearm_Back, BodySegment.Hand_Back },
        { BodySegment.Torso, BodySegment.Thigh_Front }, { BodySegment.Thigh_Front, BodySegment.Shin_Front }, { BodySegment.Shin_Front, BodySegment.Foot_Front },
        { BodySegment.Torso, BodySegment.Thigh_Back }, { BodySegment.Thigh_Back, BodySegment.Shin_Back }, { BodySegment.Shin_Back, BodySegment.Foot_Back }
    };

    private MeshRenderer meshRenderer;
    private Material material;
    private Texture2DArray canvases;
    private MaterialPropertyBlock properties;
    private readonly PixelPose pose = new();
    private readonly byte[] damage = new byte[SegmentCount * CanvasPixels];
    private Texture2D palette; // Not a color array, because the SRP Batcher would share one between every player

    private static readonly int CanvasesID = Shader.PropertyToID("_Canvases");
    private static readonly int PaletteID = Shader.PropertyToID("_Palette");
    private static readonly int FacingID = Shader.PropertyToID("_Facing");
    private static readonly int PosesID = Shader.PropertyToID("_Poses");
    private static readonly int HeadInFrontID = Shader.PropertyToID("_HeadInFront");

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
        canvases.Apply(false);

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
        ClearCanvas((int)BodySegment.Weapon);
        DrawPart(weapon);
        canvases.Apply(false);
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
        const float bodyReach = 48f; // Nothing on the body is farther from its centre than this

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
        Color32 pixel = canvases.GetPixelData<Color32>(0, (int)segment)[cell.y * CanvasWidth + cell.x];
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

        return IsOnCanvas(cell) && IsShown(canvases.GetPixelData<Color32>(0, (int)segment)[cell.y * CanvasWidth + cell.x]);
    }

    // Tears around the pixel it hit, and across a joint into the segments it grows into
    public void Wound(WoundData wound, GoreConfig config)
    {
        WoundSegment(wound.segment, wound, config);

        for (int i = 0; i < Links.GetLength(0); i++)
        {
            if (Links[i, 0] == wound.segment) WoundSegment(Links[i, 1], wound, config);
            if (Links[i, 1] == wound.segment) WoundSegment(Links[i, 0], wound, config);
        }

        canvases.Apply(false);
    }

    private void WoundSegment(BodySegment segment, WoundData wound, GoreConfig config)
    {
        NativeArray<Color32> canvas = canvases.GetPixelData<Color32>(0, (int)segment);
        float radius = wound.size * 0.5f;
        int reach = Mathf.CeilToInt(radius) + 1;

        for (int y = wound.y - reach; y <= wound.y + reach; y++)
        {
            for (int x = wound.x - reach; x <= wound.x + reach; x++)
            {
                if (!IsOnCanvas(new Vector2Int(x, y))) continue;

                // The same on every machine, and in both segments where they overlap
                float ragged = Unity.Mathematics.math.hash(new Unity.Mathematics.int3(x, y, wound.seed)) / (float)uint.MaxValue - 0.5f;
                float distance = new Vector2(x - wound.x, y - wound.y).magnitude + ragged;
                if (distance > radius) continue;

                int torn = distance <= radius * 0.5f ? wound.depth : Mathf.Max(1, wound.depth - 1);
                int index = y * CanvasWidth + x;
                int damageIndex = (int)segment * CanvasPixels + index;
                damage[damageIndex] = (byte)Mathf.Min(byte.MaxValue, damage[damageIndex] + torn);

                Color32 pixel = canvas[index];
                pixel.a = (byte)config.GetLayersGone(damage[damageIndex]);
                canvas[index] = pixel;
            }
        }
    }

    public void ClearWounds()
    {
        System.Array.Clear(damage, 0, damage.Length);

        for (int i = 0; i < SegmentCount; i++)
        {
            NativeArray<Color32> canvas = canvases.GetPixelData<Color32>(0, i);
            for (int j = 0; j < canvas.Length; j++)
            {
                Color32 pixel = canvas[j];
                pixel.a = 0;
                canvas[j] = pixel;
            }
        }

        canvases.Apply(false);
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

    private void ClearCanvas(int segment)
    {
        NativeArray<Color32> canvas = canvases.GetPixelData<Color32>(0, segment);
        for (int i = 0; i < canvas.Length; i++) canvas[i] = default;
    }

    private void DrawPart(PixelBodyData part)
    {
        foreach (PixelBodyData.Piece piece in part.pieces)
        {
            NativeArray<Color32> canvas = canvases.GetPixelData<Color32>(0, (int)piece.segment);
            RectInt area = piece.area;

            for (int i = 0; i < piece.pixels.Length; i++)
            {
                if (piece.pixels[i] == 0) continue;

                int x = area.x + i % area.width;
                int y = area.y + i / area.width;
                Color32 pixel = canvas[y * CanvasWidth + x];
                if (piece.layer == BodyLayer.Skin) pixel.r = piece.pixels[i];
                if (piece.layer == BodyLayer.Muscle) pixel.g = piece.pixels[i];
                if (piece.layer == BodyLayer.Bone) pixel.b = piece.pixels[i];
                canvas[y * CanvasWidth + x] = pixel;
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
