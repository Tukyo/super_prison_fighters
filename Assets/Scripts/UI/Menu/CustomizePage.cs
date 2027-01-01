using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Changing your prisoner by picking a part of him. From there you go closer, to his photos, or he picks up the board with his name.
/// </summary>
public class CustomizePage : MonoBehaviour
{
    [System.Serializable]
    private struct Zone
    {
        public CustomizeZoneData data;
        public PointingWriting writing;
    }

    [Header("References")]
    [SerializeField] private PlayerLookConfig looks;
    [SerializeField] private MenuConfig config;
    [SerializeField] private CellPrisoner prisoner;
    [SerializeField] private PrisonerPoseData standingPose;

    [Header("All Of Him")]
    [SerializeField] private MenuPage bodyPage;
    [SerializeField] private Zone[] zones;
    [SerializeField] private PointingWriting randomWriting;
    [SerializeField] private DiceRoll dice;
    [SerializeField] private PointingWriting nameWriting; // Without a word: the board already says it
    [SerializeField] private NameBoard board;
    [SerializeField] private HandWriting bodyTurn;
    [SerializeField] private HandWriting bodyBack;

    [Header("Close By")]
    [SerializeField] private CustomizePart part;
    [SerializeField] private MenuPage partPage;
    [SerializeField] private HandWriting partTurn;
    [SerializeField] private HandWriting partBack;
    [SerializeField] private RoomBlur blur;

    [Header("Camera")]
    // Pixels from the middle of the world
    [SerializeField] private Vector2 bodyView;
    [SerializeField] private float bodyZoom = 7.5f;
    [SerializeField] private Vector2 nameView;
    [SerializeField] private float nameZoom = 10f;

    public event System.Action OnClosed;

    private readonly TextEntry entry = new(ProfileManager.LongestName);
    private InputAction turnAction;
    private InputAction submitAction;
    private InputAction cancelAction;
    private InputAction clickAction;
    private CameraController view;
    private PrisonerLook look;
    private CustomizeZoneData shownZone; // The last one you were close to
    private bool isTyping;
    private bool isAsking; // Whether he really wants a random look

    void Awake()
    {
        foreach (Zone zone in zones) zone.writing.OnPressed += () => StartCoroutine(GoClose(zone.data));
        randomWriting.OnPressed += HandleRandom;
        randomWriting.OnSelected += HandleRandomSelected;
        nameWriting.OnPressed += () => StartCoroutine(NameRoutine());
        nameWriting.OnSelected += board.SetHovered;
        bodyTurn.OnPressed += prisoner.Turn;
        partTurn.OnPressed += prisoner.Turn;
        bodyBack.OnPressed += Close;
        bodyPage.OnCancelled += Close;
        bodyPage.OnChosen += HandleChosen;
        partBack.OnPressed += GoBack;
        partPage.OnCancelled += GoBack;
        part.OnTried += prisoner.WearPartly;
        part.OnKept += HandleKept;
    }

    void OnEnable()
    {
        turnAction = InputManager.Get("Menu/Turn");
        submitAction = InputManager.Get("Menu/Submit");
        cancelAction = InputManager.Get("Menu/Cancel");
        clickAction = InputManager.Get("Menu/Click");
        entry.OnChanged += HandleTyped;

        view = CameraManager.Instance.GetCameraController();
        look = ProfileManager.Instance.GetLook();
        board.SetName(ProfileManager.Instance.GetPlayerName());
        bodyPage.gameObject.SetActive(false);
        part.gameObject.SetActive(false);
        StartCoroutine(ShowBody(null));
    }

    // Also when something else took over, like the host leaving
    void OnDisable()
    {
        entry.OnChanged -= HandleTyped;
        if (isTyping) StopTyping();
    }

    void Update()
    {
        if (turnAction.WasPressedThisFrame() && !isTyping) prisoner.Turn();
    }

    private void Close() { StartCoroutine(CloseRoutine()); }

    private IEnumerator CloseRoutine()
    {
        HideBody();
        StartCoroutine(dice.Leave());
        yield return board.Leave();
        OnClosed?.Invoke();
    }

    private void Save() { ProfileManager.Instance.Change(look, ProfileManager.Instance.GetPlayerName()); }

    #region ALL OF HIM
    private IEnumerator ShowBody(MenuOption chosen)
    {
        part.gameObject.SetActive(false);
        prisoner.Wear(look);
        yield return view.MoveView(bodyView, bodyZoom, config.customizeMoveTime);

        bodyPage.gameObject.SetActive(true);
        if (chosen != null) bodyPage.Choose(chosen);
    }

    // What you're on lights up
    private void HandleChosen(MenuOption option)
    {
        foreach (Zone zone in zones)
        {
            if (zone.writing != option) continue;

            prisoner.SetGlow(zone.data.segments);
            return;
        }

        prisoner.SetGlow(System.Array.Empty<BodySegment>());
    }

    private void HideBody()
    {
        bodyPage.gameObject.SetActive(false);
        board.SetHovered(false);
        HandleRandomSelected(false);
        prisoner.SetGlow(System.Array.Empty<BodySegment>());
    }

    // It throws away what he's wearing, so it asks first
    private void HandleRandom()
    {
        if (!isAsking)
        {
            isAsking = true;
            randomWriting.SetText("REALLY?");
            return;
        }

        HandleRandomSelected(false);
        StartCoroutine(RollRoutine());
    }

    private void HandleRandomSelected(bool isSelected)
    {
        if (isSelected || !isAsking) return;

        isAsking = false;
        randomWriting.SetText("RANDOM");
    }

    private IEnumerator RollRoutine()
    {
        yield return dice.Roll();

        look = PrisonerLook.CreateRandom(looks, ProfileManager.Instance.Owns);
        prisoner.Wear(look);
        Save();
    }
    #endregion

    #region CLOSE BY
    private IEnumerator GoClose(CustomizeZoneData zone)
    {
        HideBody();
        StartCoroutine(board.Leave());
        StartCoroutine(blur.FadeIn(config.customizeMoveTime));
        yield return view.MoveView(zone.viewCenter, zone.viewZoom, config.customizeMoveTime);

        shownZone = zone;
        part.Open(zone, look);
    }

    private void GoBack()
    {
        MenuOption writing = null;
        foreach (Zone zone in zones)
        {
            if (zone.data == shownZone) writing = zone.writing;
        }

        StartCoroutine(board.Arrive());
        StartCoroutine(blur.FadeOut(config.customizeMoveTime));
        StartCoroutine(ShowBody(writing));
    }

    private void HandleKept(PrisonerLook newLook)
    {
        look = newLook;
        Save();
    }
    #endregion

    #region HIS NAME
    private IEnumerator NameRoutine()
    {
        HideBody();
        prisoner.FaceFront();
        prisoner.ReachForBoard(config.boardTime);
        StartCoroutine(view.MoveView(nameView, nameZoom, config.customizeMoveTime));
        yield return board.PickUp(config.boardTime);

        prisoner.HoldBoard();
        yield return new WaitForSeconds(Mathf.Max(0f, config.customizeMoveTime - config.boardTime));

        isTyping = true;
        entry.Start(ProfileManager.Instance.GetPlayerName());
        board.SetTyping(true);
        yield return null;

        while (!submitAction.WasPressedThisFrame() && !cancelAction.WasPressedThisFrame() && !clickAction.WasPressedThisFrame()) yield return null;

        StopTyping();
        prisoner.SetPose(standingPose);
        StartCoroutine(board.PutDown(config.boardTime));
        yield return ShowBody(nameWriting);
    }

    private void StopTyping()
    {
        isTyping = false;
        entry.Stop();
        ProfileManager.Instance.Change(look, entry.Text);
        if (board.isActiveAndEnabled) board.SetTyping(false);
    }

    private void HandleTyped() { board.SetName(entry.Text); }
    #endregion
}
