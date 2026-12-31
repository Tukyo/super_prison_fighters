using System.Collections;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Closes the gate between two rounds and shows the score on the board that hangs on it. The server says when, and every machine plays
/// it by itself. Its position is the middle of the screen.
/// </summary>
[RequireComponent(typeof(MeshFilter))]
[RequireComponent(typeof(MeshRenderer))]
public class GateManager : NetworkBehaviour
{
    [Header("References")]
    [SerializeField] private GateConfig config;
    [SerializeField] private HandFontData font;
    [SerializeField] private SwingTrail dust;

    private const float HiddenDrop = -460f; // Pixels, above the screen
    private const int SlateLeft = 283; // Pixels from the left of the screen
    private const int SlateBottom = 399; // Pixels from the top of it
    private static readonly Vector2Int Screen = new(960, 540);
    private static readonly int ChalkID = Shader.PropertyToID("_Chalk");
    private static readonly int OpenID = Shader.PropertyToID("_Open");
    private static readonly int DropID = Shader.PropertyToID("_Drop");
    private static readonly int SwingID = Shader.PropertyToID("_Swing");
    private static readonly int LampID = Shader.PropertyToID("_Lamp");

    private MeshRenderer meshRenderer;
    private Material material;
    private Mesh mesh;
    private ScoreBoard board;
    private Coroutine playing;

    public GateConfig GetConfig() { return config; }
    public bool IsClosed() { return playing != null; }

    void Start()
    {
        meshRenderer = GetComponent<MeshRenderer>();
        material = meshRenderer.material;
        board = new ScoreBoard(font);
        material.SetTexture(ChalkID, board.GetTexture());
        dust.Initialize();
        playing = null;
        CreateMesh();
        Hide();
    }

    public override void OnDestroy()
    {
        if (board != null)
        {
            board.Remove();
            Destroy(material);
            Destroy(mesh);
        }

        base.OnDestroy();
    }

    private void CreateMesh()
    {
        Vector2 half = (Vector2)Screen * (0.5f * PixelScale.UnitsPerPixel);
        mesh = new Mesh { hideFlags = HideFlags.HideAndDontSave };
        mesh.SetVertices(new[] { new Vector3(-half.x, -half.y), new Vector3(half.x, -half.y), new Vector3(-half.x, half.y), new Vector3(half.x, half.y) });
        mesh.SetTriangles(new[] { 0, 2, 1, 1, 2, 3 }, 0);
        GetComponent<MeshFilter>().sharedMesh = mesh;
    }

    private void Hide()
    {
        meshRenderer.enabled = false;
        SetOpen(1f);
        SetBoard(HiddenDrop, 0f);
        SetLamp(0f);
    }

    private void SetOpen(float share) { material.SetFloat(OpenID, share); }
    private void SetLamp(float share) { material.SetFloat(LampID, share); }

    private void SetBoard(float drop, float swing)
    {
        material.SetFloat(DropID, drop);
        material.SetFloat(SwingID, swing);
    }

    #region SERVER
    // The best first
    public void ShowScore(ScoreData[] scores, int round, bool isFinal) { ShowScoreRpc(scores, round, isFinal); }

    // Out of the way at once, for a match that starts over
    public void Cancel()
    {
        if (IsSpawned) CancelRpc();
    }
    #endregion

    #region EVERY MACHINE
    [Rpc(SendTo.ClientsAndHost)]
    private void ShowScoreRpc(ScoreData[] scores, int round, bool isFinal)
    {
        if (playing != null) StopCoroutine(playing);

        board.Write(scores, isFinal ? scores[0].name + "  WINS!" : "ROUND " + round);
        playing = StartCoroutine(Play(isFinal));
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void CancelRpc()
    {
        if (playing != null) StopCoroutine(playing);
        playing = null;
        Hide();
    }

    void Update() { dust.UpdateLook(); }

    private IEnumerator Play(bool isFinal)
    {
        Hide();
        meshRenderer.enabled = true;
        yield return Close();
        yield return Settle(config.boardDelay);
        yield return DropBoard();
        yield return Hang(0f, config.markDelay, 0f);
        yield return Hang(config.markDelay, config.markTime, 1f);
        yield return Hang(config.markDelay + config.markTime, isFinal ? config.finalReadTime : config.readTime, 0f);
        yield return Lift();
        yield return Open();

        playing = null;
        Hide();
    }

    private IEnumerator Close()
    {
        for (float passed = 0f; passed < config.closeTime; passed += Time.deltaTime)
        {
            float share = passed / config.closeTime;
            SetOpen(1f - share * share * share);
            yield return null;
        }

        SetOpen(0f);
        AudioManager.Instance.Play(config.slamSound);
        for (int i = 0; i < config.slamDust.x; i++)
        {
            Vector2 place = ToWorld(new Vector2(Screen.x / 2, (i + 0.5f) * Screen.y / config.slamDust.x));
            dust.Kick(place, -1f, config.slamDust.y, 130f);
            dust.Kick(place, 1f, config.slamDust.y, 130f);
        }
    }

    // Steel on steel springs back a little
    private IEnumerator Settle(float time)
    {
        for (float passed = 0f; passed < time; passed += Time.deltaTime)
        {
            SetOpen(0.012f * Mathf.Exp(-13f * passed) * Mathf.Abs(Mathf.Sin(28f * passed)));
            yield return null;
        }

        SetOpen(0f);
    }

    private IEnumerator DropBoard()
    {
        AudioManager.Instance.Play(config.boardSound);
        for (float passed = 0f; passed < config.dropTime; passed += Time.deltaTime)
        {
            float share = passed / config.dropTime;
            SetBoard(HiddenDrop * (1f - share * share), 0f);
            yield return null;
        }
    }

    // It swings on until it hangs still, while its lamp comes on and the mark is drawn. Passed is since it stopped falling
    private IEnumerator Hang(float start, float time, float mark)
    {
        bool isMarking = mark > 0f && board.HasMark();
        if (isMarking) AudioManager.Instance.Play(config.markSound);

        for (float passed = 0f; passed < time; passed += Time.deltaTime)
        {
            float since = start + passed;
            float bounce = config.bounce * Mathf.Exp(-6f * since) * Mathf.Sin(24f * since);
            SetBoard(bounce, config.swing * Mathf.Exp(-1.7f * since) * Mathf.Sin(5.5f * since));
            SetLamp(GetFlicker(since));
            if (isMarking) DrawMark(passed / time);
            yield return null;
        }

        if (isMarking) DrawMark(1f);
    }

    private static float GetFlicker(float since)
    {
        if (since < 0.12f) return 0f;
        if (since < 0.17f) return 0.8f;
        return since < 0.27f ? 0.15f : 1f;
    }

    private void DrawMark(float share)
    {
        board.DrawMark(share);
        Vector2 point = board.GetMarkPoint(share);
        dust.Puff(ToWorld(new Vector2(SlateLeft + point.x, SlateBottom - point.y)), 2, 28f);
    }

    private IEnumerator Lift()
    {
        AudioManager.Instance.Play(config.liftSound);
        for (float passed = 0f; passed < config.liftTime; passed += Time.deltaTime)
        {
            float share = passed / config.liftTime;
            SetBoard(HiddenDrop * share * share, 0f);
            SetLamp(1f - share);
            yield return null;
        }

        SetBoard(HiddenDrop, 0f);
        SetLamp(0f);
    }

    private IEnumerator Open()
    {
        AudioManager.Instance.Play(config.openSound);
        for (float passed = 0f; passed < config.openTime; passed += Time.deltaTime)
        {
            float share = passed / config.openTime;
            SetOpen(share * share);
            yield return null;
        }
    }

    // From pixels from the top left of the screen
    private Vector2 ToWorld(Vector2 place)
    {
        return (Vector2)transform.position + new Vector2(place.x - Screen.x / 2, Screen.y / 2 - place.y) * PixelScale.UnitsPerPixel;
    }
    #endregion
}
