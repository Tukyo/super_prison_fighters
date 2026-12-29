using UnityEngine;

// What a prisoner can pick. Later ones are drawn over earlier ones in the same layer
public enum LookSlot
{
    Hair,
    Face,
    Torso, // How the jumpsuit is worn
    Shirt,
    Front_Leg,
    Back_Leg,
    Hands,
    Feet,
    Torso_Accessory,
    Front_Leg_Accessory,
    Back_Leg_Accessory,
    Hand_Accessory,
    Face_Accessory,
    Hair_Accessory,
    Face_Tattoo,
    Arm_Tattoo,
    Chest_Tattoo,
    Leg_Tattoo
}

/// <summary>
/// One piece of a prisoner's look, such as a mohawk or a pair of boots.
/// </summary>
[CreateAssetMenu(fileName = "BodyPartData", menuName = "Scriptable Objects/Entity/Body/BodyPartData")]
public class BodyPartData : PixelBodyData
{
    public LookSlot slot;
    public string label;
    public SurfaceID material = SurfaceID.Cloth; // How it flies once it's shot off
    public IntRange hiddenHairRows; // For hats: rows of the canvas where hair is inside it, up to but not including the last
}
