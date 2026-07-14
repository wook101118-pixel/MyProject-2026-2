using System.Collections;
using _02_Scripts._05_Enemy;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(SoldierHealth))]
[RequireComponent(typeof(SoldierMovement))]
[RequireComponent(typeof(SoldierBlockController))]
[RequireComponent(typeof(SoldierCombat))]
[RequireComponent(typeof(SoldierTargetDetector))]
[RequireComponent(typeof(HealthBarPresenter))]
public class SoldierUnit : MonoBehaviour, IEnemyBlocker
{
    private ISoldierDeploymentOwner owner;
    private EnemySpawner enemySpawner;
    private SoldierData data;
    private SoldierHealth health;
    private SoldierMovement movement;
    private SoldierBlockController blockController;
    private SoldierCombat combat;
    private SoldierTargetDetector targetDetector;
    private SoldierAnimationController animationController;
    private HealthBarPresenter healthBarPresenter;
    private Collider2D[] colliders;
    private bool[] colliderInitialStates;
    private Coroutine deathRoutine;
    private bool initialized;
    private bool isReturningToPool;

    public SoldierState State { get; private set; } = SoldierState.Spawning;
    public int SlotIndex { get; private set; } = -1;
    public bool IsAlive => health != null && health.IsAlive && State != SoldierState.Dead && isReturningToPool == false;
    public bool CanBlockEnemy => IsAlive && owner != null && owner.IsAvailableForSoldiers;
    public Transform BlockerTransform => transform;
    public IDamageable DamageTarget => health;

    private void Awake()
    {
        CacheComponents();
        CacheColliderStates();
    }

    private void Update()
    {
        if (initialized == false || owner == null || data == null || isReturningToPool)
        {
            return;
        }

        float deltaTime = Time.deltaTime;
        if (deltaTime <= 0f || owner.IsAvailableForSoldiers == false)
        {
            return;
        }

        if (State == SoldierState.Dead)
        {
            return;
        }

        health.TickRegeneration(State, deltaTime);
        TickState(deltaTime);
    }

    public void Initialize(
        ISoldierDeploymentOwner soldierOwner,
        int slotIndex,
        SoldierData soldierData,
        EnemySpawner spawner,
        Vector2 spawnPosition,
        RuntimeAnimatorController animatorController,
        Sprite idleSprite)
    {
        CacheComponents();
        StopDeathRoutine();

        owner = soldierOwner;
        SlotIndex = slotIndex;
        enemySpawner = spawner;
        data = soldierData;
        initialized = true;
        isReturningToPool = false;
        transform.position = new Vector3(spawnPosition.x, spawnPosition.y, transform.position.z);

        SetCollidersEnabled(true);
        movement.ResetMotion();
        blockController.Initialize(this);
        targetDetector.ResetScanTimer();
        combat.Initialize(this, animationController);
        combat.ApplyData(data);
        health.Initialize(this, data);
        healthBarPresenter?.Show(health, enemySpawner != null ? enemySpawner.HealthBars : null, transform);
        animationController?.ApplyVisuals(animatorController, idleSprite);

        ChangeState(SoldierState.Spawning);
        ChangeState(SoldierState.MovingToRally);
    }

    public void ApplyLevelData(
        SoldierData soldierData,
        RuntimeAnimatorController animatorController,
        Sprite idleSprite,
        bool restoreFullHealth)
    {
        if (State == SoldierState.Dead || isReturningToPool)
        {
            return;
        }

        data = soldierData;
        blockController.ReleaseAll();
        combat.ResetCombat();
        combat.ApplyData(data);
        health.ApplyData(data, restoreFullHealth);
        animationController?.ApplyVisuals(animatorController, idleSprite);
        targetDetector.ResetScanTimer();
        ChangeState(SoldierState.MovingToRally);
    }

    public void ResetCombatAndReturnToRally()
    {
        if (State == SoldierState.Dead || isReturningToPool)
        {
            return;
        }

        blockController.ReleaseAll();
        combat.ResetCombat();
        movement.Stop();
        animationController?.SetMoving(false);
        targetDetector.ResetScanTimer();
        ChangeState(SoldierState.MovingToRally);
    }

    public void ForceDespawn(SoldierDespawnReason reason)
    {
        if (isReturningToPool)
        {
            return;
        }

        StopDeathRoutine();
        EnterDeadLogic();
        owner?.ReleaseSoldierToPool(this, reason);
    }

    public bool CanAttack(Enemy enemy)
    {
        if (enemy == null ||
            enemy.gameObject.activeInHierarchy == false ||
            enemy.IsAlive == false ||
            enemy.IsFlying ||
            blockController.BlockedEnemy != enemy ||
            IsAlive == false)
        {
            return false;
        }

        Vector2 offset = enemy.transform.position - transform.position;
        return offset.sqrMagnitude <= data.AttackRange * data.AttackRange * 1.44f;
    }

    public void HandleSoldierDeath()
    {
        if (State == SoldierState.Dead || isReturningToPool)
        {
            return;
        }

        EnterDeadLogic();
        owner?.NotifySoldierDeathStarted(this, SlotIndex);
        deathRoutine = StartCoroutine(DeathFadeThenReturn());
    }

    public void OnBlockedEnemyReleased(Enemy enemy)
    {
        blockController.NotifyEnemyReleased(enemy);
        combat.ResetCombat();
        if (State == SoldierState.Fighting && IsAlive)
        {
            ChangeState(SoldierState.MovingToRally);
        }
    }

    public void OnReturnedToPool()
    {
        StopDeathRoutine();
        blockController.ReleaseAll();
        blockController.ClearLocalReferences();
        combat.ResetCombat();
        movement.Stop();
        animationController?.ResetVisualState();
        SetCollidersToInitialStates();
        health.MarkReturnedToPool();
        healthBarPresenter?.Hide();
        owner = null;
        enemySpawner = null;
        data = null;
        SlotIndex = -1;
        initialized = false;
        isReturningToPool = false;
        State = SoldierState.Spawning;
    }

    public void ApplyAttackHit()
    {
        combat.ApplyAnimationHit();
    }

    private void TickState(float deltaTime)
    {
        switch (State)
        {
            case SoldierState.MovingToRally:
                TickMovingToRally(deltaTime);
                break;
            case SoldierState.Idle:
                TickIdle();
                break;
            case SoldierState.Chasing:
                TickChasing(deltaTime);
                break;
            case SoldierState.Fighting:
                TickFighting(deltaTime);
                break;
        }
    }

    private void TickMovingToRally(float deltaTime)
    {
        TryAcquireTarget();
        if (State == SoldierState.Chasing)
        {
            return;
        }

        Vector2 destination = owner.GetSoldierRallyPosition(SlotIndex);
        bool arrived = movement.MoveTowards(destination, data.MoveSpeed, deltaTime);
        animationController?.SetMoving(arrived == false);
        animationController?.SetDirection(movement.LastDirection);
        if (arrived)
        {
            ChangeState(SoldierState.Idle);
        }
    }

    private void TickIdle()
    {
        movement.Stop();
        animationController?.SetMoving(false);

        Vector2 destination = owner.GetSoldierRallyPosition(SlotIndex);
        if (((Vector2)transform.position - destination).sqrMagnitude > 0.01f)
        {
            ChangeState(SoldierState.MovingToRally);
            return;
        }

        TryAcquireTarget();
    }

    private void TickChasing(float deltaTime)
    {
        Enemy target = blockController.ReservedEnemy;
        if (IsValidChaseTarget(target) == false)
        {
            blockController.ReleaseReservation();
            ChangeState(SoldierState.MovingToRally);
            return;
        }

        Vector2 targetPosition = target.transform.position;
        if (IsWithinAttackRange(target))
        {
            movement.Stop();
            if (blockController.TryBlockReserved())
            {
                ChangeState(SoldierState.Fighting);
            }
            else
            {
                ChangeState(SoldierState.MovingToRally);
            }

            return;
        }

        movement.MoveTowards(targetPosition, data.MoveSpeed, deltaTime);
        animationController?.SetMoving(true);
        animationController?.SetDirection(targetPosition - (Vector2)transform.position);
    }

    private void TickFighting(float deltaTime)
    {
        Enemy target = blockController.BlockedEnemy;
        if (CanAttack(target) == false)
        {
            blockController.ReleaseBlock();
            combat.ResetCombat();
            ChangeState(SoldierState.MovingToRally);
            return;
        }

        movement.Stop();
        animationController?.SetMoving(false);
        animationController?.SetDirection(target.transform.position - transform.position);
        combat.Tick(target, deltaTime);
    }

    private void TryAcquireTarget()
    {
        Enemy target = targetDetector.FindTarget(
            enemySpawner,
            data,
            transform.position,
            owner.RallyPoint);

        if (target == null)
        {
            return;
        }

        if (blockController.TryReserve(target))
        {
            ChangeState(SoldierState.Chasing);
        }
    }

    private bool IsValidChaseTarget(Enemy target)
    {
        if (target == null ||
            target.gameObject.activeInHierarchy == false ||
            target.IsAlive == false ||
            target.IsFlying ||
            target.CanBeBlocked == false ||
            target.IsBlockedByBarracks)
        {
            return false;
        }

        Vector2 targetPosition = target.transform.position;
        float activityRange = data.ActivityRange;
        return (targetPosition - owner.RallyPoint).sqrMagnitude <= activityRange * activityRange;
    }

    private bool IsWithinAttackRange(Enemy target)
    {
        if (target == null)
        {
            return false;
        }

        Vector2 offset = target.transform.position - transform.position;
        return offset.sqrMagnitude <= data.AttackRange * data.AttackRange;
    }

    private void EnterDeadLogic()
    {
        ChangeState(SoldierState.Dead);
        combat.ResetCombat();
        blockController.ReleaseAll();
        movement.Stop();
        animationController?.SetMoving(false);
        SetCollidersEnabled(false);
    }

    private IEnumerator DeathFadeThenReturn()
    {
        float duration = data != null ? data.DeathFadeDuration : 0.3f;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            animationController?.SetDeathFade(elapsed / duration);
            yield return null;
        }

        deathRoutine = null;
        owner?.ReleaseSoldierToPool(this, SoldierDespawnReason.Death);
    }

    private void ChangeState(SoldierState newState)
    {
        State = newState;
    }

    private void CacheComponents()
    {
        if (health == null)
        {
            health = GetComponent<SoldierHealth>();
        }

        if (movement == null)
        {
            movement = GetComponent<SoldierMovement>();
        }

        if (blockController == null)
        {
            blockController = GetComponent<SoldierBlockController>();
        }

        if (combat == null)
        {
            combat = GetComponent<SoldierCombat>();
        }

        if (targetDetector == null)
        {
            targetDetector = GetComponent<SoldierTargetDetector>();
        }

        if (animationController == null)
        {
            animationController = GetComponent<SoldierAnimationController>();
        }

        if (healthBarPresenter == null)
        {
            healthBarPresenter = GetComponent<HealthBarPresenter>();
        }
    }

    private void CacheColliderStates()
    {
        colliders = GetComponentsInChildren<Collider2D>(true);
        colliderInitialStates = new bool[colliders.Length];
        for (int i = 0; i < colliders.Length; i++)
        {
            colliderInitialStates[i] = colliders[i] != null && colliders[i].enabled;
        }
    }

    private void SetCollidersEnabled(bool isEnabled)
    {
        if (colliders == null)
        {
            CacheColliderStates();
        }

        for (int i = 0; i < colliders.Length; i++)
        {
            if (colliders[i] != null)
            {
                colliders[i].enabled = isEnabled;
            }
        }
    }

    private void SetCollidersToInitialStates()
    {
        if (colliders == null || colliderInitialStates == null)
        {
            CacheColliderStates();
        }

        for (int i = 0; i < colliders.Length; i++)
        {
            if (colliders[i] != null)
            {
                bool initialState = i < colliderInitialStates.Length && colliderInitialStates[i];
                colliders[i].enabled = initialState;
            }
        }
    }

    private void StopDeathRoutine()
    {
        if (deathRoutine == null)
        {
            return;
        }

        StopCoroutine(deathRoutine);
        deathRoutine = null;
    }
}
