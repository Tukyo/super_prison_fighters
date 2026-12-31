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

    [Header("Fighting")]
    [SerializeField] private float aimError = 9f; // Degrees, at most
    [SerializeField] private FloatRange shotDelay = new(0.25f, 0.8f); // Seconds, for punches and kicks too
    [SerializeField] [Range(0f, 1f)] private float kickChance = 0.3f; // Instead of a punch

    private float move;
    private bool isSprinting;
    private bool isCrouching;
    private bool isJumping;
    private float aimOff;
    private float nextDecision;
    private float nextShot;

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

        bool isDeciding = Time.time >= nextDecision;
        if (isDeciding) Decide();

        input.move = move;
        input.isSprintHeld = isSprinting;
        input.isCrouchHeld = isCrouching;
        input.isJumpPressed = isDeciding && isJumping;
        input.isJumpHeld = isJumping;
        input.aim = new Vector2(move < 0f ? -1f : 1f, 0f);
        if (behaviour == DummyBehaviour.Fight) Fight(self, ref input);

        return input;
    }

    private void Decide()
    {
        nextDecision = Time.time + Random.Range(0.3f, 1.1f);
        move = Random.Range(0, 5) == 0 ? 0f : Random.Range(0, 2) * 2 - 1;
        isSprinting = Random.value < 0.5f;
        isCrouching = Random.value < 0.15f;
        isJumping = !isCrouching && Random.value < 0.45f;
        aimOff = Random.Range(-aimError, aimError);
    }

    private void Fight(PlayerNetworkController self, ref PlayerInputState input)
    {
        PlayerNetworkController target = FindTarget(self);
        if (target == null) return;

        Vector2 toTarget = target.transform.position - self.transform.position;
        input.aim = Quaternion.Euler(0f, 0f, aimOff) * toTarget.normalized;
        if (!self.GetWeaponController().IsGun())
        {
            input.isPickUpPressed = !self.GetWeaponController().HasWeapon(); // Grabs whatever he runs over
            Brawl(toTarget, ref input);
            return;
        }

        WeaponState weapon = self.GetPlayerController().GetMoveState().weapon;
        if (weapon.isLoaded && !weapon.isChambered)
        {
            MagazineKind kind = self.GetWeaponController().GetHeldKind();
            bool canReload = self.GetPlayerController().GetMoveState().inventory.Count(kind) > 0;
            input.isReloadPressed = canReload && !weapon.isReloading;
            input.isThrowPressed = !canReload; // At him
            return;
        }

        if (Time.time < nextShot) return;

        nextShot = Time.time + shotDelay.GetRandom();
        input.isTriggerPressed = true;
    }

    // Runs up to him first
    private void Brawl(Vector2 toTarget, ref PlayerInputState input)
    {
        const float closeEnough = 0.6f; // Units
        const float farAway = 4f;

        float distance = Mathf.Abs(toTarget.x);
        bool isClose = distance < closeEnough;
        input.move = isClose ? 0f : Mathf.Sign(toTarget.x);
        input.isSprintHeld = distance > farAway;
        if (!isClose || Mathf.Abs(toTarget.y) > 1f || Time.time < nextShot) return;

        nextShot = Time.time + shotDelay.GetRandom();
        input.isKickPressed = Random.value < kickChance;
        input.isTriggerPressed = !input.isKickPressed;
    }

    // The nearest one alive, person or dummy
    private static PlayerNetworkController FindTarget(PlayerNetworkController self)
    {
        PlayerNetworkController nearest = null;
        float nearestDistance = float.MaxValue;

        foreach (PlayerNetworkController other in PlayerNetworkController.All)
        {
            if (other == self || other.GetPlayerController().IsDead()) continue;

            float distance = (other.transform.position - self.transform.position).sqrMagnitude;
            if (distance >= nearestDistance) continue;

            nearest = other;
            nearestDistance = distance;
        }

        return nearest;
    }
}
