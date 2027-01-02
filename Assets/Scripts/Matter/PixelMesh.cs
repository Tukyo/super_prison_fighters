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
        float left = bottomLeft.x * PixelScale.UnitsPerPixel;
        float right = (bottomLeft.x + size.x) * PixelScale.UnitsPerPixel;
        float bottom = bottomLeft.y * PixelScale.UnitsPerPixel;
        float top = (bottomLeft.y + size.y) * PixelScale.UnitsPerPixel;
        corners.Add(new Vector3(left, bottom, 0f));
        corners.Add(new Vector3(right, bottom, 0f));
        corners.Add(new Vector3(left, top, 0f));
        corners.Add(new Vector3(right, top, 0f));

        Vector2 numberInShader = new(number, 0f);
        for (int i = 0; i < 4; i++)
        {
            colors.Add(color);
            numbers.Add(numberInShader);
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
