using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Lets the sun or moon in, into the cell and out through its bars. Sits on the window piece.
/// </summary>
public class ArenaWindow : MonoBehaviour
{
    [SerializeField] private int heightAboveFloor = 57; // Pixels

    public static readonly List<ArenaWindow> All = new();

    private static readonly Vector2 GlassBottom = new(11f, 2f); // Its middle, in pixels from the piece's corner

    // Pixel in the world, then how far light falls
    public Vector3 GetPlace()
    {
        Vector2 glass = (Vector2)transform.position / PixelScale.UnitsPerPixel + GlassBottom;
        return new Vector3(glass.x, glass.y, heightAboveFloor + GlassBottom.y);
    }

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }
}
