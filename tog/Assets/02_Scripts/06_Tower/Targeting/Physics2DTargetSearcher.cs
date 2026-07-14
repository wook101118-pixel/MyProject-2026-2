using _02_Scripts._05_Enemy;
using UnityEngine;

public interface ITargetSearcher
{
    Transform FindClosestTarget(Vector3 center, float range, LayerMask layerMask, ITargetValidator validator);
}

public sealed class Physics2DTargetSearcher : ITargetSearcher
{
    private readonly Collider2D[] results;
    private ContactFilter2D contactFilter;

    public Physics2DTargetSearcher(int maxResults)
    {
        results = new Collider2D[Mathf.Max(1, maxResults)];
    }

    public Transform FindClosestTarget(Vector3 center, float range, LayerMask layerMask, ITargetValidator validator)
    {
        UpdateContactFilter(layerMask);

        int hitCount = Physics2D.OverlapCircle(
            center,
            range,
            contactFilter,
            results
        );

        Transform closestTarget = null;
        float closestDistanceSqr = Mathf.Infinity;

        for (int i = 0; i < hitCount; i++)
        {
            Collider2D hit = results[i];
            if (hit == null) continue;

            EnemyHp enemyHp = hit.GetComponentInParent<EnemyHp>();
            Transform candidate = enemyHp != null ? enemyHp.transform : hit.transform;

            if (validator.IsAliveAndActive(candidate) == false) continue;

            Vector2 offset = candidate.position - center;
            float distanceSqr = offset.sqrMagnitude;

            if (distanceSqr < closestDistanceSqr)
            {
                closestDistanceSqr = distanceSqr;
                closestTarget = candidate;
            }
        }

        return closestTarget;
    }

    private void UpdateContactFilter(LayerMask layerMask)
    {
        contactFilter.SetLayerMask(layerMask);
        contactFilter.useLayerMask = true;
        contactFilter.useTriggers = Physics2D.queriesHitTriggers;
    }
}
