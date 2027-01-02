using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The smoke a rocket leaves behind, and the flame in front of it. Also the cloud behind its tube. It stays until the last puff is gone.
/// Only for show, so every machine has its own.
/// </summary>
public class SmokeTrail : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private MeshFilter smoke;
    [SerializeField] private MeshFilter flame;

    private const float Drag = 3.5f; // How fast a puff comes to rest
    private const float Rise = 0.7f; // Units per second, each second
    private const float MostGrowth = 1.4f; // Smoke_Shader lets them grow this much

    private struct Puff
    {
        public Vector2 place;
        public Vector2 velocity;
        public float size; // Pixels
        public float time;
        public float age;
        public float seed;
    }

    private RocketData data;
    private Vector2 lastTail;
    private float sinceLast; // Pixels
    private bool isEnded;
    private Mesh mesh;
    private readonly PixelMesh flamePixels = new();
    private readonly List<Puff> puffs = new();
    private readonly List<Vector3> corners = new();
    private readonly List<Vector4> places = new(); // Pixels from its middle, its size, and how much of its time is over
    private readonly List<Vector2> seeds = new();
    private readonly List<int> triangles = new();

    public void Begin(RocketData newData, Vector2 tail)
    {
        data = newData;
        lastTail = tail;
        transform.position = Vector3.zero;
        mesh = new Mesh { hideFlags = HideFlags.HideAndDontSave };
        mesh.MarkDynamic();
        smoke.sharedMesh = mesh;
        flamePixels.Create(flame);
    }

    void OnDestroy()
    {
        Destroy(mesh);
        flamePixels.Remove();
    }

    // No rocket, only what comes out of the other end of the tube
    public void Burst(RocketData newData, Vector2 place, Vector2 way)
    {
        Begin(newData, place);
        for (int i = 0; i < data.blastPuffs; i++)
        {
            Vector2 direction = Quaternion.Euler(0f, 0f, Random.Range(-data.blastSpread, data.blastSpread)) * way;
            Add(place, direction * data.blastSpeed.GetRandom(), data.blastSize.GetRandom(), data.blastTime.GetRandom());
        }

        End();
    }

    // Each frame, with the end of the rocket
    public void Move(Vector2 tail, Vector2 way, bool isBurning)
    {
        const float scatter = 0.35f; // Units per second

        flamePixels.Clear();
        Vector2 moved = tail - lastTail;
        float distance = moved.magnitude / PixelScale.UnitsPerPixel;
        if (isBurning)
        {
            for (float at = data.puffDistance - sinceLast; at <= distance; at += data.puffDistance)
            {
                Add(lastTail + moved * (at / distance), Random.insideUnitCircle * scatter, data.puffSize.GetRandom(), data.puffTime.GetRandom());
            }

            sinceLast = (sinceLast + distance) % data.puffDistance;
            DrawFlame(tail, way);
            LightManager.Instance.AddGlow(tail, data.lightRadius, data.lightColor * Random.Range(0.8f, 1f));
        }

        flamePixels.Upload();
        lastTail = tail;
    }

    public void End()
    {
        isEnded = true;
        flamePixels.Clear();
        flamePixels.Upload();
    }

    private void Add(Vector2 place, Vector2 velocity, float size, float time)
    {
        puffs.Add(new Puff { place = place, velocity = velocity, size = size, time = time, seed = Random.Range(0f, 99f) });
    }

    // Thick and white at the rocket, thin and red at its end. Matter_Shader shows slag as hot as its number says
    private void DrawFlame(Vector2 tail, Vector2 way)
    {
        const float step = 0.7f; // Pixels, so a slanted one has no holes
        const float halfWidth = 2.4f;
        const float narrowing = 0.2f;

        Vector2 start = tail / PixelScale.UnitsPerPixel;
        Vector2 up = Vector2.Perpendicular(way);
        int length = data.flameLength.GetRandom();
        HashSet<Vector2Int> drawn = new();
        for (float along = 0f; along < length; along += step)
        {
            float width = Mathf.Max(0f, halfWidth - along * narrowing);
            for (float aside = 0f; aside <= width; aside += step)
            {
                float heat = 1f - along * 0.055f - aside * 0.13f;
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector2Int pixel = Vector2Int.FloorToInt(start - way * along + up * (aside * side));
                    if (drawn.Add(pixel)) flamePixels.AddBlock(pixel, Vector2Int.one, new Color32(0, 0, 0, (byte)(MaterialID.Slag + 1)), heat);
                }
            }
        }
    }

    void Update()
    {
        float slower = Mathf.Exp(-Drag * Time.deltaTime);
        for (int i = puffs.Count - 1; i >= 0; i--)
        {
            Puff puff = puffs[i];
            puff.age += Time.deltaTime;
            puff.velocity = puff.velocity * slower + Vector2.up * (Rise * Time.deltaTime);
            puff.place += puff.velocity * Time.deltaTime;
            puffs[i] = puff;
            if (puff.age >= puff.time) puffs.RemoveAt(i);
        }

        if (isEnded && puffs.Count == 0) Destroy(gameObject);
    }

    void LateUpdate()
    {
        corners.Clear();
        places.Clear();
        seeds.Clear();
        triangles.Clear();
        foreach (Puff puff in puffs) Draw(puff);

        mesh.Clear();
        mesh.SetVertices(corners);
        mesh.SetUVs(0, places);
        mesh.SetUVs(1, seeds);
        mesh.SetTriangles(triangles, 0);
    }

    private void Draw(Puff puff)
    {
        int first = corners.Count;
        float reach = Mathf.Ceil(puff.size * MostGrowth) + 1f;
        for (int i = 0; i < 4; i++)
        {
            Vector2 corner = new(i % 2 == 0 ? -reach : reach, i / 2 == 0 ? -reach : reach);
            corners.Add(puff.place + corner * PixelScale.UnitsPerPixel);
            places.Add(new Vector4(corner.x, corner.y, puff.size, puff.age / puff.time));
            seeds.Add(new Vector2(puff.seed, 0f));
        }

        triangles.Add(first);
        triangles.Add(first + 2);
        triangles.Add(first + 1);
        triangles.Add(first + 1);
        triangles.Add(first + 2);
        triangles.Add(first + 3);
    }
}
