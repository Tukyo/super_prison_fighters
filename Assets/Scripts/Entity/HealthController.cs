using System;
using System.Collections;
using Unity.Netcode;
using UnityEngine;

public class HealthController : NetworkBehaviour
{
    [Header("References")]
    [SerializeField] private HealthConfig config;

    [Header("Settings")]
    [SerializeField] private bool canDie = true;

    private const float MaxHealth = 100f; // Percent; what it means is up to the body's blood

    // Server only
    public event Action OnDied;
    public event Action OnRespawned;

    private readonly NetworkVariable<float> health = new();

    public float GetHealth() { return health.Value; }
    public bool CanDie() { return canDie; }
    public void SetCanDie(bool newCanDie) { canDie = newCanDie; }
    public void Refill() { health.Value = MaxHealth; }
    public bool IsDead() { return health.Value <= 0f; }

    public override void OnNetworkSpawn()
    {
        if (IsServer) Refill();
    }

    public void SetHealth(float newHealth)
    {
        if (!IsServer || !canDie || IsDead()) return;

        health.Value = newHealth;
        if (IsDead()) Die();
    }

    // Whatever health is left
    public void Kill()
    {
        if (!IsServer || !canDie || IsDead()) return;

        health.Value = 0f;
        Die();
    }

    private void Die()
    {
        OnDied?.Invoke();
        StartCoroutine(RespawnAfterDelay());
    }

    private IEnumerator RespawnAfterDelay()
    {
        yield return new WaitForSeconds(config.respawnDelay);

        Refill();
        OnRespawned?.Invoke();
    }
}
