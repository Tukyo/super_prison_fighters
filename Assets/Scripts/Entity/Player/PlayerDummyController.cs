using Unity.Netcode;
using UnityEngine;

public enum DummyBehaviour
{
    Stand,
    Move,
    Fight
}

/// <summary>
/// Makes a player a dummy: this presses the buttons instead of a person. Everything else about the body is the real thing.
/// </summary>
public class PlayerDummyController : NetworkBehaviour
{
    [Header("Dummy")]
    [SerializeField] private DummyBehaviour behaviour = DummyBehaviour.Stand;
    [SerializeField] private bool isArmed = true; // Decided when it spawns

    [SerializeField] private BotConfig bot; // For a dummy that fights

    private float move;
    private bool isSprinting;
    private bool isCrouching;
    private bool isJumping;
    private float nextDecision;
    private BotBrain brain;
    private static BotMap map; // The same for all of them, in one arena
    private static int mapScene;

    public bool IsArmed() { return isArmed; }
    public bool IsPartOfScene() { return NetworkObject.InScenePlaced; }

    public DummyBehaviour GetBehaviour() { return behaviour; }
    public void SetBehaviour(DummyBehaviour newBehaviour) { behaviour = newBehaviour; }

    protected override void OnSynchronize<T>(ref BufferSerializer<T> serializer) { serializer.SerializeValue(ref isArmed); }

    // Server only
    public PlayerInputState Press(PlayerNetworkController self, int tick)
    {
        PlayerInputState input = new() { tick = tick, aim = Vector2.right };
        if (behaviour == DummyBehaviour.Stand) return input;

        if (behaviour == DummyBehaviour.Fight)
        {
            brain ??= new BotBrain(bot, self, GetMap());
            brain.Press(ref input);
            return input;
        }

        bool isDeciding = Time.time >= nextDecision;
        if (isDeciding) Decide();

        input.move = move;
        input.isSprintHeld = isSprinting;
        input.isCrouchHeld = isCrouching;
        input.isJumpPressed = isDeciding && isJumping;
        input.isJumpHeld = isJumping;
        input.aim = new Vector2(move < 0f ? -1f : 1f, 0f);
        return input;
    }

    private void Decide()
    {
        nextDecision = Time.time + Random.Range(0.3f, 1.1f);
        move = Random.Range(0, 5) == 0 ? 0f : Random.Range(0, 2) * 2 - 1;
        isSprinting = Random.value < 0.5f;
        isCrouching = Random.value < 0.15f;
        isJumping = !isCrouching && Random.value < 0.45f;
    }

    private static BotMap GetMap()
    {
        int scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().handle;
        if (map == null || mapScene != scene) map = new BotMap(LayerMask.GetMask("Ground", "Wall"));
        mapScene = scene;
        return map;
    }
}
