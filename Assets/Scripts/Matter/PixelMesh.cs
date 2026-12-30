using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// A mesh of whole game pixels, rebuilt whenever they move. Each block has a color and a number for its shader.
/// </summary>
public class PixelMesh
{
    private Mesh mesh;
    private readonly List<Vector3> corners = new();
    private readonly List<Color32> colors = new();
    private readonly List<Vector2> numbers = new();
    private readonly List<int> triangles = new();

    public void Create(MeshFilter filter)
    {
        mesh = new Mesh { indexFormat = IndexFormat.UInt32, hideFlags = HideFlags.HideAndDontSave };
        mesh.MarkDynamic();
        filter.sharedMesh = mesh;
    }

    public void Remove()
    {
        if (Application.isPlaying) Object.Destroy(mesh);
        else Object.DestroyImmediate(mesh);
    }

    public void Clear()
    {
        corners.Clear();
        colors.Clear();
        numbers.Clear();
        triangles.Clear();
    }

    // Pixels from the middle of the world
    public void AddBlock(Vector2Int bottomLeft, Vector2Int size, Color32 color, float number)
    {
        int corner = corners.Count;
        for (int i = 0; i < 4; i++)
        {
            corners.Add(new Vector3(bottomLeft.x + i % 2 * size.x, bottomLeft.y + i / 2 * size.y, 0f) * PixelScale.UnitsPerPixel);
            colors.Add(color);
            numbers.Add(new Vector2(number, 0f));
        }

        triangles.Add(corner);
        triangles.Add(corner + 2);
        triangles.Add(corner + 1);
        triangles.Add(corner + 1);
        triangles.Add(corner + 2);
        triangles.Add(corner + 3);
    }

    public void Upload()
    {
        mesh.Clear();
        mesh.SetVertices(corners);
        mesh.SetColors(colors);
        mesh.SetUVs(0, numbers);
        mesh.SetTriangles(triangles, 0);
    }
}
