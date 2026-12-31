/// <summary>
/// The blood a pixel holds: how many milliliters, and whether it's acid. Both in one number, so it goes wherever the pixel goes. Whatever
/// soaked in last decides.
/// </summary>
public static class BloodAmount
{
    public const int Most = 32767; // Milliliters
    private const uint Acid = 32768;

    public static int GetVolume(uint held) { return (int)(held & Most); }
    public static bool IsAcid(uint held) { return (held & Acid) != 0; }

    // Less than nothing takes some away
    public static uint Add(uint held, int volume, bool isAcid)
    {
        uint left = (uint)UnityEngine.Mathf.Clamp(GetVolume(held) + volume, 0, Most);
        return left == 0 ? 0 : left | (isAcid ? Acid : 0);
    }

    // How full a pixel looks, for the shaders: 127 is all the way, and acid is 128 more. See Blood_Include
    public static byte GetShare(uint held, int capacity)
    {
        int share = UnityEngine.Mathf.Min(127, GetVolume(held) * 127 / capacity);
        return (byte)(IsAcid(held) ? share + 128 : share);
    }
}
