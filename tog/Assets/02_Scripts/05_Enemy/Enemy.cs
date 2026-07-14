using System;
using System.Collections;
using System.Collections.Generic;
using _02_Scripts._01_Datas;
using _02_Scripts._05_Enemy;
using UnityEngine;

public enum EnemyDestroyType { Kill = 0, Arrive }
public enum EnemyState { Inactive = 0, Moving, Attacking, Dying }

public class Enemy : MonoBehaviour, IBossIntroControllable
{
    private int wayPointCount;
    private Transform[] wayPoints;
    private int currentIndex;

    private Movement2D movement2D;
    private EnemyHp enemyHp;
    private EnemyAnimation enemyAnimation;
    private EnemyBaseAttack baseAttack;
    private EnemyRangedBaseAttack rangedBaseAttack;
    private EnemyDeathHandler deathHandler;
    private BeeSupportAura supportAura;
    private EnemyRangedAttackRangeIndicator rangedAttackRangeIndicator;
    private BossTowerDestructionAbility towerDestructionAbility;
    private EnemySpawner enemySpawner;
    private GameAudioService audioService;
    private EnemyData enemyData;
    private SpriteRenderer spriteRenderer;
    private Collider2D[] colliders = Array.Empty<Collider2D>();

    private int gold;
    private int damageToPlayer;
    private Coroutine moveCoroutine;
    private bool isAlive;
    private bool pausedForIntro;
    private bool hasDefaultFlipX;
    private bool defaultFlipX;
    private IEnemyBlocker reservedBlocker;
    private IEnemyBlocker currentBlocker;
    private bool releasingBarracksBlock;
    private readonly HashSet<object> barracksQueueSources = new HashSet<object>();

    private const string BarracksBlockCategory = "BarracksBlock";
    private const string BarracksQueueCategory = "BarracksQueue";

    public MonsterType MonsterType { get; private set; }
    public EnemyHp Health => enemyHp;
    public SpriteRenderer RootSpriteRenderer => spriteRenderer;
    public Movement2D Movement => movement2D;
    public EnemyState State { get; private set; } = EnemyState.Inactive;
    public bool IsAlive => isAlive && State != EnemyState.Inactive && State != EnemyState.Dying &&
                           enemyHp != null && enemyHp.IsDead == false;
    public bool IsFlying => enemyData != null && enemyData.IsFlying;
    public bool CanBeBlocked => enemyData != null && enemyData.CanBeBlocked;
    public bool IsReservedByBarracks => reservedBlocker != null;
    public bool IsBlockedByBarracks => currentBlocker != null;
    public bool IsPausedForIntro => pausedForIntro;
    public bool IsWaitingAtBarracksBlockade => barracksQueueSources.Count > 0;
    public bool CanBeTargeted => (State == EnemyState.Moving || State == EnemyState.Attacking) &&
                                 isAlive &&
                                 enemyHp != null &&
                                 enemyHp.IsDead == false;
    public bool CanReceiveSupport => State == EnemyState.Moving && isAlive && movement2D != null;
    public StagePathId PathId { get; private set; } = StagePathId.Ground;

    public void Setup(EnemySpawner enemySpawner, Transform[] wayPoints, EnemyData enemyData, GameAudioService audioService)
    {
        Setup(enemySpawner, wayPoints, enemyData, audioService, false);
    }

    public void Setup(EnemySpawner enemySpawner, Transform[] wayPoints, EnemyData enemyData, GameAudioService audioService, bool startPausedForIntro)
    {
        Setup(enemySpawner, wayPoints, enemyData, audioService, StagePathId.Ground, startPausedForIntro);
    }

    public void Setup(
        EnemySpawner enemySpawner,
        Transform[] wayPoints,
        EnemyData enemyData,
        GameAudioService audioService,
        StagePathId pathId,
        bool startPausedForIntro)
    {
        StopMoveCoroutine();
        ResolveRuntimeComponents();
        CancelActiveInteractions();

        this.enemySpawner = enemySpawner;
        this.audioService = audioService;
        this.wayPoints = wayPoints;
        this.enemyData = enemyData;
        PathId = pathId;
        MonsterType = enemyData.MonsterType;

        gold = enemyData.Gold;
        damageToPlayer = enemyData.DamageToPlayer;
        isAlive = true;
        pausedForIntro = startPausedForIntro;
        State = EnemyState.Moving;
        ClearBarracksQueueWaits();
        reservedBlocker = null;
        currentBlocker = null;
        releasingBarracksBlock = false;

        if (movement2D != null)
        {
            movement2D.Setup(enemyData.MoveSpeed);
        }

        if (enemyHp != null)
        {
            enemyHp.Setup(enemyData.MaxHp, audioService);
        }

        if (spriteRenderer != null)
        {
            spriteRenderer.enabled = true;
        }

        ResetFacing();
        SetEnemyLayerIfAvailable();
        EnsureRuntimeCollider();
        SetCollidersEnabled(true);
        enemyAnimation?.ResetForSpawn();
        baseAttack?.Initialize(this, enemySpawner, enemyAnimation);
        rangedBaseAttack?.Initialize(this, enemyAnimation);
        deathHandler?.Initialize(enemyAnimation);
        supportAura?.Configure(this, enemyData);
        rangedAttackRangeIndicator?.Configure(this, enemyData);
        towerDestructionAbility?.Configure(
            this,
            enemyData.TowerDestructionAbility,
            enemySpawner != null ? enemySpawner.TowerSpawner : null,
            enemySpawner != null ? enemySpawner.GameTimeController : null,
            enemySpawner != null ? enemySpawner.WaveManager : null,
            audioService);

        wayPointCount = wayPoints == null ? 0 : wayPoints.Length;
        currentIndex = 0;

        if (wayPointCount > 0)
        {
            transform.position = wayPoints[currentIndex].position;
        }

        moveCoroutine = StartCoroutine(OnMove());
    }

    private IEnumerator OnMove()
    {
        if (movement2D == null || wayPointCount <= 1)
        {
            Debug.LogWarning("Enemy movement setup error.");
            yield break;
        }

        while (currentIndex < wayPointCount - 1)
        {
            if (pausedForIntro)
            {
                yield return null;
                continue;
            }

            if (currentBlocker != null)
            {
                yield return null;
                continue;
            }

            if (IsWaitingAtBarracksBlockade)
            {
                yield return null;
                continue;
            }

            Vector3 targetPosition = wayPoints[currentIndex + 1].position;
            UpdateFacingDirection(targetPosition.x - transform.position.x);

            if (movement2D.MoveTo(targetPosition))
            {
                currentIndex++;
            }

            yield return null;
        }

        moveCoroutine = null;
        BeginBaseInteraction();
    }

    public void OnDie(EnemyDestroyType type)
    {
        if (type == EnemyDestroyType.Arrive)
        {
            BeginBaseInteraction();
            return;
        }

        if (State == EnemyState.Dying || State == EnemyState.Inactive || isAlive == false)
        {
            return;
        }

        State = EnemyState.Dying;
        isAlive = false;
        ReleaseBarracksReservation(null, true);
        ReleaseBarracksBlock(null, true);
        ClearBarracksQueueWaits();
        StopMoveCoroutine();
        baseAttack?.Cancel();
        rangedBaseAttack?.Cancel();
        rangedAttackRangeIndicator?.Hide();
        supportAura?.DeactivateAndClear();
        movement2D?.ClearSpeedModifiers();
        SetCollidersEnabled(false);

        if (deathHandler != null && deathHandler.Begin(CompleteDeath))
        {
            return;
        }

        CompleteDeath();
    }

    private void BeginBaseInteraction()
    {
        if (State == EnemyState.Dying || State == EnemyState.Inactive || isAlive == false || currentBlocker != null)
        {
            return;
        }

        StopMoveCoroutine();
        gold = 0;
        supportAura?.DeactivateAndClear();

        if (enemyData != null && enemyData.AttacksPlayerBase && damageToPlayer > 0)
        {
            State = EnemyState.Attacking;

            if (baseAttack != null && baseAttack.Begin(damageToPlayer, CompleteBaseInteraction))
            {
                return;
            }

            enemySpawner?.ApplyBaseAttackDamage(this, damageToPlayer);
        }

        CompleteBaseInteraction();
    }

    private void CompleteBaseInteraction()
    {
        if (State == EnemyState.Dying || State == EnemyState.Inactive)
        {
            return;
        }

        State = EnemyState.Inactive;
        isAlive = false;
        ReleaseBarracksReservation(null, true);
        ReleaseBarracksBlock(null, true);
        ClearBarracksQueueWaits();
        baseAttack?.Cancel();
        rangedBaseAttack?.Cancel();
        rangedAttackRangeIndicator?.Hide();
        movement2D?.ClearSpeedModifiers();

        if (enemySpawner != null)
        {
            enemySpawner.CompleteEnemyBaseInteraction(this);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void CompleteDeath()
    {
        if (State == EnemyState.Inactive)
        {
            return;
        }

        State = EnemyState.Inactive;

        if (enemySpawner != null)
        {
            enemySpawner.DestroyEnemy(EnemyDestroyType.Kill, this, gold, 0);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void PauseForIntro()
    {
        pausedForIntro = true;
    }

    public void ResumeAfterIntro()
    {
        pausedForIntro = false;
    }

    public bool CanBeReservedByBarracks(IEnemyBlocker blocker)
    {
        return blocker != null &&
               blocker.CanBlockEnemy &&
               gameObject.activeInHierarchy &&
               IsAlive &&
               IsFlying == false &&
               CanBeBlocked &&
               reservedBlocker == null &&
               currentBlocker == null;
    }

    public bool TryReserveForBarracks(IEnemyBlocker blocker)
    {
        if (CanBeReservedByBarracks(blocker) == false)
        {
            return false;
        }

        ClearBarracksQueueWaits();
        reservedBlocker = blocker;
        return true;
    }

    public void ReleaseBarracksReservation(IEnemyBlocker blocker)
    {
        ReleaseBarracksReservation(blocker, false);
    }

    private void ReleaseBarracksReservation(IEnemyBlocker blocker, bool force)
    {
        if (reservedBlocker == null)
        {
            return;
        }

        if (force == false && reservedBlocker != blocker)
        {
            return;
        }

        reservedBlocker = null;
    }

    public bool TryBlockForBarracks(IEnemyBlocker blocker)
    {
        if (blocker == null ||
            blocker.CanBlockEnemy == false ||
            gameObject.activeInHierarchy == false ||
            IsAlive == false ||
            IsFlying ||
            CanBeBlocked == false ||
            currentBlocker != null ||
            reservedBlocker != blocker)
        {
            return false;
        }

        reservedBlocker = null;
        currentBlocker = blocker;
        ClearBarracksQueueWaits();
        State = EnemyState.Attacking;
        supportAura?.DeactivateAndClear();
        rangedAttackRangeIndicator?.Hide();
        baseAttack?.Cancel();
        rangedBaseAttack?.Cancel();

        if (movement2D != null)
        {
            movement2D.SetSpeedModifier(blocker, BarracksBlockCategory, 0f);
        }

        if (enemyData != null && enemyData.SoldierAttackDamage > 0)
        {
            IDamageable soldierTarget = blocker.DamageTarget;
            if (enemyData.UsesRangedSoldierAttack)
            {
                rangedBaseAttack?.BeginAgainstSoldier(enemyData, blocker, soldierTarget);
            }
            else
            {
                baseAttack?.BeginAgainstSoldier(
                    soldierTarget,
                    enemyData.SoldierAttackDamage,
                    enemyData.SoldierAttackInterval,
                    () => IsCurrentBarracksAttackTarget(blocker, soldierTarget)
                );
            }
        }

        return true;
    }

    public void ReleaseBarracksBlock(IEnemyBlocker blocker)
    {
        ReleaseBarracksBlock(blocker, false);
    }

    private void ReleaseBarracksBlock(IEnemyBlocker blocker, bool force)
    {
        if (currentBlocker == null || releasingBarracksBlock)
        {
            return;
        }

        if (force == false && currentBlocker != blocker)
        {
            return;
        }

        releasingBarracksBlock = true;
        IEnemyBlocker releasedBlocker = currentBlocker;
        currentBlocker = null;

        if (movement2D != null)
        {
            movement2D.RemoveSpeedModifier(releasedBlocker);
        }

        baseAttack?.Cancel();
        rangedBaseAttack?.Cancel();

        if (State == EnemyState.Attacking && isAlive && enemyHp != null && enemyHp.IsDead == false)
        {
            State = EnemyState.Moving;
            ResumeMovementAfterBarracksBlock();
        }

        releasedBlocker?.OnBlockedEnemyReleased(this);
        releasingBarracksBlock = false;
    }

    private void ResumeMovementAfterBarracksBlock()
    {
        if (moveCoroutine != null || State != EnemyState.Moving || isAlive == false)
        {
            return;
        }

        if (currentIndex < wayPointCount - 1)
        {
            moveCoroutine = StartCoroutine(OnMove());
            return;
        }

        BeginBaseInteraction();
    }

    public bool IsCurrentBarracksAttackTarget(IEnemyBlocker blocker, IDamageable target)
    {
        if (blocker is UnityEngine.Object blockerObject && blockerObject == null ||
            target is UnityEngine.Object targetObject && targetObject == null)
        {
            return false;
        }

        return blocker != null &&
               target != null &&
               currentBlocker == blocker &&
               State == EnemyState.Attacking &&
               gameObject.activeInHierarchy &&
               IsAlive &&
               blocker.CanBlockEnemy &&
               ReferenceEquals(blocker.DamageTarget, target) &&
               target.IsAlive &&
               target.DamageableTransform != null &&
               target.DamageableTransform.gameObject.activeInHierarchy;
    }

    public bool TryWaitAtBarracksBlockade(object source)
    {
        if (source == null ||
            movement2D == null ||
            gameObject.activeInHierarchy == false ||
            State != EnemyState.Moving ||
            IsAlive == false ||
            IsFlying ||
            CanBeBlocked == false ||
            reservedBlocker != null ||
            currentBlocker != null)
        {
            return false;
        }

        barracksQueueSources.Add(source);
        movement2D.SetSpeedModifier(source, BarracksQueueCategory, 0f);
        return true;
    }

    public void ReleaseBarracksQueueWait(object source)
    {
        if (source == null || barracksQueueSources.Remove(source) == false)
        {
            return;
        }

        movement2D?.RemoveSpeedModifier(source);
    }

    public bool TryGetPathProgress(out float progress, out Vector2 forwardDirection)
    {
        progress = 0f;
        forwardDirection = Vector2.right;

        if (wayPoints == null || wayPointCount <= 1)
        {
            return false;
        }

        int segmentIndex = Mathf.Clamp(currentIndex, 0, wayPointCount - 2);
        for (int i = 0; i < segmentIndex; i++)
        {
            if (wayPoints[i] != null && wayPoints[i + 1] != null)
            {
                progress += Vector2.Distance(wayPoints[i].position, wayPoints[i + 1].position);
            }
        }

        Transform segmentStartTransform = wayPoints[segmentIndex];
        Transform segmentEndTransform = wayPoints[segmentIndex + 1];
        if (segmentStartTransform == null || segmentEndTransform == null)
        {
            return false;
        }

        Vector2 segmentStart = segmentStartTransform.position;
        Vector2 segment = (Vector2)segmentEndTransform.position - segmentStart;
        float segmentLength = segment.magnitude;
        if (segmentLength <= 0.0001f)
        {
            return false;
        }

        forwardDirection = segment / segmentLength;
        float projectedDistance = Vector2.Dot((Vector2)transform.position - segmentStart, forwardDirection);
        progress += Mathf.Clamp(projectedDistance, 0f, segmentLength);
        return true;
    }

    public bool TryProjectPathProgress(Vector2 worldPosition, out float progress)
    {
        progress = 0f;
        if (wayPoints == null || wayPointCount <= 1)
        {
            return false;
        }

        float cumulativeDistance = 0f;
        float bestDistanceSqr = Mathf.Infinity;
        float bestProgress = 0f;
        bool foundSegment = false;

        for (int i = 0; i < wayPointCount - 1; i++)
        {
            if (wayPoints[i] == null || wayPoints[i + 1] == null)
            {
                continue;
            }

            Vector2 start = wayPoints[i].position;
            Vector2 segment = (Vector2)wayPoints[i + 1].position - start;
            float segmentLength = segment.magnitude;
            if (segmentLength <= 0.0001f)
            {
                continue;
            }

            Vector2 direction = segment / segmentLength;
            float projectedDistance = Mathf.Clamp(Vector2.Dot(worldPosition - start, direction), 0f, segmentLength);
            Vector2 projectedPoint = start + direction * projectedDistance;
            float distanceSqr = (worldPosition - projectedPoint).sqrMagnitude;
            if (distanceSqr < bestDistanceSqr)
            {
                bestDistanceSqr = distanceSqr;
                bestProgress = cumulativeDistance + projectedDistance;
                foundSegment = true;
            }

            cumulativeDistance += segmentLength;
        }

        progress = bestProgress;
        return foundSegment;
    }

    private void ClearBarracksQueueWaits()
    {
        if (barracksQueueSources.Count == 0)
        {
            return;
        }

        foreach (object source in barracksQueueSources)
        {
            movement2D?.RemoveSpeedModifier(source);
        }

        barracksQueueSources.Clear();
    }

    private void OnDisable()
    {
        pausedForIntro = false;
        State = EnemyState.Inactive;
        isAlive = false;
        ReleaseBarracksReservation(null, true);
        ReleaseBarracksBlock(null, true);
        ClearBarracksQueueWaits();
        StopMoveCoroutine();
        CancelActiveInteractions();
        supportAura?.DeactivateAndClear();
        movement2D?.ClearSpeedModifiers();
    }

    private void StopMoveCoroutine()
    {
        if (moveCoroutine == null) return;

        StopCoroutine(moveCoroutine);
        moveCoroutine = null;
    }

    private void ResolveRuntimeComponents()
    {
        movement2D = GetComponent<Movement2D>();
        enemyHp = GetComponent<EnemyHp>();
        spriteRenderer = GetComponent<SpriteRenderer>();

        if (spriteRenderer != null && hasDefaultFlipX == false)
        {
            defaultFlipX = spriteRenderer.flipX;
            hasDefaultFlipX = true;
        }

        Animator animator = GetComponent<Animator>();
        enemyAnimation = GetComponent<EnemyAnimation>();
        if (enemyAnimation == null && animator != null)
        {
            enemyAnimation = gameObject.AddComponent<EnemyAnimation>();
        }

        enemyAnimation?.EnsureInitialized();
        baseAttack = GetOrAddComponent<EnemyBaseAttack>();
        rangedBaseAttack = GetOrAddComponent<EnemyRangedBaseAttack>();
        deathHandler = GetOrAddComponent<EnemyDeathHandler>();
        supportAura = GetOrAddComponent<BeeSupportAura>();
        rangedAttackRangeIndicator = GetComponent<EnemyRangedAttackRangeIndicator>();
        towerDestructionAbility = GetComponent<BossTowerDestructionAbility>();
    }

    private T GetOrAddComponent<T>() where T : Component
    {
        T component = GetComponent<T>();
        if (component != null)
        {
            return component;
        }

        return gameObject.AddComponent<T>();
    }

    private void CancelActiveInteractions()
    {
        baseAttack?.Cancel();
        rangedBaseAttack?.Cancel();
        deathHandler?.Cancel();
        enemyAnimation?.CancelAttack();
        enemyAnimation?.CancelDeath();
    }

    private void EnsureRuntimeCollider()
    {
        colliders = GetComponents<Collider2D>();
        if (colliders.Length > 0)
        {
            return;
        }

        CircleCollider2D runtimeCollider = gameObject.AddComponent<CircleCollider2D>();
        runtimeCollider.isTrigger = true;
        runtimeCollider.radius = 0.25f;
        colliders = GetComponents<Collider2D>();
    }

    private void SetCollidersEnabled(bool isEnabled)
    {
        for (int i = 0; i < colliders.Length; i++)
        {
            if (colliders[i] != null)
            {
                colliders[i].enabled = isEnabled;
            }
        }
    }

    private void SetEnemyLayerIfAvailable()
    {
        int enemyLayer = LayerMask.NameToLayer("Enemy");
        if (enemyLayer >= 0)
        {
            gameObject.layer = enemyLayer;
        }
    }

    private void ResetFacing()
    {
        if (spriteRenderer != null && hasDefaultFlipX)
        {
            spriteRenderer.flipX = defaultFlipX;
        }
    }

    private void UpdateFacingDirection(float horizontalDirection)
    {
        if (spriteRenderer == null || Mathf.Abs(horizontalDirection) <= 0.001f)
        {
            return;
        }

        spriteRenderer.flipX = horizontalDirection < 0f ? !defaultFlipX : defaultFlipX;
    }
}
