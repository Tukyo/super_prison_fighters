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
    private bool isRespawning; // By himself, a moment after he dies

    public float GetHealth() { return health.Value; }
    public bool CanDie() { return canDie; }
    public void SetCanDie(bool newCanDie) { canDie = newCanDie; }
    public void Refill() { health.Value = MaxHealth; }
    public bool IsDead() { return health.Value <= 0f; }
    public bool IsRespawning() { return isRespawning; }
    public void SetRespawning(bool newIsRespawning) { isRespawning = newIsRespawning; }

    public override void OnNetworkSpawn()
    {
        if (!IsServer) return;

        bool isWaiting = RoundManager.HasToWait(this);
        health.Value = isWaiting ? 0f : MaxHealth;
        isRespawning = !isWaiting;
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
        if (isRespawning) StartCoroutine(RespawnAfterDelay());
    }

    private IEnumerator RespawnAfterDelay()
    {
        yield return new WaitForSeconds(config.respawnDelay);
        Revive();
    }

    // Server only. He's gone without dying, and doesn't come back by himself
    public void SitOut()
    {
        StopAllCoroutines();
        isRespawning = false;
        health.Value = 0f;
    }

    // Server only. Good as new, whether he was dead or not
    public void Revive()
    {
        StopAllCoroutines();
        Refill();
        OnRespawned?.Invoke();
    }
}
