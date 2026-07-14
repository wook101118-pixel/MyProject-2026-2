using System.Collections.Generic;
using UnityEngine;

public readonly struct AreaDamageRequest
{
    public AreaDamageRequest(
        Vector2 center,
        float radius,
        float damage,
        int maxTargets,
        LayerMask targetLayers,
        DamageFaction targetFaction,
        DamageType damageType,
        GameObject source,
        IDamageable excludedTarget = null)
    {
        Center = center;
        Radius = Mathf.Max(0f, radius);
        Damage = Mathf.Max(0f, damage);
        MaxTargets = maxTargets;
        TargetLayers = targetLayers;
        TargetFaction = targetFaction;
        DamageType = damageType;
        Source = source;
        ExcludedTarget = excludedTarget;
    }

    public Vector2 Center { get; }
    public float Radius { get; }
    public float Damage { get; }
    public int MaxTargets { get; }
    public LayerMask TargetLayers { get; }
    public DamageFaction TargetFaction { get; }
    public DamageType DamageType { get; }
    public GameObject Source { get; }
    public IDamageable ExcludedTarget { get; }
}

public sealed class AreaDamageResolver2D
{
    private readonly List<Candidate> candidates = new List<Candidate>();
    private readonly HashSet<IAreaDamageTarget> uniqueTargets = new HashSet<IAreaDamageTarget>();

    public int ResolveAndApply(AreaDamageRequest request)
    {
        candidates.Clear();
        uniqueTargets.Clear();

        if (request.Radius <= 0f || request.Damage <= 0f || request.TargetLayers.value == 0)
        {
            return 0;
        }

        Collider2D[] hits = Physics2D.OverlapCircleAll(
            request.Center,
            request.Radius,
            request.TargetLayers);

        for (int i = 0; i < hits.Length; i++)
        {
            IAreaDamageTarget target = ResolveTarget(hits[i]);
            if (target == null ||
                ReferenceEquals(target, request.ExcludedTarget) ||
                target.Faction != request.TargetFaction ||
                target.IsAlive == false ||
                target.DamageableTransform == null ||
                target.DamageableTransform.gameObject.activeInHierarchy == false ||
                uniqueTargets.Add(target) == false)
            {
                continue;
            }

            float distanceSqr = ((Vector2)target.DamageableTransform.position - request.Center).sqrMagnitude;
            candidates.Add(new Candidate(target, distanceSqr));
        }

        candidates.Sort((left, right) => left.DistanceSqr.CompareTo(right.DistanceSqr));
        int limit = request.MaxTargets > 0
            ? Mathf.Min(request.MaxTargets, candidates.Count)
            : candidates.Count;

        int damagedCount = 0;
        for (int i = 0; i < limit; i++)
        {
            IAreaDamageTarget target = candidates[i].Target;
            if (target == null || target.IsAlive == false)
            {
                continue;
            }

            target.TakeDamage(request.Damage, request.DamageType, request.Source);
            damagedCount++;
        }

        Reset();
        return damagedCount;
    }

    public void Reset()
    {
        candidates.Clear();
        uniqueTargets.Clear();
    }

    private static IAreaDamageTarget ResolveTarget(Collider2D hit)
    {
        Transform current = hit != null ? hit.transform : null;
        while (current != null)
        {
            MonoBehaviour[] behaviours = current.GetComponents<MonoBehaviour>();
            for (int i = 0; i < behaviours.Length; i++)
            {
                if (behaviours[i] is IAreaDamageTarget target)
                {
                    return target;
                }
            }

            current = current.parent;
        }

        return null;
    }

    private readonly struct Candidate
    {
        public Candidate(IAreaDamageTarget target, float distanceSqr)
        {
            Target = target;
            DistanceSqr = distanceSqr;
        }

        public IAreaDamageTarget Target { get; }
        public float DistanceSqr { get; }
    }
}
