using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The fire, the smoke and the burning drops of one explosion. Only for show, so every machine has its own.
/// </summary>
public class Explosion : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private MeshRenderer fire;
    [SerializeField] private MeshRenderer smoke; // Behind the drops, and those behind the fire
    [SerializeField] private MeshFilter dropMesh;

    private const int LeanRadius = 24; // Pixels around it where floors and walls push the fire away
    private const int TrailLength = 4;
    private const float ColdHeat = 0.2f; // Too dark to see

    private class Drop
    {
        public Vector2 place; // Pixels from the middle of the world
        public Vector2 velocity; // Units per second
        public float time; // Until it's cold
        public bool isLying;
        public readonly List<Vector2Int> trail = new(); // Newest last
    }

    private ExplosionLookData look;
    private LevelPixels level;
    private MatterConfig matter;
    private MaterialData dropMaterial;
    private Vector2 start; // Pixels
    private Vector2 lean;
    private float age;
    private Texture2D reached;
    private MaterialPropertyBlock properties;
    private readonly PixelMesh dropPixels = new();
    private readonly List<Drop> drops = new();

    private static readonly int ReachedID = Shader.PropertyToID("_Reached");
    private static readonly int PlaceID = Shader.PropertyToID("_Place");
    private static readonly int FireID = Shader.PropertyToID("_Fire");
    private static readonly int SmokeTimeID = Shader.PropertyToID("_SmokeTime");
    private static readonly int SmokeColorsID = Shader.PropertyToID("_SmokeColors");
    private static readonly int AgeID = Shader.PropertyToID("_Age");
    private static readonly int SeedID = Shader.PropertyToID("_Seed");

    public void Play(ExplosionLookData newLook, BlastMap map, int seed)
    {
        look = newLook;
        level = LevelManager.GetPixels();
        matter = BloodManager.Instance.GetConfig().matter;
        dropMaterial = matter.materials.Get(look.dropMaterial);
        start = map.start + Vector2.one * 0.5f;
        lean = map.GetLean(LeanRadius);

        reached = new Texture2D(map.width, map.width, TextureFormat.RFloat, false, true) { filterMode = FilterMode.Point };
        reached.SetPixelData(map.ReadOpen(), 0);
        reached.Apply(false);

        transform.position = Vector3.zero;
        PlaceQuad(fire, map.width);
        PlaceQuad(smoke, map.width);
        dropPixels.Create(dropMesh);
        ThrowDrops();

        Vector4[] smokeColors = new Vector4[look.smokeColors.Length];
        for (int i = 0; i < smokeColors.Length; i++) smokeColors[i] = look.smokeColors[i];

        properties = new MaterialPropertyBlock();
        properties.SetTexture(ReachedID, reached);
        properties.SetVector(PlaceID, new Vector4(map.start.x, map.start.y, lean.x, lean.y));
        properties.SetVector(FireID, new Vector4(look.fireSize, look.riseSpeed, look.coolSpeed, map.reach));
        properties.SetFloat(SmokeTimeID, look.smokeTime);
        properties.SetVectorArray(SmokeColorsID, smokeColors);
        properties.SetFloat(SeedID, seed % 1000);
        UpdateLook();
        AudioManager.Instance.PlayAt(look.sound, start * PixelScale.UnitsPerPixel, 1f);
    }

    private void PlaceQuad(MeshRenderer quad, int width)
    {
        quad.transform.position = start * PixelScale.UnitsPerPixel;
        quad.transform.localScale = new Vector3(width, width, 1f) * PixelScale.UnitsPerPixel;
    }

    void OnDestroy()
    {
        Destroy(reached);
        dropPixels.Remove();
    }

    void Update()
    {
        age += Time.deltaTime;
        if (age >= look.GetTotalTime())
        {
            Destroy(gameObject);
            return;
        }

        UpdateLook();
    }

    private void UpdateLook()
    {
        properties.SetFloat(AgeID, age);
        fire.SetPropertyBlock(properties);
        smoke.SetPropertyBlock(properties);

        float heat = DrawDrops();
        float flash = Mathf.Exp(-age / look.lightTime);
        float burning = drops.Count > 0 ? heat / drops.Count * look.dropLight * Random.Range(0.85f, 1f) : 0f;
        LightManager.Instance.AddGlow((start + lean) * PixelScale.UnitsPerPixel, look.lightRadius, look.lightColor * Mathf.Max(flash, burning));
    }

    #region DROPS
    private void ThrowDrops()
    {
        const float openSide = 4f; // Pixels of lean from where on there's something to throw them away from

        for (int i = 0; i < look.dropCount; i++)
        {
            Vector2 way = Random.insideUnitCircle.normalized;
            if (lean.magnitude > openSide && Vector2.Dot(way, lean) < 0f) way = Vector2.Reflect(way, lean.normalized);

            drops.Add(new Drop { place = start, velocity = way * look.dropSpeed.GetRandom(), time = look.dropTime.GetRandom() });
        }
    }

    void FixedUpdate()
    {
        foreach (Drop drop in drops)
        {
            drop.trail.Add(Vector2Int.FloorToInt(drop.place));
            if (drop.trail.Count > TrailLength) drop.trail.RemoveAt(0);
            if (!drop.isLying) Move(drop);
        }
    }

    private void Move(Drop drop)
    {
        drop.velocity = Flight.Fall(drop.velocity, matter, 1f, Time.fixedDeltaTime);
        Vector2 way = drop.velocity * (Time.fixedDeltaTime / PixelScale.UnitsPerPixel);
        drop.velocity *= Flight.GetSpeedLeft(dropMaterial, 1f, drop.velocity.magnitude * Time.fixedDeltaTime);

        int count = Mathf.CeilToInt(Mathf.Max(Mathf.Abs(way.x), Mathf.Abs(way.y))); // Less than a pixel at a time
        for (int i = 0; i < count && !drop.isLying; i++)
        {
            Vector2 aside = new(drop.place.x + way.x / count, drop.place.y);
            if (IsOpen(aside)) drop.place = aside;
            else drop.velocity.x = way.x = 0f;

            Vector2 next = new(drop.place.x, drop.place.y + way.y / count);
            if (IsOpen(next)) drop.place = next;
            else if (way.y < 0f) drop.isLying = true;
            else drop.velocity.y = way.y = 0f;
        }
    }

    private bool IsOpen(Vector2 place)
    {
        Vector2Int pixel = Vector2Int.FloorToInt(place);
        return level.TryGetCell(pixel.x, pixel.y, out int cell) && !level.solid[cell];
    }

    // Returns how hot all of them are together
    private float DrawDrops()
    {
        float total = 0f;
        dropPixels.Clear();
        foreach (Drop drop in drops)
        {
            float heat = Mathf.Min(1f, 1.2f * (1f - age / drop.time));
            if (heat <= ColdHeat) continue;

            total += heat;
            Vector2Int pixel = Vector2Int.FloorToInt(drop.place);
            if (drop.isLying) DrawFlame(pixel, heat);
            else DrawTrail(drop, pixel, heat);
        }

        dropPixels.Upload();
        return total;
    }

    private void DrawTrail(Drop drop, Vector2Int pixel, float heat)
    {
        const float coolerPerStep = 0.14f;

        DrawHot(pixel, heat);
        for (int i = 0; i < drop.trail.Count; i++)
        {
            float left = heat - (drop.trail.Count - i) * coolerPerStep;
            if (left > ColdHeat && drop.trail[i] != pixel) DrawHot(drop.trail[i], left);
        }
    }

    private void DrawFlame(Vector2Int pixel, float heat)
    {
        const float tallest = 6f; // Pixels

        int height = 1 + Mathf.FloorToInt(heat * tallest * Mathf.PerlinNoise(age * 11f, pixel.x * 0.37f));
        for (int i = 0; i < height; i++)
        {
            float left = Mathf.Max(0.4f, Mathf.Min(1f, heat + 0.3f) - i * 0.14f);
            DrawHot(pixel + Vector2Int.up * i, left);
        }
    }

    // Matter_Shader shows slag as hot as its number says
    private void DrawHot(Vector2Int pixel, float heat) { dropPixels.AddBlock(pixel, Vector2Int.one, new Color32(0, 0, 0, (byte)(MaterialID.Slag + 1)), heat); }
    #endregion
}
