using Unity.Netcode;
using UnityEngine;

public enum MagazineKind : byte
{
    Light,
    Heavy
}

// What he carries besides the weapon in his hands
public struct InventoryState : INetworkSerializable
{
    public byte lightMagazines;
    public byte heavyMagazines;

    public readonly int Count(MagazineKind kind) { return kind == MagazineKind.Light ? lightMagazines : heavyMagazines; }

    public void Add(MagazineKind kind, int amount)
    {
        if (kind == MagazineKind.Light) lightMagazines = (byte)(lightMagazines + amount);
        else heavyMagazines = (byte)(heavyMagazines + amount);
    }

    public readonly bool IsSame(InventoryState other) { return lightMagazines == other.lightMagazines && heavyMagazines == other.heavyMagazines; }

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref lightMagazines);
        serializer.SerializeValue(ref heavyMagazines);
    }
}

[System.Serializable]
public struct MagazineRules
{
    public MagazineKind kind;
    public int start; // He has this many at first, and again after dying
    public int most;

    [Header("Looks")]
    public ItemLookData floorLook;
    public LoosePieceData beltPiece;
    public ArenaPieceData icon; // On the sign

    [Header("Sound")]
    public SoundID dropSound; // Each time a full one hits the level
    [Range(0.5f, 2f)] public float dropPitch; // So a heavy one can sound heavier with the same takes
}

/// <summary>
/// What a player can carry on his belt, and how much of it.
/// </summary>
[CreateAssetMenu(fileName = "InventoryConfig", menuName = "Scriptable Objects/Combat/InventoryConfig")]
public class InventoryConfig : ScriptableObject
{
    public MagazineRules[] magazines; // One for each kind
    public int secondOnBelt = 3; // From this many on, two of them hang on his belt

    public MagazineRules Get(MagazineKind kind)
    {
        foreach (MagazineRules rules in magazines)
        {
            if (rules.kind == kind) return rules;
        }

        Debug.LogError("No rules for magazine: " + kind);
        return default;
    }

    public InventoryState GetStart()
    {
        InventoryState state = new();
        foreach (MagazineRules rules in magazines) state.Add(rules.kind, rules.start);
        return state;
    }

    public bool HasRoom(InventoryState state, MagazineKind kind) { return state.Count(kind) < Get(kind).most; }
}
