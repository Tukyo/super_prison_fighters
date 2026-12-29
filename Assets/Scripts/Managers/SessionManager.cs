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
    [SerializeField] private string codeToJoin; // Until there is a start screen: enter a code, then right-click this component > Join

    private NetworkManager networkManager;
    private UnityTransport transport;

    public string JoinCode { get; private set; }

    void Awake()
    {
        networkManager = GetComponent<NetworkManager>();
        transport = GetComponent<UnityTransport>();
    }

    public async void Host()
    {
        await SignIn();
        Allocation allocation = await RelayService.Instance.CreateAllocationAsync(config.maxPlayers - 1); // The host isn't counted
        string code = await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);
        if (this == null) return; // Play stopped while waiting

        transport.SetRelayServerData(allocation.ToRelayServerData(RelayProtocol.DTLS));
        if (!networkManager.StartHost()) return;

        JoinCode = code;
        Debug.Log($"Join code: {code}");
    }

    public async void Join(string code)
    {
        await SignIn();
        JoinAllocation allocation = await RelayService.Instance.JoinAllocationAsync(code);
        if (this == null) return;

        transport.SetRelayServerData(allocation.ToRelayServerData(RelayProtocol.DTLS));
        if (networkManager.StartClient()) JoinCode = code;
    }

    [ContextMenu("Join")]
    private void JoinTypedCode()
    {
        Join(codeToJoin);
    }

    // Relay only talks to signed-in players. This makes an anonymous account, with nothing to fill in
    private async Task SignIn()
    {
        if (UnityServices.State != ServicesInitializationState.Initialized) await UnityServices.InitializeAsync();
        if (!AuthenticationService.Instance.IsSignedIn) await AuthenticationService.Instance.SignInAnonymouslyAsync();
    }
}
