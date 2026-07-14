using _02_Scripts._05_Enemy;
using UnityEngine;

public interface ITargetValidator
{
    Transform CachedTarget { get; }

    void CacheTarget(Transform target);
    bool IsAliveAndActive(Transform candidate);
    bool IsValid(Transform candidate, Vector3 center, float range, bool checkRange);
}

public sealed class EnemyTargetValidator : ITargetValidator
{
    public Transform CachedTarget { get; private set; }

    private EnemyHp cachedTargetHp;

    public void CacheTarget(Transform target)
    {
        CachedTarget = target;
        cachedTargetHp = GetEnemyHp(target);
    }

    public bool IsValid(Transform candidate, Vector3 center, float range, bool checkRange)
    {
        if (IsAliveAndActive(candidate) == false)
        {
            return false;
        }

        if (checkRange == false)
        {
            return true;
        }

        Vector2 offset = candidate.position - center;
        return offset.sqrMagnitude <= range * range;
    }

    public bool IsAliveAndActive(Transform candidate)
    {
        EnemyHp enemyHp = candidate == CachedTarget ? cachedTargetHp : GetEnemyHp(candidate);
        return IsAliveAndActive(candidate, enemyHp);
    }

    private bool IsAliveAndActive(Transform candidate, EnemyHp enemyHp)
    {
        if (candidate == null || candidate.gameObject.activeInHierarchy == false)
        {
            return false;
        }

        return enemyHp == null || enemyHp.IsDead == false;
    }

    private EnemyHp GetEnemyHp(Transform candidate)
    {
        if (candidate == null)
        {
            return null;
        }

        EnemyHp enemyHp = candidate.GetComponent<EnemyHp>();
        return enemyHp != null ? enemyHp : candidate.GetComponentInParent<EnemyHp>();
    }
}
