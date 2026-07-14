using System.Collections.Generic;
using _02_Scripts._05_Enemy;
using UnityEngine;

public readonly struct TowerTargetSelection
{
    public TowerTargetSelection(Enemy enemy, Transform target, EnemyHp enemyHp)
    {
        Enemy = enemy;
        Target = target;
        EnemyHp = enemyHp;
    }

    public Enemy Enemy { get; }
    public Transform Target { get; }
    public EnemyHp EnemyHp { get; }
    public bool HasTarget => Target != null && EnemyHp != null;
}

public sealed class EnemyListTargetSearcher
{
    public TowerTargetSelection FindClosestTarget(
        IReadOnlyList<Enemy> enemies,
        Vector3 center,
        float range,
        int damage,
        TowerTargetPolicy targetPolicy)
    {
        if (enemies == null)
        {
            return default;
        }

        Transform closestTarget = null;
        Enemy closestEnemy = null;
        EnemyHp closestHp = null;
        float closestDistanceSqr = Mathf.Infinity;
        float rangeSqr = range * range;

        for (int i = 0; i < enemies.Count; i++)
        {
            Enemy enemy = enemies[i];
            if (enemy == null || enemy.gameObject.activeInHierarchy == false)
            {
                continue;
            }

            if (enemy.CanBeTargeted == false)
            {
                continue;
            }

            if (targetPolicy.Allows(enemy) == false)
            {
                continue;
            }

            EnemyHp enemyHp = enemy.Health;
            if (enemyHp == null || enemyHp.CanReserveDamage(damage) == false)
            {
                continue;
            }

            Vector3 offset = enemy.transform.position - center;
            float distanceSqr = offset.sqrMagnitude;

            if (distanceSqr <= rangeSqr && distanceSqr < closestDistanceSqr)
            {
                closestDistanceSqr = distanceSqr;
                closestEnemy = enemy;
                closestTarget = enemy.transform;
                closestHp = enemyHp;
            }
        }

        return new TowerTargetSelection(closestEnemy, closestTarget, closestHp);
    }
}

public sealed class DamageReservationHandler
{
    public bool IsAttackable(
        Transform target,
        Enemy enemy,
        EnemyHp enemyHp,
        Vector3 center,
        float range,
        int damage,
        TowerTargetPolicy targetPolicy)
    {
        if (target == null ||
            target.gameObject.activeInHierarchy == false ||
            targetPolicy.Allows(enemy) == false ||
            enemyHp == null ||
            enemyHp.CanReserveDamage(damage) == false)
        {
            return false;
        }

        Vector3 offset = target.position - center;
        return offset.sqrMagnitude <= range * range;
    }

    public bool TryReserve(EnemyHp enemyHp, int damage)
    {
        return enemyHp != null && enemyHp.TryReserveDamage(damage);
    }

    public void Release(EnemyHp enemyHp, int damage)
    {
        if (enemyHp == null)
        {
            return;
        }

        enemyHp.ReleaseReservedDamage(damage);
    }
}

public sealed class ProjectileLauncher
{
    private GameObject projectilePrefab;
    private Transform spawnPoint;
    private Transform fallbackTransform;

    public void Initialize(GameObject prefab, Transform projectileSpawnPoint, Transform fallback)
    {
        projectilePrefab = prefab;
        spawnPoint = projectileSpawnPoint;
        fallbackTransform = fallback;
    }

    public Vector3 GetSpawnPosition()
    {
        if (spawnPoint != null)
        {
            return spawnPoint.position;
        }

        return fallbackTransform != null ? fallbackTransform.position : Vector3.zero;
    }

    public bool TryLaunch(ProjectileLaunchContext context)
    {
        if (projectilePrefab == null || context.Target == null || context.TargetHp == null)
        {
            return false;
        }

        GameObject clone = Object.Instantiate(projectilePrefab, GetSpawnPosition(), Quaternion.identity);
        ITowerProjectile projectile = ResolveProjectile(clone);

        if (projectile == null || projectile.Initialize(context) == false)
        {
            Object.Destroy(clone);
            return false;
        }

        return true;
    }

    private static ITowerProjectile ResolveProjectile(GameObject projectileObject)
    {
        MonoBehaviour[] behaviours = projectileObject.GetComponents<MonoBehaviour>();
        for (int i = 0; i < behaviours.Length; i++)
        {
            if (behaviours[i] is ITowerProjectile projectile)
            {
                return projectile;
            }
        }

        return null;
    }
}

public sealed class TowerAimController
{
    private BowOrbitAim bowOrbitAim;
    private TowerCharacterAim characterAim;

    public void Initialize(BowOrbitAim bowAim, TowerCharacterAim multiCharacterAim)
    {
        bowOrbitAim = bowAim;
        characterAim = multiCharacterAim;
    }

    public void SetTarget(Transform target)
    {
        if (target == null)
        {
            bowOrbitAim?.ClearTarget();
            characterAim?.ClearTarget();
            return;
        }

        bowOrbitAim?.SetTarget(target);
        characterAim?.SetTarget(target);
    }
}

public sealed class TowerAttackAudioResponder
{
    private TowerWeapon boundWeapon;
    private GameAudioService audioService;
    private SoundId attackSoundId = SoundId.TowerAttackArrow;

    public void Initialize(GameAudioService audio, SoundId soundId)
    {
        audioService = audio;
        attackSoundId = soundId;
    }

    public void SetAttackSound(SoundId soundId)
    {
        attackSoundId = soundId;
    }

    public void Bind(TowerWeapon weapon)
    {
        if (boundWeapon == weapon)
        {
            return;
        }

        Unbind();
        boundWeapon = weapon;

        if (boundWeapon != null)
        {
            boundWeapon.AttackSucceeded += OnAttackSucceeded;
        }
    }

    public void Unbind()
    {
        if (boundWeapon != null)
        {
            boundWeapon.AttackSucceeded -= OnAttackSucceeded;
        }

        boundWeapon = null;
    }

    private void OnAttackSucceeded(Vector3 spawnPosition)
    {
        audioService?.PlayWorld(attackSoundId, spawnPosition);
    }
}
