using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// The server moves every player from their inputs. A client predicts its own player with the same code and replays from the server's
/// state when they disagree. Everyone else's player is shown slightly in the past, between two known states.
/// </summary>
[RequireComponent(typeof(PlayerController))]
public class PlayerNetworkController : NetworkBehaviour
{
    [Header("References")]
    [SerializeField] private NetworkConfigData config;

    private const int HistorySize = 256;

    private PlayerController playerController;

    // Owning client
    private readonly PlayerInputState[] inputHistory = new PlayerInputState[HistorySize];
    private readonly PlayerMoveState[] stateHistory = new PlayerMoveState[HistorySize];
    private int inputTick;
    private int confirmedTick;

    // Server
    private readonly Queue<PlayerInputState> queuedInputs = new();
    private int lastQueuedTick;
    private int lastSimulatedTick;
    private bool isBuffering;
    private int serverTick;

    // Other clients
    private struct Snapshot
    {
        public int tick;
        public PlayerMoveState state;
    }
    private readonly List<Snapshot> snapshots = new();
    private float shownTick;

    public int CorrectionCount { get; private set; } // How often the server disagreed with the prediction

    public override void OnNetworkSpawn()
    {
        playerController = GetComponent<PlayerController>();
        playerController.Initialize(transform.position, (int)OwnerClientId, IsServer || IsOwner);

        inputTick = 0;
        confirmedTick = 0;
        lastQueuedTick = 0;
        lastSimulatedTick = 0;
        serverTick = 0;
        isBuffering = true;
        queuedInputs.Clear();
        snapshots.Clear();
        CorrectionCount = 0;
    }

    void Update()
    {
        if (!IsSpawned) return;

        if (IsOwner) playerController.ReadInput();
        if (!IsServer && !IsOwner) ShowSnapshots();

        playerController.UpdateLook();
    }

    void FixedUpdate()
    {
        if (!IsSpawned) return;

        if (IsServer) SimulateOnServer();
        else if (IsOwner) Predict();
    }

    #region OWNER
    private void Predict()
    {
        inputTick++;
        PlayerInputState input = playerController.TakeInput(inputTick);

        playerController.Simulate(input);
        inputHistory[inputTick % HistorySize] = input;
        stateHistory[inputTick % HistorySize] = playerController.GetMoveState();

        int sentCount = Mathf.Min(config.inputsPerMessage, inputTick);
        PlayerInputState[] recentInputs = new PlayerInputState[sentCount]; // Repeats the last few, so one lost message costs nothing
        for (int i = 0; i < sentCount; i++)
        {
            recentInputs[i] = inputHistory[(inputTick - sentCount + 1 + i) % HistorySize];
        }

        SendInputsRpc(recentInputs);
    }

    private void Reconcile(PlayerMoveState serverState, int tick)
    {
        if (tick <= confirmedTick || tick > inputTick || inputTick - tick >= HistorySize) return;
        confirmedTick = tick;

        PlayerMoveState predicted = stateHistory[tick % HistorySize];
        bool isPositionRight = (predicted.position - serverState.position).sqrMagnitude < 0.0001f;
        bool isVelocityRight = (predicted.velocity - serverState.velocity).sqrMagnitude < 0.0001f;
        if (isPositionRight && isVelocityRight && predicted.playerState == serverState.playerState) return;

        CorrectionCount++;
        playerController.SetMoveState(serverState);
        stateHistory[tick % HistorySize] = serverState;

        for (int i = tick + 1; i <= inputTick; i++)
        {
            playerController.Simulate(inputHistory[i % HistorySize]);
            stateHistory[i % HistorySize] = playerController.GetMoveState();
        }
    }
    #endregion

    #region SERVER
    private void SimulateOnServer()
    {
        if (IsOwner) playerController.Simulate(playerController.TakeInput(0));
        else SimulateQueuedInputs();

        serverTick++;
        SendStateRpc(playerController.GetMoveState(), serverTick, lastSimulatedTick);
    }

    private void SimulateQueuedInputs()
    {
        if (isBuffering && queuedInputs.Count < config.bufferedInputs) return;

        isBuffering = queuedInputs.Count == 0;
        if (isBuffering) return;

        SimulateNextInput();
        if (queuedInputs.Count > config.maxQueuedInputs) SimulateNextInput(); // Catches up after a hiccup
    }

    private void SimulateNextInput()
    {
        PlayerInputState input = queuedInputs.Dequeue();
        playerController.SetAim(input.aim);
        playerController.Simulate(input);
        lastSimulatedTick = input.tick;
    }

    [Rpc(SendTo.Server, Delivery = RpcDelivery.Unreliable, InvokePermission = RpcInvokePermission.Owner)]
    private void SendInputsRpc(PlayerInputState[] inputs)
    {
        foreach (PlayerInputState input in inputs)
        {
            if (input.tick <= lastQueuedTick) continue;

            lastQueuedTick = input.tick;
            queuedInputs.Enqueue(input);
        }
    }
    #endregion

    #region OTHER CLIENTS
    [Rpc(SendTo.NotServer, Delivery = RpcDelivery.Unreliable)]
    private void SendStateRpc(PlayerMoveState state, int tick, int simulatedInputTick)
    {
        if (IsOwner)
        {
            Reconcile(state, simulatedInputTick);
            return;
        }

        if (snapshots.Count > 0 && tick <= snapshots[^1].tick) return;
        if (snapshots.Count == 0) shownTick = tick - config.interpolationTicks;

        snapshots.Add(new Snapshot { tick = tick, state = state });
    }

    private void ShowSnapshots()
    {
        if (snapshots.Count == 0) return;

        float targetTick = snapshots[^1].tick - config.interpolationTicks;
        shownTick += Time.deltaTime / Time.fixedDeltaTime;
        shownTick = Mathf.Lerp(shownTick, targetTick, Time.deltaTime * 2f); // Drifts back to the right delay without a visible jump
        if (Mathf.Abs(shownTick - targetTick) > config.interpolationTicks * 3f) shownTick = targetTick;

        while (snapshots.Count > 2 && snapshots[1].tick <= shownTick)
        {
            snapshots.RemoveAt(0);
        }

        Snapshot from = snapshots[0];
        Snapshot to = snapshots.Count > 1 ? snapshots[1] : from;
        float progress = Mathf.InverseLerp(from.tick, to.tick, shownTick);

        PlayerMoveState shown = progress < 0.5f ? from.state : to.state;
        bool isTeleport = from.state.playerState == PlayerState.Dead || to.state.playerState == PlayerState.Dead;
        if (!isTeleport) shown.position = Vector2.Lerp(from.state.position, to.state.position, progress);

        playerController.Show(shown);
    }
    #endregion
}
