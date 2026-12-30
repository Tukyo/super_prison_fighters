using UnityEngine;

/// <summary>
/// What the title's plate breaks out of the wall, and where it bleeds. Places are pixels from the middle of the world.
/// </summary>
[CreateAssetMenu(fileName = "TitleStampData", menuName = "Scriptable Objects/UI/TitleStampData")]
public class TitleStampData : ScriptableObject
{
    // A chunk of the wall, or a bit of the plate
    [System.Serializable]
    public struct Rubble
    {
        public Vector2Int place; // Its first pixel
        public byte[] offsets; // As in ClumpData
        public uint[] colors; // As in MatterColors
    }

    [System.Serializable]
    public struct BloodSpot
    {
        public Vector2Int place;
        public int reach; // Pixels
        public int drops;
    }

    public BloodSpot[] bloodSpots;
    public Vector2Int[] runs; // Where lines of blood start running down the plate
    [HideInInspector] public Rubble[] rubble; // Biggest first, so dust fills what's between
}
