using System;
using System.Collections;
using Unity.Netcode;
using UnityEngine;

public class HealthController : NetworkBehaviour
{
    [Header("References")]
    [SerializeField] private HealthConfig config;

    // Server only
    public event Action<Vector2> OnDamaged; // Knockback
    public event Action OnDied;
    public event Action OnRespawned;

    private readonly NetworkVariable<float> health = new();

    public float GetHealth() { return health.Value; }
    public bool IsDead() { return health.Value <= 0f; }

    public override void OnNetworkSpawn()
    {
        if (IsServer) health.Value = config.maxHealth;
    }

    public void TakeDamage(float damage, Vector2 knockback)
    {
        if (!IsServer || IsDead()) return;

        health.Value -= damage;
        OnDamaged?.Invoke(knockback);

        if (!IsDead()) return;

        OnDied?.Invoke();
        StartCoroutine(RespawnAfterDelay());
    }

    private IEnumerator RespawnAfterDelay()
    {
        yield return new WaitForSeconds(config.respawnDelay);

        health.Value = config.maxHealth;
        OnRespawned?.Invoke();
    }
}
