using UnityEngine;

public class DamageableTarget : MonoBehaviour
{
    [SerializeField] private int maxHealth = 100;

    private int currentHealth;

    public int CurrentHealth => currentHealth;
    public int MaxHealth => maxHealth;
    public float HealthFraction => maxHealth > 0
        ? Mathf.Clamp01((float)currentHealth / maxHealth)
        : 0f;

    private void Awake()
    {
        currentHealth = maxHealth;
    }

    public void TakeDamage(int damage)
    {
        if (currentHealth <= 0 || damage <= 0)
            return;

        currentHealth = Mathf.Max(0, currentHealth - damage);

        Debug.Log(
            $"{name} отримав {damage} шкоди. " +
            $"Залишилося HP: {currentHealth}"
        );

        if (currentHealth <= 0)
            Destroy(gameObject);
    }
}
