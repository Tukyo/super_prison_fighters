using Unity.Netcode;
using UnityEngine;

[RequireComponent(typeof(NetworkManager))]
public class ConnectionManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform[] spawnPoints;

    private NetworkManager networkManager;

    void Start()
    {
        networkManager = GetComponent<NetworkManager>();
        networkManager.NetworkConfig.ConnectionApproval = true;
        networkManager.ConnectionApprovalCallback = HandleApproval;

        if (IsJoining()) networkManager.StartClient();
        else networkManager.StartHost();
    }

    // Until there are join codes: the main editor hosts, and extra players join it on this PC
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
