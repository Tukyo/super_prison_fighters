using System.Collections;
using System.Collections.Generic;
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
    [SerializeField] private CardPicker picker;

    private const float HiddenDrop = -460f; // Pixels, above the screen
    private const int SlateLeft = 259; // Pixels from the left of the screen
    private const int SlateBottom = 399; // Pixels from the top of it
    private static readonly Vector2Int Screen = new(960, 540);
    private static readonly int ChalkID = Shader.PropertyToID("_Chalk");
    private static readonly int OpenID = Shader.PropertyToID("_Open");
    private static readonly int DropID = Shader.PropertyToID("_Drop");
    private static readonly int SwingID = Shader.PropertyToID("_Swing");
    private static readonly int EraserID = Shader.PropertyToID("_Eraser");
    private static readonly int LampID = Shader.PropertyToID("_Lamp");

    private MeshRenderer meshRenderer;
    private Material material;
    private Mesh mesh;
    private ScoreBoard board;
    private Coroutine playing;
    private bool isPicking; // The cards are dealt
    private bool isOver; // Everyone has picked
    private ScoreData[] pickers;
    private readonly List<int> picked = new(); // Which of them are done
    private int struck; // How many of those the board shows

    private readonly ChalkSound chalkSound = new();
    private readonly EraserSound eraserSound = new();
    private readonly BoardEraser eraser = new();
    private float eraserAngle; // Degrees

    private static readonly Vector2 Tray = new(574f, 398f); // The eraser's middle when it lies there, from the top left of the screen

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
        chalkSound.Stop(font);
        eraserSound.Stop(config);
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
        chalkSound.Stop(font);
        eraserSound.Stop(config);
        meshRenderer.enabled = false;
        SetOpen(1f);
        SetBoard(HiddenDrop, 0f);
        SetLamp(0f);
        PlaceEraser(Tray, 0f, 0f);
        picker.Clear();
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
    public void ShowScore(ScoreData[] scores, int round, bool isFinal, int wonCigarettes) { ShowScoreRpc(scores, round, isFinal, wonCigarettes); }

    // Everyone wipes the board. Whoever got cards picks one, and the others see who is still picking
    public void StartPicking(ScoreData[] names) { StartPickingRpc(names); }
    public void MarkPicked(int place) { MarkPickedRpc((byte)place); }
    public void EndPicking() { EndPickingRpc(); }

    // Out of the way at once, for a match that starts over
    public void Cancel()
    {
        if (IsSpawned) CancelRpc();
    }
    #endregion

    #region EVERY MACHINE
    [Rpc(SendTo.ClientsAndHost)]
    private void ShowScoreRpc(ScoreData[] scores, int round, bool isFinal, int wonCigarettes)
    {
        if (playing != null) StopCoroutine(playing);

        isPicking = false;
        isOver = false;
        picked.Clear();
        struck = 0;
        string prize = wonCigarettes > 0 ? " " + wonCigarettes + " CIGS!" : "!";
        board.Write(scores, isFinal ? scores[0].name + "  WINS" + prize : "ROUND " + round);
        playing = StartCoroutine(Play(isFinal));
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void StartPickingRpc(ScoreData[] names)
    {
        pickers = names;
        isPicking = true;
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void MarkPickedRpc(byte place) { picked.Add(place); }

    [Rpc(SendTo.ClientsAndHost)]
    private void EndPickingRpc() { isOver = true; }

    [Rpc(SendTo.ClientsAndHost)]
    private void CancelRpc()
    {
        if (playing != null) StopCoroutine(playing);
        playing = null;
        Hide();
        const float fadeTime = 0.1f;
        AudioManager.Instance.Stop(config.closeSound, fadeTime);
        AudioManager.Instance.Stop(config.openSound, fadeTime);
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
        if (!isFinal) yield return Pick();
        yield return Lift();
        yield return Open();

        playing = null;
        Hide();
    }

    // Its sound has the bars coming in and the slam, so it starts with them
    private IEnumerator Close()
    {
        AudioManager.Instance.Play(config.closeSound);
        for (float passed = 0f; passed < config.closeTime; passed += Time.deltaTime)
        {
            float share = passed / config.closeTime;
            SetOpen(1f - share * share * share);
            yield return null;
        }

        SetOpen(0f);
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

        for (float passed = 0f; passed < time; passed += Time.deltaTime)
        {
            float since = start + passed;
            float bounce = config.bounce * Mathf.Exp(-6f * since) * Mathf.Sin(24f * since);
            SetBoard(bounce, config.swing * Mathf.Exp(-1.7f * since) * Mathf.Sin(5.5f * since));
            SetLamp(GetFlicker(since));
            if (isMarking) DrawMark(passed / time);
            yield return null;
        }

        if (!isMarking) yield break;

        DrawMark(1f);
        chalkSound.Stop(font);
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
        Vector2 place = ToWorld(ToScreen(board.GetMarkPoint(share)));
        dust.Puff(place, 2, 28f);
        chalkSound.Follow(font, 0, place, ScoreBoard.TitleSize, 1f);
    }

    #region PICKING
    private IEnumerator Pick()
    {
        while (!isPicking && !isOver) yield return null;

        PlayerCardController mine = FindMine();
        yield return Wipe(ScoreBoard.GetArea());
        if (mine != null && mine.HasToPick())
        {
            yield return WriteTitle("PICK A CARD");
            yield return picker.Throw(mine);
            yield return picker.Choose(mine);
            if (!isOver) yield return Wipe(ScoreBoard.GetTitleArea());
            if (!isOver) yield return WriteTitle("WAITING ON OPPONENTS");
        }
        else
        {
            yield return WriteTitle("WAITING ON OPPONENTS");
            board.WriteNames(pickers);
            while (!isOver)
            {
                if (struck < picked.Count) yield return StrikeName(picked[struck++]);
                else yield return null;
            }

            for (; struck < picked.Count; struck++) board.StrikeName(picked[struck], 1f); // No time left
        }

        while (!isOver) yield return null;
        yield return picker.PutAway(config.putAwayTime);
    }

    private IEnumerator StrikeName(int place)
    {
        for (float passed = 0f; passed < config.strikeTime; passed += Time.deltaTime)
        {
            board.StrikeName(place, passed / config.strikeTime);
            chalkSound.Follow(font, 0, transform.position, ScoreBoard.TitleSize, 1f);
            yield return null;
        }

        board.StrikeName(place, 1f);
        chalkSound.Stop(font);
    }

    private static PlayerCardController FindMine()
    {
        foreach (PlayerNetworkController player in PlayerNetworkController.All)
        {
            if (player.IsPlayedHere()) return player.GetCardController();
        }

        return null;
    }

    // Takes the eraser out of the tray, wipes whatever is written there, and puts it back
    private IEnumerator Wipe(Rect area)
    {
        if (!board.TryFindWriting(area, out Rect writing)) yield break;

        eraser.Plan(writing, board);
        yield return CarryEraser(Tray, ToScreen(eraser.GetStart()), eraser.GetAngle(0f), true);
        eraserSound.Start(config, ToWorld(ToScreen(eraser.GetStart())));
        yield return FollowEraser(Mathf.Min(config.wipeTime, eraser.GetLength() / config.wipeSpeed));
        yield return CarryEraser(ToScreen(eraser.GetEnd()), Tray, 0f, false);
        PlaceEraser(Tray, 0f, 0f);
    }

    private IEnumerator FollowEraser(float time)
    {
        Vector2 last = eraser.GetStart();
        for (float passed = 0f; passed < time; passed += Time.deltaTime)
        {
            RubBoard(last, eraser.GetPlace(passed / time), eraser.GetAngle(passed / time));
            last = eraser.GetPlace(passed / time);
            yield return null;
        }

        RubBoard(last, eraser.GetEnd(), eraser.GetAngle(1f));
        eraserSound.Stop(config);
    }

    private void RubBoard(Vector2 from, Vector2 to, float angle)
    {
        board.Wipe(from, to, angle);
        PlaceEraser(ToScreen(to), angle, 1f);
        eraserSound.Follow(config, ToWorld(ToScreen(to)), Vector2.Distance(from, to));
        Vector2 felt = to + new Vector2(Random.Range(-20f, 20f), -8f);
        if (Random.value < Time.deltaTime * 40f) dust.Puff(ToWorld(ToScreen(felt)), 1, 22f);
    }

    // In a bow, the way an arm moves, and to the right, where no card is in the way
    private IEnumerator CarryEraser(Vector2 from, Vector2 to, float angle, bool isWiping)
    {
        const float fullWay = 260f; // Pixels. A shorter way takes less time

        float startAngle = eraserAngle;
        Vector2 way = to - from;
        float time = config.eraserTime * Mathf.Clamp(way.magnitude / fullWay, 0.35f, 1.3f);
        float startRoll = material.GetVector(EraserID).w;
        Vector2 bow = new Vector2(-way.y, way.x) * (Random.Range(0.06f, 0.18f) * (way.y > 0f ? -1f : 1f));
        for (float passed = 0f; passed < time; passed += Time.deltaTime)
        {
            float share = passed / time;
            float moved = isWiping ? share * share * (3f - 2f * share) : 1f - (1f - share) * (1f - share); // Lets go softly
            PlaceEraser(Vector2.Lerp(from, to, moved) + bow * Mathf.Sin(moved * Mathf.PI), Mathf.LerpAngle(startAngle, angle, moved), Mathf.Lerp(startRoll, isWiping ? 1f : 0f, moved));
            yield return null;
        }

        PlaceEraser(to, angle, isWiping ? 1f : 0f);
    }

    // On the screen, from its top left. Roll 0 lies in the tray, 1 has its felt on the board
    private void PlaceEraser(Vector2 place, float angle, float roll)
    {
        eraserAngle = angle;
        material.SetVector(EraserID, new Vector4(Mathf.Round(place.x), Mathf.Round(place.y), angle * Mathf.Deg2Rad, roll));
    }

    private static Vector2 ToScreen(Vector2 onSlate) { return new Vector2(SlateLeft + onSlate.x, SlateBottom - onSlate.y); }

    private IEnumerator WriteTitle(string title)
    {
        board.PlanTitle(title);
        for (float passed = 0f; passed < config.writeTime; passed += Time.deltaTime)
        {
            float share = passed / config.writeTime;
            board.WriteTitle(share);
            chalkSound.Follow(font, board.GetTitleStroke(share), transform.position, ScoreBoard.TitleSize, 1f);
            yield return null;
        }

        board.WriteTitle(1f);
        chalkSound.Stop(font);
    }
    #endregion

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

    // Quick at first, then slower until it hits its stops, like the clanks in its sound
    private IEnumerator Open()
    {
        AudioManager.Instance.Play(config.openSound);
        for (float passed = 0f; passed < config.openTime; passed += Time.deltaTime)
        {
            float share = passed / config.openTime;
            SetOpen(1f - (1f - share) * (1f - share));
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
