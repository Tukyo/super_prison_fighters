using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(PlayerController))]
[RequireComponent(typeof(PlayerNetworkController))]
public class PlayerWeaponController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private WeaponRegistry weaponRegistry;
    [SerializeField] private AttackHitbox hitboxPrefab;
    [SerializeField] private DroppedWeapon droppedPrefab;
    [SerializeField] private MeshRenderer flashRenderer;
    [SerializeField] private MeshFilter magazineMesh; // The new one in his hand

    [Header("Weapon")]
    [SerializeField] private WeaponID startingWeapon = WeaponID.Fists;

    private PlayerController playerController;
    private PlayerNetworkController networkController;
    private CameraController cameraController;
    private Material flashMaterial;
    private WeaponData weapon;
    private WeaponID weaponID;
    private bool hasDropped; // Server only

    private InputAction lookAction;
    private InputAction attackAction;
    private InputAction reloadAction;
    private Vector2 aim;
    private bool isMouseAiming;
    private bool isTriggerHeld;
    private bool isTriggerPressed; // Kept until the next tick takes it
    private bool isReloadPressed; // This too

    private float flashTimer;
    private float slideTimer;
    private WeaponState shownState; // To hear what changed
    private readonly PixelMesh handMagazine = new();

    private static readonly int FlashColorID = Shader.PropertyToID("_FlashColor");
    private static readonly int FlashSizeID = Shader.PropertyToID("_FlashSize");

    public void Initialize()
    {
        playerController = GetComponent<PlayerController>();
        networkController = GetComponent<PlayerNetworkController>();
        cameraController = CameraManager.Instance.GetCameraController();
        flashMaterial = flashRenderer.material;

        lookAction = InputManager.Get("Player/Look");
        attackAction = InputManager.Get("Player/Attack");
        reloadAction = InputManager.Get("Player/Reload");
        handMagazine.Create(magazineMesh);

        aim = Vector2.right;
        isMouseAiming = Mouse.current != null;
        isTriggerHeld = false;
        isTriggerPressed = false;
        isReloadPressed = false;
        Equip(startingWeapon);
    }

    void OnDestroy()
    {
        if (flashMaterial == null) return; // Never had a weapon

        Destroy(flashMaterial);
        handMagazine.Remove();
    }

    public void Equip(WeaponID id)
    {
        weaponID = id;
        weapon = weaponRegistry.Get(id);
        flashTimer = 0f;
        flashRenderer.enabled = false;
        playerController.GetPoseController().SetHeldHands(weapon.handsNeeded);
        playerController.SetHandsNeeded(weapon.handsNeeded);

        if (!IsGun())
        {
            playerController.GetPixelBody().SetWeaponShown(false);
            return;
        }

        playerController.GetPixelBody().SetWeapon(weapon.look.body);
        flashMaterial.SetColor(FlashColorID, weapon.look.flashColor);
        DrawHandMagazine();
    }

    public bool IsGun() { return weapon != null && weapon.melee == null; }

    // What a press of the trigger swings. Null for a gun
    public MeleeData GetMelee() { return weapon == null ? null : weapon.melee; }

    #region INPUT
    public void ReadInput()
    {
        UpdateAim();

        isTriggerHeld = attackAction.IsPressed();
        if (attackAction.WasPressedThisFrame()) isTriggerPressed = true;
        if (reloadAction.WasPressedThisFrame()) isReloadPressed = true;
    }

    public void AddInput(ref PlayerInputState input)
    {
        input.isTriggerHeld = isTriggerHeld;
        input.isTriggerPressed = isTriggerPressed;
        input.isReloadPressed = isReloadPressed;
        isTriggerPressed = false;
        isReloadPressed = false;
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

    public Vector2 GetMouseWorldPosition()
    {
        return cameraController.GetWorldPoint(Mouse.current.position.ReadValue());
    }
    #endregion

    #region FIRING
    /// <summary>
    /// Runs one tick of the trigger. Like movement, it depends only on the state and the input, so it can be predicted and replayed.
    /// </summary>
    public void Simulate(PlayerInputState input, out bool isShot)
    {
        isShot = false;
        if (!IsGun()) return;

        PlayerMoveState state = playerController.GetMoveState();
        if (!state.weapon.isLoaded) Load(ref state.weapon);

        if (state.playerState == PlayerState.Dead || state.CountHands() < Mathf.Max(1, weapon.handsNeeded))
        {
            state.weapon.burstShotsLeft = 0;
            state.weapon.isTriggerPending = false;
            state.weapon.isReloading = false;
        }
        else
        {
            UpdateReload(ref state, input);
            if (!state.weapon.isReloading) isShot = UpdateTrigger(ref state.weapon, input);
        }

        if (isShot)
        {
            state.weapon.shotCount++;
            FeedNext(ref state.weapon);
            state.velocity -= input.aim * weapon.kick;
        }

        playerController.SetMoveState(state);
    }

    private bool UpdateTrigger(ref WeaponState state, PlayerInputState input)
    {
        state.fireTimer -= Time.fixedDeltaTime;
        if (input.isTriggerPressed) state.isTriggerPending = true;

        if (!state.isChambered)
        {
            if (state.isTriggerPending) state.emptyCount++;
            state.isTriggerPending = false;
            state.burstShotsLeft = 0;
            return false;
        }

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

    #region RELOADING
    // Full, with one of its bullets ready to fire
    private void Load(ref WeaponState state)
    {
        state.isLoaded = true;
        state.hasMagazine = true;
        state.isChambered = true;
        state.bullets = (byte)(weapon.magazine.size - 1);
    }

    private static void FeedNext(ref WeaponState state)
    {
        bool hasNext = state.hasMagazine && state.bullets > 0;
        state.isChambered = hasNext;
        if (hasNext) state.bullets--;
    }

    /// <summary>
    /// The old magazine falls right away, with everything in it. The bullet that's ready stays. Grabbing a ledge stops it, and then there's
    /// no magazine until he starts again.
    /// </summary>
    private void UpdateReload(ref PlayerMoveState state, PlayerInputState input)
    {
        if (state.IsOnLedge())
        {
            state.weapon.isReloading = false;
            return;
        }

        if (state.weapon.isReloading)
        {
            state.weapon.isTriggerPending = false;
            state.weapon.reloadTimer -= Time.fixedDeltaTime;
            if (state.weapon.reloadTimer <= 0f) FinishReload(ref state.weapon);
            return;
        }

        bool isFull = state.weapon.hasMagazine && state.weapon.bullets == weapon.magazine.size;
        if (!input.isReloadPressed || isFull) return;

        if (state.weapon.hasMagazine && networkController.IsServer) DropMagazine(state.weapon.bullets);
        state.weapon.hasMagazine = false;
        state.weapon.bullets = 0;
        state.weapon.burstShotsLeft = 0;
        state.weapon.isReloading = true;
        state.weapon.reloadTimer = weapon.reloadTime;
    }

    private void FinishReload(ref WeaponState state)
    {
        state.isReloading = false;
        state.hasMagazine = true;
        state.bullets = (byte)weapon.magazine.size;
        if (!state.isChambered) FeedNext(ref state);
    }

    // Server only
    private void DropMagazine(int bullets)
    {
        Vector2 grip = (Vector2)transform.position + playerController.GetShownOffset() + playerController.GetPoseController().GetGrip();
        Vector2 velocity = playerController.GetMoveState().velocity + new Vector2(Random.Range(-1.5f, 1.5f), -2f);
        MatterManager.Instance.Eject(weapon.magazine.GetLook(bullets), grip, velocity);
    }
    #endregion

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
        slideTimer = weapon.look.slideTime;
        if (networkController.IsServer) ThrowShell();
        LightManager.Instance.AddFlash((Vector2)transform.position + GetDrawnMuzzle());
        AudioManager.Instance.PlayAt(weapon.look.shotSound, transform.position, 1f);
        Vector2 flashSize = new(weapon.look.flashLength.GetRandom(), weapon.look.flashHeight.GetRandom());
        flashMaterial.SetVector(FlashSizeID, flashSize * PixelScale.UnitsPerPixel);
    }

    // Up out of the gun and back, never twice the same way
    private void ThrowShell()
    {
        if (weapon.look.shell == null) return;

        Vector2 aimed = playerController.GetPoseController().GetShownAim();
        float facing = aimed.x < 0f ? -1f : 1f;
        Vector2 up = new Vector2(-aimed.y, aimed.x) * facing;
        float turn = weapon.look.shellTilt + Random.Range(-weapon.look.shellSpread, weapon.look.shellSpread);
        Vector2 way = Quaternion.Euler(0f, 0f, turn * facing) * up;

        Vector2 port = (Vector2)transform.position + playerController.GetShownOffset() + playerController.GetPoseController().GetDrawnShoulder();
        port += (aimed * weapon.look.shellDistance + up * 2f) * PixelScale.UnitsPerPixel;
        MatterManager.Instance.Eject(weapon.look.shell, port, playerController.GetMoveState().velocity * 0.5f + way * weapon.look.shellSpeed.GetRandom());
    }
    #endregion

    #region DROPPING
    /// <summary>
    /// Server only. Leaves the weapon behind where it is drawn. Respawning brings a new one.
    /// </summary>
    public void Drop(Vector2 thrown)
    {
        if (hasDropped || !IsGun()) return;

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
        if (!networkController.IsPlayedHere()) aim = playerController.GetAim();
        if (!IsGun()) return;

        flashTimer -= Time.deltaTime;
        playerController.GetPixelBody().SetWeaponShown(playerController.GetMoveState().CountHands() > 0);

        Vector2 shownAim = playerController.GetPoseController().GetShownAim();
        flashRenderer.transform.localPosition = GetDrawnMuzzle();
        flashRenderer.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(shownAim.y, shownAim.x) * Mathf.Rad2Deg);
        flashRenderer.enabled = flashTimer > 0f && !playerController.IsDead();

        WeaponState state = playerController.GetMoveState().weapon;
        ShowParts(state);
        Sound(state);
        shownState = state;
    }

    // The slide stays back when it's empty, and the grip is open without a magazine
    private void ShowParts(WeaponState state)
    {
        slideTimer -= Time.deltaTime;
        bool isOpen = slideTimer > 0f || state.isLoaded && !state.isChambered;
        bool hasMagazine = state.hasMagazine || !state.isLoaded;
        PixelBodyData open = hasMagazine ? weapon.look.openBody : weapon.look.openBodyWithoutMagazine;
        PixelBodyData closed = hasMagazine ? weapon.look.body : weapon.look.bodyWithoutMagazine;
        playerController.GetPixelBody().ChangeWeaponLook(isOpen ? open : closed);

        PlayerPoseController pose = playerController.GetPoseController();
        pose.SetReload(state.isReloading ? 1f - state.reloadTimer / weapon.reloadTime : -1f);
        bool isInHand = pose.TryGetNewMagazine(out Vector2 place) && !playerController.IsDead();
        magazineMesh.GetComponent<MeshRenderer>().enabled = isInHand;
        if (isInHand) magazineMesh.transform.position = (Vector2)Vector2Int.RoundToInt(((Vector2)transform.position + playerController.GetShownOffset() + place) / PixelScale.UnitsPerPixel) * PixelScale.UnitsPerPixel;
    }

    private void DrawHandMagazine()
    {
        LoosePieceData look = weapon.magazine.GetLook(weapon.magazine.size);
        handMagazine.Clear();
        for (int i = 0; i < look.pixels.Length; i++)
        {
            Vector2Int pixel = new Vector2Int(i % look.size.x, i / look.size.x) - look.size / 2;
            if (look.pixels[i].a != 0) handMagazine.AddBlock(pixel, Vector2Int.one, look.pixels[i], 0f);
        }

        handMagazine.Upload();
    }

    // Everyone hears it from the state, so nothing extra is sent
    private void Sound(WeaponState state)
    {
        if (!shownState.isLoaded || playerController.IsDead()) return;

        Vector2 place = transform.position;
        if (state.emptyCount != shownState.emptyCount) AudioManager.Instance.PlayAt(weapon.look.emptySound, place, 1f);
        if (state.isReloading && !shownState.isReloading) AudioManager.Instance.PlayAt(weapon.look.reloadStartSound, place, 1f);
        if (!state.isReloading && shownState.isReloading && state.hasMagazine) AudioManager.Instance.PlayAt(weapon.look.reloadEndSound, place, 1f);
    }
    #endregion
}
