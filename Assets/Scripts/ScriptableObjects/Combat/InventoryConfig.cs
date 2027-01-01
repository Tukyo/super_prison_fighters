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
    public WeaponID tool; // Only one kind at a time
    public byte tools; // How many of them, 4 at most
    public uint toolPaints; // 8 bits for each of them

    private const int PaintBits = 8;

    public readonly int Count(MagazineKind kind) { return kind == MagazineKind.Light ? lightMagazines : heavyMagazines; }

    public void Add(MagazineKind kind, int amount)
    {
        if (kind == MagazineKind.Light) lightMagazines = (byte)(lightMagazines + amount);
        else heavyMagazines = (byte)(heavyMagazines + amount);
    }

    public void AddTool(WeaponID id, byte paint)
    {
        int shift = tools * PaintBits;
        toolPaints = (toolPaints & ~(255u << shift)) | ((uint)paint << shift);
        tool = id;
        tools++;
    }

    // The last one he got. Returns its paint
    public byte TakeTool()
    {
        tools--;
        return GetToolPaint(tools);
    }

    public readonly byte GetToolPaint(int index) { return (byte)(toolPaints >> (index * PaintBits)); }

    public readonly bool HasSameTools(InventoryState other) { return tools == other.tools && (tools == 0 || tool == other.tool && toolPaints == other.toolPaints); }
    public readonly bool IsSame(InventoryState other) { return lightMagazines == other.lightMagazines && heavyMagazines == other.heavyMagazines && HasSameTools(other); }

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref lightMagazines);
        serializer.SerializeValue(ref heavyMagazines);
        serializer.SerializeValue(ref tools);
        if (tools == 0) return;

        serializer.SerializeValue(ref tool);
        serializer.SerializeValue(ref toolPaints);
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
