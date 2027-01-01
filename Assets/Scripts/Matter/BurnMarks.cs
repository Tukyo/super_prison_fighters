using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;

/// <summary>
/// How hot each pixel of slag and level still is, and how scorched the level is. Only for show.
/// </summary>
public class BurnMarks
{
    private struct HeatStart
    {
        public float since;
        public float start; // How hot it was then, from 0 to 1
    }

    public const float MostCharred = 1.3f; // Times its reach, where a blast burned farthest

    private const float RefreshTime = 0.05f; // Seconds between two steps of cooling down

    private readonly LevelPixels level;
    private readonly MeltRayConfig config;
    private readonly byte[] marks; // Two for each pixel: heat, then scorch
    private readonly HeatStart[] heats; // One for each pixel, so a second ray replaces the first one's heat
    private readonly List<int> hotCells = new();
    private readonly Texture2D texture;
    private float nextRefresh;
    private bool isChanged;

    private static readonly int MarksID = Shader.PropertyToID("_Burns");
    private static readonly int AreaID = Shader.PropertyToID("_BurnArea");

    public BurnMarks(LevelPixels newLevel, MeltRayConfig newConfig)
    {
        level = newLevel;
        config = newConfig;
        marks = new byte[level.Count * 2];
        heats = new HeatStart[level.Count];
        texture = new Texture2D(level.width, level.height, TextureFormat.RG16, false, true) { filterMode = FilterMode.Point };
        isChanged = true;
        Upload();
        Shader.SetGlobalTexture(MarksID, texture);
        Shader.SetGlobalVector(AreaID, new Vector4(level.origin.x, level.origin.y, level.width, level.height));
    }

    public void Remove()
    {
        Shader.SetGlobalVector(AreaID, Vector4.zero);
        Object.Destroy(texture);
    }

    public void Clear()
    {
        hotCells.Clear();
        System.Array.Clear(marks, 0, marks.Length);
        isChanged = true;
    }

    public void Heat(int cell, float amount)
    {
        byte heat = (byte)Mathf.RoundToInt(amount * 255f);
        if (heat <= marks[cell * 2]) return; // Already hotter

        if (marks[cell * 2] == 0) hotCells.Add(cell);
        heats[cell] = new HeatStart { since = Time.time, start = amount };
        marks[cell * 2] = heat;
        isChanged = true;
    }

    // No two look the same, but every machine gets the same one from the ray's seed. Someone who joins late only gets what's cold
    public void Scorch(MeltRayData ray, bool isHot)
    {
        Unity.Mathematics.Random random = Unity.Mathematics.Random.CreateFromIndex(ray.seed);
        int middle = ray.x + random.NextInt(-4, 5);
        float left = (config.radius + config.scorchSpread) * random.NextFloat(0.6f, 1.25f);
        float right = (config.radius + config.scorchSpread) * random.NextFloat(0.6f, 1.25f);
        float deepest = config.scorchDepth * random.NextFloat(0.55f, 1.4f);
        float lean = random.NextFloat(-0.45f, 0.45f); // Deeper on one side

        for (int across = -Mathf.CeilToInt(left); across <= right; across++)
        {
            float share = across < 0 ? -across / left : across / right; // 0 in the middle, 1 at the edge
            float strength = Mathf.Clamp01((1f - share) * 2.6f);
            float bumps = GetWave(across, 7f, ray.seed) * 0.6f + GetWave(across, 2.6f, ray.seed + 1) * 0.4f;
            float depth = deepest * Mathf.Sqrt(1f - share * share) * (0.35f + 1.1f * bumps) * (1f + lean * across / config.radius);
            BurnDown(ray, middle + across, depth, strength, isHot ? GetHeat(ray, middle + across - ray.x) : 0f);
        }

        int cracks = random.NextInt(1, 5);
        for (int i = 0; i < cracks; i++) Crack(ray, middle + random.NextInt(-config.radius, config.radius + 1), Mathf.RoundToInt(deepest * random.NextFloat(0.9f, 1.9f)), ref random);

        int spots = random.NextInt(4, 12);
        for (int i = 0; i < spots; i++)
        {
            float away = random.NextFloat(0.95f, 1.7f);
            int x = middle + Mathf.RoundToInt(random.NextBool() ? right * away : -left * away);
            BurnDown(ray, x, random.NextFloat(1f, 3.5f), random.NextFloat(0.3f, 0.8f), 0f);
        }

        isChanged = true;
    }

    // Everything a blast got to: floors, walls and ceilings, unevenly
    public void Char(BlastMap map, int reach, int seed)
    {
        RectInt area = map.GetArea();
        foreach (Vector2Int pixel in area.allPositionsWithin)
        {
            if (!level.TryGetCell(pixel.x, pixel.y, out int cell) || !level.solid[cell] || !map.TryGetSteps(pixel, out int steps)) continue;

            float waves = GetWave(pixel.x, 7f, seed) * 0.6f + GetWave(pixel.y, 7f, seed + 1) * 0.4f;
            float share = steps / (BlastMap.Steps * reach * Mathf.Lerp(0.6f, MostCharred, waves));
            if (share < 1f) Darken(cell, (1f - share * share) * (0.75f + 0.4f * GetGrain(cell, seed)));
        }

        isChanged = true;
    }

    private void BurnDown(MeltRayData ray, int x, float depth, float strength, float heat)
    {
        if (!TryFindSurface(x, ray.floor, out int cell)) return;

        for (int down = 0; down < depth && cell >= 0 && level.solid[cell]; down++, cell -= level.width)
        {
            float grain = GetGrain(cell, ray.seed);
            Darken(cell, strength * (1f - down * down / (depth * depth)) * (0.75f + 0.4f * grain));

            float left = heat - down * 0.22f - grain * 0.25f;
            if (left > 0.05f) Heat(cell, left);
        }
    }

    // Of the level itself: most in the middle of the ray, and uneven
    private float GetHeat(MeltRayData ray, int across)
    {
        float share = Mathf.Clamp01(1f - Mathf.Abs(across) / (config.radius + 2f));
        return Mathf.Clamp01(Mathf.Sqrt(share) * (0.75f + 0.6f * GetWave(across, 4f, ray.seed + 2)));
    }

    // A thin line that wanders down into the stone
    private void Crack(MeltRayData ray, int x, int length, ref Unity.Mathematics.Random random)
    {
        if (!TryFindSurface(x, ray.floor, out int cell)) return;

        int side = random.NextBool() ? 1 : -1;
        for (int i = 0; i < length && cell >= 0 && level.solid[cell]; i++)
        {
            Darken(cell, 1f - 0.6f * i / length);
            float turn = random.NextFloat();
            if (turn < 0.4f) cell += side;
            if (turn > 0.25f) cell -= level.width;
            if (random.NextFloat() < 0.12f) side = -side;
        }
    }

    private void Darken(int cell, float amount)
    {
        int mark = cell * 2 + 1;
        marks[mark] = (byte)Mathf.Max(marks[mark], Mathf.RoundToInt(Mathf.Clamp01(amount) * 255f));
    }

    // From 0 to 1. The normal hash makes stripes in pixels next to each other
    private static float GetGrain(int cell, int seed)
    {
        uint mixed = (uint)cell * 747796405u + (uint)seed * 2891336453u + 1u;
        mixed = ((mixed >> (int)((mixed >> 28) + 4u)) ^ mixed) * 277803737u;
        return ((mixed >> 22) ^ mixed) / (float)uint.MaxValue;
    }

    // From 0 to 1, going up and down smoothly
    private static float GetWave(float place, float length, int seed)
    {
        float along = place / length + 1000f;
        int step = Mathf.FloorToInt(along);
        float from = math.hash(new int2(step, seed)) / (float)uint.MaxValue;
        float to = math.hash(new int2(step + 1, seed)) / (float)uint.MaxValue;
        return Mathf.SmoothStep(from, to, along - step);
    }

    // The top of the level there, close to that height
    private bool TryFindSurface(int x, int floor, out int cell)
    {
        const int near = 4;
        for (int y = floor + near; y >= floor - near; y--)
        {
            if (!level.TryGetCell(x, y, out cell) || !level.solid[cell]) continue;
            return y < floor + near;
        }

        cell = 0;
        return false;
    }

    public void Update()
    {
        if (hotCells.Count > 0 && Time.time >= nextRefresh) CoolDown();
        Upload();
    }

    private void CoolDown()
    {
        nextRefresh = Time.time + RefreshTime;
        isChanged = true;
        for (int i = hotCells.Count - 1; i >= 0; i--)
        {
            int cell = hotCells[i];
            float speed = 0.75f + GetGrain(cell, 0) * 0.5f; // Not all of it at once
            float left = Mathf.Clamp01(heats[cell].start - (Time.time - heats[cell].since) * speed / config.coolTime);
            marks[cell * 2] = (byte)Mathf.RoundToInt(left * 255f);
            if (marks[cell * 2] > 0) continue;

            hotCells[i] = hotCells[^1];
            hotCells.RemoveAt(hotCells.Count - 1);
        }
    }

    private void Upload()
    {
        if (!isChanged) return;

        isChanged = false;
        texture.SetPixelData(marks, 0);
        texture.Apply(false);
    }
}
