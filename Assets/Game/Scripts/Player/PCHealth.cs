using UnityEngine;

public class PCHealth : MonoBehaviour
{
    [SerializeField] private float maxHealth = 100f;
    private float currentHealth;
    private float damageReduction;
    private int shieldHitsRemaining;
    private bool drownPlateReady;
    public float CurrentHealth => currentHealth;
    public float MaxHealth => maxHealth;

    private void Awake()
    {
        currentHealth = Mathf.Max(1f, maxHealth);
        EnsureProjectileHitbox();
    }

    private void EnsureProjectileHitbox()
    {
        CharacterController controller = GetComponent<CharacterController>();
        if (controller == null || transform.Find("ProjectileHitbox") != null) return;

        var hitboxObject = new GameObject("ProjectileHitbox");
        hitboxObject.transform.SetParent(transform, false);
        hitboxObject.transform.localPosition = controller.center;
        var hitbox = hitboxObject.AddComponent<CapsuleCollider>();
        hitbox.direction = 1;
        hitbox.center = Vector3.zero;
        hitbox.height = Mathf.Max(controller.height, controller.radius * 2f);
        hitbox.radius = Mathf.Max(0.1f, controller.radius * 0.9f);
        hitbox.isTrigger = true;
    }

    public void TakeDamage(float amount)
    {
        if (amount <= 0f || currentHealth <= 0f) return;
        if (shieldHitsRemaining > 0) { shieldHitsRemaining--; Debug.Log("Emergency shield blocked a projectile.", this); return; }
        float finalDamage = Mathf.Max(1f, amount - damageReduction);
        currentHealth = Mathf.Max(0f, currentHealth - finalDamage);
        Debug.Log($"PCPlayer took {finalDamage:0.#} damage. HP: {currentHealth:0.#}/{maxHealth:0.#}", this);
        if (currentHealth <= 0f) Debug.Log("PCPlayer defeated. Round result can be handled here.", this);
    }

    public bool TryTakeProjectileDamage(float amount)
    {
        if (shieldHitsRemaining <= 0) { TakeDamage(amount); return false; }
        shieldHitsRemaining--;
        Debug.Log("Emergency shield blocked a projectile; VR takes the miss penalty.", this);
        return true;
    }

    public void RestoreFullHealth() { currentHealth = Mathf.Max(1f, maxHealth); drownPlateReady = false; }
    public void DefeatByLeavingArena() => currentHealth = 0f;
    public void IncreaseMaxHealth(float amount) { maxHealth += amount; currentHealth += amount; }
    public void AddDamageReduction(float amount) => damageReduction += amount;
    public void GrantEmergencyShield(int blockedHits) => shieldHitsRemaining = blockedHits;
    public bool ConsumeDrownPlate() { if (!drownPlateReady) return false; drownPlateReady = false; return true; }
    public void EnableDrownPlate() => drownPlateReady = true;
    public void SetReplicatedHealth(float value) => currentHealth = Mathf.Clamp(value, 0f, maxHealth);
    public void SetReplicatedMaxHealth(float value) { maxHealth = Mathf.Max(1f, value); currentHealth = Mathf.Min(currentHealth, maxHealth); }
}
