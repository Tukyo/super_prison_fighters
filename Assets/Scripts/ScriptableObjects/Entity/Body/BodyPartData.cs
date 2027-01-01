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
    [Min(0)] public int price; // Cigarettes. 0 is free for everyone. A piece for the legs is bought once for both, by the price of the front one
    public MaterialID material = MaterialID.Cloth; // How it flies once it's shot off
    public IntRange hiddenHairRows; // For hats: rows of the canvas where hair is inside it, up to but not including the last

    // His hair, hats and masks always stay on
    public static bool IsOff(Piece piece, ShownClothes clothes)
    {
        if (piece.segment == BodySegment.Head || clothes == ShownClothes.All) return false;
        if (piece.layer == BodyLayer.Suit) return true;
        return clothes == ShownClothes.Nothing && (piece.layer == BodyLayer.Accessory || piece.layer == BodyLayer.Undergarments);
    }
}
