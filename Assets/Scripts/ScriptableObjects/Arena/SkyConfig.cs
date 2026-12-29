using UnityEngine;

// How the world is lit at one hour. In between, it blends
[System.Serializable]
public struct SkyHour
{
    public float hour;
    public Color top;
    public Color bottom;
    public Color ambient; // Light that gets everywhere
    [ColorUsage(false, true)] public Color beam; // What falls in through windows
    [Range(0f, 1f)] public float lamps; // How strong lamps are next to the daylight
    [Range(0f, 1f)] public float stars;
}

[CreateAssetMenu(fileName = "SkyConfig", menuName = "Scriptable Objects/Arena/SkyConfig")]
public class SkyConfig : ScriptableObject
{
    [Header("Time")]
    [Range(0f, 24f)] public float startHour = 3.8f;
    public float hoursPerMinute = 0.25f; // 0 keeps it at the start hour

    [Header("Sky")]
    public SkyHour[] hours; // In order
    public Color moonColor = new(0.89f, 0.9f, 0.86f);
    public Color sunColor = new(1f, 0.93f, 0.7f);
    public Vector2Int path = new(420, 224); // Pixels sun and moon travel: from the middle to each side, and up
    public int lowest = 60; // Pixels above the middle where they rise and set

    [Header("Windows")]
    public float mostSlant = 0.75f; // Pixels sideways for each pixel down, when they rise and set
    [Range(0f, 1f)] public float throughBars = 0.35f; // Part of the light that gets out to the fighters
}
