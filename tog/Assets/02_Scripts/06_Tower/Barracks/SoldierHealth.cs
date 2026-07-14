using System;
using _02_Scripts._05_Enemy;
using UnityEngine;

[DisallowMultipleComponent]
public class SoldierHealth : MonoBehaviour, ILifeVersionedDamageable, IAreaDamageTarget, IHealthValueProvider
{
    private SoldierUnit owner;
    private SoldierData data;
    private float maxHealth;
    private float currentHealth;
    private float armor;
    private float regenerationDelayRemaining;
    private bool isDead;
    private int lifeVersion;

    public bool IsAlive => isDead == false && currentHealth > 0f;
    public Transform DamageableTransform => transform;
    public DamageFaction Faction => DamageFaction.Player;
    public int LifeVersion => lifeVersion;
    public float CurrentHealth => currentHealth;
    public float MaxHealth => maxHealth;
    public bool IsHealthBarVisible => gameObject.activeInHierarchy && IsAlive;
    public event Action HealthChanged;

    public void Initialize(SoldierUnit soldierOwner, SoldierData soldierData)
    {
        owner = soldierOwner;
        unchecked
        {
            lifeVersion++;
        }
        ApplyData(soldierData, true);
    }

    public void ApplyData(SoldierData soldierData, bool restoreFullHealth)
    {
        data = soldierData;
        maxHealth = data != null ? data.MaxHealth : 1f;
        armor = data != null ? data.Armor : 0f;
        isDead = false;

        if (restoreFullHealth)
        {
            currentHealth = maxHealth;
            regenerationDelayRemaining = 0f;
        }
        else
        {
            currentHealth = Mathf.Clamp(currentHealth, 0f, maxHealth);
            regenerationDelayRemaining = Mathf.Min(
                regenerationDelayRemaining,
                data != null ? data.RegenerationDelayAfterDamage : 0f);
        }

        HealthChanged?.Invoke();
    }

    public void TickRegeneration(SoldierState state, float deltaTime)
    {
        if (data == null ||
            IsAlive == false ||
            gameObject.activeInHierarchy == false ||
            currentHealth >= maxHealth)
        {
            return;
        }

        if (regenerationDelayRemaining > 0f)
        {
            regenerationDelayRemaining = Mathf.Max(0f, regenerationDelayRemaining - deltaTime);
            if (regenerationDelayRemaining > 0f)
            {
                return;
            }
        }

        float healAmount = 0f;
        if (state == SoldierState.Idle || state == SoldierState.MovingToRally)
        {
            healAmount = data.IdleRegenerationPerSecond * deltaTime;
        }
        else if (state == SoldierState.Chasing || state == SoldierState.Fighting)
        {
            healAmount = maxHealth * data.CombatRegenerationPercentPerSecond * deltaTime;
        }

        Heal(healAmount);
    }

    public void TakeDamage(float amount, DamageType damageType, GameObject source)
    {
        if (IsAlive == false || amount <= 0f)
        {
            return;
        }

        float finalDamage = amount;
        if (damageType == DamageType.Physical)
        {
            finalDamage *= 1f - armor;
        }

        if (finalDamage <= 0f)
        {
            return;
        }

        regenerationDelayRemaining = data != null ? data.RegenerationDelayAfterDamage : 0f;
        currentHealth = Mathf.Max(0f, currentHealth - finalDamage);
        if (currentHealth <= 0f)
        {
            Die();
            return;
        }

        HealthChanged?.Invoke();
    }

    public void Heal(float amount)
    {
        if (IsAlive == false || amount <= 0f || currentHealth >= maxHealth)
        {
            return;
        }

        currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
        HealthChanged?.Invoke();
    }

    public void RestoreFullHealth()
    {
        if (isDead)
        {
            return;
        }

        currentHealth = maxHealth;
        regenerationDelayRemaining = 0f;
        HealthChanged?.Invoke();
    }

    public void MarkReturnedToPool()
    {
        unchecked
        {
            lifeVersion++;
        }
        owner = null;
        data = null;
        currentHealth = 0f;
        regenerationDelayRemaining = 0f;
        isDead = false;
        HealthChanged?.Invoke();
    }

    private void Die()
    {
        if (isDead)
        {
            return;
        }

        isDead = true;
        currentHealth = 0f;
        HealthChanged?.Invoke();
        owner?.HandleSoldierDeath();
    }

    private void OnDisable()
    {
        HealthChanged?.Invoke();
    }
}
