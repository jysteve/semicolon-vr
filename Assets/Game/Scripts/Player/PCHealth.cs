using UnityEngine;

public class PCHealth : MonoBehaviour
{
    [SerializeField] private float maxHealth = 100f;
    private float currentHealth;
    private CapsuleCollider hitbox;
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
        if (controller == null) return;
        var existing = transform.Find("ProjectileHitbox");
        if (existing != null) { hitbox = existing.GetComponent<CapsuleCollider>(); return; }

        var hitboxObject = new GameObject("ProjectileHitbox");
        hitboxObject.transform.SetParent(transform, false);
        hitboxObject.transform.localPosition = controller.center;
        hitbox = hitboxObject.AddComponent<CapsuleCollider>();
        hitbox.direction = 1;
        hitbox.center = Vector3.zero;
        hitbox.height = Mathf.Max(controller.height, controller.radius * 2f);
        hitbox.radius = Mathf.Max(0.1f, controller.radius * 0.9f);
        hitbox.isTrigger = true;
    }

    private void LateUpdate()
    {
        if (!hitbox || !TryGetComponent<CharacterController>(out var controller)) return;
        hitbox.transform.localPosition = controller.center;
        hitbox.height = controller.height;
        hitbox.radius = controller.radius * .9f;
    }

    public void SetRemoteHealth(float health) => currentHealth = Mathf.Clamp(health, 0f, MaxHealth);

    public void TakeDamage(float amount)
    {
        if (amount <= 0f || currentHealth <= 0f) return;
        currentHealth = Mathf.Max(0f, currentHealth - amount);
        Debug.Log($"PCPlayer took {amount:0.#} damage. HP: {currentHealth:0.#}/{maxHealth:0.#}", this);
        if (currentHealth <= 0f) Debug.Log("PCPlayer defeated. Round result can be handled here.", this);
    }
}
