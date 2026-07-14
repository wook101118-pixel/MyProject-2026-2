using System;
using System.Collections;
using UnityEngine;

namespace _02_Scripts._05_Enemy
{
    public class EnemyHp : MonoBehaviour, IHealthValueProvider, IAreaDamageTarget
    { 
        private float maxHp = 5f;

        private float currentHp;
        private float reservedDamage;
        private bool isDead;
        private int lifeVersion;

        private Enemy enemy;
        private SpriteRenderer spriteRenderer;
        private global::GameAudioService audioService;

        public float CurrentHp => currentHp;
        public float MaxHp => maxHp;
        public float CurrentHealth => currentHp;
        public float MaxHealth => maxHp;
        public bool IsHealthBarVisible => gameObject.activeInHierarchy && isDead == false && currentHp > 0f;
        public float ReservedDamage => reservedDamage;
        public float ExpectedHp => currentHp - reservedDamage;
        public bool IsDead => isDead;
        public bool IsAlive => isDead == false && currentHp > 0f;
        public Transform DamageableTransform => transform;
        public DamageFaction Faction => DamageFaction.Enemy;
        public int LifeVersion => lifeVersion;
        public event Action LifeReset;
        public event Action HealthChanged;

        private void Awake()
        {
            enemy = GetComponent<Enemy>();
            spriteRenderer = GetComponent<SpriteRenderer>();
            currentHp = maxHp;
        }

        public void Setup(float maxHp, global::GameAudioService audioService)
        {
            StopCoroutine(nameof(HitAlphaAnimation));

            this.audioService = audioService;
            this.maxHp = maxHp;
            currentHp = maxHp;
            reservedDamage = 0f;
            isDead = false;
            lifeVersion++;
            LifeReset?.Invoke();
            HealthChanged?.Invoke();

            if (spriteRenderer != null)
            {
                Color color = spriteRenderer.color;
                color.a = 1f;
                spriteRenderer.color = color;
            }
        }

        public bool CanReserveDamage(float damage)
        {
            return isDead == false && damage > 0f && ExpectedHp > 0f;
        }

        public bool TryReserveDamage(float damage)
        {
            if (CanReserveDamage(damage) == false) return false;

            reservedDamage += damage;
            return true;
        }

        public void ReleaseReservedDamage(float damage)
        {
            reservedDamage = Mathf.Max(0f, reservedDamage - damage);
        }

        public void ApplyReservedDamage(float damage)
        {
            ReleaseReservedDamage(damage);
            TakeDamage(damage);
        }

        public void TakeDamage(float damage)
        {
            if (isDead || damage <= 0f) return;

            currentHp = Mathf.Max(0f, currentHp - damage);

            if (currentHp <= 0f)
            {
                Die();
                return;
            }

            HealthChanged?.Invoke();

            audioService?.PlayWorld(global::SoundId.EnemyHit, transform.position);

            if (spriteRenderer != null)
            {
                StopCoroutine(nameof(HitAlphaAnimation));
                StartCoroutine(nameof(HitAlphaAnimation));
            }
        }

        private void Die()
        {
            if (isDead) return;

            isDead = true;
            HealthChanged?.Invoke();
            audioService?.PlayWorld(global::SoundId.EnemyDeath, transform.position);

            if (enemy != null)
            {
                enemy.OnDie(EnemyDestroyType.Kill);
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private IEnumerator HitAlphaAnimation()
        {
            Color color = spriteRenderer.color;
            color.a = 0.7f;
            spriteRenderer.color = color;

            yield return new WaitForSeconds(0.5f);

            color.a = 1f;
            spriteRenderer.color = color;
        }

        public void TakeDamage(float amount, DamageType damageType, GameObject source)
        {
            TakeDamage(amount);
        }

        private void OnDisable()
        {
            HealthChanged?.Invoke();
        }
    }
}
