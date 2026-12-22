using UnityEngine;

public class PCHealth : MonoBehaviour
{
    [SerializeField] private float maxHealth = 100f;
    private float currentHealth;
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
        currentHealth = Mathf.Max(0f, currentHealth - amount);
        Debug.Log($"PCPlayer took {amount:0.#} damage. HP: {currentHealth:0.#}/{maxHealth:0.#}", this);
        if (currentHealth <= 0f) Debug.Log("PCPlayer defeated. Round result can be handled here.", this);
    }
}
