using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Throws what he carries on his belt. Holding the button pulls the pin and aims, and letting go throws. The fuse burns meanwhile, so if he
/// waits too long it goes off in his hand.
/// </summary>
[RequireComponent(typeof(PlayerController))]
public class PlayerToolController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private WeaponRegistry weapons;
    [SerializeField] private WeaponHandlingConfig handling;
    [SerializeField] private DroppedTool droppedPrefab;
    [SerializeField] private MeshFilter handMesh;

    // What the server still has to do after a tick
    private enum ToolEvent
    {
        None,
        Pin_Out,
        Thrown,
        Gone_Off
    }

    private const float LayerSpeed = 14f;

    private PlayerController playerController;
    private PlayerNetworkController networkController;
    private InputAction toolAction;
    private bool isPressed; // Kept until the next tick takes it
    private ToolEvent due;
    private ToolState dueTool; // As it was then

    private readonly PixelMesh hand = new();
    private readonly List<Vector2Int> cells = new();
    private readonly List<Color32> colors = new();
    private ToolPhase shownPhase;
    private float shownTime;
    private float shownAmount;
    private float standAmount;
    private BodyPose shownPose;

    public void Initialize()
    {
        playerController = GetComponent<PlayerController>();
        networkController = GetComponent<PlayerNetworkController>();
        toolAction = InputManager.Get("Player/Tool");
        hand.Create(handMesh);
        isPressed = false;
        due = ToolEvent.None;
        shownPhase = ToolPhase.None;
        shownTime = 0f;
        shownAmount = 0f;
        standAmount = 1f;
    }

    void OnDestroy()
    {
        if (playerController != null) hand.Remove(); // Otherwise he never spawned
    }

    private ToolData GetData(WeaponID id) { return weapons.Get(id).tool; }

    // What he's throwing, or would throw next
    public ToolData GetThrowable()
    {
        PlayerMoveState state = playerController.GetMoveState();
        return GetData(state.tool.phase != ToolPhase.None ? state.tool.id : state.inventory.tool);
    }

    #region INPUT
    public void ReadInput()
    {
        if (toolAction.WasPressedThisFrame()) isPressed = true;
    }

    public void AddInput(ref PlayerInputState input)
    {
        input.isToolPressed = isPressed;
        input.isToolHeld = toolAction.IsPressed();
        isPressed = false;
    }
    #endregion

    #region EVERY TICK
    /// <summary>
    /// Runs one tick, and takes away what he can't do meanwhile. It depends only on the state and the input, so it can be predicted.
    /// </summary>
    public void Simulate(ref PlayerInputState input)
    {
        PlayerMoveState state = playerController.GetMoveState();
        if (state.playerState == PlayerState.Dead || state.freezeTimer > 0f) return;

        if (playerController.IsHeld()) PutBack(ref state);
        else if (state.tool.phase != ToolPhase.None) Advance(ref state, input);
        else if (input.isToolPressed && CanStart(state)) Begin(ref state);

        playerController.SetMoveState(state);
        if (state.tool.phase == ToolPhase.None) return;

        input.isTriggerPressed = false;
        input.isTriggerHeld = false;
        input.isReloadPressed = false;
        input.isKickPressed = false;
        input.isKickHeld = false;
        input.isThrowPressed = false;
    }

    private static bool CanStart(PlayerMoveState state)
    {
        bool isBusy = state.IsDashing() || state.IsOnLedge() || state.melee.isSprintAttack;
        return state.inventory.tools > 0 && state.CountHands() > 0 && !isBusy;
    }

    private static void Begin(ref PlayerMoveState state)
    {
        state.tool = new ToolState { phase = ToolPhase.Pulling, id = state.inventory.tool, isInBackHand = state.HasLost(BodyLoss.Front_Hand) };
        state.weapon.isReloading = false;
        state.weapon.burstShotsLeft = 0;
        state.melee.Stop();
    }

    // The round is over. It never went off
    private static void PutBack(ref PlayerMoveState state)
    {
        if (state.tool.HasPinOut()) state.inventory.AddTool(state.tool.id, state.tool.paint);
        state.tool = default;
    }

    private void Advance(ref PlayerMoveState state, PlayerInputState input)
    {
        ToolData data = GetData(state.tool.id);
        state.tool.time += Time.fixedDeltaTime;
        if (state.tool.HasPinOut())
        {
            state.tool.fuse -= Time.fixedDeltaTime;
            if (state.tool.fuse <= 0f)
            {
                Remember(ToolEvent.Gone_Off, state.tool);
                state.tool = default;
                return;
            }
        }

        switch (state.tool.phase)
        {
            case ToolPhase.Pulling:
                if (state.tool.time < data.pullTime) return;

                state.tool.paint = state.inventory.TakeTool();
                state.tool.fuse = data.fuse;
                state.tool.Enter(ToolPhase.Holding);
                Remember(ToolEvent.Pin_Out, state.tool);
                break;
            case ToolPhase.Holding:
                if (!input.isToolHeld && state.tool.time >= data.readyTime - data.pullTime) state.tool.Enter(ToolPhase.Throwing);
                break;
            case ToolPhase.Throwing:
                if (state.tool.time < data.throwTime) return;

                Remember(ToolEvent.Thrown, state.tool);
                state.tool.Enter(ToolPhase.Recovering);
                break;
            case ToolPhase.Recovering:
                if (state.tool.time >= data.recoverTime) state.tool = default;
                break;
        }
    }

    private void Remember(ToolEvent newEvent, ToolState tool)
    {
        due = newEvent;
        dueTool = tool;
    }

    /// <summary>
    /// Server only, after the whole tick, because a blast changes him too.
    /// </summary>
    public void FinishTick(Vector2 aimed)
    {
        ToolEvent happened = due;
        due = ToolEvent.None;
        switch (happened)
        {
            case ToolEvent.Pin_Out:
                ThrowPin();
                break;
            case ToolEvent.Thrown:
                Throw(aimed);
                break;
            case ToolEvent.Gone_Off:
                WeaponData weapon = weapons.Get(dueTool.id);
                ExplosionManager.Instance.ExplodeItem(weapon.tool.explosion, weapon.look, dueTool.paint, GetHandPlace(dueTool.isInBackHand), networkController);
                break;
        }
    }
    #endregion

    #region SERVER
    private Vector2 GetHandPlace(bool isBackHand)
    {
        return (Vector2)transform.position + playerController.GetShownOffset() + playerController.GetPoseController().GetHandPoint(isBackHand);
    }

    private void ThrowPin()
    {
        ToolLookData look = GetData(dueTool.id).look;
        Vector2 velocity = playerController.GetMoveState().velocity;
        float facing = playerController.GetPoseController().GetShownFacing();
        MatterManager.Instance.Eject(look.pin, GetHandPlace(!dueTool.isInBackHand), velocity + new Vector2(facing * Random.Range(3f, 5f), Random.Range(4f, 7f)));
        MatterManager.Instance.Eject(look.lever, GetHandPlace(dueTool.isInBackHand), velocity + new Vector2(-facing * Random.Range(1f, 4f), Random.Range(9f, 13f)));
    }

    // On the line he aims along, like a thrown weapon, and never into a wall
    private void Throw(Vector2 aimed)
    {
        ToolData data = GetData(dueTool.id);
        Vector2 shoulder = (Vector2)transform.position + playerController.GetShownOffset() + playerController.GetPoseController().GetDrawnShoulder();
        float facing = aimed.x < 0f ? -1f : 1f;
        float reach = handling.throwReach * PixelScale.UnitsPerPixel;
        float space = handling.wallSpace * PixelScale.UnitsPerPixel;
        RaycastHit2D wall = Physics2D.Raycast(shoulder, aimed, reach + space, handling.solidLayers);
        if (wall.collider != null) reach = Mathf.Max(0f, wall.distance - space);

        Vector2 velocity = aimed * data.throwSpeed + playerController.GetMoveState().velocity * handling.throwCarry + Vector2.up * data.throwLift;
        Release(dueTool, shoulder + aimed * reach, velocity, -facing * handling.throwSpin);
    }

    private void Release(ToolState tool, Vector2 place, Vector2 velocity, float spin)
    {
        ToolItem item = new() { id = tool.id, isClaimed = true, paint = tool.paint, fuse = tool.fuse };
        DroppedTool.Spawn(droppedPrefab, item, place, 0f, playerController.GetPoseController().GetShownFacing(), velocity, spin, networkController);
    }

    public bool CanTake(WeaponID id)
    {
        PlayerMoveState state = playerController.GetMoveState();
        bool isOtherKind = state.inventory.tools > 0 && state.inventory.tool != id;
        return state.playerState != PlayerState.Dead && !playerController.IsHeld() && !isOtherKind && state.inventory.tools < GetData(id).most;
    }

    public void Take(ToolItem item)
    {
        PlayerMoveState state = playerController.GetMoveState();
        state.inventory.AddTool(item.id, item.isClaimed ? item.paint : (byte)networkController.GetWeaponPaint(item.id));
        playerController.SetMoveState(state);
    }

    // When he loses the hand it's in
    public void DropWithoutHand()
    {
        PlayerMoveState state = playerController.GetMoveState();
        BodyLoss needed = state.tool.isInBackHand ? BodyLoss.Back_Hand : BodyLoss.Front_Hand;
        if (state.tool.phase != ToolPhase.None && state.HasLost(needed)) LetGo(ref state, Vector2.zero);
        playerController.SetMoveState(state);
    }

    // What he was about to throw still goes off, and the rest lies there for anyone
    public void DropAll(Vector2 thrown)
    {
        PlayerMoveState state = playerController.GetMoveState();
        LetGo(ref state, thrown);
        while (state.inventory.tools > 0)
        {
            WeaponID id = state.inventory.tool;
            ToolItem item = new() { id = id, isClaimed = true, paint = state.inventory.TakeTool() };
            Vector2 velocity = state.velocity + thrown + new Vector2(Random.Range(-3f, 3f), Random.Range(2f, 5f));
            DroppedTool.Spawn(droppedPrefab, item, transform.position, 0f, 1f, velocity, Random.Range(-handling.dropSpin, handling.dropSpin), null);
        }

        playerController.SetMoveState(state);
    }

    private void LetGo(ref PlayerMoveState state, Vector2 thrown)
    {
        if (state.tool.HasPinOut()) Release(state.tool, GetHandPlace(state.tool.isInBackHand), state.velocity + thrown + Vector2.up * handling.dropLift, handling.dropSpin);
        state.tool = default;
        due = ToolEvent.None;
    }
    #endregion

    #region LOOK
    /// <summary>
    /// Before his pose is worked out. Only his upper body does this while he moves.
    /// </summary>
    public void AddPose(PlayerMoveState state, Vector2 aim, PlayerPoseController poseController)
    {
        bool isBusy = state.tool.phase != ToolPhase.None;
        if (shownPhase != state.tool.phase) Sound(state.tool);
        shownTime = shownPhase != state.tool.phase ? state.tool.time : Mathf.Clamp(shownTime + Time.deltaTime, state.tool.time - Time.fixedDeltaTime, state.tool.time + Time.fixedDeltaTime);
        shownPhase = state.tool.phase;

        bool isLeaving = !isBusy || shownPhase == ToolPhase.Recovering && shownTime > GetData(state.tool.id).recoverTime * 0.5f;
        shownAmount = Mathf.MoveTowards(shownAmount, isLeaving ? 0f : 1f, Time.deltaTime * LayerSpeed * (isLeaving ? 0.5f : 1f));
        standAmount = Mathf.MoveTowards(standAmount, state.playerState == PlayerState.Idle ? 1f : 0f, Time.deltaTime * LayerSpeed);
        if (isBusy) shownPose = FindPose(state.tool, Mathf.Asin(Mathf.Clamp(aim.y, -1f, 1f)) * Mathf.Rad2Deg);
        if (shownAmount <= 0f) return;

        float amount = Mathf.SmoothStep(0f, 1f, shownAmount);
        float legs = amount * standAmount;
        poseController.AddLayer(new PoseLayer { pose = shownPose, body = amount, arms = amount, frontLeg = legs, backLeg = legs });
    }

    private BodyPose FindPose(ToolState tool, float angle)
    {
        ToolData data = GetData(tool.id);
        ToolLookData look = data.look;
        BodyPose aiming = look.aim;
        aiming.backArm.upperArm += angle;
        aiming.frontArm.upperArm += Mathf.Sin(Time.time * 95f) * look.shake * Mathf.InverseLerp(data.fuse * 0.5f, 0f, tool.fuse);
        BodyPose release = look.release;
        release.frontArm.upperArm += angle * 0.6f;

        BodyPose pose;
        switch (tool.phase)
        {
            case ToolPhase.Pulling:
                pose = Blend(look.grip, look.pull, data.pullTime * 0.5f, data.pullTime);
                break;
            case ToolPhase.Holding:
                pose = Blend(look.pull, aiming, 0.04f, data.readyTime - data.pullTime);
                break;
            case ToolPhase.Throwing:
                pose = shownTime < data.throwTime * 0.5f ? Blend(aiming, look.whip, 0f, data.throwTime * 0.5f) : Blend(look.whip, release, data.throwTime * 0.5f, data.throwTime);
                break;
            default:
                pose = Blend(release, look.follow, 0f, data.recoverTime * 0.5f);
                break;
        }

        if (tool.isInBackHand) (pose.frontArm, pose.backArm) = (pose.backArm, pose.frontArm);
        return pose;
    }

    private BodyPose Blend(BodyPose from, BodyPose to, float start, float end) { return BodyPose.Blend(from, to, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(start, end, shownTime))); }

    private void Sound(ToolState tool)
    {
        if (tool.phase == ToolPhase.Holding) AudioManager.Instance.PlayAt(GetData(tool.id).look.pinSound, transform.position, 1f);
        if (tool.phase == ToolPhase.Throwing) AudioManager.Instance.PlayAt(GetData(tool.id).look.throwSound, transform.position, 1f);
    }

    /// <summary>
    /// After his pose is known.
    /// </summary>
    public void ShowInHand(PlayerMoveState state, PlayerPoseController poseController)
    {
        ToolState tool = state.tool;
        bool isInHand = tool.phase != ToolPhase.None && tool.phase != ToolPhase.Recovering && state.playerState != PlayerState.Dead;
        handMesh.GetComponent<MeshRenderer>().enabled = isInHand;
        if (!isInHand) return;

        WeaponData weapon = weapons.Get(tool.id);
        bool isOn = tool.HasPinOut() && weapon.tool.look.IsBlinking(tool.fuse, weapon.tool.fuse);
        uint paint = tool.HasPinOut() ? tool.paint : state.inventory.GetToolPaint(state.inventory.tools - 1);
        Vector2 place = GetHandPlace(tool.isInBackHand);
        if (isOn) LightManager.Instance.AddGlow(place, weapon.tool.look.lightRadius, weapon.tool.look.lightColor);

        weapon.look.ListPixels(isOn, !tool.HasPinOut(), paint, cells, colors);
        Vector2Int size = weapon.look.GetShape().bounds.size;
        bool isFlipped = poseController.GetShownFacing() < 0f;
        hand.Clear();
        for (int i = 0; i < cells.Count; i++)
        {
            Vector2Int pixel = cells[i] - size / 2 + Vector2Int.up;
            if (isFlipped) pixel.x = -pixel.x;
            hand.AddBlock(pixel, Vector2Int.one, colors[i], 0f);
        }

        hand.Upload();
        handMesh.transform.position = (Vector2)Vector2Int.FloorToInt(place / PixelScale.UnitsPerPixel) * PixelScale.UnitsPerPixel;
    }
    #endregion
}
