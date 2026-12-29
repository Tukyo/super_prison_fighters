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
    [SerializeField] private DroppedWeapon droppedPrefab;
    [SerializeField] private MeshRenderer flashRenderer;

    [Header("Weapon")]
    [SerializeField] private WeaponID startingWeapon = WeaponID.Pistol;

    private PlayerController playerController;
    private PlayerNetworkController networkController;
    private PixelPerfectCamera pixelCamera;
    private Transform cameraTransform;
    private Material flashMaterial;
    private WeaponData weapon;
    private WeaponID weaponID;
    private bool hasDropped; // Server only

    private InputAction lookAction;
    private InputAction attackAction;
    private Vector2 aim;
    private bool isMouseAiming;
    private bool isTriggerHeld;
    private bool isTriggerPressed; // Kept until the next tick takes it

    private float flashTimer;

    private static readonly int FlashColorID = Shader.PropertyToID("_FlashColor");
    private static readonly int FlashSizeID = Shader.PropertyToID("_FlashSize");

    public void Initialize()
    {
        playerController = GetComponent<PlayerController>();
        networkController = GetComponent<PlayerNetworkController>();
        pixelCamera = Camera.main.GetComponent<PixelPerfectCamera>();
        cameraTransform = pixelCamera.transform;
        flashMaterial = flashRenderer.material;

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
        Destroy(flashMaterial);
    }

    public void Equip(WeaponID id)
    {
        weaponID = id;
        weapon = weaponRegistry.Get(id);
        flashTimer = 0f;

        playerController.GetPixelBody().SetWeapon(weapon.look.body);
        playerController.GetPoseController().SetHeldHands(weapon.handsNeeded);
        playerController.SetHandsNeeded(weapon.handsNeeded);
        flashMaterial.SetColor(FlashColorID, weapon.look.flashColor);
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

        if (isMouseAiming) look = GetMouseWorldPosition() - (Vector2)transform.position - playerController.GetShoulderOffset();
        if (look.sqrMagnitude > 0.1f) aim = look.normalized;

        playerController.SetAim(aim);
    }

    // The picture is centred on screen at a whole-number zoom, so this stays right when there are black borders
    public Vector2 GetMouseWorldPosition()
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

        if (state.playerState == PlayerState.Dead || state.CountHands() < Mathf.Max(1, weapon.handsNeeded))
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
        float muzzleDistance = weapon.look.muzzleDistance * PixelScale.UnitsPerPixel;
        Vector2 drawnMuzzle = (Vector2)transform.position + GetDrawnMuzzle();
        uint seed = (uint)shot.shotNumber * 7919u + (uint)networkController.OwnerClientId * 104729u + 1u;
        Unity.Mathematics.Random random = Unity.Mathematics.Random.CreateFromIndex(seed);

        for (int i = 0; i < weapon.bulletsPerShot; i++)
        {
            float offset = random.NextFloat(-0.5f, 0.5f) * weapon.spread;
            Vector2 direction = Quaternion.Euler(0f, 0f, offset) * shot.aim;

            AttackHitbox hitbox = Instantiate(hitboxPrefab);
            hitbox.Launch(weapon.attack, networkController, shot.position, direction, muzzleDistance, drawnMuzzle, rewindTicks);
        }

        playerController.GetPoseController().Recoil(weapon.look);
        flashTimer = weapon.look.flashDuration;
        LightManager.Instance.AddFlash((Vector2)transform.position + GetDrawnMuzzle());
        Vector2 flashSize = new(weapon.look.flashLength.GetRandom(), weapon.look.flashHeight.GetRandom());
        flashMaterial.SetVector(FlashSizeID, flashSize * PixelScale.UnitsPerPixel);
    }
    #endregion

    #region DROPPING
    /// <summary>
    /// Server only. Leaves the weapon behind where it is drawn. Respawning brings a new one.
    /// </summary>
    public void Drop(Vector2 thrown)
    {
        if (hasDropped) return;

        hasDropped = true;
        Vector2 shownAim = playerController.GetPoseController().GetShownAim();
        float facing = shownAim.x < 0f ? -1f : 1f;
        float angle = Mathf.Atan2(shownAim.y * facing, Mathf.Abs(shownAim.x)) * Mathf.Rad2Deg;
        Vector2 position = (Vector2)transform.position + GetDrawnMuzzle() - shownAim * (5f * PixelScale.UnitsPerPixel);
        DroppedWeapon.Spawn(droppedPrefab, weaponID, position, angle, facing, playerController.GetMoveState().velocity + thrown + Vector2.up * 3f, Random.Range(-300f, 300f), PixelBody.OnlyWeapon(playerController.GetPixelBody().ReadStains()));
        playerController.GetPixelBody().SetWeaponShown(false);
    }

    public void PickUpAgain() { hasDropped = false; }
    #endregion

    #region LOOK
    // The tip of the gun as it's drawn right now, from this object's position
    private Vector2 GetDrawnMuzzle()
    {
        PlayerPoseController pose = playerController.GetPoseController();
        Vector2 drawnShoulder = playerController.GetShownOffset() + pose.GetDrawnShoulder();
        return drawnShoulder + pose.GetShownAim() * (weapon.look.muzzleDistance * PixelScale.UnitsPerPixel);
    }

    public void UpdateLook()
    {
        flashTimer -= Time.deltaTime;
        playerController.GetPixelBody().SetWeaponShown(playerController.GetMoveState().CountHands() > 0);
        if (!networkController.IsPlayedHere()) aim = playerController.GetAim();

        Vector2 shownAim = playerController.GetPoseController().GetShownAim();
        flashRenderer.transform.localPosition = GetDrawnMuzzle();
        flashRenderer.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(shownAim.y, shownAim.x) * Mathf.Rad2Deg);
        flashRenderer.enabled = flashTimer > 0f && !playerController.IsDead();
    }
    #endregion
}
