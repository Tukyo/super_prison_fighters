using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum ConnectionMode
{
    Local, // Everyone is on this PC
    Online, // Through Relay, with a join code
    Menu // Waits until someone hosts or joins in the menu
}

/// <summary>
/// Who is in the game and where: gives everyone a cell in the lobby, and takes them all to a fight and back.
/// </summary>
[RequireComponent(typeof(NetworkManager))]
[RequireComponent(typeof(SessionManager))]
public class ConnectionManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private NetworkConfigData config;
    [SerializeField] private LobbyPlayer lobbyPlayerPrefab;

    [Header("Settings")]
    [SerializeField] private ConnectionMode mode = ConnectionMode.Local;

    public static ConnectionManager Instance { get; private set; }

    private NetworkManager networkManager;
    private SessionManager sessionManager;

    public SessionManager GetSession() { return sessionManager; }
    public bool IsHost() { return networkManager.IsHost; }
    public bool IsFromMenu() { return mode == ConnectionMode.Menu; }

    // The one from the scene you started in stays, with its connection
    void Awake()
    {
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        networkManager = GetComponent<NetworkManager>();
        sessionManager = GetComponent<SessionManager>();
        networkManager.NetworkConfig.ConnectionApproval = true;
        networkManager.ConnectionApprovalCallback = HandleApproval;
        networkManager.OnClientConnectedCallback += HandleClientConnected;
        sessionManager.OnEnded += HandleSessionEnded;
    }

    void OnDestroy()
    {
        if (Instance != this) return;

        Instance = null;
        networkManager.OnClientConnectedCallback -= HandleClientConnected;
        sessionManager.OnEnded -= HandleSessionEnded;
    }

    IEnumerator Start()
    {
        yield return null; // Players need the rest of the scene to have started

        if (Instance != this || mode == ConnectionMode.Menu) yield break;

        if (mode == ConnectionMode.Local) StartLocal();
        else if (!IsJoining()) sessionManager.Host(); // Extra players wait for a code
    }

    private void StartLocal()
    {
        if (IsJoining()) networkManager.StartClient();
        else networkManager.StartHost();
    }

    // For an arena started directly: the main editor hosts, and extra players join it
    private bool IsJoining()
    {
#if UNITY_EDITOR
        return !Unity.Multiplayer.Playmode.CurrentPlayer.IsMainEditor;
#else
        return System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-join") >= 0;
#endif
    }

    private bool IsInArena() { return SceneManager.GetActiveScene().name == config.arenaScene; }

    // From the menu, fighters appear once the arena is there
    private void HandleApproval(NetworkManager.ConnectionApprovalRequest request, NetworkManager.ConnectionApprovalResponse response)
    {
        response.Approved = true;
        response.CreatePlayerObject = !IsFromMenu();
        if (IsFromMenu()) return;

        response.Position = LevelManager.GetSpawnPoint((int)request.ClientNetworkId);
        response.Rotation = Quaternion.identity;
    }

    #region LOBBY
    private void HandleClientConnected(ulong clientId)
    {
        if (!networkManager.IsServer || !IsFromMenu()) return;

        LobbyPlayer player = Instantiate(lobbyPlayerPrefab);
        player.NetworkObject.SpawnWithOwnership(clientId); // Comes along to other scenes
        player.SetSeat(FindFreeSeat());
        if (IsInArena()) SpawnFighter(clientId);
    }

    private int FindFreeSeat()
    {
        for (int seat = 0; seat < config.maxPlayers; seat++)
        {
            bool isTaken = false;
            foreach (LobbyPlayer player in LobbyPlayer.All) isTaken |= player.GetSeat() == seat;
            if (!isTaken) return seat;
        }

        return config.maxPlayers - 1;
    }
    #endregion

    #region FIGHT
    // Host only
    public void StartFight()
    {
        networkManager.SceneManager.OnLoadEventCompleted += HandleArenaLoaded;
        networkManager.SceneManager.LoadScene(config.arenaScene, LoadSceneMode.Single);
    }

    private void HandleArenaLoaded(string sceneName, LoadSceneMode loadMode, List<ulong> loaded, List<ulong> timedOut)
    {
        if (sceneName != config.arenaScene) return;

        networkManager.SceneManager.OnLoadEventCompleted -= HandleArenaLoaded;
        StartCoroutine(SpawnFighters(loaded));
    }

    // Everything in the arena has to start first, like its camera
    private IEnumerator SpawnFighters(List<ulong> clientIds)
    {
        yield return null;
        yield return null;
        foreach (ulong clientId in clientIds)
        {
            if (networkManager.ConnectedClients.ContainsKey(clientId)) SpawnFighter(clientId);
        }
    }

    private void SpawnFighter(ulong clientId)
    {
        if (networkManager.ConnectedClients[clientId].PlayerObject != null) return;

        Vector2 place = LevelManager.GetSpawnPoint(FindSeat(clientId));
        GameObject fighter = Instantiate(networkManager.NetworkConfig.PlayerPrefab, place, Quaternion.identity);
        fighter.GetComponent<NetworkObject>().SpawnAsPlayerObject(clientId, true);
    }

    private static int FindSeat(ulong clientId)
    {
        foreach (LobbyPlayer player in LobbyPlayer.All)
        {
            if (player.OwnerClientId == clientId) return player.GetSeat();
        }

        return 0;
    }

    // The host takes everyone along, anyone else goes alone
    public void GoBackToCells()
    {
        if (!IsHost())
        {
            sessionManager.Leave();
            return;
        }

        RoundManager.Instance.CallOff();
        RemoveFightObjects();
        networkManager.SceneManager.LoadScene(config.menuScene, LoadSceneMode.Single);
    }

    // Fighters, dummies, guns and pieces that lie around would come along otherwise
    private void RemoveFightObjects()
    {
        List<NetworkObject> removed = new();
        foreach (NetworkObject spawned in networkManager.SpawnManager.SpawnedObjectsList)
        {
            if (!spawned.InScenePlaced && spawned.GetComponent<LobbyPlayer>() == null) removed.Add(spawned);
        }

        foreach (NetworkObject spawned in removed) spawned.Despawn(true);
    }

    private void HandleSessionEnded(string reason)
    {
        if (IsFromMenu() && IsInArena()) SceneManager.LoadScene(config.menuScene);
    }
    #endregion
}
