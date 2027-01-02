using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Loose pixels that are only there for a moment: the streak behind a big swing, dust and a flash. Everyone makes their own.
/// </summary>
[RequireComponent(typeof(MeshFilter))]
[RequireComponent(typeof(MeshRenderer))]
public class SwingTrail : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private float streakTime = 0.11f; // Seconds a pixel of it stays
    [SerializeField] private float dustTime = 0.35f;
    [SerializeField] private Color32 dustColor = new(150, 140, 130, 255);
    [SerializeField] private Color32 flashColor = new(255, 246, 207, 255);

    private struct Speck
    {
        public Vector2 place; // Pixels
        public Vector2 velocity; // Pixels per second
        public Color32 color;
        public float bornAt;
        public float life;
        public bool isStreak;
    }

    private readonly List<Speck> specks = new();
    private readonly PixelMesh mesh = new();
    private Vector2 lastRoot;
    private Vector2 lastTip;
    private bool hasLast;
    private bool isReady;
    private bool isEmpty;

    public void Initialize()
    {
        if (!isReady) mesh.Create(GetComponent<MeshFilter>());
        isReady = true;
        specks.Clear();
        hasLast = false;
        isEmpty = false;
    }

    void OnDestroy()
    {
        if (isReady) mesh.Remove();
    }

    public void StartStreak() { hasLast = false; }

    // Fills what the edge went over since the last frame
    public void AddStreak(Vector2 root, Vector2 tip, Color32 color)
    {
        const int across = 14;

        Vector2 newRoot = root / PixelScale.UnitsPerPixel;
        Vector2 newTip = tip / PixelScale.UnitsPerPixel;
        if (hasLast)
        {
            int along = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max((newTip - lastTip).magnitude, (newRoot - lastRoot).magnitude)), 1, 40);
            for (int i = 0; i < along; i++)
            {
                float step = (i + 1f) / along;
                Vector2 from = Vector2.Lerp(lastRoot, newRoot, step);
                Vector2 to = Vector2.Lerp(lastTip, newTip, step);
                for (int j = 0; j <= across; j++) AddStreakPixel(Vector2.Lerp(from, to, j / (float)across), color, j / (float)across);
            }
        }

        lastRoot = newRoot;
        lastTip = newTip;
        hasLast = true;
    }

    // Three curved cuts through the air in front of him, from top to bottom. The way is where he aims
    public void AddSlash(Vector2 shoulder, Vector2 way, Color32 color)
    {
        const int cuts = 3;
        const float from = 72f; // Degrees above his aim
        const float to = -58f;
        const float steps = 64f;

        Vector2 middle = shoulder / PixelScale.UnitsPerPixel;
        float side = way.x < 0f ? -1f : 1f;
        for (int cut = 0; cut < cuts; cut++)
        {
            float radius = 21f + cut * 6f;
            float shift = (cut - 1) * 7f; // So they don't all start at once
            for (int i = 0; i <= steps; i++)
            {
                float share = i / steps;
                Vector2 spoke = Quaternion.Euler(0f, 0f, (Mathf.Lerp(from, to, share) + shift) * side) * way;
                Vector2 place = middle + spoke * radius;
                float thickness = Mathf.Sin(share * Mathf.PI) * 2.6f;
                float life = streakTime * (0.7f + share * 1.3f); // It fades the way it was cut
                for (float depth = 0f; depth <= thickness; depth++) specks.Add(new Speck { place = place - spoke * depth, color = color, bornAt = Time.time, life = life * (1f - depth * 0.18f), isStreak = true });
            }
        }
    }

    // A thin line behind each of several points, like claws. The last places are the caller's
    public void AddScratches(Vector2[] last, Vector2[] now, Color32 color)
    {
        for (int i = 0; i < now.Length; i++)
        {
            Vector2 from = last[i] / PixelScale.UnitsPerPixel;
            Vector2 to = now[i] / PixelScale.UnitsPerPixel;
            int steps = Mathf.Clamp(Mathf.CeilToInt((to - from).magnitude), 1, 60);
            for (int step = 0; step < steps; step++)
            {
                Vector2 place = Vector2.Lerp(from, to, step / (float)steps);
                specks.Add(new Speck { place = place, color = color, bornAt = Time.time, life = streakTime * 1.5f, isStreak = true });
                specks.Add(new Speck { place = place + Vector2.up, color = color, bornAt = Time.time, life = streakTime * 0.9f, isStreak = true });
            }
        }
    }

    // Thinner toward his hands
    private void AddStreakPixel(Vector2 place, Color32 color, float share)
    {
        if (Random.value > 0.25f + share * 0.75f) return;
        specks.Add(new Speck { place = place, color = color, bornAt = Time.time, life = streakTime * (0.4f + 0.6f * share), isStreak = true });
    }

    public void Puff(Vector2 feet, int count, float speed)
    {
        for (int i = 0; i < count; i++)
        {
            Vector2 way = new(Random.Range(-1f, 1f), Random.Range(0.05f, 0.6f));
            Color32 color = PixelCanvas.Shade(dustColor, Random.Range(0.6f, 1.1f));
            specks.Add(new Speck { place = feet / PixelScale.UnitsPerPixel, velocity = way * speed, color = color, bornAt = Time.time, life = dustTime * Random.Range(0.5f, 1f) });
        }
    }

    // Dust that flies off to one side
    public void Kick(Vector2 feet, float side, int count, float speed)
    {
        for (int i = 0; i < count; i++)
        {
            Vector2 way = new(side * Random.Range(0.15f, 1f), Random.Range(0.02f, 0.45f));
            Color32 color = PixelCanvas.Shade(dustColor, Random.Range(0.6f, 1.15f));
            specks.Add(new Speck { place = feet / PixelScale.UnitsPerPixel, velocity = way * speed, color = color, bornAt = Time.time, life = dustTime * Random.Range(0.4f, 1f) });
        }
    }

    // A small star, to show that it's full
    public void Flash(Vector2 place)
    {
        const int arm = 6;

        Vector2 middle = place / PixelScale.UnitsPerPixel;
        for (int i = -arm; i <= arm; i++)
        {
            float life = 0.16f * (1f - Mathf.Abs(i) / (arm + 1f)) + 0.03f;
            specks.Add(new Speck { place = middle + Vector2.right * i, color = flashColor, bornAt = Time.time, life = life });
            specks.Add(new Speck { place = middle + Vector2.up * i, color = flashColor, bornAt = Time.time, life = life });
        }
    }

    public void UpdateLook()
    {
        specks.RemoveAll(speck => Time.time >= speck.bornAt + speck.life);
        if (specks.Count == 0 && isEmpty) return;

        isEmpty = specks.Count == 0;
        transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        mesh.Clear();
        foreach (Speck speck in specks)
        {
            float age = Time.time - speck.bornAt;
            Vector2Int pixel = Vector2Int.FloorToInt(speck.place + speck.velocity * age * (1f - 0.5f * age / speck.life));
            float left = 1f - age / speck.life;
            mesh.AddBlock(pixel, Vector2Int.one, speck.isStreak ? PixelCanvas.Shade(speck.color, 0.45f + 0.55f * left) : speck.color, 0f);
        }

        mesh.Upload();
    }
}
