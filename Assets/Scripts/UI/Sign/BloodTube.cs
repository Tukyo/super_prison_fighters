using UnityEngine;

/// <summary>
/// A glass tube with as much blood as he can still lose. It tilts when he changes speed, and leaks while he bleeds.
/// </summary>
public class BloodTube
{
    private const int Cap = 4; // Pixels of metal at each end
    private const int GlassLight = 10; // The row that shines, from the bottom
    private const float BleedMemory = 0.4f; // Seconds it keeps leaking after the last loss

    private readonly PlayerSignConfig config;
    private readonly Vector2Int corner; // Bottom left

    private float share;
    private float lastHealth = 1f;
    private float tilt;
    private float tiltSpeed;
    private float slowSpeed; // His own speed, following behind
    private float bleedsUntil;

    public BloodTube(PlayerSignConfig newConfig, Vector2Int newCorner)
    {
        config = newConfig;
        corner = newCorner;
    }

    public void Update(float health, float speed, float deltaTime)
    {
        const float hit = 0.02f; // Losing this much at once is a hit

        float lost = lastHealth - health;
        if (lost > 0f) bleedsUntil = Time.time + BleedMemory;
        if (lost > hit) tiltSpeed += Random.value < 0.5f ? -config.hitPush : config.hitPush;
        lastHealth = health;

        share = Mathf.Lerp(share, health, 1f - Mathf.Exp(-config.bloodSpeed * deltaTime));
        slowSpeed = Mathf.Lerp(slowSpeed, speed, 1f - Mathf.Exp(-3f * deltaTime));

        float wanted = (speed - slowSpeed) * config.sloshPush;
        float step = Mathf.Min(deltaTime, 0.02f);
        tiltSpeed += ((wanted - tilt) * config.stiffness - tiltSpeed * config.calming) * step;
        tilt = Mathf.Clamp(tilt + tiltSpeed * step, -2f, 2f);
    }

    public void Draw(PixelCanvas canvas)
    {
        canvas.Draw(config.tube, corner.x, corner.y, 1f);

        int length = config.tube.size.x - Cap * 2;
        int height = config.tube.size.y;
        float front = share * length;

        for (int y = 1; y < height - 1; y++)
        {
            float lean = tilt * (height / 2 - y) * 0.8f + Mathf.Sin(Time.time * 7f + y * 0.9f) * (0.35f + Mathf.Abs(tilt) * 0.5f);
            float edge = share <= 0.001f ? 0f : Mathf.Clamp(front + lean, 0f, length);
            for (int x = 0; x < edge; x++)
            {
                Color32 color = x > edge - 2f ? config.bloodFront : GetColor(y, height);
                bool isShining = y == GlassLight && x > 1 && x < length * 2 / 3;
                canvas.Set(corner.x + Cap + x, corner.y + y, isShining ? Color32.Lerp(color, Color.white, x < length / 2 ? 0.4f : 0.2f) : color);
            }
        }

        DrawExtra(canvas, (share - 1f) * length, length, height);
        DrawBubbles(canvas, Mathf.Min(front, length));
        if (Time.time < bleedsUntil) DrawDrops(canvas);
    }

    // With the Blood Bag synergy he has more than one tube of it, like the health of a boss. Each one lies over the last
    private void DrawExtra(PixelCanvas canvas, float extra, int length, int height)
    {
        for (int layer = 0; extra > 0.5f; layer++, extra -= length)
        {
            for (int y = 1; y < height - 1; y++)
            {
                float edge = Mathf.Min(length, extra + Mathf.Sin(Time.time * 7f + y * 0.9f) * 0.5f);
                for (int x = 0; x < edge; x++)
                {
                    Color32 bright = layer % 2 == 0 ? new Color32(255, 120, 60, 255) : new Color32(255, 90, 190, 255);
                    canvas.Set(corner.x + Cap + x, corner.y + y, Color32.Lerp(GetColor(y, height), bright, x > edge - 2f ? 0.9f : 0.5f));
                }
            }
        }
    }

    private Color32 GetColor(int y, int height)
    {
        int fromTop = height - 1 - y;
        if (fromTop <= 2) return config.bloodTop;
        if (fromTop == 3) return config.bloodLight;
        return fromTop >= 9 ? config.bloodBottom : config.bloodMid;
    }

    private void DrawBubbles(PixelCanvas canvas, float front)
    {
        if (front < 6f) return;

        for (int i = 0; i < 5; i++)
        {
            int x = (int)((i * 13 + Time.time * (5 + i)) % front);
            int y = 4 + (i * 3 + (int)(Time.time * 3f + i)) % 5;
            if (x < front - 5f) canvas.Set(corner.x + Cap + x, corner.y + y, config.bubbleColor);
        }
    }

    private void DrawDrops(PixelCanvas canvas)
    {
        for (int i = 0; i < 2; i++)
        {
            float fall = Mathf.Repeat(Time.time * 1.7f + i * 0.5f, 1f);
            canvas.Set(corner.x + config.tube.size.x - 3 + i, corner.y + 1 - (int)(fall * fall * 8f), config.bloodTop);
        }
    }
}
