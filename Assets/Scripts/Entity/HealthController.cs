using System;
using System.Collections;
using Unity.Netcode;
using UnityEngine;

public class HealthController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private HealthConfig config;

    public event Action<Vector2> OnDamaged; // Knockback
    public event Action OnDied;
    public event Action OnRespawned;

    private float health;
    private bool isDead;

    public float GetHealth() { return health; }
    public bool IsDead() { return isDead; }

    void Start()
    {
        health = config.maxHealth;
        isDead = false;
    }

    public void TakeDamage(float damage, Vector2 knockback)
    {
        if (!NetworkManager.Singleton.IsServer) return; // Only the server decides damage
        if (isDead) return;

        health -= damage;
        OnDamaged?.Invoke(knockback);

        if (health > 0f) return;

        isDead = true;
        OnDied?.Invoke();
        StartCoroutine(RespawnAfterDelay());
    }

    private IEnumerator RespawnAfterDelay()
    {
        yield return new WaitForSeconds(config.respawnDelay);

        health = config.maxHealth;
        isDead = false;
        OnRespawned?.Invoke();
    }
}
