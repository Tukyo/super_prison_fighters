using System.Collections;
using UnityEngine;

/// <summary>
/// The menu after the title: your cell from the outside, the inside of it, and the block with everyone in the lobby.
/// </summary>
public class CellMenuController : MonoBehaviour
{
    [Header("Title")]
    [SerializeField] private TitleStamp stamp;
    [SerializeField] private TitleCollapse collapse;
    [SerializeField] private GameObject titleRoom;
    [SerializeField] private GameObject titleScreen;

    [Header("Places")]
    [SerializeField] private GameObject block; // Every cell from the outside
    [SerializeField] private GameObject room; // Yours. It's also what you see through the bars from the title
    [SerializeField] private GameObject[] lobbyFurniture; // What your cell has instead while you're in the lobby
    [SerializeField] private CellFurniture roomFurniture;
    [SerializeField] private ArenaLight roomLamp;
    [SerializeField] private LobbyCell[] cells; // By seat. The first is yours until you're online
    [SerializeField] private Transform menuDoor; // With the plates on it
    [SerializeField] private GameObject lobbyDoor; // The same door without
    [SerializeField] private CellPrisoner roomPrisoner;

    [Header("Outside")]
    [SerializeField] private MenuPage doorPage;
    [SerializeField] private MenuPlate playPlate;
    [SerializeField] private MenuPlate quitPlate;

    [Header("Inside")]
    [SerializeField] private MenuPage roomPage;
    [SerializeField] private HandWriting hostWriting;
    [SerializeField] private HandWriting joinWriting;
    [SerializeField] private HandWriting customizeWriting;
    [SerializeField] private HandWriting roomBack;
    [SerializeField] private HandWriting roomMessage;
    [SerializeField] private MenuPage joinBackPage;
    [SerializeField] private JoinPage joinPage;
    [SerializeField] private HandWriting joinBack;
    [SerializeField] private CustomizePage customizePage;
    [SerializeField] private CustomizeMenu customizeMenu; // Comes before every page of it

    [Header("Lobby")]
    [SerializeField] private MenuPage lobbyPage;
    [SerializeField] private MenuPlate startPlate;
    [SerializeField] private MenuPlate invitePlate;
    [SerializeField] private MenuPlate lobbyCustomizePlate;
    [SerializeField] private MenuPlate leavePlate;

    [Header("Settings")]
    [SerializeField] private MenuConfig config;
    [SerializeField] private PrisonerPoseData sittingPose;
    [SerializeField] private PrisonerPoseData standingPose;

    // Where the camera looks, in pixels from the middle of the world, and how far it zooms in
    private static readonly Vector2 DoorView = new(-180f, 72f);
    private static readonly Vector2 RoomView = new(-191f, 67f);
    private static readonly Vector2 LobbyView = Vector2.zero;
    private const int DoorZoom = 4;
    private const int RoomZoom = 6;
    private const int LobbyZoom = 2;

    private const int DoorSlide = 62; // Pixels
    private static readonly Vector2 RoomBed = new(-150f, 49.5f); // Where his body's middle is
    private static readonly Vector2 RoomFloor = new(-173f, 49.5f);
    private static readonly Vector2 CigaretteLanding = new(-127f, 25f); // In front of the bed, away from where he goes

    private static readonly Vector2 Doorway = new(-198f, 70f); // Everything around it moves past you on the way in
    private const float Closest = 0.86f; // Of the way to the bars' own place, where they are far off screen

    private SessionManager session;
    private LightWall[] blockWalls;
    private Vector3 doorPlace;
    private bool isOnInvite;

    void OnEnable() { GameManager.OnApplicationStateChanged += HandleApplicationStateChanged; }
    void OnDisable() { GameManager.OnApplicationStateChanged -= HandleApplicationStateChanged; }

    void Start()
    {
        session = ConnectionManager.Instance.GetSession();
        doorPlace = menuDoor.localPosition;
        blockWalls = block.GetComponentsInChildren<LightWall>(true);

        playPlate.OnPressed += HandlePlay;
        quitPlate.OnPressed += HandleQuit;
        hostWriting.OnPressed += HandleHost;
        joinWriting.OnPressed += ShowJoin;
        customizeWriting.OnPressed += ShowCustomize;
        roomBack.OnPressed += HandleRoomBack;
        roomPage.OnCancelled += HandleRoomBack;
        joinPage.OnEntered += HandleCodeEntered;
        joinBack.OnPressed += HandleJoinBack;
        joinBackPage.OnCancelled += HandleJoinBack;
        customizePage.OnClosed += () => ShowLook(false);
        customizeMenu.OnLookChosen += () => ShowLook(true);
        customizeMenu.OnClosed += HandleCustomizeClosed;
        startPlate.OnPressed += HandleStart;
        invitePlate.OnPressed += HandleInvite;
        invitePlate.OnSelected += HandleInviteSelected;
        lobbyCustomizePlate.OnPressed += ShowCustomize;
        leavePlate.OnPressed += HandleLeave;
        session.OnEnded += HandleSessionEnded;
        LobbyPlayer.OnChanged += HandleLobbyChanged;
    }

    // The session outlives this scene
    void OnDestroy()
    {
        LobbyPlayer.OnChanged -= HandleLobbyChanged;
        if (session != null) session.OnEnded -= HandleSessionEnded;
        if (UserInterfaceManager.Instance != null) UserInterfaceManager.Instance.CloseLayer(UserInterfaceLayer.Menu);
    }

    private void HandleApplicationStateChanged(ApplicationState newState)
    {
        if (newState != ApplicationState.Menu) return;

        UserInterfaceManager.Instance.OpenLayer(UserInterfaceLayer.Menu);
        StartCoroutine(OpenRoutine());
    }

    private IEnumerator OpenRoutine()
    {
        yield return null; // Coming back from a fight, this scene has only just loaded

        bool isFromTitle = stamp.IsFinished;
        if (isFromTitle)
        {
            stamp.Stop();
            yield return collapse.Play();
        }

        titleScreen.SetActive(false);
        titleRoom.SetActive(false);
        if (isFromTitle)
        {
            yield return new WaitForSeconds(config.darkTime);
            yield return WakeRoutine();
            yield break;
        }

        SkyManager.Instance.Brightness = 1f;
        if (LobbyPlayer.GetMine() != null) ShowLobby();
        else ShowRoom(session.EndReason);
    }

    #region VIEWS
    private void HidePages()
    {
        doorPage.gameObject.SetActive(false);
        roomPage.gameObject.SetActive(false);
        joinPage.gameObject.SetActive(false);
        customizePage.gameObject.SetActive(false);
        customizeMenu.gameObject.SetActive(false);
        lobbyPage.gameObject.SetActive(false);
    }

    private void ShowBlock(Vector2 view, int zoom)
    {
        HidePages();
        PassBlock(0f);
        block.SetActive(true);
        CameraManager.Instance.GetCameraController().SetView(view, zoom);
    }

    // How far you are on the way in. The bars and the walls around them come closer much faster than the room
    private void PassBlock(float share)
    {
        float size = 1f / (1f - share * Closest);
        block.transform.localScale = new Vector3(size, size, 1f);
        block.transform.position = Doorway * ((1f - size) * PixelScale.UnitsPerPixel);
        bool isStoppingLight = share < 0.05f; // Before the lamp is carried up into the beam
        foreach (LightWall wall in blockWalls) wall.enabled = isStoppingLight;
    }

    private void ShowFurniture(bool isLobby)
    {
        foreach (GameObject piece in lobbyFurniture) piece.SetActive(isLobby);
    }

    // Everyone else's cell is dark while you're alone
    private void ShowDoor(bool isSmoking)
    {
        ShowBlock(DoorView, DoorZoom);
        foreach (LobbyCell cell in cells) cell.ShowEmpty();
        ShowFurniture(false);
        room.SetActive(true);
        roomFurniture.Show(ProfileManager.Instance.GetCell());
        roomLamp.enabled = false;
        roomPrisoner.Show(ProfileManager.Instance.GetLook(), sittingPose, isSmoking);
        roomPrisoner.SetPlace(RoomBed);
        menuDoor.gameObject.SetActive(true);
        lobbyDoor.SetActive(false);
    }

    private void ShowRoom(string message)
    {
        StopAllCoroutines();
        HidePages();
        block.SetActive(false);
        room.SetActive(true);
        roomFurniture.Show(ProfileManager.Instance.GetCell());
        roomLamp.enabled = true;
        CameraManager.Instance.GetCameraController().SetView(RoomView, RoomZoom);
        roomPrisoner.Show(ProfileManager.Instance.GetLook(), standingPose, false);
        roomPrisoner.SetPlace(RoomFloor);
        ShowCustomizeWriting(true);
        roomPage.gameObject.SetActive(true);
        roomMessage.SetText(message);
    }

    private void ShowJoin()
    {
        roomPage.gameObject.SetActive(false);
        joinPage.gameObject.SetActive(true);
    }

    private void ShowCustomize()
    {
        ShowRoom("");
        roomPage.gameObject.SetActive(false);
        customizeMenu.gameObject.SetActive(true);
    }

    // Or back to the photos
    private void ShowLook(bool isShown)
    {
        customizePage.gameObject.SetActive(isShown);
        customizeMenu.gameObject.SetActive(!isShown);
    }

    private void ShowLobby()
    {
        StopAllCoroutines();
        ShowBlock(LobbyView, LobbyZoom);
        room.SetActive(false);
        ShowFurniture(true);
        menuDoor.gameObject.SetActive(false);
        lobbyDoor.SetActive(true);
        lobbyPage.gameObject.SetActive(true);

        bool isHost = ConnectionManager.Instance.IsHost();
        startPlate.SetEnabled(isHost);
        startPlate.SetLabel(isHost ? null : "WAITING");
        FillCells();
    }

    private void FillCells()
    {
        for (int seat = 0; seat < cells.Length; seat++)
        {
            LobbyPlayer player = FindPlayer(seat);
            if (player == null) cells[seat].ShowEmpty();
            else cells[seat].ShowPlayer(player.GetLook(), player.GetCell(), player.GetShownName(), player.IsOwner);
        }
    }

    private static LobbyPlayer FindPlayer(int seat)
    {
        foreach (LobbyPlayer player in LobbyPlayer.All)
        {
            if (player.GetSeat() == seat && player.HasLook()) return player;
        }

        return null;
    }
    #endregion

    #region OUTSIDE
    // Out of the dark, with a bulb that needs a few tries
    private IEnumerator WakeRoutine()
    {
        ShowDoor(true);
        SkyManager.Instance.Brightness = 0.12f;
        yield return cells[0].FlickerOn();

        doorPage.gameObject.SetActive(true);
        for (float time = 0f; time < 0.3f; time += Time.deltaTime)
        {
            SkyManager.Instance.Brightness = Mathf.Lerp(0.12f, 1f, time / 0.3f);
            yield return null;
        }

        SkyManager.Instance.Brightness = 1f;
    }

    private void HandlePlay()
    {
        StopAllCoroutines(); // Or he lights another one on the way
        SkyManager.Instance.Brightness = 1f;
        StartCoroutine(ComeInRoutine());
    }

    private void HandleQuit()
    {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    // Faster and faster until it slams, like the gate in the arena
    private IEnumerator CloseDoor()
    {
        AudioManager.Instance.PlayPitched(config.doorCloseSound, menuDoor.position, 1f, config.doorPitch);
        for (float time = 0f; time < config.doorCloseTime; time += Time.deltaTime)
        {
            float share = time / config.doorCloseTime;
            MoveDoor(Mathf.RoundToInt(DoorSlide * (1f - share * share * share)));
            yield return null;
        }

        MoveDoor(0);
    }

    // Quick at first, then slower until it hits its stops, like the clanks in its sound
    private IEnumerator OpenDoor()
    {
        AudioManager.Instance.PlayPitched(config.doorOpenSound, menuDoor.position, 1f, config.doorPitch);
        for (float time = 0f; time < config.doorOpenTime; time += Time.deltaTime)
        {
            float left = 1f - time / config.doorOpenTime;
            MoveDoor(Mathf.RoundToInt(DoorSlide * (1f - left * left)));
            yield return null;
        }

        MoveDoor(DoorSlide);
    }

    private void MoveDoor(int slide) { menuDoor.localPosition = doorPlace + Vector3.left * (slide * PixelScale.UnitsPerPixel); }

    private IEnumerator ComeInRoutine()
    {
        yield return new WaitForSeconds(0.12f); // The plate goes in first
        doorPage.enabled = false;
        roomPrisoner.Rest(0.2f); // He may have been lighting one
        Coroutine opening = StartCoroutine(OpenDoor());
        yield return new WaitForSeconds(config.doorWalkDelay); // Open far enough to go through

        doorPage.enabled = true;
        HidePages();
        yield return PassRoutine(0f, 1f);
        yield return opening;

        block.SetActive(false);
        CameraManager.Instance.GetCameraController().SetView(RoomView, RoomZoom);
        yield return new WaitForSeconds(config.standUpTime);

        if (roomPrisoner.IsSmoking) yield return roomPrisoner.Flick(CigaretteLanding);

        roomMessage.SetText("");
        ShowCustomizeWriting(false);
        roomPage.gameObject.SetActive(true);
        yield return roomPrisoner.GetUp(RoomFloor, standingPose);

        ShowCustomizeWriting(true);
    }

    // It's where he sits, so it waits until he's out of the way
    private void ShowCustomizeWriting(bool isShown)
    {
        customizeWriting.SetEnabled(isShown);
        customizeWriting.gameObject.SetActive(isShown);
    }

    // The camera goes through the open door, or back out. The room never changes on the way, so there's no cut
    private IEnumerator PassRoutine(float from, float to)
    {
        CameraController view = CameraManager.Instance.GetCameraController();
        roomLamp.enabled = true;
        for (float time = 0f; time < config.walkInTime; time += Time.deltaTime)
        {
            float share = Mathf.SmoothStep(from, to, time / config.walkInTime);
            PassBlock(share);
            float inside = Mathf.Clamp01(share * 2f - 1f); // The room's own lamp takes over once the walls are out of the way
            cells[0].SetLampStrength(1f - inside);
            roomLamp.SetShare(inside);
            view.SetViewBetween(Vector2.Lerp(DoorView, RoomView, share), Mathf.Lerp(DoorZoom, RoomZoom, share));
            yield return null;
        }

        cells[0].SetLampStrength(1f);
        roomLamp.SetShare(1f);
    }

    private void HandleRoomBack()
    {
        StopAllCoroutines(); // He may still be getting up
        StartCoroutine(GoOutRoutine());
    }

    private IEnumerator GoOutRoutine()
    {
        roomPage.gameObject.SetActive(false);
        StartCoroutine(roomPrisoner.SitDown(RoomBed, sittingPose));
        yield return new WaitForSeconds(config.riseTime * 2.4f); // He's still sitting down when you leave

        foreach (LobbyCell cell in cells) cell.ShowEmpty();
        ShowFurniture(false);
        menuDoor.gameObject.SetActive(true);
        lobbyDoor.SetActive(false);
        MoveDoor(DoorSlide);
        PassBlock(1f);
        block.SetActive(true);
        cells[0].SetLamp(true);
        yield return PassRoutine(1f, 0f);

        roomLamp.enabled = false;
        PassBlock(0f);
        CameraManager.Instance.GetCameraController().SetView(DoorView, DoorZoom);
        yield return CloseDoor();

        doorPage.gameObject.SetActive(true);
        yield return new WaitForSeconds(config.relightTime);

        yield return roomPrisoner.LightUp();
    }
    #endregion

    #region INSIDE
    private void HandleHost()
    {
        roomPage.gameObject.SetActive(false);
        roomPage.gameObject.SetActive(true);
        roomMessage.SetText("OPENING...");
        roomPage.enabled = false;
        session.Host();
    }

    private void HandleCodeEntered(string code) { session.Join(code); }

    private void HandleJoinBack()
    {
        session.Leave(); // In case it was still trying
        ShowRoom("");
    }

    private void HandleCustomizeClosed()
    {
        customizeMenu.gameObject.SetActive(false);
        LobbyPlayer mine = LobbyPlayer.GetMine();
        if (mine == null)
        {
            StartCoroutine(LeaveHimRoutine());
            return;
        }

        mine.SendProfile();
        ShowLobby();
    }

    private IEnumerator LeaveHimRoutine()
    {
        yield return CameraManager.Instance.GetCameraController().MoveView(RoomView, RoomZoom, config.customizeMoveTime);
        ShowRoom("");
    }

    private void HandleSessionEnded(string reason)
    {
        roomPage.enabled = true;
        if (reason.Length == 0) return;

        if (joinPage.gameObject.activeSelf) joinPage.Reopen(reason);
        else ShowRoom(reason);
    }
    #endregion

    #region LOBBY
    private void HandleLobbyChanged()
    {
        LobbyPlayer mine = LobbyPlayer.GetMine();
        if (mine == null || !mine.HasLook() || GameManager.Instance.GetApplicationState() != ApplicationState.Menu) return;

        roomPage.enabled = true;
        bool isWaiting = roomPage.gameObject.activeSelf || joinPage.gameObject.activeSelf;
        if (isWaiting) ShowLobby();
        else if (lobbyPage.gameObject.activeSelf) FillCells();
    }

    private void HandleStart() { ConnectionManager.Instance.StartFight(); }

    // The plate shows the code while you're on it
    private void HandleInviteSelected(bool isSelected)
    {
        isOnInvite = isSelected;
        invitePlate.SetLabel(isSelected ? session.JoinCode : null);
    }

    private void HandleInvite()
    {
        GUIUtility.systemCopyBuffer = session.JoinCode;
        StartCoroutine(ShowCopied());
    }

    private IEnumerator ShowCopied()
    {
        invitePlate.SetLabel("COPIED");
        yield return new WaitForSeconds(0.9f);
        HandleInviteSelected(isOnInvite);
    }

    private void HandleLeave()
    {
        session.Leave();
        ShowRoom("");
    }
    #endregion
}
