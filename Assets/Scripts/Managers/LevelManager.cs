using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Holds the level as pixels, for everything that lands on it.
/// </summary>
public class LevelManager : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private LayerMask solidLayers;

    [Header("References")]
    [SerializeField] private Transform[] spawnPoints; // None in the menu

    private static LevelPixels pixels;

    // Whoever asks first builds it, because the order managers start in isn't fixed
    public static LevelPixels GetPixels()
    {
        pixels ??= new LevelPixels(FindAnyObjectByType<LevelManager>().solidLayers);
        return pixels;
    }

    public static Vector2 GetSpawnPoint(int index)
    {
        Transform[] points = FindAnyObjectByType<LevelManager>().spawnPoints;
        return points[index % points.Length].position;
    }

    public static List<Vector2> ListSpawnPoints()
    {
        List<Vector2> places = new();
        foreach (Transform point in FindAnyObjectByType<LevelManager>().spawnPoints) places.Add(point.position);
        return places;
    }

    public static Vector2 GetRandomSpawnPoint() { return GetSpawnPoint(Random.Range(0, 1000)); }

    void OnDestroy() { pixels = null; }
}
