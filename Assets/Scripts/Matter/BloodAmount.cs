// What blood can be. Shaders and pixels keep these as numbers
public enum BloodKind : byte
{
    Blood,
    Acid,
    Poison // Of someone with the plague
}

/// <summary>
/// The blood a pixel holds: how many milliliters, and which kind. Both in one number, so it goes wherever the pixel goes. Whatever
/// soaked in last decides.
/// </summary>
public static class BloodAmount
{
    public const int Most = 16383; // Milliliters
    private const int KindBits = 14; // Where the kind starts

    public static int GetVolume(uint held) { return (int)(held & Most); }
    public static BloodKind GetKind(uint held) { return (BloodKind)(held >> KindBits & 3); }

    // Less than nothing takes some away
    public static uint Add(uint held, int volume, BloodKind kind)
    {
        uint left = (uint)UnityEngine.Mathf.Clamp(GetVolume(held) + volume, 0, Most);
        return left == 0 ? 0 : left | (uint)kind << KindBits;
    }

    // How full a pixel looks, for the shaders: up to 127 is blood, then 64 steps for acid and 64 for poison. See Blood_Include
    public static byte GetShare(uint held, int capacity)
    {
        BloodKind kind = GetKind(held);
        int steps = kind == BloodKind.Blood ? 127 : 63;
        int first = kind == BloodKind.Blood ? 0 : kind == BloodKind.Acid ? 128 : 192;
        return (byte)(first + UnityEngine.Mathf.Min(steps, GetVolume(held) * steps / capacity));
    }
}
