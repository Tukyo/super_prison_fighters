using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A piece of the arena in the scene. Its position is its bottom left corner, and it always sits on whole pixels.
/// </summary>
[ExecuteAlways]
[RequireComponent(typeof(MeshFilter))]
[RequireComponent(typeof(MeshRenderer))]
public class ArenaPiece : MonoBehaviour
{
    [SerializeField] private ArenaPieceData data;
    [SerializeField] private Shader shader;
    [SerializeField] private Vector2Int size; // Pixels; 0 keeps the size it was drawn at
    [SerializeField] private bool isFlipped;

    private Mesh mesh;

    void OnEnable() { Rebuild(); }

    void OnDisable()
    {
        if (Application.isPlaying) Destroy(mesh);
        else DestroyImmediate(mesh);

        mesh = null; // It's only gone at the end of the frame, and the piece could be back before that
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        UnityEditor.EditorApplication.delayCall += () =>
        {
            if (this != null && isActiveAndEnabled) Rebuild();
        };
    }

    void Update()
    {
        if (Application.isPlaying || !transform.hasChanged) return;

        transform.hasChanged = false;
        Rebuild();
    }
#endif

    public void Set(ArenaPieceData newData, Vector2Int newSize, bool newIsFlipped)
    {
        data = newData;
        size = newSize;
        isFlipped = newIsFlipped;
        Rebuild();
    }

    public ArenaPieceData GetData() { return data; }

    // Its first frame, without mirroring. Pixels from the middle of the world
    public Color32 GetColor(Vector2Int place)
    {
        Vector2Int pixel = place - Vector2Int.RoundToInt((Vector2)transform.position / PixelScale.UnitsPerPixel);
        pixel.x = Mathf.Clamp(pixel.x, 0, data.size.x - 1);
        pixel.y = Mathf.Clamp(pixel.y, 0, data.size.y - 1);
        byte color = data.pixels[pixel.y * data.size.x + pixel.x];
        return color == 0 || color >= ArenaPieceData.FirstShade ? new Color32(0, 0, 0, 255) : data.colors[color - 1];
    }

    private void Rebuild()
    {
        if (data == null || shader == null) return;

        Vector2Int shown = new(size.x > 0 ? size.x : data.size.x, size.y > 0 ? size.y : data.size.y);
        if (mesh == null) mesh = new Mesh { hideFlags = HideFlags.HideAndDontSave };

        // A few pixels to spare for pieces that sway, and for the stars on gold
        Vector2Int spare = new(Mathf.CeilToInt(Mathf.Abs(data.sway.x)), Mathf.CeilToInt(Mathf.Abs(data.sway.y)));
        if (data.CountGold() > 0) spare = Vector2Int.Max(spare, Vector2Int.one * 2);
        Vector2 snapped = Vector2Int.RoundToInt((Vector2)transform.position / PixelScale.UnitsPerPixel);
        Vector2 offset = snapped * PixelScale.UnitsPerPixel - (Vector2)transform.position;

        List<Vector3> corners = new();
        List<Vector4> places = new(); // Pixel within the piece, then its size
        for (int i = 0; i < 4; i++)
        {
            Vector2 corner = new(i % 2 == 0 ? -spare.x : shown.x + spare.x, i / 2 == 0 ? -spare.y : shown.y + spare.y);
            corners.Add(offset + corner * PixelScale.UnitsPerPixel);
            places.Add(new Vector4(isFlipped ? shown.x - corner.x : corner.x, corner.y, shown.x, shown.y));
        }

        mesh.Clear();
        mesh.SetVertices(corners);
        mesh.SetUVs(0, places);
        mesh.SetUVs(1, new Vector4[4]); // It doesn't fall. Left out, the shader would get the places again
        mesh.SetTriangles(new[] { 0, 2, 1, 1, 2, 3 }, 0);
        mesh.RecalculateBounds();

        GetComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer pieceRenderer = GetComponent<MeshRenderer>();
        pieceRenderer.sharedMaterial = data.GetMaterial(shader);
        pieceRenderer.sortingOrder = data.order;
    }
}
