using System.Collections;
using _02_Scripts._05_Enemy;
using UnityEngine;

[DisallowMultipleComponent]
public class EnemyRangedBaseAttack : MonoBehaviour
{
    private static readonly WizardProjectilePool ProjectilePool = new WizardProjectilePool();

    private Enemy owner;
    private EnemyAnimation enemyAnimation;
    private Coroutine attackCoroutine;
    private EnemyData enemyData;
    private IEnemyBlocker blocker;
    private IDamageable soldierTarget;
    private int targetLifeVersion;
    private int ownerLifeVersion;
    private bool hasTargetLifeVersion;
    private bool fireRequested;

    public void Initialize(Enemy enemy, EnemyAnimation animation)
    {
        owner = enemy;
        enemyAnimation = animation;
    }

    public bool BeginAgainstSoldier(EnemyData data, IEnemyBlocker attackBlocker, IDamageable target)
    {
        if (data == null ||
            data.UsesRangedSoldierAttack == false ||
            data.RangedProjectilePrefab == null ||
            enemyAnimation == null ||
            owner == null ||
            attackBlocker == null ||
            target == null ||
            target.DamageableTransform == null)
        {
            return false;
        }

        Cancel();

        enemyData = data;
        blocker = attackBlocker;
        soldierTarget = target;
        hasTargetLifeVersion = target is ILifeVersionedDamageable;
        targetLifeVersion = hasTargetLifeVersion
            ? ((ILifeVersionedDamageable)target).LifeVersion
            : 0;
        ownerLifeVersion = owner.Health != null ? owner.Health.LifeVersion : 0;
        attackCoroutine = StartCoroutine(AttackLoop());
        return true;
    }

    public void Cancel()
    {
        if (attackCoroutine != null)
        {
            StopCoroutine(attackCoroutine);
            attackCoroutine = null;
        }

        fireRequested = false;
        enemyData = null;
        blocker = null;
        soldierTarget = null;
        targetLifeVersion = 0;
        ownerLifeVersion = 0;
        hasTargetLifeVersion = false;
        enemyAnimation?.CancelAttack();
    }

    private IEnumerator AttackLoop()
    {
        while (CanContinueRangedSoldierAttack())
        {
            fireRequested = false;
            bool animationComplete = false;
            float elapsedSinceAttackStart = 0f;

            enemyAnimation.PlayAttack(
                enemyAnimation.GetAttackDuration(),
                FireProjectileOnce,
                () => animationComplete = true
            );

            while (animationComplete == false)
            {
                if (CanContinueRangedSoldierAttack() == false)
                {
                    Cancel();
                    yield break;
                }

                elapsedSinceAttackStart += Time.deltaTime;
                yield return null;
            }

            float attackInterval = Mathf.Max(0.01f, enemyData.RangedAttackRate);
            while (elapsedSinceAttackStart < attackInterval)
            {
                if (CanContinueRangedSoldierAttack() == false)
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

    private void FireProjectileOnce()
    {
        if (fireRequested || CanContinueRangedSoldierAttack() == false)
        {
            return;
        }

        fireRequested = true;

        WizardProjectile projectile = ProjectilePool.Get(enemyData.RangedProjectilePrefab, transform.position);
        if (projectile == null)
        {
            return;
        }

        projectile.Launch(
            soldierTarget,
            blocker,
            targetLifeVersion,
            hasTargetLifeVersion,
            ownerLifeVersion,
            enemyData.RangedProjectileSpeed,
            enemyData.SoldierAttackDamage,
            enemyData.RangedProjectileLifetime,
            owner,
            ProjectilePool,
            enemyData.RangedImpactEffectPrefab,
            enemyData.RangedImpactEffectSize,
            enemyData.RangedExplosionRadius,
            enemyData.RangedExplosionMaxTargets,
            enemyData.RangedExplosionTargetLayers,
            enemyData.RangedExplosionTargetFaction
        );
    }

    private bool CanContinueRangedSoldierAttack()
    {
        if (owner == null ||
            owner.Health == null ||
            owner.Health.LifeVersion != ownerLifeVersion ||
            owner.IsCurrentBarracksAttackTarget(blocker, soldierTarget) == false)
        {
            return false;
        }

        return hasTargetLifeVersion == false ||
               soldierTarget is ILifeVersionedDamageable versionedTarget &&
               versionedTarget.LifeVersion == targetLifeVersion;
    }

    private void OnDisable()
    {
        Cancel();
    }
}
