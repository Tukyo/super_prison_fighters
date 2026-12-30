using UnityEngine;

[CreateAssetMenu(fileName = "NetworkConfigData", menuName = "Scriptable Objects/Network/NetworkConfigData")]
public class NetworkConfigData : ScriptableObject
{
    [Header("Session")]
    public int maxPlayers = 8; // Including the host. Everyone needs a cell
    public string menuScene = "Scene_Menu";
    public string arenaScene = "Scene_Main";

    [Header("Client To Server")]
    public int inputsPerMessage = 4; // Each message repeats this many recent ticks, to survive lost messages
    public int bufferedInputs = 2; // Ticks the server waits for before moving a player, to absorb uneven arrival
    public int maxQueuedInputs = 6; // Above this the server runs two ticks at once to catch up

    [Header("Server To Client")]
    public float interpolationTicks = 4f; // How far in the past other players are shown

    [Header("Corrections")]
    public float correctionSmoothing = 18f; // How fast a corrected player slides to the right place; higher is faster
    public float maxSmoothedCorrection = 3f; // Units; anything bigger, like a respawn, jumps straight there

    [Header("Hits")]
    public int maxRewindTicks = 15; // How far back the server will go to match what the shooter saw

    [Header("Packets")]
    // Through Relay, the normal 1296 sometimes ends up just too big. That packet never arrives, and everything after it waits forever
    public int packetSize = 1000; // Bytes
}
