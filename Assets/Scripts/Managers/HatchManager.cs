using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Opens a random hatch every so often. The server decides which one and what comes out; everyone shows the lights and doors themselves.
/// </summary>
public class HatchManager : NetworkBehaviour
{
    [Header("References")]
    [SerializeField] private HatchConfig config;
    [SerializeField] private WeaponRegistry weapons;
    [SerializeField] private DroppedWeapon weaponPrefab;
    [SerializeField] private DroppedMagazine magazinePrefab;
    [SerializeField] private ArenaHatch[] hatches;

    private struct Delivery
    {
        public ArenaHatch hatch;
        public HatchEntry entry;
        public float time;
    }

    // Server only
    private readonly List<Delivery> deliveries = new();
    private float timeLeft;
    private bool isRunning;

    public int GetHatchCount() { return hatches.Length; }
    public string GetHatchName(int index) { return hatches[index].name; }

    public override void OnNetworkSpawn()
    {
        deliveries.Clear();
        if (IsServer) StartTimer();
    }

    #region SERVER
    public void StartTimer()
    {
        isRunning = true;
        timeLeft = config.interval.GetRandom();
    }

    public void StopTimer() { isRunning = false; }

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
        OpenRandom();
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
        if (hatches[index].IsBusy()) return;

        HatchEntry entry = config.PickEntry();
        bool isSpecial = entry.item == HatchItem.Weapon && weapons.Get(entry.weapon).weaponClass == WeaponClass.Special;
        deliveries.Add(new Delivery { hatch = hatches[index], entry = entry, time = Time.time + config.GetReleaseTime() });
        OpenRpc(index, isSpecial);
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

        WeaponState fresh = new() { id = delivery.entry.weapon };
        DroppedWeapon.Spawn(weaponPrefab, fresh, mouth, angle, facing, velocity, spin, new uint[PixelBody.TotalPixels]);
    }
    #endregion

    [Rpc(SendTo.ClientsAndHost)]
    private void OpenRpc(int index, bool isSpecial) { hatches[index].Open(config, isSpecial); }
}
