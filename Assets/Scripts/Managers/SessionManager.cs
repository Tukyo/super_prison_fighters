using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Multiplayer;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;

/// <summary>
/// Plays over the internet through Unity Relay. The host gets a short code, and anyone who enters it joins that game.
/// </summary>
[RequireComponent(typeof(NetworkManager))]
[RequireComponent(typeof(UnityTransport))]
public class SessionManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private NetworkConfigData config;

    [Header("Testing")]
    [SerializeField] private string codeToJoin; // For an arena started directly: enter a code, then right-click this component > Join

    public const int CodeLength = 6;

    public event System.Action<string> OnEnded; // It didn't work, or it's over. Says why, or nothing when you left yourself

    private NetworkManager networkManager;
    private UnityTransport transport;
    private bool hasConnected;
    private bool isLeaving;
    private int attempt; // Goes up with every try to join and every time you leave

    public string JoinCode { get; private set; }
    public string EndReason { get; private set; } = ""; // Of the last session

    void Awake()
    {
        networkManager = GetComponent<NetworkManager>();
        transport = GetComponent<UnityTransport>();
        networkManager.OnClientConnectedCallback += HandleConnected;
        networkManager.OnClientStopped += HandleStopped;
        networkManager.OnServerStarted += LimitPackets;
        networkManager.OnClientStarted += LimitPackets;
    }

    void OnDestroy()
    {
        networkManager.OnClientConnectedCallback -= HandleConnected;
        networkManager.OnClientStopped -= HandleStopped;
        networkManager.OnServerStarted -= LimitPackets;
        networkManager.OnClientStarted -= LimitPackets;
    }

    // Can only be set once it's running
    private void LimitPackets() { networkManager.MaximumTransmissionUnitSize = config.packetSize; }

    public async void Host()
    {
        try
        {
            await Prepare();
            Allocation allocation = await RelayService.Instance.CreateAllocationAsync(config.maxPlayers - 1); // The host isn't counted
            string code = await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);
            if (this == null) return; // Play stopped while waiting

            transport.SetRelayServerData(allocation.ToRelayServerData(RelayProtocol.DTLS));
            JoinCode = code;
            if (!networkManager.StartHost()) OnEnded?.Invoke("CAN'T HOST");
            else Debug.Log($"Join code: {code}");
        }
        catch (RequestFailedException exception)
        {
            Fail(exception, "NO INTERNET");
        }
    }

    public async void Join(string code)
    {
        try
        {
            int mine = ++attempt;
            await Prepare();
            JoinAllocation allocation = await RelayService.Instance.JoinAllocationAsync(code);
            if (this == null || mine != attempt) return; // Play stopped, or you went back while it was still trying

            transport.SetRelayServerData(allocation.ToRelayServerData(RelayProtocol.DTLS));
            JoinCode = code;
            if (!networkManager.StartClient()) OnEnded?.Invoke("CAN'T JOIN");
        }
        catch (RelayServiceException exception)
        {
            Fail(exception, exception.Reason == RelayExceptionReason.NetworkError ? "NO INTERNET" : "WRONG CODE");
        }
        catch (RequestFailedException exception)
        {
            Fail(exception, "NO INTERNET");
        }
    }

    public void Leave()
    {
        attempt++;
        isLeaving = true;
        networkManager.Shutdown();
    }

    [ContextMenu("Join")]
    private void JoinTypedCode() { Join(codeToJoin); }

    private void Fail(RequestFailedException exception, string reason)
    {
        Debug.LogWarning(exception.Message);
        if (this != null) OnEnded?.Invoke(reason);
    }

    // Relay only talks to signed-in players. This makes an anonymous account, with nothing to fill in
    private async Task Prepare()
    {
        hasConnected = false;
        isLeaving = false;
        while (networkManager.ShutdownInProgress) await Task.Yield(); // The last game is still closing

        if (UnityServices.State != ServicesInitializationState.Initialized) await UnityServices.InitializeAsync();
        if (!AuthenticationService.Instance.IsSignedIn) await AuthenticationService.Instance.SignInAnonymouslyAsync();
    }

    private void HandleConnected(ulong clientId)
    {
        if (clientId == networkManager.LocalClientId) hasConnected = true;
    }

    private void HandleStopped(bool wasHost)
    {
        EndReason = isLeaving ? "" : hasConnected ? "HOST LEFT" : "CAN'T JOIN";
        OnEnded?.Invoke(EndReason);
    }
}
