using UnityEngine;

[CreateAssetMenu(fileName = "NetworkConfigData", menuName = "Scriptable Objects/Network/NetworkConfigData")]
public class NetworkConfigData : ScriptableObject
{
    [Header("Client To Server")]
    public int inputsPerMessage = 4; // Each message repeats this many recent ticks, to survive lost messages
    public int bufferedInputs = 2; // Ticks the server waits for before moving a player, to absorb uneven arrival
    public int maxQueuedInputs = 6; // Above this the server runs two ticks at once to catch up

    [Header("Server To Client")]
    public float interpolationTicks = 4f; // How far in the past other players are shown
}
