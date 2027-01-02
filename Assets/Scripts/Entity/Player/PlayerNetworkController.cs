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

    public static readonly List<PlayerNetworkController> All = new();
    private static float viewedTick; // The server tick this machine is showing other players at

    private PlayerController playerController;
    private PlayerWeaponController weaponController; // Null on the dummy
    private PlayerToolController toolController; // The same
    private PlayerMeleeController meleeController;
    private HealthController healthController;
    private PlayerDamageController damageController;
    private PlayerCardController cardController;
    private PlayerGroundCards groundCards; // Server only
    private PlayerDummyController dummy; // Null for people
    private PrisonerLook look; // Random until the person playing sends theirs
    private bool hasLook;
    private uint[] weaponPaints = System.Array.Empty<uint>(); // By WeaponID. Only the server needs them, and dummies have none
    private WeaponID weaponOnJoin = WeaponID.Fists; // What he holds when someone joins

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
    private bool isLeaving;
    private readonly Snapshot[] pastStates = new Snapshot[HistorySize]; // By server tick, to rewind targets
    private readonly PixelPose[] pastPoses = new PixelPose[HistorySize];

    // Other clients
    private struct Snapshot
    {
        public int tick;
        public PlayerMoveState state;
    }
    private readonly List<Snapshot> snapshots = new();
    private float shownTick;
    private readonly Queue<ShotData> pendingShots = new(); // Wait until the shooter is shown at the tick they fired
    private readonly Queue<HitData> pendingHits = new(); // The same, for the sound of a punch or kick

    public int CorrectionCount { get; private set; } // How often the server disagreed with the prediction

    public override void OnNetworkSpawn()
    {
        playerController = GetComponent<PlayerController>();
        healthController = GetComponent<HealthController>();
        meleeController = GetComponent<PlayerMeleeController>();
        damageController = GetComponent<PlayerDamageController>();
        cardController = GetComponent<PlayerCardController>();
        dummy = GetComponent<PlayerDummyController>();
        groundCards = new PlayerGroundCards(this);
        if (IsPlayedHere()) TakeLook(playerController.GetLookConfig().GetMyLook());
        else if (!hasLook) TakeLook(PrisonerLook.CreateRandom(playerController.GetLookConfig()));
        else TakeLook(playerController.GetLookConfig().KeepWhatExists(look)); // It came with joining, from someone else's game
        playerController.Initialize(transform.position, look, IsServer || IsOwner);
        if (IsPlayedHere() && !IsServer) SendLookToServerRpc(look);
        if (IsPlayedHere() && ProfileManager.Instance != null) SendWeaponPaintsRpc(ProfileManager.Instance.ListWeaponPaints());

        if (dummy == null || dummy.IsArmed())
        {
            weaponController = GetComponent<PlayerWeaponController>();
            weaponController.Initialize();
            toolController = GetComponent<PlayerToolController>();
            if (!IsServer) weaponController.ShowHeldShape(weaponOnJoin);
        }

        bool isOut = IsServer ? RoundManager.HasToWait(this) : healthController.IsDead();
        if (isOut) playerController.StayOut();

        inputTick = 0;
        confirmedTick = 0;
        lastQueuedTick = 0;
        lastSimulatedTick = 0;
        isBuffering = true;
        isLeaving = false;
        queuedInputs.Clear();
        snapshots.Clear();
        pendingShots.Clear();
        pendingHits.Clear();
        System.Array.Clear(pastStates, 0, HistorySize);
        CorrectionCount = 0;
        All.Add(this);
    }

    public override void OnNetworkDespawn()
    {
        All.Remove(this);
        isLeaving = IsServer && !NetworkManager.ShutdownInProgress && gameObject.scene.isLoaded;
        if (isLeaving && weaponController != null) weaponController.Drop(Vector2.zero); // His weapon stays in the game
        if (isLeaving && toolController != null) toolController.DropAll(Vector2.zero);
        hasLook = false;
    }

    protected override void OnSynchronize<T>(ref BufferSerializer<T> serializer)
    {
        look.NetworkSerialize(serializer);
        if (serializer.IsReader) hasLook = true;
        if (serializer.IsWriter && weaponController != null) weaponOnJoin = playerController.GetMoveState().weapon.id;
        serializer.SerializeValue(ref weaponOnJoin);
    }

    private void TakeLook(PrisonerLook newLook)
    {
        look = newLook;
        hasLook = true;
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
    private void SendLookToServerRpc(PrisonerLook newLook) { SendLookRpc(newLook); }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
    private void SendWeaponPaintsRpc(uint[] paints) { weaponPaints = paints; }

    // Server only. What a weapon gets when he's the first to have it
    public uint GetWeaponPaint(WeaponID id) { return (int)id < weaponPaints.Length ? weaponPaints[(int)id] : 0; }

    [Rpc(SendTo.ClientsAndHost)]
    private void SendLookRpc(PrisonerLook newLook)
    {
        TakeLook(playerController.GetLookConfig().KeepWhatExists(newLook));
        playerController.SetLook(look);
    }

    public override void OnDestroy()
    {
        All.Remove(this); // Leaving play mode doesn't always despawn first
        base.OnDestroy();
    }

    public PlayerWeaponController GetWeaponController() { return weaponController; }
    public PlayerToolController GetToolController() { return toolController; }
    public HealthController GetHealthController() { return healthController; }
    public PlayerDamageController GetDamageController() { return damageController; }
    public PlayerCardController GetCardController() { return cardController; }
    public PlayerController GetPlayerController() { return playerController; }

    void Update()
    {
        if (!IsSpawned) return;

        if (IsPlayedHere()) playerController.ReadInput();
        if (IsPlayedHere() && weaponController != null) weaponController.ReadInput();
        if (IsPlayedHere()) meleeController.ReadInput();
        if (IsPlayedHere() && toolController != null) toolController.ReadInput();
        if (!IsServer && !IsOwner) ShowSnapshots();

        playerController.UpdateLook(config.correctionSmoothing);
        if (weaponController != null) weaponController.UpdateLook();
    }

    void FixedUpdate()
    {
        if (!IsSpawned) return;

        if (IsServer) SimulateOnServer();
        else if (IsOwner) Predict();
    }

    // By the person at this machine
    public bool IsPlayedHere() { return IsOwner && dummy == null; }

    private PlayerInputState TakeInput(int tick)
    {
        if (dummy != null) return TakeDummyInput(tick);

        PlayerInputState input = playerController.TakeInput(tick);
        input.viewedTick = viewedTick;
        if (weaponController != null) weaponController.AddInput(ref input);
        meleeController.AddInput(ref input);
        if (toolController != null) toolController.AddInput(ref input);

        return input;
    }

    private PlayerInputState TakeDummyInput(int tick)
    {
        PlayerInputState input = dummy.Press(this, tick);
        playerController.SetAim(input.aim);
        return input;
    }

    private bool Simulate(PlayerInputState input)
    {
        bool isShot = false;
        if (playerController.IsHeld()) input = new PlayerInputState { tick = input.tick, viewedTick = input.viewedTick, aim = input.aim };
        if (weaponController != null) weaponController.CountHands();
        playerController.Simulate(input);
        if (toolController != null) toolController.Simulate(ref input);
        if (weaponController != null) weaponController.Simulate(input, out isShot);
        meleeController.Simulate(input);

        return isShot;
    }

    private ShotData CreateShot(PlayerInputState input, int tick)
    {
        PlayerMoveState state = playerController.GetMoveState();
        return new ShotData { tick = tick, weapon = state.weapon.id, position = state.position + playerController.GetShoulderOffset(), aim = input.aim, shotNumber = state.weapon.shotCount, isBlood = state.weapon.isBloodShot };
    }

    #region OWNER
    private void Predict()
    {
        inputTick++;
        PlayerInputState input = TakeInput(inputTick);

        if (Simulate(input)) weaponController.LaunchShot(CreateShot(input, inputTick), 0f); // For show; the server fires the real one
        meleeController.Strike(input.aim, 0f, false);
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
        bool isStateRight = predicted.playerState == serverState.playerState && predicted.isCrouched == serverState.isCrouched && predicted.losses == serverState.losses && predicted.arriveTimer > 0f == serverState.arriveTimer > 0f && predicted.IsLeaving() == serverState.IsLeaving() && predicted.IsDashing() == serverState.IsDashing() && predicted.weapon.shotCount == serverState.weapon.shotCount && predicted.weapon.IsSameWeapon(serverState.weapon) && predicted.weapon.HasSameAmmo(serverState.weapon) && predicted.inventory.IsSame(serverState.inventory);
        bool isMeleeRight = predicted.melee.count == serverState.melee.count && predicted.melee.move == serverState.melee.move && predicted.melee.isCharging == serverState.melee.isCharging && predicted.melee.isLocked == serverState.melee.isLocked && predicted.tool.phase == serverState.tool.phase && predicted.flinch.count == serverState.flinch.count;
        if (isPositionRight && isVelocityRight && isStateRight && isMeleeRight) return;

        CorrectionCount++;
        playerController.SetMoveState(serverState);
        stateHistory[tick % HistorySize] = serverState;

        for (int i = tick + 1; i <= inputTick; i++)
        {
            Simulate(inputHistory[i % HistorySize]);
            stateHistory[i % HistorySize] = playerController.GetMoveState();
        }

        playerController.AbsorbCorrection(config.maxSmoothedCorrection);
    }
    #endregion

    #region SERVER
    private void SimulateOnServer()
    {
        int serverTick = GetServerTick();
        playerController.SetAdrenaline(healthController.GetHealth());
        groundCards.Run();

        if (IsOwner) SimulateInput(TakeInput(0), 0f);
        else SimulateQueuedInputs();

        PlayerMoveState state = playerController.GetMoveState();
        pastStates[serverTick % HistorySize] = new Snapshot { tick = serverTick, state = state };
        pastPoses[serverTick % HistorySize] ??= new PixelPose();
        pastPoses[serverTick % HistorySize].CopyFrom(playerController.GetPixelBody().GetPose());
        SendStateRpc(state, serverTick, lastSimulatedTick);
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
        SimulateInput(input, Mathf.Clamp(GetServerTick() - input.viewedTick, 0f, config.maxRewindTicks));
        lastSimulatedTick = input.tick;
    }

    private void SimulateInput(PlayerInputState input, float rewindTicks)
    {
        bool isShot = Simulate(input);
        ShotData shot = isShot ? CreateShot(input, GetServerTick()) : default; // Before he can have another weapon in his hands
        if (playerController.TryTakeCrash(out float side)) damageController.Burst(Vector2.right * side);
        meleeController.Strike(input.aim, rewindTicks, true);
        meleeController.StrikeDash(rewindTicks);
        meleeController.StrikeSlide();
        if (toolController != null) toolController.FinishTick(input.aim);
        if (weaponController != null && input.isPickUpPressed && !playerController.IsHeld()) weaponController.PickUp();
        if (input.isAbilityPressed && !playerController.IsHeld() && !playerController.IsDead()) cardController.UseAbility(playerController.GetAimPoint());
        if (!isShot) return;

        weaponController.LaunchShot(shot, rewindTicks);
        SendShotRpc(shot);
    }

    // Server only
    public void ShareHit(SoundID sound, Vector2 place) { SendHitRpc(new HitData { tick = GetServerTick(), sound = sound, place = place }); }

    // Server only. The blood on what he holds now. In the same order as all other blood, so everyone ends up with the same
    public void ShareWeaponStains(WeaponID weapon, uint[] stains)
    {
        if (!isLeaving) SendWeaponStainsRpc(weapon, LevelPixels.Pack(stains));
    }

    private int GetServerTick() { return Mathf.RoundToInt(Time.fixedTime / Time.fixedDeltaTime); }

    /// <summary>
    /// Where this body was, and how it was bent, that many ticks ago. With 0 it's the body as drawn right now. False if they can't be hit,
    /// because they are or were dead, or were in the middle of a dash.
    /// </summary>
    public bool TryGetPastBody(float ticks, out Vector2 center, out PixelPose pose)
    {
        PixelBody pixelBody = playerController.GetPixelBody();
        center = pixelBody.transform.position;
        pose = pixelBody.GetPose();
        if (playerController.IsDead()) return false;
        if (ticks <= 0f) return !playerController.GetMoveState().IsDashing();

        float pastTick = GetServerTick() - ticks;
        int earlierTick = Mathf.FloorToInt(pastTick);
        Snapshot earlier = pastStates[earlierTick % HistorySize];
        Snapshot later = pastStates[(earlierTick + 1) % HistorySize];
        if (earlier.tick != earlierTick || later.tick != earlierTick + 1) return true; // Only just joined
        if (earlier.state.playerState == PlayerState.Dead || later.state.playerState == PlayerState.Dead) return false;

        float progress = pastTick - earlierTick;
        if ((progress < 0.5f ? earlier : later).state.IsDashing()) return false;

        center = Vector2.Lerp(earlier.state.position, later.state.position, progress);
        pose = pastPoses[(progress < 0.5f ? earlierTick : earlierTick + 1) % HistorySize];
        return true;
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

    [Rpc(SendTo.NotServer)]
    private void SendShotRpc(ShotData shot)
    {
        if (!IsOwner) pendingShots.Enqueue(shot); // The shooter already showed their own
    }

    [Rpc(SendTo.NotServer)]
    private void SendHitRpc(HitData hit)
    {
        if (!IsOwner) pendingHits.Enqueue(hit); // Whoever threw it already heard it
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void SendWeaponStainsRpc(WeaponID weapon, byte[] packed)
    {
        weaponController.ShowHeldShape(weapon);
        uint[] stains = new uint[PixelBody.TotalPixels];
        LevelPixels.Unpack(packed, stains);
        playerController.GetPixelBody().SetWeaponStains(stains);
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
        viewedTick = shownTick;

        while (pendingShots.Count > 0 && pendingShots.Peek().tick <= shownTick)
        {
            weaponController.LaunchShot(pendingShots.Dequeue(), 0f);
        }

        while (pendingHits.Count > 0 && pendingHits.Peek().tick <= shownTick)
        {
            HitData hit = pendingHits.Dequeue();
            AudioManager.Instance.PlayAt(hit.sound, hit.place, 1f);
        }
    }
    #endregion
}
