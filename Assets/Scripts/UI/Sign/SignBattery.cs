using UnityEngine;

/// <summary>
/// How long he can keep going. It sparks while it drains, and blinks when it's nearly empty.
/// </summary>
public class SignBattery
{
    private const int Border = 3; // Pixels of metal at each end
    private const int Pole = 3; // The tip that sticks out on the right
    private const float SparkMemory = 0.15f; // Seconds

    private readonly PlayerSignConfig config;
    private readonly Vector2Int corner; // Bottom left

    private float share = 1f;
    private float sparksUntil;

    public SignBattery(PlayerSignConfig newConfig, Vector2Int newCorner)
    {
        config = newConfig;
        corner = newCorner;
    }

    public void Update(float newShare)
    {
        if (newShare < share) sparksUntil = Time.time + SparkMemory;
        share = newShare;
    }

    public void Draw(PixelCanvas canvas)
    {
        canvas.Draw(config.battery, corner.x, corner.y, 1f);

        bool isOff = share < config.blinksBelow && (int)(Time.time * config.blinkSpeed) % 2 == 1;
        if (!isOff) DrawCharge(canvas);
        if (Time.time < sparksUntil) DrawSparks(canvas);
    }

    private void DrawCharge(PixelCanvas canvas)
    {
        ChargeColors colors = config.GetCharge(share);
        int length = config.battery.size.x - Border * 2 - Pole;
        int height = config.battery.size.y;
        int end = Mathf.RoundToInt(share * length);

        for (int x = 0; x < end; x++)
        {
            for (int y = 1; y < height - 1; y++)
            {
                int fromTop = height - 1 - y;
                Color32 color = fromTop == 1 || x == end - 1 ? colors.bright : fromTop <= 6 ? colors.light : fromTop <= 9 ? colors.mid : colors.dark;
                if (IsMark(x, y, length)) color = new Color32(20, 22, 28, 255);
                else if (IsWorn(x, fromTop)) color = PixelCanvas.Shade(color, 0.6f);
                canvas.Set(corner.x + Border + x, corner.y + y, color);
            }
        }
    }

    // Its minus and plus
    private static bool IsMark(int x, int y, int length)
    {
        const int middle = 6;
        bool isMinus = y == middle && x >= 3 && x < 8;
        bool isPlus = (y == middle && x >= length - 9 && x < length - 4) || (x == length - 7 && Mathf.Abs(y - middle) <= 2);
        return isMinus || isPlus;
    }

    private static bool IsWorn(int x, int fromTop) { return x * 13 % 17 == 5 && fromTop == 3 + x * 7 % 7; }

    private void DrawSparks(PixelCanvas canvas)
    {
        Random.State before = Random.state; // The same sparks for a few frames, without touching anyone else's luck
        Random.InitState((int)(Time.time * 14f));

        Vector2Int tip = corner + new Vector2Int(config.battery.size.x, config.battery.size.y / 2);
        for (int i = 0; i < 3; i++)
        {
            Vector2Int place = tip + new Vector2Int(Random.Range(0, 4), Random.Range(-5, 6));
            canvas.Set(place.x, place.y, Random.value < 0.5f ? config.brightSparkColor : config.sparkColor);
        }

        Random.state = before;
    }
}
