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
    [SerializeField] private ArenaHatch[] hatches;

    private struct Delivery
    {
        public ArenaHatch hatch;
        public WeaponID weapon;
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

        WeaponID weapon = config.PickWeapon();
        deliveries.Add(new Delivery { hatch = hatches[index], weapon = weapon, time = Time.time + config.GetReleaseTime() });
        OpenRpc(index, weapons.Get(weapon).weaponClass == WeaponClass.Special);
    }

    private void Deliver(int index)
    {
        Delivery delivery = deliveries[index];
        deliveries.RemoveAt(index);

        Vector2 way = Quaternion.Euler(0f, 0f, Random.Range(-config.spread, config.spread)) * delivery.hatch.GetDirection();
        float facing = Random.value < 0.5f ? -1f : 1f;
        float spin = Random.Range(-config.spin, config.spin);
        WeaponState fresh = new() { id = delivery.weapon };
        DroppedWeapon.Spawn(weaponPrefab, fresh, delivery.hatch.GetMouth(), Random.Range(0f, 360f), facing, way * config.speed.GetRandom(), spin, new uint[PixelBody.TotalPixels]);
    }
    #endregion

    [Rpc(SendTo.ClientsAndHost)]
    private void OpenRpc(int index, bool isSpecial) { hatches[index].Open(config, isSpecial); }
}
