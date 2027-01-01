using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(PlayerController))]
[RequireComponent(typeof(PlayerNetworkController))]
public class PlayerWeaponController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private WeaponRegistry weaponRegistry;
    [SerializeField] private WeaponHandlingConfig handling;
    [SerializeField] private InventoryConfig inventory;
    [SerializeField] private PlayerBelt belt;
    [SerializeField] private AttackHitbox hitboxPrefab;
    [SerializeField] private DroppedWeapon droppedPrefab;
    [SerializeField] private MeshRenderer flashRenderer;
    [SerializeField] private PlayerLaserSight laserSight;
    [SerializeField] private MeshFilter magazineMesh; // The new one in his hand

    [Header("Weapon")]
    [SerializeField] private WeaponID startingWeapon = WeaponID.Fists;

    private PlayerController playerController;
    private PlayerNetworkController networkController;
    private PlayerMeleeController meleeController;
    private HealthController healthController;
    private PlayerCardController cards;
    private CameraController cameraController;
    private Material flashMaterial;
    private WeaponData weapon; // As it's shown. What he really holds is in his state
    private bool isAside; // Only in his other hand, while he throws something from his belt

    private InputAction lookAction;
    private InputAction attackAction;
    private InputAction reloadAction;
    private InputAction pickUpAction;
    private InputAction throwAction;
    private InputAction abilityAction;
    private Vector2 aim;
    private float aimDistance;
    private bool isMouseAiming;
    private bool isTriggerHeld;
    private bool isTriggerPressed; // Kept until the next tick takes it
    private bool isReloadPressed; // These too
    private bool isPickUpPressed;
    private bool isThrowPressed;
    private bool isAbilityPressed;

    private float flashTimer;
    private float slideTimer; // Waits for the slide to go back first
    private float spinTurns;
    private WeaponState shownState; // To hear what changed
    private readonly PixelMesh handMagazine = new();

    private static readonly int FlashColorID = Shader.PropertyToID("_FlashColor");
    private static readonly int FlashSizeID = Shader.PropertyToID("_FlashSize");

    public void Initialize()
    {
        playerController = GetComponent<PlayerController>();
        networkController = GetComponent<PlayerNetworkController>();
        meleeController = GetComponent<PlayerMeleeController>();
        healthController = GetComponent<HealthController>();
        cards = GetComponent<PlayerCardController>();
        cameraController = CameraManager.Instance.GetCameraController();
        flashMaterial = flashRenderer.material;

        lookAction = InputManager.Get("Player/Look");
        attackAction = InputManager.Get("Player/Attack");
        reloadAction = InputManager.Get("Player/Reload");
        pickUpAction = InputManager.Get("Player/Interact");
        throwAction = InputManager.Get("Player/Throw");
        abilityAction = InputManager.Get("Player/Ability");
        handMagazine.Create(magazineMesh);
        belt.Initialize();
        laserSight.Initialize();

        aim = Vector2.right;
        isMouseAiming = Mouse.current != null;
        isTriggerHeld = false;
        isTriggerPressed = false;
        isReloadPressed = false;
        isPickUpPressed = false;
        isThrowPressed = false;
        isAbilityPressed = false;
        healthController.OnRespawned += StartOver;
        StartOver();
        ShowHeldShape(startingWeapon);
        Equip(playerController.GetMoveState().weapon);
    }

    void OnDestroy()
    {
        if (flashMaterial == null) return; // Never had a weapon

        healthController.OnRespawned -= StartOver;
        Destroy(flashMaterial);
        handMagazine.Remove();
    }

    private void StartOver()
    {
        PlayerMoveState state = playerController.GetMoveState();
        state.weapon = state.weapon.ChangeTo(new WeaponState { id = startingWeapon });
        state.inventory = inventory.GetStart();
        state.tool = default;
        playerController.SetMoveState(state);
    }

    // Where blood can go on what he holds
    public void ShowHeldShape(WeaponID id)
    {
        WeaponData data = weaponRegistry.Get(id);
        playerController.GetPixelBody().SetWeaponShape(data.look == null ? null : data.look.GetShape());
    }

    // Before each tick, because it decides if he can hang on a ledge, and how fast he runs
    public void CountHands()
    {
        WeaponData held = GetHeld();
        PlayerMoveState state = playerController.GetMoveState();
        playerController.SetHandsNeeded(state.tool.phase != ToolPhase.None ? 2 : held.handsNeeded);
        playerController.SetWeaponSpeed(held.carriedSpeed);
    }

    private WeaponData GetHeld() { return weaponRegistry.Get(playerController.GetMoveState().weapon.id); }

    // Only the look
    private void Equip(WeaponState state)
    {
        weapon = weaponRegistry.Get(state.id);
        shownState = state;
        flashTimer = 0f;
        slideTimer = 0f;
        flashRenderer.enabled = false;
        bool isGun = weapon.melee == null;
        PlayerPoseController pose = playerController.GetPoseController();
        pose.SetSolidLayers(handling.solidLayers);
        HoldAside(playerController.GetMoveState().tool.phase != ToolPhase.None);

        if (!isGun)
        {
            pose.SetReload(-1f);
            magazineMesh.GetComponent<MeshRenderer>().enabled = false;
        }

        if (weapon.look == null)
        {
            playerController.GetPixelBody().SetWeaponShown(false);
            return;
        }

        playerController.GetPixelBody().SetWeapon(weapon.look, weapon.look.GetStateDrawing(state, false), state.paint);
        if (!isGun) return;

        flashMaterial.SetColor(FlashColorID, weapon.look.flashColor);
        DrawHandMagazine();
    }

    private void HoldAside(bool newIsAside)
    {
        isAside = newIsAside;
        bool isGun = weapon.melee == null;
        bool isInFist = !isGun && weapon.look != null;
        PlayerPoseController pose = playerController.GetPoseController();
        pose.SetHeldHands(isGun && !isAside ? weapon.handsNeeded : 0);
        pose.SetGun(isGun && !isAside ? weapon.look : null);
        if (isAside && weapon.look != null) pose.SetItemAside(weapon.look, isGun);
        else pose.SetHeldItem(isInFist ? weapon.look : null, isInFist && weapon.handsNeeded > 1);
    }

    public float GetBulletFall() { return GetHeld().attack.fallShare * handling.matter.gravity; }
    public float GetBulletSpeed() { return GetHeld().attack.speed; } // Only with a gun in his hands
    public bool IsReloadable() { return GetHeld().IsReloadable(); }
    public bool IsAutomatic() { return GetHeld().fireMode == FireMode.Automatic; }
    public int CountHandsNeeded(WeaponID id) { return weaponRegistry.Get(id).handsNeeded; }
    public WeaponHandlingConfig GetHandling() { return handling; }
    public bool IsGun() { return GetHeld().melee == null; }
    public bool HasWeapon() { return GetHeld().look != null; } // Anything but his fists
    public float GetGuardAngle() { return HasWeapon() ? GetHeld().look.guardAngle : 0f; }

    // Only with a gun in his hands
    public MagazineKind GetHeldKind() { return GetHeld().magazine.kind; }

    // What a press of the trigger swings. Null for a gun
    public MeleeData GetMelee() { return weapon == null ? null : GetHeld().melee; }

    #region INPUT
    public void ReadInput()
    {
        UpdateAim();

        isTriggerHeld = attackAction.IsPressed();
        if (attackAction.WasPressedThisFrame()) isTriggerPressed = true;
        if (reloadAction.WasPressedThisFrame()) isReloadPressed = true;
        if (pickUpAction.WasPressedThisFrame()) isPickUpPressed = true;
        if (throwAction.WasPressedThisFrame()) isThrowPressed = true;
        if (abilityAction.WasPressedThisFrame()) isAbilityPressed = true;
    }

    public void AddInput(ref PlayerInputState input)
    {
        input.isTriggerHeld = isTriggerHeld;
        input.isTriggerPressed = isTriggerPressed;
        input.isReloadPressed = isReloadPressed;
        input.isPickUpPressed = isPickUpPressed;
        input.isThrowPressed = isThrowPressed;
        input.aimDistance = aimDistance;
        input.isAbilityPressed = isAbilityPressed;
        isAbilityPressed = false;
        isTriggerPressed = false;
        isReloadPressed = false;
        isPickUpPressed = false;
        isThrowPressed = false;
    }
    #endregion

    #region AIM
    private void UpdateAim()
    {
        Vector2 look = lookAction.ReadValue<Vector2>();
        if (look != Vector2.zero) isMouseAiming = lookAction.activeControl.device is Pointer;

        if (isMouseAiming) look = GetMouseWorldPosition() - (Vector2)transform.position - playerController.GetShoulderOffset();
        if (look.sqrMagnitude > 0.1f) aim = look.normalized;
        aimDistance = isMouseAiming ? look.magnitude : handling.stickAimDistance;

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
        WeaponData held = GetHeld();
        PlayerMoveState state = playerController.GetMoveState();
        if (state.melee.isSprintAttack || state.freezeTimer > 0f) return; // Busy with something bigger

        bool canThrow = held.look != null && state.playerState != PlayerState.Dead && !state.IsDashing();
        if (input.isThrowPressed && canThrow)
        {
            ThrowAway(ref state, input.aim);
            playerController.SetMoveState(state);
            return;
        }

        if (held.melee != null) return;
        if (!state.weapon.isLoaded) Load(ref state.weapon, held);

        if (state.playerState == PlayerState.Dead || state.CountHands() < Mathf.Max(1, held.handsNeeded))
        {
            state.weapon.burstShotsLeft = 0;
            state.weapon.spin = 0;
            state.weapon.isTriggerPending = false;
            state.weapon.isReloading = false;
        }
        else
        {
            UpdateReload(ref state, input, held);
            if (!state.weapon.isReloading) isShot = UpdateTrigger(ref state.weapon, input, held, !state.IsDashing());
        }

        if (isShot)
        {
            state.weapon.isBloodShot = !state.weapon.isChambered;
            if (state.weapon.isBloodShot && networkController.IsServer) networkController.GetDamageController().Spend(Mathf.RoundToInt(cards.GetStat(StatID.Blood_Shot_Cost, cards.GetConfig().bloodBullets.cost)));
            state.weapon.shotCount++;
            int extraBullets = Mathf.RoundToInt(cards.GetStat(StatID.Ammo_Per_Shot, 1f)) - 1;
            state.weapon.bullets = (byte)Mathf.Max(0, state.weapon.bullets - extraBullets);
            FeedNext(ref state.weapon);
            state.velocity -= input.aim * held.kick;
            if (held.steadyPush > 0f) PushBack(ref state, -input.aim.x * held.steadyPush);
        }

        playerController.SetMoveState(state);
    }

    // Builds up over a few shots. Being hit harder than that stays as it is
    private static void PushBack(ref PlayerMoveState state, float wanted)
    {
        const float perShot = 1.8f; // More than his feet stop between two shots

        bool isPushedHarder = state.push * wanted > 0f && Mathf.Abs(state.push) > Mathf.Abs(wanted);
        if (!isPushedHarder) state.push = Mathf.MoveTowards(state.push, wanted, perShot);
    }

    // Not with the last of it. By what the server says he has left, so a client knows it too
    private bool CanShootBlood() { return cards.Count(CardID.Blood_Bullets) > 0 && playerController.GetMoveState().adrenaline < PlayerMoveState.AdrenalineSteps; }

    private bool UpdateTrigger(ref WeaponState state, PlayerInputState input, WeaponData held, bool canFire)
    {
        state.fireTimer -= Time.fixedDeltaTime;
        if (input.isTriggerPressed && state.fireTimer <= handling.earlyPressTime) state.isTriggerPending = true;
        if (held.spinUpTime > 0f && !UpdateSpin(ref state, input, held)) return false;
        if (!canFire) return false; // Comes right after the dash

        if (!state.isChambered && !CanShootBlood())
        {
            if (state.isTriggerPending) state.emptyCount++;
            state.isTriggerPending = false;
            state.burstShotsLeft = 0;
            return false;
        }

        if (state.burstShotsLeft > 0) return UpdateBurst(ref state, held);

        bool isFiring = state.isTriggerPending || (held.fireMode == FireMode.Automatic && input.isTriggerHeld);
        if (!isFiring || state.fireTimer > 0f) return false;

        state.isTriggerPending = false;
        state.fireTimer = cards.GetStat(StatID.Fire_Interval, held.fireInterval);

        if (held.fireMode == FireMode.Burst)
        {
            state.burstShotsLeft = held.burstCount - 1;
            state.burstTimer = cards.GetStat(StatID.Fire_Interval, held.burstInterval);
        }

        return true;
    }

    // True at full speed, and only then it fires. Letting go slows it down just as fast
    private static bool UpdateSpin(ref WeaponState state, PlayerInputState input, WeaponData held)
    {
        int needed = Mathf.RoundToInt(held.spinUpTime / Time.fixedDeltaTime);
        bool isSpeedingUp = input.isTriggerHeld && state.isChambered;
        state.spin = (byte)Mathf.Clamp(state.spin + (isSpeedingUp ? 1 : -1), 0, needed);
        bool isReady = state.spin == needed || !state.isChambered;
        if (!isReady) state.isTriggerPending = false;
        return isReady;
    }

    #region RELOADING
    // Full, with one of its bullets ready to fire
    private static void Load(ref WeaponState state, WeaponData held)
    {
        state.isLoaded = true;
        state.hasMagazine = true;
        state.isChambered = true;
        state.bullets = (byte)(held.magazine.size - 1);
    }

    private static void FeedNext(ref WeaponState state)
    {
        bool hasNext = state.hasMagazine && state.bullets > 0;
        state.isChambered = hasNext;
        if (hasNext) state.bullets--;
    }

    /// <summary>
    /// The old magazine falls right away, with everything in it. The bullet that's ready stays. Grabbing a ledge stops it, and then there's
    /// no magazine until he starts again. The new one is only gone from his belt when it's in the gun.
    /// </summary>
    private void UpdateReload(ref PlayerMoveState state, PlayerInputState input, WeaponData held)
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
            if (state.weapon.reloadTimer > 0f) return;

            FinishReload(ref state.weapon, held);
            state.inventory.Add(held.magazine.kind, -1);
            return;
        }

        bool isFull = state.weapon.hasMagazine && state.weapon.bullets == held.magazine.size;
        if (!input.isReloadPressed || isFull || !held.IsReloadable() || state.inventory.Count(held.magazine.kind) == 0) return;

        if (state.weapon.hasMagazine && networkController.IsServer) DropMagazine(held.magazine.GetLook(state.weapon.bullets));
        state.weapon.hasMagazine = false;
        state.weapon.bullets = 0;
        state.weapon.burstShotsLeft = 0;
        state.weapon.isReloading = true;
        state.weapon.reloadTimer = held.reloadTime;
    }

    private static void FinishReload(ref WeaponState state, WeaponData held)
    {
        state.isReloading = false;
        state.hasMagazine = true;
        state.bullets = (byte)held.magazine.size;
        if (!state.isChambered) FeedNext(ref state);
    }

    // Server only
    private void DropMagazine(LoosePieceData look)
    {
        Vector2 grip = (Vector2)transform.position + playerController.GetShownOffset() + playerController.GetPoseController().GetGrip();
        Vector2 velocity = playerController.GetMoveState().velocity + new Vector2(Random.Range(-1.5f, 1.5f), -2f);
        MatterManager.Instance.Eject(look, grip, velocity);
    }
    #endregion

    private bool UpdateBurst(ref WeaponState state, WeaponData held)
    {
        state.burstTimer -= Time.fixedDeltaTime;
        if (state.burstTimer > 0f) return false;

        state.burstTimer = cards.GetStat(StatID.Fire_Interval, held.burstInterval);
        state.fireTimer = cards.GetStat(StatID.Fire_Interval, held.fireInterval);
        state.burstShotsLeft--;
        return true;
    }

    /// <summary>
    /// Sends out a shot's bullets. Every machine gets the same bullets from the same shot, but only the server's do damage.
    /// </summary>
    public void LaunchShot(ShotData shot, float rewindTicks)
    {
        WeaponData fired = weaponRegistry.Get(shot.weapon);
        float muzzleDistance = fired.look.muzzleDistance * PixelScale.UnitsPerPixel;
        Vector2 drawnMuzzle = (Vector2)transform.position + GetDrawnMuzzle(fired.look);
        uint seed = (uint)shot.shotNumber * 7919u + (uint)networkController.OwnerClientId * 104729u + 1u;
        Unity.Mathematics.Random random = Unity.Mathematics.Random.CreateFromIndex(seed);

        int bullets = Mathf.RoundToInt(cards.GetStat(StatID.Bullets, fired.bulletsPerShot));
        float spread = cards.GetStat(StatID.Bullet_Spread, fired.spread);

        for (int i = 0; i < bullets; i++)
        {
            float offset = random.NextFloat(-0.5f, 0.5f) * spread;
            Vector2 direction = Quaternion.Euler(0f, 0f, offset) * shot.aim;

            AttackHitbox hitbox = Instantiate(hitboxPrefab);
            hitbox.Launch(fired.attack, networkController, shot.position, direction, muzzleDistance, drawnMuzzle, rewindTicks);
            if (shot.isBlood) hitbox.ShowAsBlood();
        }

        playerController.GetPoseController().Recoil(fired.look);
        flashTimer = fired.look.flashDuration;
        slideTimer = fired.look.slideDelay + fired.look.slideTime;
        if (fired.look.slideDelay <= 0f) SoundPump(fired.look);
        if (networkController.IsServer && !shot.isBlood) ThrowShell(fired.look);
        LightManager.Instance.AddFlash((Vector2)transform.position + GetDrawnMuzzle(fired.look));
        AudioManager.Instance.PlayAt(fired.look.shotSound, transform.position, 1f);
        Vector2 flashSize = new(fired.look.flashLength.GetRandom(), fired.look.flashHeight.GetRandom());
        flashMaterial.SetVector(FlashSizeID, flashSize * PixelScale.UnitsPerPixel);
    }

    // Up out of the gun and back, never twice the same way
    private void ThrowShell(WeaponLookData look)
    {
        if (look.shell == null) return;

        Vector2 aimed = playerController.GetPoseController().GetShownAim();
        float facing = aimed.x < 0f ? -1f : 1f;
        Vector2 up = new Vector2(-aimed.y, aimed.x) * facing;
        float turn = look.shellTilt + Random.Range(-look.shellSpread, look.shellSpread);
        Vector2 way = Quaternion.Euler(0f, 0f, turn * facing) * up;

        Vector2 port = (Vector2)transform.position + playerController.GetShownOffset() + playerController.GetPoseController().GetDrawnShoulder();
        port += (aimed * look.shellDistance + up * 2f) * PixelScale.UnitsPerPixel;
        MatterManager.Instance.Eject(look.shell, port, playerController.GetMoveState().velocity * 0.5f + way * look.shellSpeed.GetRandom());
    }
    #endregion

    #region MAGAZINES
    // Server only
    public bool CanTake(MagazineKind kind)
    {
        PlayerMoveState state = playerController.GetMoveState();
        return state.playerState != PlayerState.Dead && inventory.HasRoom(state.inventory, kind);
    }

    // Server only
    public void AddMagazine(MagazineKind kind)
    {
        PlayerMoveState state = playerController.GetMoveState();
        state.inventory.Add(kind, 1);
        playerController.SetMoveState(state);
    }
    #endregion

    #region HANDLING
    // Predicted, so it leaves his hand right away. The one that flies is the server's
    private void ThrowAway(ref PlayerMoveState state, Vector2 aimed)
    {
        float facing = aimed.x < 0f ? -1f : 1f;
        Vector2 velocity = aimed * handling.throwSpeed + state.velocity * handling.throwCarry + Vector2.up * handling.throwLift;
        Vector2 start = (Vector2)transform.position + playerController.GetShownOffset() + playerController.GetShoulderOffset() + aimed * (handling.throwReach * PixelScale.UnitsPerPixel);
        if (networkController.IsServer) ReleaseAt(start, state.weapon, velocity, -facing * handling.throwSpin).BeDangerous(networkController, playerController.GetMomentum());

        state.weapon = state.weapon.ChangeTo(new WeaponState { id = WeaponID.Fists });
        meleeController.Begin(ref state, MeleeMove.Throw);
    }

    /// <summary>
    /// Server only. He lets go of it, because he died or has nothing left to hold it with.
    /// </summary>
    public void Drop(Vector2 thrown)
    {
        if (!HasWeapon()) return;

        PlayerMoveState state = playerController.GetMoveState();
        Release(state.weapon, state.velocity + thrown + Vector2.up * handling.dropLift, GetDropSpin());
        state.weapon = state.weapon.ChangeTo(new WeaponState { id = WeaponID.Fists });
        playerController.SetMoveState(state);
    }

    // Server only. A blade in skin that's too thick to get it out again
    public void LoseIn(PlayerNetworkController struck, BodySegment segment, Vector2Int cell, Vector2 direction)
    {
        bool isBlade = HasWeapon() && GetHeld().isSticking;
        if (!isBlade || struck.GetPlayerController().IsDead()) return;

        PlayerMoveState state = playerController.GetMoveState();
        Release(state.weapon, Vector2.zero, 0f).StickIn(struck, segment, cell, direction);
        state.weapon = state.weapon.ChangeTo(new WeaponState { id = WeaponID.Fists });
        playerController.SetMoveState(state);
    }

    // Server only. It's gone, for a new round
    public void TakeAway()
    {
        if (!HasWeapon()) return;

        PlayerMoveState state = playerController.GetMoveState();
        state.weapon = state.weapon.ChangeTo(new WeaponState { id = WeaponID.Fists });
        playerController.SetMoveState(state);
        networkController.ShareWeaponStains(WeaponID.Fists, new uint[PixelBody.TotalPixels]);
    }

    // Server only. A prisoner throws him something, out of a cell from where nothing is in the way
    public void ReceiveGift(CardConfig config)
    {
        Vector2 to = transform.position;
        List<CrowdMember> close = CrowdMember.All.FindAll(member => IsThrowClear(member.transform.position, to, config.crowdFavorite.flightTime));
        close.Sort((a, b) => Vector2.Distance(a.transform.position, to).CompareTo(Vector2.Distance(b.transform.position, to)));
        Vector2 start = close.Count > 0 ? close[Random.Range(0, Mathf.Min(close.Count, 3))].transform.position : to + Vector2.up; // Otherwise it just drops on him

        WeaponState gift = new() { id = config.crowdFavorite.weapons[Random.Range(0, config.crowdFavorite.weapons.Length)] };
        DroppedWeapon.Spawn(droppedPrefab, gift, start, Random.Range(0f, 360f), 1f, GetThrow(start, to, config.crowdFavorite.flightTime), handling.dropSpin, new uint[PixelBody.TotalPixels]);
    }

    private Vector2 GetThrow(Vector2 start, Vector2 to, float time) { return (to - start) / time + Vector2.up * (droppedPrefab.GetGravity() * time * 0.5f); }

    private bool IsThrowClear(Vector2 start, Vector2 to, float time)
    {
        const int steps = 8;
        const float space = 0.25f; // Units around it

        Vector2 velocity = GetThrow(start, to, time);
        Vector2 last = start;
        for (int i = 1; i <= steps; i++)
        {
            float passed = time * i / steps;
            Vector2 next = start + velocity * passed + Vector2.down * (droppedPrefab.GetGravity() * passed * passed * 0.5f);
            Vector2 way = next - last;
            if (Physics2D.CircleCast(last, space, way, way.magnitude, handling.solidLayers).collider != null) return false;

            last = next;
        }

        return true;
    }

    // Server only. New, out of nowhere, and painted like his
    public void Give(WeaponID id)
    {
        PlayerMoveState state = playerController.GetMoveState();
        state.weapon = state.weapon.ChangeTo(new WeaponState { id = id, isClaimed = true, paint = networkController.GetWeaponPaint(id) });
        playerController.SetMoveState(state);
        networkController.ShareWeaponStains(id, new uint[PixelBody.TotalPixels]);
    }

    // Server only. The winner of a round goes on with what he had
    public void GiveBack(PlayerMoveState before)
    {
        PlayerMoveState state = playerController.GetMoveState();
        state.weapon = before.weapon;
        state.inventory = before.inventory;
        playerController.SetMoveState(state);
    }

    // Server only, when he loses a hand. Big weapons take both
    public void DropWithoutHands()
    {
        PlayerMoveState state = playerController.GetMoveState();
        if (state.CountHands() < Mathf.Max(1, GetHeld().handsNeeded)) Drop(Vector2.zero);
    }

    private float GetDropSpin() { return Random.Range(-handling.dropSpin, handling.dropSpin); }

    // Server only. Puts it into the world where it's drawn, but never inside a wall
    private DroppedWeapon Release(WeaponState released, Vector2 velocity, float spin)
    {
        Vector2 center = (Vector2)transform.position + playerController.GetShownOffset();
        Vector2 place = center + playerController.GetPoseController().GetWeaponPoint(weaponRegistry.Get(released.id).look.GetShape().GetMiddle());
        return ReleaseAt(place, released, velocity, spin);
    }

    // A throw starts in front of his shoulder, on the line he aims along, and not where his arm hangs
    private DroppedWeapon ReleaseAt(Vector2 place, WeaponState released, Vector2 velocity, float spin)
    {
        PlayerPoseController pose = playerController.GetPoseController();
        Vector2 shoulder = (Vector2)transform.position + playerController.GetShownOffset() + pose.GetDrawnShoulder();
        float facing = pose.GetShownFacing();

        Vector2 way = place - shoulder;
        float space = handling.wallSpace * PixelScale.UnitsPerPixel;
        RaycastHit2D wall = Physics2D.Raycast(shoulder, way, way.magnitude + space, handling.solidLayers);
        if (wall.collider != null) place = shoulder + way.normalized * Mathf.Max(0f, wall.distance - space);

        released.isReloading = false;
        uint[] stains = PixelBody.OnlyWeapon(playerController.GetPixelBody().ReadStains());
        playerController.GetPixelBody().SetWeaponShown(false);
        networkController.ShareWeaponStains(WeaponID.Fists, new uint[PixelBody.TotalPixels]);
        return DroppedWeapon.Spawn(droppedPrefab, released, place, facing * pose.GetWeaponTurn(), facing, velocity, spin, stains);
    }

    // What he would get right now, so the line around it never promises too much
    private DroppedWeapon FindPickUp()
    {
        PlayerMoveState state = playerController.GetMoveState();
        if (state.playerState == PlayerState.Dead || state.melee.isSprintAttack) return null;

        float reach = handling.pickUpReach * PixelScale.UnitsPerPixel;
        float range = cards.GetStat(StatID.Pick_Up_Range, 0f);
        DroppedWeapon found = null;
        if (range > 0f) found = DroppedWeapon.FindPointedAt(state.position + playerController.GetShoulderOffset(), playerController.GetAimPoint(), range, reach);
        if (found == null) found = DroppedWeapon.FindNearest(state.position, reach);
        return found != null && CanHold(found) ? found : null;
    }

    private bool CanHold(DroppedWeapon found) { return playerController.GetMoveState().CountHands() >= Mathf.Max(1, weaponRegistry.Get(found.GetState().id).handsNeeded); }

    // Server only. It came back to him. False if he can't take it
    public bool TryCatch(DroppedWeapon thrown)
    {
        PlayerMoveState state = playerController.GetMoveState();
        if (state.playerState == PlayerState.Dead || state.melee.isSprintAttack || HasWeapon() || !CanHold(thrown)) return false;

        Take(thrown);
        return true;
    }

    /// <summary>
    /// Server only. Takes the nearest weapon he can reach, and leaves the one he had.
    /// </summary>
    public void PickUp()
    {
        DroppedWeapon found = FindPickUp();
        if (found != null) Take(found);
    }

    private void Take(DroppedWeapon found)
    {
        PlayerMoveState state = playerController.GetMoveState();
        WeaponState taken = found.GetState();
        if (!taken.isClaimed) taken.paint = networkController.GetWeaponPaint(taken.id);
        taken.isClaimed = true;
        if (HasWeapon()) Release(state.weapon, state.velocity + Vector2.up * handling.dropLift, GetDropSpin());
        state.weapon = state.weapon.ChangeTo(taken);
        state.melee.Stop();
        playerController.SetMoveState(state);

        networkController.ShareWeaponStains(taken.id, found.ReadStains());
        found.NetworkObject.Despawn();
    }
    #endregion

    #region LOOK
    // The tip of the gun as it's drawn right now, from this object's position
    private Vector2 GetDrawnMuzzle(WeaponLookData look)
    {
        PlayerPoseController pose = playerController.GetPoseController();
        Vector2 drawnShoulder = playerController.GetShownOffset() + pose.GetDrawnShoulder();
        Vector2 shownAim = pose.GetShownAim();
        return drawnShoulder + shownAim * (look.muzzleDistance * PixelScale.UnitsPerPixel);
    }

    public void UpdateLook()
    {
        if (networkController.IsPlayedHere()) DroppedWeapon.ShowLine(FindPickUp());
        else aim = playerController.GetAim();

        belt.UpdateLook(playerController.GetMoveState().inventory, inventory, weaponRegistry, playerController.IsDead() || playerController.IsHeld());
        WeaponState state = playerController.GetMoveState().weapon;
        if (!state.IsSameWeapon(shownState)) Equip(state);
        bool isThrowing = playerController.GetMoveState().tool.phase != ToolPhase.None;
        if (isThrowing != isAside) HoldAside(isThrowing);
        playerController.GetPixelBody().SetWeaponShown(weapon.look != null && playerController.GetMoveState().CountHands() > (isAside ? 1 : 0));
        ShowLaser(state);
        if (weapon.melee != null) return;

        flashTimer -= Time.deltaTime;

        Vector2 shownAim = playerController.GetPoseController().GetShownAim();
        flashRenderer.transform.localPosition = GetDrawnMuzzle(weapon.look);
        flashRenderer.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(shownAim.y, shownAim.x) * Mathf.Rad2Deg);
        flashRenderer.enabled = flashTimer > 0f && !playerController.IsDead();

        ShowParts(state);
        Sound(state);
        shownState = state;
    }

    private void ShowLaser(WeaponState state)
    {
        bool isShown = weapon.melee == null && cards.Count(CardID.Laser_Sight) > 0 && !isAside && !state.isReloading && !playerController.IsDead() && !playerController.IsHeld() && !playerController.GetMoveState().IsOnLedge();
        if (!isShown)
        {
            laserSight.Hide();
            return;
        }

        laserSight.Show(cards.GetConfig().laserSight, networkController, (Vector2)transform.position + GetDrawnMuzzle(weapon.look), playerController.GetPoseController().GetShownAim(), handling.solidLayers);
    }

    private void ShowParts(WeaponState state)
    {
        bool wasWaiting = slideTimer > weapon.look.slideTime;
        slideTimer -= Time.deltaTime;
        bool isWaiting = slideTimer > weapon.look.slideTime;
        if (wasWaiting && !isWaiting && !playerController.IsDead()) SoundPump(weapon.look);
        bool isOpen = slideTimer > 0f && !isWaiting;
        if (weapon.spinUpTime > 0f) isOpen = IsTurned(state);
        playerController.GetPixelBody().ChangeWeaponLook(weapon.look.GetStateDrawing(state, isOpen));

        PlayerPoseController pose = playerController.GetPoseController();
        pose.SetReload(state.isReloading ? 1f - state.reloadTimer / weapon.reloadTime : -1f);
        bool isInHand = pose.TryGetNewMagazine(out Vector2 place) && !playerController.IsDead();
        magazineMesh.GetComponent<MeshRenderer>().enabled = isInHand;
        if (isInHand) magazineMesh.transform.position = (Vector2)Vector2Int.RoundToInt(((Vector2)transform.position + playerController.GetShownOffset() + place) / PixelScale.UnitsPerPixel) * PixelScale.UnitsPerPixel;
    }

    // Spinning barrels switch between two drawings, faster the faster they turn
    private bool IsTurned(WeaponState state)
    {
        const float fastest = 15f; // Times a second

        spinTurns += state.spin * Time.fixedDeltaTime / weapon.spinUpTime * fastest * Time.deltaTime;
        return Mathf.Repeat(spinTurns, 1f) > 0.5f;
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

    private void SoundPump(WeaponLookData look) { AudioManager.Instance.PlayAt(look.pumpSound, transform.position, 1f); }

    // Everyone hears it from the state, so nothing extra is sent
    private void Sound(WeaponState state)
    {
        if (!shownState.isLoaded || playerController.IsDead()) return;

        Vector2 place = transform.position;
        if (state.emptyCount != shownState.emptyCount) AudioManager.Instance.PlayAt(weapon.look.emptySound, place, 1f);
        if (state.isReloading && !shownState.isReloading) AudioManager.Instance.PlayAt(weapon.look.reloadStartSound, place, 1f);

        float early = weapon.look.reloadEndEarly;
        bool wasEnding = shownState.isReloading && shownState.reloadTimer <= early;
        bool isEnding = state.isReloading ? state.reloadTimer <= early : state.hasMagazine;
        if (shownState.isReloading && isEnding && !wasEnding) AudioManager.Instance.PlayAt(weapon.look.reloadEndSound, place, 1f);
    }
    #endregion
}
