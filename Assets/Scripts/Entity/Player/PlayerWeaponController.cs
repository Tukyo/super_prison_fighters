using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

[RequireComponent(typeof(PlayerController))]
[RequireComponent(typeof(PlayerNetworkController))]
public class PlayerWeaponController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private WeaponRegistry weaponRegistry;
    [SerializeField] private AttackHitbox hitboxPrefab;
    [SerializeField] private MeshRenderer weaponRenderer;

    [Header("Weapon")]
    [SerializeField] private WeaponID startingWeapon = WeaponID.Pistol;

    private PlayerController playerController;
    private PlayerNetworkController networkController;
    private PixelPerfectCamera pixelCamera;
    private Transform cameraTransform;
    private Material weaponMaterial;
    private WeaponData weapon;

    private InputAction lookAction;
    private InputAction attackAction;
    private Vector2 aim;
    private bool isMouseAiming;
    private bool isTriggerHeld;
    private bool isTriggerPressed; // Kept until the next tick takes it

    private float flashTimer;

    private static readonly int WeaponColorID = Shader.PropertyToID("_WeaponColor");
    private static readonly int GripColorID = Shader.PropertyToID("_GripColor");
    private static readonly int FlashColorID = Shader.PropertyToID("_FlashColor");
    private static readonly int BarrelSizeID = Shader.PropertyToID("_BarrelSize");
    private static readonly int GripSizeID = Shader.PropertyToID("_GripSize");
    private static readonly int FlashID = Shader.PropertyToID("_Flash");

    public void Initialize()
    {
        playerController = GetComponent<PlayerController>();
        networkController = GetComponent<PlayerNetworkController>();
        pixelCamera = Camera.main.GetComponent<PixelPerfectCamera>();
        cameraTransform = pixelCamera.transform;
        weaponMaterial = weaponRenderer.material;

        lookAction = InputManager.Get("Player/Look");
        attackAction = InputManager.Get("Player/Attack");

        aim = Vector2.right;
        isMouseAiming = Mouse.current != null;
        isTriggerHeld = false;
        isTriggerPressed = false;
        Equip(startingWeapon);
    }

    void OnDestroy()
    {
        Destroy(weaponMaterial);
    }

    public void Equip(WeaponID id)
    {
        weapon = weaponRegistry.Get(id);
        flashTimer = 0f;

        weaponMaterial.SetColor(WeaponColorID, weapon.look.weaponColor);
        weaponMaterial.SetColor(GripColorID, weapon.look.gripColor);
        weaponMaterial.SetColor(FlashColorID, weapon.look.flashColor);
        weaponMaterial.SetVector(BarrelSizeID, weapon.look.barrelSize);
        weaponMaterial.SetVector(GripSizeID, weapon.look.gripSize);
    }

    #region INPUT
    public void ReadInput()
    {
        UpdateAim();

        isTriggerHeld = attackAction.IsPressed();
        if (attackAction.WasPressedThisFrame()) isTriggerPressed = true;
    }

    public void AddInput(ref PlayerInputState input)
    {
        input.isTriggerHeld = isTriggerHeld;
        input.isTriggerPressed = isTriggerPressed;
        isTriggerPressed = false;
    }
    #endregion

    #region AIM
    private void UpdateAim()
    {
        Vector2 look = lookAction.ReadValue<Vector2>();
        if (look != Vector2.zero) isMouseAiming = lookAction.activeControl.device is Pointer;

        if (isMouseAiming) look = GetMouseWorldPosition() - (Vector2)transform.position;
        if (look.sqrMagnitude > 0.1f) aim = look.normalized;

        playerController.SetAim(aim);
    }

    // The picture is centred on screen at a whole-number zoom, so this stays right when there are black borders
    private Vector2 GetMouseWorldPosition()
    {
        Vector2 fromCenter = Mouse.current.position.ReadValue() - new Vector2(Screen.width, Screen.height) * 0.5f;
        float screenPixelsPerUnit = pixelCamera.pixelRatio * pixelCamera.assetsPPU;
        return (Vector2)cameraTransform.position + fromCenter / screenPixelsPerUnit;
    }
    #endregion

    #region FIRING
    /// <summary>
    /// Runs one tick of the trigger. Like movement, it depends only on the state and the input, so it can be predicted and replayed.
    /// </summary>
    public void Simulate(PlayerInputState input, out bool isShot)
    {
        PlayerMoveState state = playerController.GetMoveState();
        isShot = false;

        if (state.playerState == PlayerState.Dead)
        {
            state.weapon.burstShotsLeft = 0;
            state.weapon.isTriggerPending = false;
        }
        else
        {
            isShot = UpdateTrigger(ref state.weapon, input);
        }

        if (isShot)
        {
            state.weapon.shotCount++;
            state.velocity -= input.aim * weapon.kick;
        }

        playerController.SetMoveState(state);
    }

    private bool UpdateTrigger(ref WeaponState state, PlayerInputState input)
    {
        state.fireTimer -= Time.fixedDeltaTime;
        if (input.isTriggerPressed) state.isTriggerPending = true;

        if (state.burstShotsLeft > 0) return UpdateBurst(ref state);

        bool isFiring = state.isTriggerPending || (weapon.fireMode == FireMode.Automatic && input.isTriggerHeld);
        if (!isFiring || state.fireTimer > 0f) return false;

        state.isTriggerPending = false;
        state.fireTimer = weapon.fireInterval;

        if (weapon.fireMode == FireMode.Burst)
        {
            state.burstShotsLeft = weapon.burstCount - 1;
            state.burstTimer = weapon.burstInterval;
        }

        return true;
    }

    private bool UpdateBurst(ref WeaponState state)
    {
        state.burstTimer -= Time.fixedDeltaTime;
        if (state.burstTimer > 0f) return false;

        state.burstTimer = weapon.burstInterval;
        state.fireTimer = weapon.fireInterval;
        state.burstShotsLeft--;
        return true;
    }

    /// <summary>
    /// Sends out a shot's bullets. Every machine gets the same bullets from the same shot, but only the server's do damage.
    /// </summary>
    public void LaunchShot(ShotData shot, float rewindTicks)
    {
        float muzzleDistance = weapon.look.holdDistance + weapon.look.barrelSize.x;
        uint seed = (uint)shot.shotNumber * 7919u + (uint)networkController.OwnerClientId * 104729u + 1u;
        Unity.Mathematics.Random random = Unity.Mathematics.Random.CreateFromIndex(seed);

        for (int i = 0; i < weapon.bulletsPerShot; i++)
        {
            float offset = random.NextFloat(-0.5f, 0.5f) * weapon.spread;
            Vector2 direction = Quaternion.Euler(0f, 0f, offset) * shot.aim;

            AttackHitbox hitbox = Instantiate(hitboxPrefab);
            hitbox.Launch(weapon.attack, weapon.look, networkController, shot.position, direction, muzzleDistance, rewindTicks);
        }

        flashTimer = weapon.look.flashDuration;
    }
    #endregion

    #region LOOK
    public void UpdateLook()
    {
        flashTimer -= Time.deltaTime;
        if (!networkController.IsOwner) aim = playerController.GetAim();

        float angle = Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg;
        Transform weaponTransform = weaponRenderer.transform;
        Vector3 scale = weaponTransform.localScale;
        scale.y = Mathf.Abs(scale.y) * (aim.x < 0f ? -1f : 1f);

        weaponTransform.localPosition = playerController.GetShownOffset() + aim * weapon.look.holdDistance;
        weaponTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
        weaponTransform.localScale = scale;

        weaponRenderer.enabled = !playerController.IsDead();
        weaponMaterial.SetFloat(FlashID, flashTimer > 0f ? 1f : 0f);
    }
    #endregion
}
