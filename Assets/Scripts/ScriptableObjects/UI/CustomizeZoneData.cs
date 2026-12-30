using UnityEngine;

/// <summary>
/// One part of the body you can pick in Customize: what there is to change, and how the camera looks at it.
/// </summary>
[CreateAssetMenu(fileName = "CustomizeZoneData", menuName = "Scriptable Objects/UI/CustomizeZoneData")]
public class CustomizeZoneData : ScriptableObject
{
    [System.Serializable]
    public struct Tab
    {
        public string label; // Up to 6 letters fit
        public LookSlot slot;
        public LookColor color; // What the paint under the photos changes
        public ShownClothes clothes; // Off, for what is under them
        public Vector2Int photoCorner; // Bottom left of what the photos show, on the body's canvas
    }

    public BodySegment[] segments; // What lights up
    public Tab[] tabs;

    [Header("Camera")]
    public Vector2 viewCenter; // Pixels from the middle of the world
    public float viewZoom = 10f;
}
