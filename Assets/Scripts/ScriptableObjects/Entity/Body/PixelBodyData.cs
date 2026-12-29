using UnityEngine;

// Front to back. A segment is a group of pixels that moves together; damage ignores them
public enum BodySegment
{
    Hand_Front,
    Forearm_Front,
    Upper_Arm_Front,
    Weapon,
    Head,
    Torso,
    Neck,
    Thigh_Front,
    Shin_Front,
    Foot_Front,
    Thigh_Back,
    Shin_Back,
    Foot_Back,
    Upper_Arm_Back,
    Forearm_Back,
    Hand_Back
}

// Each ramp is four shades of one material, dark to light. The fixed details come after these
public enum PixelRamp
{
    Jumpsuit,
    Skin,
    Detail,
    Hair,
    Shoes,
    Undergarments,
    Metal,
    Grip,
    Muscle,
    Bone,
    Brain,
    Gut,
    Liver,
    Lung,
    Heart,
    Gloves,
    Tattoos,
    Hair_Accessory,
    Face_Accessory,
    Torso_Accessory,
    Front_Leg_Accessory,
    Back_Leg_Accessory,
    Hand_Accessory
}

// The numbers are how drawings store them; PixelBody knows which lies over which
public enum BodyLayer
{
    Skin = 0, // And tattoos, faces, weapons
    Muscle = 1,
    Bone = 2, // And organs
    Accessory = 3,
    Suit = 4, // And hair, shoes, gloves
    Undergarments = 5
}

/// <summary>
/// One swappable part of a body, or a weapon held in its hands. A pixel is 0 when empty, otherwise 1 + ramp * 4 + shade.
/// </summary>
[CreateAssetMenu(fileName = "PixelBodyData", menuName = "Scriptable Objects/Entity/Body/PixelBodyData")]
public class PixelBodyData : ScriptableObject
{
    [System.Serializable]
    public struct Piece
    {
        public BodyLayer layer;
        public BodySegment segment;
        public RectInt area; // Where it sits on the body's canvas, from the bottom left
        public byte[] pixels; // Row by row from the bottom
    }

    public Piece[] pieces;
    public Piece[] frontPieces; // The same, seen from the front
}
