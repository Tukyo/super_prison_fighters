using Unity.Netcode;

/// <summary>
/// Everything someone put in his cell. What can't show right now, like books without a shelf, stays in here.
/// </summary>
[System.Serializable]
public struct CellLook : INetworkSerializable
{
    public byte[] items; // By CellSlot: 0 for nothing, otherwise 1 + the number in its list
    public byte[] variants; // By CellSlot

    public static readonly int SlotCount = System.Enum.GetValues(typeof(CellSlot)).Length;

    public static CellLook CreateEmpty() { return new CellLook { items = new byte[SlotCount], variants = new byte[SlotCount] }; }

    public CellLook Copy() { return new CellLook { items = (byte[])items.Clone(), variants = (byte[])variants.Clone() }; }

    public void Set(CellSlot slot, int item, int variant)
    {
        items[(int)slot] = (byte)item;
        variants[(int)slot] = (byte)variant;
    }

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref items);
        serializer.SerializeValue(ref variants);
    }
}
