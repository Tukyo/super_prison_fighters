using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Blood that hangs weightless in the air for a moment, and then gets sucked into someone. Every machine shows its own, and the server
/// counts what arrives. None of it lands anywhere, because he drinks all of it.
/// </summary>
public class BloodStream
{
    private struct Blob
    {
        public Vector2 place; // Units
        public Vector2 velocity;
        public float pulledAt;
        public float shade;
    }

    private const float ArriveReach = 0.4f; // Units
    private const float LongestTime = 2.5f; // Seconds, if it can't get there

    private readonly PlayerNetworkController drinker;
    private readonly List<Blob> blobs = new();
    private readonly float volume; // Milliliters for each of them
    private readonly float endsAt;
    private readonly bool isAcid;

    public bool IsOver() { return blobs.Count == 0; }

    public BloodStream(Vector2 place, Vector2 way, PlayerNetworkController newDrinker, int count, float totalVolume, bool newIsAcid)
    {
        const int strings = 5; // They hang together in, one after the other

        drinker = newDrinker;
        isAcid = newIsAcid;
        volume = totalVolume / count;
        endsAt = Time.time + LongestTime;
        for (int i = 0; i < count; i++)
        {
            float along = (i / strings + 0.5f) / (count / (float)strings);
            float angle = (i % strings - (strings - 1) * 0.5f) * 24f + Random.Range(-4f, 4f);
            blobs.Add(new Blob
            {
                place = place + Random.insideUnitCircle * 0.1f,
                velocity = Quaternion.Euler(0f, 0f, angle) * way * Mathf.Lerp(2f, 15f, along),
                pulledAt = Time.time + Mathf.Lerp(0.62f, 0.38f, along),
                shade = Random.value
            });
        }
    }

    public void Update(float deltaTime, bool isServer)
    {
        bool isThere = drinker != null && drinker.IsSpawned;
        if (!isThere || Time.time > endsAt)
        {
            blobs.Clear();
            return;
        }

        Vector2 mouth = (Vector2)drinker.transform.position + Vector2.up * 0.35f;
        int arrived = 0;
        for (int i = blobs.Count - 1; i >= 0; i--)
        {
            Blob blob = blobs[i];
            Vector2 way = mouth - blob.place;
            if (Time.time < blob.pulledAt) Float(ref blob, deltaTime);
            else
            {
                float pulled = Time.time - blob.pulledAt;
                blob.velocity = Vector2.Lerp(blob.velocity, way.normalized * (5f + pulled * 45f), 1f - Mathf.Exp(-9f * deltaTime));
            }

            blob.place += blob.velocity * deltaTime;
            blobs[i] = blob;
            if (Time.time < blob.pulledAt || way.magnitude > ArriveReach + blob.velocity.magnitude * deltaTime) continue;

            blobs.RemoveAt(i);
            arrived++;
        }

        if (isServer && arrived > 0) drinker.GetDamageController().Drink(volume * arrived);
    }

    // Weightless: it slows down and sways
    private static void Float(ref Blob blob, float deltaTime)
    {
        blob.velocity *= Mathf.Exp(-5f * deltaTime);
        blob.velocity += new Vector2(Mathf.Sin(Time.time * 5f + blob.place.y * 3f), Mathf.Cos(Time.time * 4f + blob.place.x * 3f)) * (2.5f * deltaTime);
    }

    public void Draw(BloodWave wave)
    {
        foreach (Blob blob in blobs)
        {
            Vector2Int pixel = Vector2Int.FloorToInt(blob.place / PixelScale.UnitsPerPixel);
            wave.Add(pixel, blob.shade, isAcid);
            wave.Add(pixel + Vector2Int.right, blob.shade, isAcid);
        }
    }
}
