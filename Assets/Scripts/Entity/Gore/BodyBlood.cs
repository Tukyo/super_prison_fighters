using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The blood in a body, or in a piece of one, and the wounds it runs out of. Only the server has these.
/// </summary>
public class BodyBlood
{
    private struct Bleed
    {
        public BodySegment segment;
        public Vector2Int cell; // On the body's canvas
        public Vector2 direction; // In the drawing, so it turns with the segment
        public float volume; // In total
        public float age;
        public float owed; // Not enough for a drop yet
        public bool isEndless; // Goes on as a trickle
    }

    private readonly BloodConfig config;
    private readonly BloodMoonSettings bloodMoon; // For wounds that never stop
    private readonly List<Bleed> bleeds = new();
    private int blood;
    private int fullest = 1;
    private int capacity; // What a whole body of this size holds
    private readonly float bleedDuration; // Seconds until his wounds stop by themselves
    private float heartPhase;
    private readonly PlayerNetworkController bleeder; // Also once it's in a piece of him
    private PixelBody source; // Its own blood has to get off this first

    public int GetBlood() { return blood; }
    public bool IsBleeding() { return bleeds.Count > 0; }
    public void Refill() { blood = capacity; }

    public BodyBlood(BloodConfig newConfig, int volume, int newCapacity, float newBleedDuration, PlayerNetworkController newBleeder, BloodMoonSettings newBloodMoon)
    {
        bloodMoon = newBloodMoon;
        bleeder = newBleeder;
        config = newConfig;
        blood = volume;
        capacity = newCapacity;
        bleedDuration = newBleedDuration;
    }

    public void Gain(int volume) { blood = Mathf.Max(blood, Mathf.Min(GetMost(), blood + volume)); }

    // 1 for a body full of blood, 2 for twice his health
    public void SetFullest(int newFullest) { fullest = newFullest; }
    private int GetMost() { return capacity + GetHealthVolume(fullest - 1); }

    // Of what he can live without
    public void LoseShare(float share) { Lose(GetHealthVolume(share)); }

    // For something he does himself. It never kills him
    public void Lose(int volume)
    {
        int least = Mathf.CeilToInt(capacity * (1f - config.lethalLoss * 0.99f));
        blood = Mathf.Max(Mathf.Min(blood, least), blood - volume);
    }

    // The part of his health is out of 1. This can kill him
    public void Pay(float share) { blood = Mathf.Max(0, blood - GetHealthVolume(share)); }
    public int GetHealthVolume(float share) { return Mathf.RoundToInt(capacity * config.lethalLoss * share); }

    // 100 when full, 0 once he lost more than he can live without
    public float GetHealth()
    {
        if (capacity == 0) return 0f;

        float lost = 1f - blood / (float)capacity;
        return Mathf.Clamp(Mathf.Ceil(100f * (1f - lost / config.lethalLoss)), 0f, 100f * fullest);
    }

    /// <summary>
    /// The part that leaves with a cut-off piece. Losing it doesn't bring him closer to death, because he is that much smaller now.
    /// </summary>
    public BodyBlood TakeShare(int pixels, int totalPixels)
    {
        int takenBlood = blood * pixels / totalPixels;
        int takenCapacity = capacity * pixels / totalPixels;
        blood -= takenBlood;
        capacity -= takenCapacity;
        return new BodyBlood(config, takenBlood, takenCapacity, bleedDuration, bleeder, bloodMoon);
    }

    #region BLEEDING
    public float GetVolume(TornPixels torn)
    {
        return torn.flesh * config.fleshBleeding + torn.organs * config.organBleeding + torn.heart * config.heartBleeding;
    }

    /// <summary>
    /// Clothes torn out of a wound are soaked with its blood. They fly off with the first spray, so that's where it comes from, and the spurts
    /// stay as they are. Returns how much they took.
    /// </summary>
    public float SoakClothes(TornPixels torn, float volume)
    {
        float left = volume * config.burstShare;
        float soaked = 0f;
        BloodKind kind = BloodManager.GetKind(bleeder);
        for (int i = 0; i < torn.pixels.Count; i++)
        {
            MatterPixel pixel = torn.pixels[i];
            if (left < config.clothSoak || blood < config.clothSoak) return soaked;
            if (MatterColors.GetMaterial(pixel.color) != MaterialID.Cloth) continue;

            pixel.blood = (ushort)BloodAmount.Add(pixel.blood, config.clothSoak, kind);
            torn.pixels[i] = pixel;
            blood -= config.clothSoak;
            left -= config.clothSoak;
            soaked += config.clothSoak;
        }

        return soaked;
    }

    // Both sides of a cut bleed for the smaller one
    public float GetCutVolume(int piecePixels, int restPixels) { return Mathf.Min(piecePixels, restPixels) * config.severedBleeding; }

    /// <summary>
    /// Sprays the first part along with the bullet, and bleeds the rest back out where it came in.
    /// </summary>
    public void Open(PixelBody body, PixelPose pose, WoundData wound, Vector2 direction, float volume, float soaked, Vector2 center, Vector2 velocity, bool isEndless)
    {
        source = body;
        Vector2Int cell = new(wound.x, wound.y);
        if (!body.TryFindNearest(wound.segment, cell, out BodySegment segment, out Vector2Int nearest)) return;

        float burst = volume * config.burstShare;
        Vector2 point = center + PixelBody.GetDrawnPoint(segment, nearest + new Vector2(0.5f, 0.5f), pose);
        Spray(point, velocity, direction * config.burstSpeed.GetRandom(), config.burstSpread, Mathf.RoundToInt(Mathf.Max(0f, burst - soaked) / config.dropVolume));

        bleeds.Add(new Bleed
        {
            segment = segment,
            cell = nearest,
            direction = PixelBody.TurnIntoDrawing(pose, segment, -direction),
            volume = volume - burst,
            isEndless = isEndless
        });
    }

    /// <summary>
    /// All at once out of one spot, for a hit that doesn't open anything.
    /// </summary>
    public void Spit(PixelBody body, PixelPose pose, BodySegment segment, Vector2Int cell, Vector2 way, float volume, Vector2 center, Vector2 velocity)
    {
        source = body;
        if (!body.TryFindNearest(segment, cell, out BodySegment nearestSegment, out Vector2Int nearest)) return;

        Vector2 point = center + PixelBody.GetDrawnPoint(nearestSegment, nearest + new Vector2(0.5f, 0.5f), pose);
        Spray(point, velocity, way * config.spitSpeed.GetRandom(), config.burstSpread, Mathf.RoundToInt(volume / config.dropVolume));
    }

    // After it lost pixels, so nothing bleeds from thin air
    public void MoveBleeds(PixelBody body)
    {
        for (int i = bleeds.Count - 1; i >= 0; i--)
        {
            Bleed bleed = bleeds[i];
            if (body.TryFindNearest(bleed.segment, bleed.cell, out bleed.segment, out bleed.cell)) bleeds[i] = bleed;
            else bleeds.RemoveAt(i);
        }
    }

    /// <summary>
    /// Blood gathers behind a wound and leaves as one strand with every beat of the heart. Without one it runs out by itself.
    /// </summary>
    public void Run(PixelPose pose, Vector2 center, Vector2 velocity, bool isAlive, float deltaTime)
    {
        bool isBeating = isAlive && Beat(deltaTime);
        float pressure = capacity == 0 ? 0f : blood / (float)capacity;
        float speed = isAlive ? Mathf.Lerp(config.spurtSpeed.Min, config.spurtSpeed.Max, pressure) : config.spurtSpeed.Min;

        int trickles = 0;
        for (int i = bleeds.Count - 1; i >= 0; i--)
        {
            Bleed bleed = bleeds[i];
            bleed.age += deltaTime;
            bool isTrickling = isAlive && bleed.isEndless && bleed.age >= bleedDuration;
            bool isOver = !isTrickling && bleed.age >= bleedDuration;
            float left = Mathf.Max(0f, 1f - bleed.age / bleedDuration); // Stopping sooner also saves blood, because it doesn't run any faster
            bleed.owed += 2f * bleed.volume / config.bleedDuration * left * pressure * deltaTime;
            if (isTrickling && trickles++ < bloodMoon.mostWounds) bleed.owed += bloodMoon.bleeding * deltaTime;

            int drops = Mathf.FloorToInt(bleed.owed / config.dropVolume);
            bool isRunning = !isAlive && drops >= config.runLength;
            if (drops > 0 && (isBeating || isRunning || isOver))
            {
                bleed.owed -= drops * config.dropVolume;
                Vector2 point = center + PixelBody.GetDrawnPoint(bleed.segment, bleed.cell + new Vector2(0.5f, 0.5f), pose);
                Spray(point, velocity, PixelBody.TurnFromDrawing(pose, bleed.segment, bleed.direction) * speed, config.spurtSpread, drops);
            }

            if (isOver) bleeds.RemoveAt(i);
            else bleeds[i] = bleed;
        }
    }

    // For something that was shot to nothing
    public void SprayAll(Vector2 point, Vector2 velocity) { Spray(point, Vector2.zero, velocity, config.burstSpread, blood / config.dropVolume); }

    // True on every beat. It races as he runs low
    private bool Beat(float deltaTime)
    {
        float rate = Mathf.Lerp(config.heartRate.Max, config.heartRate.Min, GetHealth() / 100f);
        heartPhase += rate / 60f * deltaTime;
        if (heartPhase < 1f) return false;

        heartPhase -= 1f;
        return true;
    }

    // As strands that each go their own way. Never more than there is
    private void Spray(Vector2 point, Vector2 bodyVelocity, Vector2 sprayed, float spread, int drops)
    {
        drops = Mathf.Min(drops, blood / config.dropVolume);
        blood -= drops * config.dropVolume;
        Vector2 across = new(-sprayed.y, sprayed.x);

        while (drops > 0)
        {
            int length = Mathf.Min(drops, Random.Range(config.strandLength / 2, config.strandLength + 1));
            drops -= length;
            Vector2 strand = sprayed * Random.Range(0.6f, 1f) + across * Random.Range(-spread, spread);
            BloodManager.Instance.AddSpurt(point, bodyVelocity + strand, length, new BloodOrigin { body = source, bleeder = bleeder });
        }
    }
    #endregion
}
