using Unity.Netcode;
using UnityEngine;

// What a prisoner can color
public enum LookColor
{
    Skin,
    Hair,
    Jumpsuit,
    Undergarments,
    Shoes,
    Gloves,
    Tattoos,
    Hair_Accessory,
    Face_Accessory,
    Torso_Accessory,
    Front_Leg_Accessory,
    Back_Leg_Accessory,
    Hand_Accessory
}

// What of it shows, for looking at what's under his clothes
public enum ShownClothes { All, No_Suit, Nothing }

/// <summary>
/// Everything one prisoner picked. It never changes how hard he is to hit or to kill.
/// </summary>
[System.Serializable]
public struct PrisonerLook : INetworkSerializable
{
    public byte[] parts; // By LookSlot: the piece's number in the registry, 0 for nothing
    public Color32[] colors; // By LookColor

    public static readonly int SlotCount = System.Enum.GetValues(typeof(LookSlot)).Length;
    public static readonly int ColorCount = System.Enum.GetValues(typeof(LookColor)).Length;

    public static bool IsRequired(LookSlot slot)
    {
        return slot == LookSlot.Face || slot == LookSlot.Torso || slot == LookSlot.Front_Leg || slot == LookSlot.Back_Leg;
    }

    private static bool IsAccessory(LookSlot slot) { return slot >= LookSlot.Torso_Accessory && slot <= LookSlot.Hair_Accessory; }

    public static PrisonerLook CreateRandom(PlayerLookConfig config)
    {
        PrisonerLook look = new() { parts = new byte[SlotCount], colors = new Color32[ColorCount] };
        for (int i = 0; i < SlotCount; i++)
        {
            LookSlot slot = (LookSlot)i;
            float bareChance = IsRequired(slot) ? 0f : IsAccessory(slot) || slot >= LookSlot.Face_Tattoo ? config.bareChance : 0.12f;
            look.parts[i] = Random.value < bareChance ? (byte)0 : (byte)Random.Range(1, config.parts.Count(slot) + 1);
        }

        for (int i = 0; i < ColorCount; i++) look.colors[i] = Pick(config.accessoryColors);
        look.colors[(int)LookColor.Skin] = Pick(config.skinColors);
        look.colors[(int)LookColor.Hair] = Pick(config.hairColors);
        look.colors[(int)LookColor.Jumpsuit] = Pick(config.jumpsuitColors);
        look.colors[(int)LookColor.Undergarments] = Pick(config.undergarmentColors);
        look.colors[(int)LookColor.Tattoos] = Pick(config.tattooColors);
        return look;
    }

    private static Color32 Pick(Color[] from) { return from[Random.Range(0, from.Length)]; }

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref parts);
        serializer.SerializeValue(ref colors);
    }
}
