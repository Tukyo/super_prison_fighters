using UnityEngine;

/// <summary>
/// Holds the level as pixels, for everything that lands on it.
/// </summary>
public class LevelManager : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private LayerMask solidLayers;

    private static LevelPixels pixels;

    // Whoever asks first builds it, because the order managers start in isn't fixed
    public static LevelPixels GetPixels()
    {
        pixels ??= new LevelPixels(FindAnyObjectByType<LevelManager>().solidLayers);
        return pixels;
    }

    void OnDestroy() { pixels = null; }
}
