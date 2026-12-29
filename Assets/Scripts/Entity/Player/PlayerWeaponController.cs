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
    private bool isTriggerPressed; // Kept until the shot goes off, so a press just before the weapon is ready still counts

    private float fireTimer;
    private float burstTimer;
    private int burstShotsLeft;
    private float flashTimer;

    private static readonly int WeaponColorID = Shader.PropertyToID("_WeaponColor");
    private static readonly int GripColorID = Shader.PropertyToID("_GripColor");
    private static readonly int FlashColorID = Shader.PropertyToID("_FlashColor");
    private static readonly int BarrelSizeID = Shader.PropertyToID("_BarrelSize");
    private static readonly int GripSizeID = Shader.PropertyToID("_GripSize");
    private static readonly int FlashID = Shader.PropertyToID("_Flash");

    void Start()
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
        Equip(startingWeapon);
    }

    void Update()
    {
        if (networkController.IsOwner) ReadInput();
        else aim = playerController.GetAim();

        flashTimer -= Time.deltaTime;
        UpdateLook();
    }

    void FixedUpdate()
    {
        if (playerController.IsDead())
        {
            burstShotsLeft = 0;
            isTriggerPressed = false;
            return;
        }

        fireTimer -= Time.fixedDeltaTime;

        if (burstShotsLeft > 0)
        {
            UpdateBurst();
            return;
        }

        bool isFiring = isTriggerPressed || (weapon.fireMode == FireMode.Automatic && isTriggerHeld);
        if (!isFiring || fireTimer > 0f) return;

        isTriggerPressed = false;
        fireTimer = weapon.fireInterval;
        FireShot();

        if (weapon.fireMode != FireMode.Burst) return;

        burstShotsLeft = weapon.burstCount - 1;
        burstTimer = weapon.burstInterval;
    }

    void OnDestroy()
    {
        Destroy(weaponMaterial);
    }

    public void Equip(WeaponID id)
    {
        weapon = weaponRegistry.Get(id);
        fireTimer = 0f;
        burstShotsLeft = 0;
        flashTimer = 0f;
        isTriggerPressed = false;

        weaponMaterial.SetColor(WeaponColorID, weapon.look.weaponColor);
        weaponMaterial.SetColor(GripColorID, weapon.look.gripColor);
        weaponMaterial.SetColor(FlashColorID, weapon.look.flashColor);
        weaponMaterial.SetVector(BarrelSizeID, weapon.look.barrelSize);
        weaponMaterial.SetVector(GripSizeID, weapon.look.gripSize);
    }

    private void ReadInput()
    {
        UpdateAim();

        isTriggerHeld = attackAction.IsPressed();
        if (attackAction.WasPressedThisFrame()) isTriggerPressed = true;
    }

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
    private void UpdateBurst()
    {
        burstTimer -= Time.fixedDeltaTime;
        if (burstTimer > 0f) return;

        burstTimer = weapon.burstInterval;
        fireTimer = weapon.fireInterval;
        burstShotsLeft--;
        FireShot();
    }

    private void FireShot()
    {
        float muzzleDistance = weapon.look.holdDistance + weapon.look.barrelSize.x;

        for (int i = 0; i < weapon.bulletsPerShot; i++)
        {
            float offset = Random.Range(-0.5f, 0.5f) * weapon.spread;
            Vector2 direction = Quaternion.Euler(0f, 0f, offset) * aim;

            AttackHitbox hitbox = Instantiate(hitboxPrefab);
            hitbox.Launch(weapon.attack, weapon.look, gameObject, direction, muzzleDistance);
        }

        flashTimer = weapon.look.flashDuration;
        if (networkController.IsServer) playerController.AddVelocity(-aim * weapon.kick);
    }
    #endregion

    #region LOOK
    private void UpdateLook()
    {
        float angle = Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg;
        Transform weaponTransform = weaponRenderer.transform;
        Vector3 scale = weaponTransform.localScale;
        scale.y = Mathf.Abs(scale.y) * (aim.x < 0f ? -1f : 1f);

        weaponTransform.localPosition = aim * weapon.look.holdDistance;
        weaponTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
        weaponTransform.localScale = scale;

        weaponRenderer.enabled = !playerController.IsDead();
        weaponMaterial.SetFloat(FlashID, flashTimer > 0f ? 1f : 0f);
    }
    #endregion
}
