/// <summary>
/// How one single weapon is painted, packed into one number: 4 bits for each zone of its look. 0 is plain, otherwise 1 + the paint's place in
/// the zone's list.
/// </summary>
public static class WeaponPaint
{
    public const int MostZones = 8;

    private const int BitsPerZone = 4;
    private const uint Mask = (1u << BitsPerZone) - 1;

    public static int Get(uint paint, int zone) { return (int)((paint >> (zone * BitsPerZone)) & Mask); }

    public static uint Set(uint paint, int zone, int number)
    {
        int shift = zone * BitsPerZone;
        return (paint & ~(Mask << shift)) | ((uint)number << shift);
    }
}
