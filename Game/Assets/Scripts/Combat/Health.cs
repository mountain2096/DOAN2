using System;
using UnityEngine;

public sealed class Health : MonoBehaviour
{
    // PROVISIONAL test value; the GDD leaves health values TBD.
    [SerializeField] private float maxHealth = 100f;

    private float currentHealth;

    public float MaxHealth
    {
        get => maxHealth;
        set
        {
            maxHealth = Mathf.Max(0.01f, value);
            currentHealth = Mathf.Min(currentHealth, maxHealth);
        }
    }

    public float CurrentHealth => currentHealth;
    public bool IsDead { get; private set; }

    public event Action<DamageInfo, float> OnDamaged;
    public event Action<DamageInfo> OnDied;
    public event Action<float, float> OnHealthChanged;

    private void Awake()
    {
        maxHealth = Mathf.Max(0.01f, maxHealth);
        currentHealth = maxHealth;
        IsDead = false;
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    public void TakeDamage(DamageInfo info)
    {
        if (IsDead || info.amount <= 0f)
        {
            return;
        }

        currentHealth = Mathf.Max(0f, currentHealth - info.amount);
        OnDamaged?.Invoke(info, currentHealth);
        OnHealthChanged?.Invoke(currentHealth, maxHealth);

        if (currentHealth <= 0f)
        {
            IsDead = true;
            OnDied?.Invoke(info);
        }
    }

    public void AddMaxHealth(float amount)
    {
        if (IsDead || amount <= 0f)
        {
            return;
        }

        maxHealth += amount;
        currentHealth = Mathf.Min(currentHealth + amount, maxHealth);
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    public void SetMaxHealth(float newMaxHealth, bool healToFull = false)
    {
        if (IsDead)
        {
            return;
        }

        maxHealth = Mathf.Max(0.01f, newMaxHealth);
        currentHealth = healToFull ? maxHealth : Mathf.Min(currentHealth, maxHealth);
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }
}
