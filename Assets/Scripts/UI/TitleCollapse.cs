using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Takes the title down: every brick breaks into pieces from the middle outward, and all of it falls off screen, until it's dark.
/// </summary>
public class TitleCollapse : MonoBehaviour
{
    // A drawing that breaks into bricks. Places are pixels from the middle of the world
    [System.Serializable]
    private struct Layer
    {
        public ArenaPieceData data;
        public Vector2Int place;
        public Vector2Int size;
        public bool isWhole; // Comes down in one piece
        public int order;
    }

    // A handful of the matter that lay on the floor
    private struct Heap
    {
        public List<int> cells;
        public float delay;
        public Vector2 velocity;
    }

    [Header("References")]
    [SerializeField] private Layer[] layers;
    [SerializeField] private GameObject[] replaced; // The pieces these layers stand in for
    [SerializeField] private ArenaLight[] lamps;
    [SerializeField] private Shader arenaShader;
    [SerializeField] private Material matterMaterial;
    [SerializeField] private MenuConfig config;

    private const float Gravity = 1620f; // Pixels per second, every second. The same as for loose matter
    private const int Lowest = -420; // Far enough below the screen
    private const int HeapSize = 8;
    private const float CrackTime = 0.12f; // Seconds the pieces show before they fly. Matches Arena_Shader
    private const int FewestPieces = 4; // From one brick
    private const int MostPieces = 13;
    private const int RowsPerFrame = 30; // Cut in advance, while the splash plays
    private const int SmallPiece = 14; // Pixels. Too small to have a lit side
    private const float FastestPiece = 16f; // Units per second
    private const float MostBrightness = 2.5f; // Matches Arena_Shader
    private static readonly RectInt Area = new(-516, -306, 1032, 612); // Everything that breaks
    private static readonly float[] Sizes = { 0f, 0f, 1f, 2f, 3f, 5f, 8f }; // Pixels a piece reaches further than a small one
    // The rubble's colors, the common ones more than once. Black keeps the wall's own
    private static readonly Color32[] Stones =
    {
        new(0, 0, 0, 0), new(0, 0, 0, 0), new(69, 64, 71, 0), new(69, 64, 71, 0), new(99, 92, 98, 0), new(99, 92, 98, 0), new(133, 124, 126, 0),
        new(41, 38, 43, 0), new(106, 53, 32, 0)
    };
    private const int Flashes = 7;
    private static readonly Vector2Int BrickSize = new(36, 18);
    private static readonly int FallTimeID = Shader.PropertyToID("_FallTime");
    private static readonly int BrokenAreaID = Shader.PropertyToID("_BrokenArea");
    private static readonly int BrokenLookID = Shader.PropertyToID("_BrokenLook");

    private readonly int[] pieceAt = new int[Area.width * Area.height]; // Which piece each pixel belongs to
    private readonly List<Vector4> pieceFalls = new();
    private readonly List<Color32> pieceLooks = new(); // Alpha is its brightness
    private readonly List<int> pieceSizes = new(); // Pixels
    private readonly List<GameObject> falling = new();
    private Texture2D brokenLook;
    private float endTime; // Seconds until the last piece is off screen

    private readonly List<Vector3> corners = new();
    private readonly List<Vector4> places = new();
    private readonly List<Vector4> falls = new();
    private readonly List<int> triangles = new();
    private readonly List<Mesh> meshes = new();
    private readonly List<Heap> heaps = new();
    private readonly PixelMesh matter = new();
    private IEnumerator cutting;
    private LevelPixels level;
    private uint[] matterColors;
    private uint[] matterBlood;

    void OnEnable() { GameManager.OnApplicationStateChanged += HandleApplicationStateChanged; }
    void OnDisable() { GameManager.OnApplicationStateChanged -= HandleApplicationStateChanged; }

    void OnDestroy()
    {
        foreach (Mesh mesh in meshes) Destroy(mesh);
        Destroy(brokenLook);
        if (matterColors != null) matter.Remove();
    }

    private void HandleApplicationStateChanged(ApplicationState newState)
    {
        if (newState != ApplicationState.Splash) return;

        cutting = CutRoutine();
        StartCoroutine(cutting);
    }

    public IEnumerator Play()
    {
        level = LevelManager.GetPixels();
        FinishCutting();
        TakeMatter();
        Shader.SetGlobalFloat(FallTimeID, 0f);
        Shader.SetGlobalTexture(BrokenLookID, brokenLook);
        Shader.SetGlobalVector(BrokenAreaID, new Vector4(Area.x, Area.y, 0f, 0f));
        for (int i = 0; i < layers.Length; i++) ShowLayer(layers[i], meshes[i]);
        foreach (GameObject piece in replaced) piece.SetActive(false);

        CameraController view = CameraManager.Instance.GetCameraController();
        view.Shake(config.shakeSize, config.shakeTime);
        AudioSource sound = AudioManager.Instance.PlayAt(config.collapseSound, Vector2.zero, 1f);
        if (sound != null) sound.time = config.collapseSoundStart;

        bool isRumbling = false;
        int flashes = 0;

        float startedAt = Time.time;
        float time = 0f;
        while (time < endTime)
        {
            time = Time.time - startedAt;
            Shader.SetGlobalFloat(FallTimeID, time);
            DrawHeaps(time);
            DropLamps(time);
            if (flashes < Flashes && time > flashes * 0.06f) Flash(flashes++);
            if (!isRumbling && time > config.shakeTime * 2f)
            {
                view.Shake(config.collapseShake, config.collapseTime * 0.4f);
                isRumbling = true;
            }

            SkyManager.Instance.Brightness = 1f - Mathf.InverseLerp(0.6f, 1f, time / endTime);
            yield return null;
        }

        foreach (GameObject piece in falling) piece.SetActive(false);
        BloodManager.Instance.Clear();
        System.Array.Clear(level.backdrop, 0, level.backdrop.Length);
    }

    // The same for the same spot
    private static float GetRandom(int x, int y) { return Mathf.Repeat(Mathf.Sin(x * 12.9898f + y * 78.233f) * 43758.5453f, 1f); }

    private float GetDelay(Vector2 place, float random) { return CrackTime + place.magnitude / config.breakSpeed + random * 0.12f; }

    // Away from the middle and up, a few of them much faster, like the rubble of the hit
    private Vector2 GetVelocity(Vector2 place, float random, float randomWay)
    {
        float speed = -Mathf.Log(1f - random * 0.98f) * config.rubbleSpeed * config.breakForce;
        Vector2 way = Quaternion.Euler(0f, 0f, (randomWay - 0.5f) * 140f) * place.normalized;
        speed = Mathf.Min(speed, FastestPiece);
        return (way * speed + Vector2.up * config.rubbleLift) / PixelScale.UnitsPerPixel;
    }

    // Until something that starts here is below the screen
    private void AddEnd(float y, Vector4 fall)
    {
        const float bottom = -300f;
        float time = (fall.y + Mathf.Sqrt(fall.y * fall.y + 2f * Gravity * Mathf.Max(0f, y - bottom))) / Gravity;
        endTime = Mathf.Max(endTime, fall.z + time);
    }

    private static void Flash(int number)
    {
        Vector2 place = Random.insideUnitCircle.normalized * (number * 60f);
        LightManager.Instance.AddFlash(place * PixelScale.UnitsPerPixel);
    }

    #region BRICKS
    private void FinishCutting()
    {
        if (cutting != null) StopCoroutine(cutting);
        cutting ??= CutRoutine();
        while (cutting.MoveNext()) { }
    }

    private IEnumerator CutRoutine()
    {
        int firstRow = Mathf.FloorToInt(Area.yMin / (float)BrickSize.y);
        int lastRow = Mathf.FloorToInt((Area.yMax - 1) / (float)BrickSize.y);
        for (int row = firstRow; row <= lastRow; row++)
        {
            BreakRow(row);
            yield return null;
        }

        PaintPieces();
        yield return null;

        foreach (Layer layer in layers)
        {
            corners.Clear();
            places.Clear();
            falls.Clear();
            triangles.Clear();

            RectInt whole = new(layer.place, layer.size);
            if (layer.isWhole)
            {
                Vector4 fall = new(0f, config.rubbleLift / PixelScale.UnitsPerPixel, CrackTime, 2f);
                AddPiece(layer, whole, fall);
                AddEnd(whole.yMax, fall);
            }
            else
            {
                for (int y = whole.yMin; y < whole.yMax; y++)
                {
                    CutRow(layer, y);
                    if ((y - whole.yMin) % RowsPerFrame == 0) yield return null;
                }
            }

            meshes.Add(CreateMesh());
            yield return null;
        }
    }

    private void BreakRow(int row)
    {
        int shift = (row & 1) * BrickSize.x / 2;
        int first = Mathf.FloorToInt((Area.xMin + shift) / (float)BrickSize.x);
        int last = Mathf.FloorToInt((Area.xMax - 1 + shift) / (float)BrickSize.x);
        for (int column = first; column <= last; column++)
        {
            RectInt brick = new(column * BrickSize.x - shift, row * BrickSize.y, BrickSize.x, BrickSize.y);
            brick.ClampToBounds(Area);
            BreakBrick(brick);
        }
    }

    // A few big chunks, and small bits between them
    private void BreakBrick(RectInt brick)
    {
        int first = pieceFalls.Count;
        int count = Random.Range(FewestPieces, MostPieces + 1);
        Vector3[] middles = new Vector3[count]; // And how far it reaches
        for (int i = 0; i < count; i++)
        {
            Vector2 middle = new(Random.Range(brick.xMin, (float)brick.xMax), Random.Range(brick.yMin, (float)brick.yMax));
            middles[i] = new Vector3(middle.x, middle.y, Sizes[Random.Range(0, Sizes.Length)]);

            Vector2 velocity = GetVelocity(middle, Random.value, Random.value);
            Vector4 fall = new(velocity.x, velocity.y, GetDelay(middle, Random.value), 1f);
            pieceFalls.Add(fall);
            AddEnd(brick.yMax, fall);

            Color32 look = Stones[Random.Range(0, Stones.Length)];
            look.a = (byte)(Random.Range(0.85f, 1.35f) / MostBrightness * 255f);
            pieceLooks.Add(look);
            pieceSizes.Add(0);
        }

        foreach (Vector2Int pixel in brick.allPositionsWithin)
        {
            int closest = 0;
            float shortest = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                float x = middles[i].x - pixel.x;
                float y = middles[i].y - pixel.y;
                float away = Mathf.Sqrt(x * x + y * y) - middles[i].z;
                if (away >= shortest) continue;

                shortest = away;
                closest = i;
            }

            pieceAt[GetIndex(pixel.x, pixel.y)] = first + closest;
            pieceSizes[first + closest]++;
        }
    }

    // Lit along the top and dark along the bottom, like the rubble on the floor
    private void PaintPieces()
    {
        const float topLight = 1.7f;
        const float bottomShade = 0.5f;

        Color32[] looks = new Color32[pieceAt.Length];
        for (int i = 0; i < pieceAt.Length; i++)
        {
            int piece = pieceAt[i];
            Color32 look = pieceLooks[piece];
            if (pieceSizes[piece] > SmallPiece)
            {
                bool isTop = i + Area.width >= pieceAt.Length || pieceAt[i + Area.width] != piece;
                bool isBottom = i < Area.width || pieceAt[i - Area.width] != piece;
                if (isTop) look.a = (byte)Mathf.Min(255f, look.a * topLight);
                else if (isBottom) look.a = (byte)(look.a * bottomShade);
            }

            looks[i] = look;
        }

        brokenLook = new Texture2D(Area.width, Area.height, TextureFormat.RGBA32, false, true) { filterMode = FilterMode.Point };
        brokenLook.SetPixels32(looks);
        brokenLook.Apply(false, true);
    }

    private static int GetIndex(int x, int y) { return (y - Area.y) * Area.width + x - Area.x; }

    // One row of pixels, split wherever another piece starts
    private void CutRow(Layer layer, int y)
    {
        int right = layer.place.x + layer.size.x;
        int from = layer.place.x;
        int piece = GetPiece(layer, from, y);
        for (int x = from + 1; x <= right; x++)
        {
            int next = x < right ? GetPiece(layer, x, y) : -1;
            if (x < right && next == piece) continue;

            if (piece >= 0) AddPiece(layer, new RectInt(from, y, x - from, 1), pieceFalls[piece]);
            from = x;
            piece = next;
        }
    }

    // Negative where the drawing is empty
    private int GetPiece(Layer layer, int x, int y) { return IsFilled(layer, x, y) ? pieceAt[GetIndex(x, y)] : -1; }

    // Stretched drawings have no gaps
    private static bool IsFilled(Layer layer, int x, int y)
    {
        if (layer.size != layer.data.size) return true;
        return layer.data.pixels[(y - layer.place.y) * layer.size.x + x - layer.place.x] != 0;
    }

    private void AddPiece(Layer layer, RectInt area, Vector4 fall)
    {
        int first = corners.Count;
        for (int i = 0; i < 4; i++)
        {
            Vector2Int corner = area.min + new Vector2Int(i % 2 * area.width, i / 2 * area.height);
            Vector2Int inDrawing = corner - layer.place;
            corners.Add((Vector2)corner * PixelScale.UnitsPerPixel);
            places.Add(new Vector4(inDrawing.x, inDrawing.y, layer.size.x, layer.size.y));
            falls.Add(fall);
        }

        triangles.Add(first);
        triangles.Add(first + 2);
        triangles.Add(first + 1);
        triangles.Add(first + 1);
        triangles.Add(first + 2);
        triangles.Add(first + 3);
    }

    private Mesh CreateMesh()
    {
        Mesh mesh = new() { indexFormat = IndexFormat.UInt32 };
        mesh.SetVertices(corners);
        mesh.SetUVs(0, places);
        mesh.SetUVs(1, falls);
        mesh.SetTriangles(triangles, 0);
        mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1000f); // The shader moves it
        mesh.UploadMeshData(true);
        return mesh;
    }

    private void ShowLayer(Layer layer, Mesh mesh)
    {
        GameObject pieces = new("Falling_" + layer.data.name);
        pieces.transform.SetParent(transform);
        pieces.AddComponent<MeshFilter>().sharedMesh = mesh;
        falling.Add(pieces);
        MeshRenderer layerRenderer = pieces.AddComponent<MeshRenderer>();
        layerRenderer.sharedMaterial = layer.data.GetMaterial(arenaShader);
        layerRenderer.sortingOrder = layer.order;
    }

    private void DropLamps(float time)
    {
        for (int i = 0; i < lamps.Length; i++)
        {
            float delay = config.collapseTime * (0.14f + 0.07f * ((i * 3) % lamps.Length));
            if (time < delay) continue;

            lamps[i].enabled = false;
            Vector2Int start = Vector2Int.RoundToInt((Vector2)lamps[i].transform.position / PixelScale.UnitsPerPixel);
            if (start.y > Lowest) lamps[i].transform.position += Vector3.down * (Gravity * (time - delay) * Time.deltaTime * PixelScale.UnitsPerPixel);
        }
    }
    #endregion

    #region RUBBLE
    // Out of the level and into handfuls that fall on their own
    private void TakeMatter()
    {
        MatterManager.Instance.FinishFlights();
        matterColors = (uint[])level.matter.Clone();
        matterBlood = (uint[])level.blood.Clone();

        Dictionary<Vector2Int, List<int>> groups = new();
        for (int cell = 0; cell < matterColors.Length; cell++)
        {
            if (matterColors[cell] == 0) continue;

            Vector2Int group = new(cell % level.width / HeapSize, cell / level.width / HeapSize);
            if (!groups.TryGetValue(group, out List<int> cells))
            {
                cells = new List<int>();
                groups.Add(group, cells);
            }

            cells.Add(cell);
        }

        foreach (KeyValuePair<Vector2Int, List<int>> group in groups)
        {
            float random = GetRandom(group.Key.x, group.Key.y);
            Vector2 place = level.origin + group.Key * HeapSize;
            Vector2 velocity = GetVelocity(place, random, GetRandom(group.Key.y, group.Key.x));
            heaps.Add(new Heap { cells = group.Value, delay = GetDelay(place, random), velocity = velocity });
        }

        MatterManager.Instance.Clear();

        GameObject rubble = new("Falling_Rubble");
        rubble.transform.SetParent(transform);
        falling.Add(rubble);
        MeshRenderer rubbleRenderer = rubble.AddComponent<MeshRenderer>();
        rubbleRenderer.sharedMaterial = matterMaterial;
        rubbleRenderer.sortingOrder = 3;
        matter.Create(rubble.AddComponent<MeshFilter>());
    }

    private static Vector2Int GetMoved(float time, Vector2 velocity)
    {
        if (time <= 0f) return Vector2Int.zero;
        return Vector2Int.RoundToInt(velocity * time + Vector2.down * (Gravity * 0.5f * time * time));
    }

    private void DrawHeaps(float time)
    {
        int capacity = BloodManager.Instance.GetConfig().matterCapacity;
        matter.Clear();
        foreach (Heap heap in heaps)
        {
            Vector2Int moved = GetMoved(time - heap.delay, heap.velocity);
            foreach (int cell in heap.cells)
            {
                Vector2Int pixel = level.origin + new Vector2Int(cell % level.width, cell / level.width) + moved;
                if (pixel.y < Lowest) break;

                float blood = BloodAmount.GetShare(matterBlood[cell], capacity) / 255f;
                matter.AddBlock(pixel, Vector2Int.one, MatterColors.GetColor(matterColors[cell]), blood);
            }
        }

        matter.Upload();
    }
    #endregion
}
