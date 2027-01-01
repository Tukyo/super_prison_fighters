using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Opens a random hatch every so often, but only during a round. The server decides which one and what comes out; everyone shows the lights and doors themselves.
/// </summary>
public class HatchManager : NetworkBehaviour
{
    [Header("References")]
    [SerializeField] private HatchConfig config;
    [SerializeField] private WeaponRegistry weapons;
    [SerializeField] private DroppedWeapon weaponPrefab;
    [SerializeField] private DroppedMagazine magazinePrefab;
    [SerializeField] private DroppedTool toolPrefab;
    [SerializeField] private ArenaHatch[] hatches;

    private struct Delivery
    {
        public ArenaHatch hatch;
        public HatchEntry entry;
        public float time;
    }

    // Server only
    private readonly List<Delivery> deliveries = new();
    private readonly List<HatchEntry> pool = new(); // What's still to come, in order
    private HatchEntry[] entries; // What the pool is filled with
    private readonly HashSet<MagazineKind> usedMagazines = new();
    private readonly List<DroppedObject> lying = new();
    private HatchEntry lastEntry;
    private bool hasLastEntry;
    private float timeLeft;
    private bool isRunning;
    private int nextHatch; // Known ahead, for the Inside Man card

    public int GetHatchCount() { return hatches.Length; }
    public int GetPoolCount() { return pool.Count; }
    public string GetHatchName(int index) { return hatches[index].name; }

    public override void OnNetworkSpawn()
    {
        deliveries.Clear();
        entries = config.entries;
        if (IsServer) FillPool();
    }

    #region SERVER
    // Every round gets a new pool, and nothing that was still on its way
    public void StartRound(int round)
    {
        deliveries.Clear();
        entries = config.GetRound(round);
        StartTimer();
    }

    public void StartTimer()
    {
        isRunning = true;
        hasLastEntry = false;
        FillPool();
        timeLeft = config.interval.GetRandom();
        PickNext();
    }

    // Also calls off whatever was about to come out
    public void StopTimer()
    {
        isRunning = false;
        TellNext(false);
        if (deliveries.Count == 0) return;

        deliveries.Clear();
        CallOffRpc();
    }

    void FixedUpdate()
    {
        if (!IsSpawned || !IsServer) return;

        for (int i = deliveries.Count - 1; i >= 0; i--)
        {
            if (Time.time >= deliveries[i].time) Deliver(i);
        }

        if (!isRunning) return;

        timeLeft -= Time.fixedDeltaTime;
        if (timeLeft > 0f) return;

        timeLeft = config.interval.GetRandom();
        if (hatches[nextHatch].IsBusy()) OpenRandom();
        else Open(nextHatch);
        PickNext();
    }

    private void PickNext()
    {
        nextHatch = Random.Range(0, hatches.Length);
        TellNext(true);
    }

    private void TellNext(bool isShown)
    {
        foreach (PlayerNetworkController player in PlayerNetworkController.All)
        {
            PlayerCardController cards = player.GetCardController();
            if (cards.Count(CardID.Inside_Man) > 0) cards.MarkHatchRpc(isShown, hatches[nextHatch].GetMouth(), hatches[nextHatch].GetDirection());
        }
    }

    public void OpenRandom()
    {
        List<int> free = new();
        for (int i = 0; i < hatches.Length; i++)
        {
            if (!hatches[i].IsBusy()) free.Add(i);
        }

        if (free.Count > 0) Open(free[Random.Range(0, free.Count)]);
    }

    public void Open(int index)
    {
        if (hatches[index].IsBusy() || !TryTakeFromPool(out HatchEntry entry)) return;

        bool isSpecial = entry.item == HatchItem.Weapon && weapons.Get(entry.weapon).weaponClass == WeaponClass.Special;
        deliveries.Add(new Delivery { hatch = hatches[index], entry = entry, time = Time.time + config.GetReleaseTime() });
        OpenRpc(index, isSpecial);
    }

    private void FillPool()
    {
        pool.Clear();
        foreach (HatchEntry entry in entries)
        {
            for (int i = 0; i < entry.count; i++) pool.Insert(Random.Range(0, pool.Count + 1), entry);
        }
    }

    // The next one that isn't the same as the last, if there is any. Magazines stay in the pool until there's a gun for them
    private bool TryTakeFromPool(out HatchEntry taken)
    {
        FindUsedMagazines();
        int index = pool.FindIndex(entry => IsUseful(entry) && !(hasLastEntry && entry.IsSame(lastEntry)));
        if (index < 0) index = pool.FindIndex(IsUseful);

        taken = index < 0 ? default : pool[index];
        if (index < 0) return false;

        lastEntry = taken;
        hasLastEntry = true;
        pool.RemoveAt(index);
        return true;
    }

    private bool IsUseful(HatchEntry entry) { return entry.item != HatchItem.Magazine || usedMagazines.Contains(entry.magazine); }

    // Of every gun in the arena, in someone's hands or on the floor
    private void FindUsedMagazines()
    {
        usedMagazines.Clear();
        foreach (PlayerNetworkController player in PlayerNetworkController.All)
        {
            if (!player.GetHealthController().IsDead()) AddMagazineOf(player.GetPlayerController().GetMoveState().weapon.id);
        }

        DroppedObject.ListAll(lying);
        foreach (DroppedObject item in lying)
        {
            if (item is DroppedWeapon weapon) AddMagazineOf(weapon.GetState().id);
        }
    }

    private void AddMagazineOf(WeaponID id)
    {
        WeaponData weapon = weapons.Get(id);
        if (weapon.melee == null && weapon.magazine != null && weapon.IsReloadable()) usedMagazines.Add(weapon.magazine.kind);
    }

    private void Deliver(int index)
    {
        Delivery delivery = deliveries[index];
        deliveries.RemoveAt(index);

        Vector2 way = Quaternion.Euler(0f, 0f, Random.Range(-config.spread, config.spread)) * delivery.hatch.GetDirection();
        float facing = Random.value < 0.5f ? -1f : 1f;
        float spin = Random.Range(-config.spin, config.spin);
        float angle = Random.Range(0f, 360f);
        Vector2 mouth = delivery.hatch.GetMouth();
        Vector2 velocity = way * config.speed.GetRandom();

        if (delivery.entry.item == HatchItem.Magazine)
        {
            DroppedMagazine.Spawn(magazinePrefab, delivery.entry.magazine, mouth, angle, facing, velocity, spin);
            return;
        }

        if (delivery.entry.item == HatchItem.Tool)
        {
            DroppedTool.Spawn(toolPrefab, new ToolItem { id = delivery.entry.weapon }, mouth, angle, facing, velocity, spin, null);
            return;
        }

        WeaponState fresh = new() { id = delivery.entry.weapon };
        DroppedWeapon.Spawn(weaponPrefab, fresh, mouth, angle, facing, velocity, spin, new uint[PixelBody.TotalPixels]);
    }
    #endregion

    [Rpc(SendTo.ClientsAndHost)]
    private void CallOffRpc()
    {
        foreach (ArenaHatch hatch in hatches) hatch.CallOff();
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void OpenRpc(int index, bool isSpecial) { hatches[index].Open(config, isSpecial); }
}
