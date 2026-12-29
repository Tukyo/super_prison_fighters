using Unity.Netcode;
using UnityEngine;

public enum ConnectionMode
{
    Local, // Everyone is on this PC
    Online // Through Relay, with a join code
}

[RequireComponent(typeof(NetworkManager))]
[RequireComponent(typeof(SessionManager))]
public class ConnectionManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform[] spawnPoints;

    [Header("Settings")]
    [SerializeField] private ConnectionMode mode = ConnectionMode.Local;

    private NetworkManager networkManager;

    void Start()
    {
        networkManager = GetComponent<NetworkManager>();
        networkManager.NetworkConfig.ConnectionApproval = true;
        networkManager.ConnectionApprovalCallback = HandleApproval;

        if (mode == ConnectionMode.Local) StartLocal();
        else if (!IsJoining()) GetComponent<SessionManager>().Host(); // Extra players wait for a code
    }

    public Vector2 GetRandomSpawnPoint() { return spawnPoints[Random.Range(0, spawnPoints.Length)].position; }

    private void StartLocal()
    {
        if (IsJoining()) networkManager.StartClient();
        else networkManager.StartHost();
    }

    // Until there is a start screen: the main editor hosts, and extra players join it
    private bool IsJoining()
    {
#if UNITY_EDITOR
        return !Unity.Multiplayer.Playmode.CurrentPlayer.IsMainEditor;
#else
        return System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-join") >= 0;
#endif
    }

    private void HandleApproval(NetworkManager.ConnectionApprovalRequest request, NetworkManager.ConnectionApprovalResponse response)
    {
        int spawnIndex = (int)(request.ClientNetworkId % (ulong)spawnPoints.Length);

        response.Approved = true;
        response.CreatePlayerObject = true;
        response.Position = spawnPoints[spawnIndex].position;
        response.Rotation = Quaternion.identity;
    }
}
