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

    private void Rebuild()
    {
        if (data == null || shader == null) return;

        Vector2Int shown = new(size.x > 0 ? size.x : data.size.x, size.y > 0 ? size.y : data.size.y);
        if (mesh == null) mesh = new Mesh { hideFlags = HideFlags.HideAndDontSave };

        // A few pixels to spare for pieces that sway
        Vector2Int spare = new(Mathf.CeilToInt(Mathf.Abs(data.sway.x)), Mathf.CeilToInt(Mathf.Abs(data.sway.y)));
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
        mesh.SetTriangles(new[] { 0, 2, 1, 1, 2, 3 }, 0);
        mesh.RecalculateBounds();

        GetComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer pieceRenderer = GetComponent<MeshRenderer>();
        pieceRenderer.sharedMaterial = data.GetMaterial(shader);
        pieceRenderer.sortingOrder = data.order;
    }
}
