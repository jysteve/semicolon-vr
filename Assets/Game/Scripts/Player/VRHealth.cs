using UnityEngine;

public sealed class VRHealth : MonoBehaviour
{
    [SerializeField, Min(1f)] private float maxHealth = 100f;
    private float currentHealth;
    public float CurrentHealth => currentHealth;
    public float MaxHealth => maxHealth;

    private void Awake() => currentHealth = Mathf.Max(1f, maxHealth);

    public void TakeDamage(float amount)
    {
        if (amount <= 0f || currentHealth <= 0f) return;
        currentHealth = Mathf.Max(0f, currentHealth - amount);
        Debug.Log($"VRPlayer took {amount:0.#} damage. HP: {currentHealth:0.#}/{maxHealth:0.#}", this);
        if (currentHealth <= 0f) Debug.Log("VRPlayer defeated. Round result can be handled here.", this);
    }

    public void RestoreFullHealth() => currentHealth = Mathf.Max(1f, maxHealth);
    public void DefeatByLeavingArena() => currentHealth = 0f;
    public void DefeatByTimeout() => currentHealth = 0f;
    public void SetReplicatedHealth(float value) => currentHealth = Mathf.Clamp(value, 0f, maxHealth);
}
