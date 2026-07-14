using System.Collections.Generic;
using _02_Scripts._05_Enemy;
using UnityEngine;

public readonly struct WizardAreaDamageResult
{
    public WizardAreaDamageResult(int damagedCount, bool primaryReservationConsumed)
    {
        DamagedCount = damagedCount;
        PrimaryReservationConsumed = primaryReservationConsumed;
    }

    public int DamagedCount { get; }
    public bool PrimaryReservationConsumed { get; }
}

public sealed class WizardAreaDamageResolver
{
    private readonly List<Candidate> candidates = new List<Candidate>();
    private readonly HashSet<Enemy> uniqueEnemies = new HashSet<Enemy>();

    public WizardAreaDamageResult ResolveAndApply(
        IReadOnlyList<Enemy> enemies,
        Enemy primaryEnemy,
        EnemyHp primaryHp,
        int primaryLifeVersion,
        Vector3 center,
        int damage,
        TowerAttackProfile attackProfile,
        bool primaryReservationActive)
    {
        candidates.Clear();
        uniqueEnemies.Clear();

        TowerImpactProfile impact = attackProfile.Impact;
        float radius = impact.Radius;
        float radiusSqr = radius * radius;

        TryAddCandidate(
            primaryEnemy,
            primaryHp,
            primaryLifeVersion,
            center,
            radiusSqr,
            true,
            attackProfile.TargetPolicy);

        if (enemies != null)
        {
            for (int i = 0; i < enemies.Count; i++)
            {
                Enemy enemy = enemies[i];
                if (enemy == primaryEnemy)
                {
                    continue;
                }

                TryAddCandidate(enemy, null, 0, center, radiusSqr, false, attackProfile.TargetPolicy);
            }
        }

        candidates.Sort(CompareCandidates);

        int damageCount = 0;
        bool primaryReservationConsumed = false;
        int targetCount = Mathf.Min(impact.MaxTargets, candidates.Count);

        for (int i = 0; i < targetCount; i++)
        {
            Candidate candidate = candidates[i];
            EnemyHp hp = candidate.Health;
            if (hp == null || hp.IsDead)
            {
                continue;
            }

            if (candidate.IsPrimary && primaryReservationActive)
            {
                hp.ApplyReservedDamage(damage);
                primaryReservationConsumed = true;
            }
            else
            {
                hp.TakeDamage(damage);
            }

            damageCount++;
            ApplySlowIfNeeded(candidate.Enemy, impact);
        }

        return new WizardAreaDamageResult(damageCount, primaryReservationConsumed);
    }

    private void TryAddCandidate(
        Enemy enemy,
        EnemyHp expectedHp,
        int expectedLifeVersion,
        Vector3 center,
        float radiusSqr,
        bool isPrimary,
        TowerTargetPolicy targetPolicy)
    {
        if (enemy == null ||
            enemy.gameObject.activeInHierarchy == false ||
            enemy.CanBeTargeted == false ||
            targetPolicy.Allows(enemy) == false ||
            uniqueEnemies.Add(enemy) == false)
        {
            return;
        }

        EnemyHp hp = enemy.Health;
        if (hp == null || hp.IsDead)
        {
            return;
        }

        if (isPrimary)
        {
            if (hp != expectedHp || hp.LifeVersion != expectedLifeVersion)
            {
                return;
            }
        }
        else if (hp.CanReserveDamage(1f) == false)
        {
            return;
        }

        float distanceSqr = (enemy.transform.position - center).sqrMagnitude;
        if (distanceSqr > radiusSqr)
        {
            return;
        }

        candidates.Add(new Candidate(enemy, hp, distanceSqr, isPrimary));
    }

    private static int CompareCandidates(Candidate left, Candidate right)
    {
        if (left.IsPrimary != right.IsPrimary)
        {
            return left.IsPrimary ? -1 : 1;
        }

        return left.DistanceSqr.CompareTo(right.DistanceSqr);
    }

    private static void ApplySlowIfNeeded(Enemy enemy, TowerImpactProfile impact)
    {
        if (enemy == null || impact.AppliesSlow == false)
        {
            return;
        }

        EnemyTimedSlowController controller = enemy.GetComponent<EnemyTimedSlowController>();
        if (controller == null)
        {
            Debug.LogWarning($"{enemy.name} needs {nameof(EnemyTimedSlowController)} for Wizard slow effects.", enemy);
            return;
        }

        controller.ApplySlow(impact.SlowMultiplier, impact.SlowDuration);
    }

    private readonly struct Candidate
    {
        public Candidate(Enemy enemy, EnemyHp health, float distanceSqr, bool isPrimary)
        {
            Enemy = enemy;
            Health = health;
            DistanceSqr = distanceSqr;
            IsPrimary = isPrimary;
        }

        public Enemy Enemy { get; }
        public EnemyHp Health { get; }
        public float DistanceSqr { get; }
        public bool IsPrimary { get; }
    }
}
