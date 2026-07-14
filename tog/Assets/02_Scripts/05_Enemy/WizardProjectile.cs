using System.Collections.Generic;
using _02_Scripts._05_Enemy;
using UnityEngine;

[DisallowMultipleComponent]
public class WizardProjectile : MonoBehaviour
{
    public static event System.Action<WizardProjectile> Launched;
    private Vector3 targetPosition;
    private float speed;
    private float lifetime;
    private float elapsed;
    private int damage;
    private Enemy owner;
    private IEnemyBlocker blocker;
    private IDamageable target;
    private int targetLifeVersion;
    private int ownerLifeVersion;
    private bool hasTargetLifeVersion;
    private WizardProjectilePool pool;
    private ProjectileSparkleEffect sparkleEffect;
    private GameObject impactEffectPrefab;
    private float impactEffectSize;
    private float explosionRadius;
    private int explosionMaxTargets;
    private LayerMask explosionTargetLayers;
    private DamageFaction explosionTargetFaction;
    private bool hasFinished;
    private readonly AreaDamageResolver2D areaDamageResolver = new AreaDamageResolver2D();

    public GameObject SourcePrefab { get; private set; }

    public void SetSourcePrefab(GameObject prefab)
    {
        SourcePrefab = prefab;
    }

    public void Launch(
        IDamageable damageTarget,
        IEnemyBlocker currentBlocker,
        int expectedTargetLifeVersion,
        bool validateTargetLifeVersion,
        int expectedOwnerLifeVersion,
        float moveSpeed,
        int attackDamage,
        float maxLifetime,
        Enemy projectileOwner,
        WizardProjectilePool projectilePool,
        GameObject impactPrefab,
        float impactSize,
        float areaRadius,
        int areaMaxTargets,
        LayerMask areaTargetLayers,
        DamageFaction areaTargetFaction)
    {
        target = damageTarget;
        blocker = currentBlocker;
        targetLifeVersion = expectedTargetLifeVersion;
        hasTargetLifeVersion = validateTargetLifeVersion;
        ownerLifeVersion = expectedOwnerLifeVersion;
        speed = Mathf.Max(0.01f, moveSpeed);
        damage = Mathf.Max(0, attackDamage);
        lifetime = Mathf.Max(0.05f, maxLifetime);
        owner = projectileOwner;
        pool = projectilePool;
        impactEffectPrefab = impactPrefab;
        impactEffectSize = Mathf.Max(0f, impactSize);
        explosionRadius = Mathf.Max(0f, areaRadius);
        explosionMaxTargets = Mathf.Max(0, areaMaxTargets);
        explosionTargetLayers = areaTargetLayers;
        explosionTargetFaction = areaTargetFaction;
        elapsed = 0f;
        hasFinished = false;
        RefreshTargetPosition();
        sparkleEffect ??= GetComponent<ProjectileSparkleEffect>();
        sparkleEffect?.Play();
        gameObject.SetActive(true);
        Launched?.Invoke(this);
    }

    private void Update()
    {
        if (hasFinished)
        {
            return;
        }

        if (IsAttackContextValid() == false)
        {
            Finish(false);
            return;
        }

        elapsed += Time.deltaTime;
        if (elapsed >= lifetime)
        {
            Finish(false);
            return;
        }

        RefreshTargetPosition();
        transform.position = Vector3.MoveTowards(transform.position, targetPosition, speed * Time.deltaTime);
        if (Vector3.Distance(transform.position, targetPosition) <= 0.01f)
        {
            Finish(true);
        }
    }

    private void Finish(bool applyDamage)
    {
        if (hasFinished)
        {
            return;
        }

        hasFinished = true;
        applyDamage = applyDamage && damage > 0 && IsAttackContextValid();

        if (applyDamage)
        {
            GameObject source = owner != null ? owner.gameObject : null;
            target.TakeDamage(damage, DamageType.Physical, source);

            if (explosionMaxTargets <= 0 || explosionMaxTargets > 1)
            {
                int secondaryTargetLimit = explosionMaxTargets > 0 ? explosionMaxTargets - 1 : 0;
                AreaDamageRequest request = new AreaDamageRequest(
                    targetPosition,
                    explosionRadius,
                    damage,
                    secondaryTargetLimit,
                    explosionTargetLayers,
                    explosionTargetFaction,
                    DamageType.Physical,
                    source,
                    target);
                areaDamageResolver.ResolveAndApply(request);
            }

            ProjectileImpactVisualSpawner.Spawn(impactEffectPrefab, targetPosition, impactEffectSize);
        }

        sparkleEffect?.StopAndClear();
        pool?.Release(this);
    }

    private bool IsAttackContextValid()
    {
        if (owner == null ||
            owner.gameObject.activeInHierarchy == false ||
            owner.IsAlive == false ||
            owner.Health == null ||
            owner.Health.LifeVersion != ownerLifeVersion ||
            owner.IsCurrentBarracksAttackTarget(blocker, target) == false)
        {
            return false;
        }

        return hasTargetLifeVersion == false ||
               target is ILifeVersionedDamageable versionedTarget &&
               versionedTarget.LifeVersion == targetLifeVersion;
    }

    private void RefreshTargetPosition()
    {
        Transform targetTransform = target != null ? target.DamageableTransform : null;
        targetPosition = targetTransform != null ? targetTransform.position : transform.position;
        targetPosition.z = transform.position.z;
    }

    private void OnDisable()
    {
        hasFinished = true;
        sparkleEffect?.StopAndClear();
        owner = null;
        blocker = null;
        target = null;
        targetLifeVersion = 0;
        ownerLifeVersion = 0;
        hasTargetLifeVersion = false;
        pool = null;
        impactEffectPrefab = null;
        impactEffectSize = 0f;
        explosionRadius = 0f;
        explosionMaxTargets = 0;
        explosionTargetLayers = 0;
        explosionTargetFaction = DamageFaction.Player;
        targetPosition = Vector3.zero;
        speed = 0f;
        lifetime = 0f;
        elapsed = 0f;
        damage = 0;
        areaDamageResolver.Reset();
    }
}

public sealed class WizardProjectilePool
{
    private readonly Dictionary<GameObject, Queue<WizardProjectile>> pools = new Dictionary<GameObject, Queue<WizardProjectile>>();
    private Transform inactiveRoot;

    public WizardProjectile Get(GameObject prefab, Vector3 position)
    {
        if (prefab == null)
        {
            return null;
        }

        Queue<WizardProjectile> pool = GetPool(prefab);
        while (pool.Count > 0)
        {
            WizardProjectile projectile = pool.Dequeue();
            if (projectile == null)
            {
                continue;
            }

            projectile.transform.SetParent(null);
            projectile.transform.position = position;
            projectile.gameObject.SetActive(true);
            return projectile;
        }

        GameObject instance = Object.Instantiate(prefab, position, Quaternion.identity);
        WizardProjectile newProjectile = instance.GetComponent<WizardProjectile>();
        if (newProjectile == null)
        {
            newProjectile = instance.AddComponent<WizardProjectile>();
        }

        newProjectile.SetSourcePrefab(prefab);
        return newProjectile;
    }

    public void Release(WizardProjectile projectile)
    {
        if (projectile == null)
        {
            return;
        }

        GameObject sourcePrefab = projectile.SourcePrefab;
        if (sourcePrefab == null)
        {
            Object.Destroy(projectile.gameObject);
            return;
        }

        EnsureInactiveRoot();
        projectile.gameObject.SetActive(false);
        projectile.transform.SetParent(inactiveRoot, false);
        GetPool(sourcePrefab).Enqueue(projectile);
    }

    private Queue<WizardProjectile> GetPool(GameObject prefab)
    {
        if (pools.TryGetValue(prefab, out Queue<WizardProjectile> pool))
        {
            return pool;
        }

        pool = new Queue<WizardProjectile>();
        pools.Add(prefab, pool);
        return pool;
    }

    private void EnsureInactiveRoot()
    {
        if (inactiveRoot != null)
        {
            return;
        }

        GameObject root = new GameObject("Inactive Wizard Projectile Pool");
        inactiveRoot = root.transform;
    }
}
