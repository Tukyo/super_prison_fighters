using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Blood that hangs in the air in the shape of a body, and then falls all at once. Whatever flies into it nearly stops. Every machine makes
/// its own from the dash it shows, but only the server's bullets count, and only the server's drops stain anything.
/// </summary>
public class HangingBlood
{
    private class Shape
    {
        public RectInt area; // Pixels from the middle of the world
        public bool[] isFilled;
        public readonly List<Bit> bits = new();
        public float fallsAt;
        public PlayerNetworkController bleeder;
        public bool isFalling;
        public bool isAcid;
        public LeakySettings leaky; // Of whoever left it
    }

    // One or two pixels next to each other
    private struct Bit
    {
        public Vector2Int place;
        public int width;
        public float shade;
        public float landsAfter; // Ticks
    }

    private readonly BloodStains stains;
    private readonly int gravity; // BloodStains.Steps per tick, every tick
    private readonly List<Shape> shapes = new();
    private readonly List<Vector2Int> places = new();

    private static readonly RectInt Everywhere = new(-100000, -100000, 200000, 200000);

    public HangingBlood(BloodStains newStains, int newGravity)
    {
        stains = newStains;
        gravity = newGravity;
    }

    public void Clear() { shapes.Clear(); }

    public void Add(PixelBody body, PlayerNetworkController bleeder, float fallsAt)
    {
        body.FindInside(body.GetPose(), Everywhere, places);
        if (places.Count == 0) return;

        Vector2Int min = places[0];
        Vector2Int max = places[0];
        foreach (Vector2Int place in places)
        {
            min = Vector2Int.Min(min, place);
            max = Vector2Int.Max(max, place);
        }

        Shape shape = new() { area = new RectInt(min, max - min + Vector2Int.one), fallsAt = fallsAt, bleeder = bleeder, isAcid = BloodManager.IsAcid(bleeder), leaky = bleeder.GetCardController().GetConfig().leaky };
        shape.isFilled = new bool[shape.area.width * shape.area.height];
        foreach (Vector2Int place in places) shape.isFilled[GetIndex(shape, place)] = true;
        Divide(shape);
        shapes.Add(shape);
    }

    private static int GetIndex(Shape shape, Vector2Int place) { return (place.y - shape.area.yMin) * shape.area.width + place.x - shape.area.xMin; }

    private static void Divide(Shape shape)
    {
        for (int y = shape.area.yMin; y < shape.area.yMax; y++)
        {
            for (int x = shape.area.xMin; x < shape.area.xMax; x++)
            {
                Vector2Int place = new(x, y);
                if (!shape.isFilled[GetIndex(shape, place)]) continue;

                bool isWide = x + 1 < shape.area.xMax && shape.isFilled[GetIndex(shape, place + Vector2Int.right)];
                float shade = Mathf.Clamp01(Mathf.PerlinNoise(x * 0.17f + 500f, y * 0.11f + 500f) * 0.8f + Random.Range(0f, 0.2f));
                shape.bits.Add(new Bit { place = place, width = isWide ? 2 : 1, shade = shade });
                if (isWide) x++;
            }
        }
    }

    #region SLOWING DOWN
    // In units, like everything that flies
    public bool Contains(Vector2 point) { return Find(point) != null; }

    // Null for none
    private Shape Find(Vector2 point)
    {
        Vector2Int place = Vector2Int.FloorToInt(point / PixelScale.UnitsPerPixel);
        foreach (Shape shape in shapes)
        {
            if (!shape.isFalling && shape.area.Contains(place) && shape.isFilled[GetIndex(shape, place)]) return shape;
        }

        return null;
    }

    private bool IsNear(Vector2 from, Vector2 to)
    {
        Vector2Int min = Vector2Int.FloorToInt(Vector2.Min(from, to) / PixelScale.UnitsPerPixel);
        Vector2Int max = Vector2Int.FloorToInt(Vector2.Max(from, to) / PixelScale.UnitsPerPixel);
        RectInt path = new(min, max - min + Vector2Int.one);
        foreach (Shape shape in shapes)
        {
            if (!shape.isFalling && shape.area.Overlaps(path)) return true;
        }

        return false;
    }

    // How far it can fly until it's in there. All the way if it never is
    public float GetDistance(Vector2 from, Vector2 direction, float distance)
    {
        if (!IsNear(from, from + direction * distance)) return distance;

        for (float reached = 0f; reached < distance; reached += PixelScale.UnitsPerPixel)
        {
            if (Contains(from + direction * reached)) return reached;
        }

        return distance;
    }
    #endregion

    #region FALLING
    public void Update(bool isServer)
    {
        for (int i = shapes.Count - 1; i >= 0; i--)
        {
            Shape shape = shapes[i];
            if (!shape.isFalling && Time.time >= shape.fallsAt) LetGo(shape, isServer);
            if (shape.isFalling && shape.bits.TrueForAll(bit => GetTicks(shape) >= bit.landsAfter)) shapes.RemoveAt(i);
        }
    }

    // What's drawn is far more than what lands, or one dash would drown the place
    private void LetGo(Shape shape, bool isServer)
    {
        shape.isFalling = true;
        for (int i = 0; i < shape.bits.Count; i++)
        {
            Bit bit = shape.bits[i];
            int middle = BloodStains.Steps / 2;
            bit.landsAfter = stains.GetFlightTicks(bit.place.x * BloodStains.Steps + middle, bit.place.y * BloodStains.Steps + middle, 0, 0, gravity);
            shape.bits[i] = bit;
        }

        for (int i = 0; isServer && i < shape.leaky.drops; i++)
        {
            Vector2 point = (Vector2)shape.bits[Random.Range(0, shape.bits.Count)].place * PixelScale.UnitsPerPixel;
            BloodManager.Instance.AddSpurt(point, Vector2.zero, shape.leaky.dropSize, new BloodOrigin { bleeder = shape.bleeder, isMadeUp = true });
        }
    }

    // Server only. Whoever is in it gets some on him. What burns sticks to him, so it goes along with his speed
    public void Smear(PixelBody body, Vector2 velocity)
    {
        Vector2 spot = (Vector2)body.transform.position + new Vector2(Random.Range(-8, 9), Random.Range(-20, 21)) * PixelScale.UnitsPerPixel;
        Shape shape = Find(spot);
        if (shape == null) return;

        PlayerNetworkController bleeder = shape.bleeder;
        bool isBurning = bleeder != null && bleeder.IsSpawned && bleeder.GetCardController().GetSynergyCount(SynergyID.Acid_Ghost) > 0;
        int size = isBurning ? bleeder.GetCardController().GetSynergies().acidGhost.dropSize : 2;
        BloodManager.Instance.AddSpurt(spot, isBurning ? velocity : Vector2.zero, size, new BloodOrigin { bleeder = bleeder, isMadeUp = true });
    }

    private static float GetTicks(Shape shape) { return (Time.time - shape.fallsAt) / Time.fixedDeltaTime; }
    #endregion

    public void Draw(PixelMesh mesh)
    {
        foreach (Shape shape in shapes)
        {
            float ticks = shape.isFalling ? GetTicks(shape) : 0f;
            int fallen = Mathf.FloorToInt(gravity / (float)BloodStains.Steps * ticks * (ticks + 1f) * 0.5f);
            foreach (Bit bit in shape.bits)
            {
                if (shape.isFalling && ticks >= bit.landsAfter) continue;

                float flow = Mathf.Sin(Time.time * 5f + bit.place.x * 0.5f + bit.place.y * 0.3f) * 0.15f;
                mesh.AddBlock(bit.place + Vector2Int.down * fallen, new Vector2Int(bit.width, 1), default, BloodManager.GetShade(Mathf.Clamp01(bit.shade + flow), shape.isAcid));
            }
        }
    }
}
