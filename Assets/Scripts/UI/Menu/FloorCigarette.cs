using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The cigarettes he flicks away. They smoke until they go out, and every one of them stays on the floor.
/// </summary>
[RequireComponent(typeof(MeshFilter))]
[RequireComponent(typeof(MeshRenderer))]
public class FloorCigarette : MonoBehaviour
{
    private struct Butt
    {
        public Vector2Int place;
        public float landedAt;
    }

    [Header("References")]
    [SerializeField] private MenuConfig config;

    private const float FlightTime = 0.42f; // Seconds
    private const float Arc = 16f; // Pixels it goes up on its way
    private const int SmokeHeight = 18;
    private static readonly Vector2Int Spread = new(7, 2); // Pixels they land away from each other, each way
    private static readonly Color32 Paper = new(120, 116, 106, 255);
    private static readonly Color32 Ember = new(255, 110, 30, 255);
    private static readonly Color32 Ash = new(30, 28, 28, 255);
    private static readonly Color32 Smoke = new(46, 48, 56, 255);

    private readonly PixelMesh mesh = new();
    private readonly List<Butt> butts = new();
    private Vector2Int heldPlace; // The one that isn't on the floor yet
    private bool isHeld;
    private bool isUpright;

    void OnEnable() { mesh.Create(GetComponent<MeshFilter>()); }

    void OnDisable()
    {
        isHeld = false;
        mesh.Remove();
    }

    void Update()
    {
        mesh.Clear();
        foreach (Butt butt in butts)
        {
            float glow = Mathf.Clamp01(1f - (Time.time - butt.landedAt) / config.cigaretteTime);
            Draw(butt.place, false, glow, glow > 0f);
        }

        if (isHeld) Draw(heldPlace, isUpright, 1f, false);
        mesh.Upload();
    }

    // Between his fingers. Pixels from the middle of the world
    public void Hold(Vector2 place)
    {
        heldPlace = Vector2Int.FloorToInt(place);
        isUpright = false;
        isHeld = true;
    }

    public void Flick(Vector2 from, Vector2 to)
    {
        Vector2 landing = to + new Vector2(Random.Range(-Spread.x, Spread.x + 1), Random.Range(-Spread.y, Spread.y + 1));
        StartCoroutine(FlickRoutine(from, landing));
    }

    private IEnumerator FlickRoutine(Vector2 from, Vector2 to)
    {
        for (float time = 0f; time < FlightTime; time += Time.deltaTime)
        {
            float share = time / FlightTime;
            Hold(Vector2.Lerp(from, to, share) + Vector2.up * (Arc * 4f * share * (1f - share)));
            isUpright = Mathf.FloorToInt(share * 8f) % 2 == 1;
            yield return null;
        }

        isHeld = false;
        butts.Add(new Butt { place = Vector2Int.FloorToInt(to), landedAt = Time.time });
    }

    private void Draw(Vector2Int place, bool isStanding, float glow, bool isSmoking)
    {
        Vector2Int along = isStanding ? Vector2Int.up : Vector2Int.right;
        for (int i = 0; i < 3; i++) mesh.AddBlock(place + along * i, Vector2Int.one, Paper, 0.1f);
        mesh.AddBlock(place + along * 3, Vector2Int.one, Color32.Lerp(Ash, Ember, glow * 3f), glow * 0.9f);

        int height = isSmoking ? Mathf.CeilToInt(SmokeHeight * glow) : 0;
        for (int y = 0; y < height; y++)
        {
            if (Mathf.Repeat(y - Time.time * 9f, 7f) < 2f) continue; // Broken up, and rising

            int aside = Mathf.RoundToInt(1.8f * Mathf.Sin(y * 0.4f - Time.time * 2f) * y / SmokeHeight);
            mesh.AddBlock(place + new Vector2Int(4 + aside, 2 + y), Vector2Int.one, Smoke, 0f);
        }
    }
}
