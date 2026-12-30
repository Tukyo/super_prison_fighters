using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Stops light like the level does, but nothing else. Its position is its bottom left corner.
/// </summary>
public class LightWall : MonoBehaviour
{
    [SerializeField] private Vector2Int size; // Pixels

    public static readonly List<LightWall> All = new();
    public static int Version { get; private set; } // Goes up whenever a wall comes or goes

    public RectInt GetArea() { return new RectInt(Vector2Int.RoundToInt((Vector2)transform.position / PixelScale.UnitsPerPixel), size); }

    void OnEnable()
    {
        All.Add(this);
        Version++;
    }

    void OnDisable()
    {
        All.Remove(this);
        Version++;
    }
}
