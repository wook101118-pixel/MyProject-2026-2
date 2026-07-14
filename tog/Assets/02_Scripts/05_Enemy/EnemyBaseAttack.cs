using System;
using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
public class EnemyBaseAttack : MonoBehaviour
{
    private Enemy owner;
    private EnemySpawner enemySpawner;
    private EnemyAnimation enemyAnimation;
    private Action completeCallback;
    private Func<bool> soldierAttackCondition;
    private IDamageable soldierTarget;
    private GameObject soldierDamageSource;
    private Coroutine soldierAttackCoroutine;
    private int damageToPlayer;
    private int damageToSoldier;
    private float soldierAttackInterval = 1f;
    private bool isRunning;
    private bool damageApplied;

    public void Initialize(Enemy enemy, EnemySpawner spawner, EnemyAnimation animation)
    {
        owner = enemy;
        enemySpawner = spawner;
        enemyAnimation = animation;
    }

    public bool Begin(int damage, Action onComplete)
    {
        if (enemyAnimation == null)
        {
            return false;
        }

        Cancel();

        damageToPlayer = damage;
        completeCallback = onComplete;
        isRunning = true;
        damageApplied = false;

        enemyAnimation.PlayAttack(enemyAnimation.GetAttackDuration(), ApplyDamage, Complete);
        return true;
    }

    public bool BeginAgainstSoldier(
        IDamageable target,
        int damage,
        float attackInterval,
        Func<bool> canContinue)
    {
        if (enemyAnimation == null || target == null)
        {
            return false;
        }

        Cancel();

        soldierTarget = target;
        soldierDamageSource = owner != null ? owner.gameObject : gameObject;
        damageToSoldier = Mathf.Max(0, damage);
        soldierAttackInterval = Mathf.Max(0.1f, attackInterval);
        soldierAttackCondition = canContinue;
        isRunning = true;
        soldierAttackCoroutine = StartCoroutine(SoldierAttackLoop());
        return true;
    }

    public void Cancel()
    {
        if (soldierAttackCoroutine != null)
        {
            StopCoroutine(soldierAttackCoroutine);
            soldierAttackCoroutine = null;
        }

        isRunning = false;
        completeCallback = null;
        soldierAttackCondition = null;
        soldierTarget = null;
        soldierDamageSource = null;
        damageApplied = false;
        enemyAnimation?.CancelAttack();
    }

    private void ApplyDamage()
    {
        if (isRunning == false || damageApplied)
        {
            return;
        }

        damageApplied = true;
        enemySpawner?.ApplyBaseAttackDamage(owner, damageToPlayer);
    }

    private void Complete()
    {
        if (isRunning == false)
        {
            return;
        }

        isRunning = false;
        Action callback = completeCallback;
        completeCallback = null;
        callback?.Invoke();
    }

    private IEnumerator SoldierAttackLoop()
    {
        while (CanContinueSoldierAttack())
        {
            bool hitApplied = false;
            bool animationComplete = false;
            float elapsedSinceAttackStart = 0f;

            enemyAnimation.PlayAttack(
                enemyAnimation.GetAttackDuration(),
                () =>
                {
                    if (hitApplied || CanContinueSoldierAttack() == false)
                    {
                        return;
                    }

                    hitApplied = true;
                    if (damageToSoldier > 0)
                    {
                        soldierTarget.TakeDamage(damageToSoldier, DamageType.Physical, soldierDamageSource);
                    }
                },
                () => animationComplete = true
            );

            while (animationComplete == false)
            {
                if (CanContinueSoldierAttack() == false)
                {
                    Cancel();
                    yield break;
                }

                elapsedSinceAttackStart += Time.deltaTime;
                yield return null;
            }

            while (elapsedSinceAttackStart < soldierAttackInterval)
            {
                if (CanContinueSoldierAttack() == false)
                {
                    Cancel();
                    yield break;
                }

                elapsedSinceAttackStart += Time.deltaTime;
                yield return null;
            }
        }

        Cancel();
    }

    private bool CanContinueSoldierAttack()
    {
        return isRunning &&
               soldierTarget != null &&
               soldierTarget.IsAlive &&
               (soldierAttackCondition == null || soldierAttackCondition());
    }
}
