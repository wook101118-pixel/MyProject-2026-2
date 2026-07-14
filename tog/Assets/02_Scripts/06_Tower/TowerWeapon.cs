using System;
using System.Collections;
using _02_Scripts._05_Enemy;
using UnityEngine;

public enum WeaponState { SearchTarget = 0, AttackToTarget  }

public class TowerWeapon : MonoBehaviour, ISelectableTower
{
    [SerializeField] private Transform spawnPoints;
    [SerializeField] private TowerLevelVisual levelVisual;
    [SerializeField] private BowOrbitAim bowOrbitAim;
    [SerializeField] private TowerCharacterAim characterAim;
    [SerializeField] private TowerAttackPoint attackPoint;
    
    private GameObject projectilePrefab;
    private TowerData towerData;
    private float attackRate;
    private float firstAttackTime;
    private float baseAttackRate = 1f;
    private float attackRange;
    private int attackDamage = 1;
    private int currentLevel = 1;
    private SoundId attackSoundId = SoundId.TowerAttackArrow;
    private TowerAttackProfile currentAttackProfile;

    private WeaponState weaponState = WeaponState.SearchTarget;
    private Transform attackTarget = null;
    private Enemy attackTargetEnemy;
    private EnemyHp attackTargetHp;
    private EnemySpawner enemySpawner;
    private TowerAttackAnimation attackAnimation;
    private ITowerAttackProfileController attackProfileController;
    private bool hasSetup;
    private readonly EnemyListTargetSearcher targetSearcher = new EnemyListTargetSearcher();
    private readonly DamageReservationHandler damageReservationHandler = new DamageReservationHandler();
    private readonly ProjectileLauncher projectileLauncher = new ProjectileLauncher();
    private readonly TowerAimController aimController = new TowerAimController();
    private readonly TowerAttackAudioResponder audioResponder = new TowerAttackAudioResponder();
    private readonly ITowerAttackTimingPolicy attackTimingPolicy = new TowerAttackTimingPolicy();

    public Transform AttackTarget => attackTarget;
    public TowerData TowerData => towerData;
    public string TowerName => towerData != null && string.IsNullOrEmpty(towerData.TowerName) == false ? towerData.TowerName : name;
    public float AttackRate => attackRate;
    public float AttackRange => attackRange;
    public int AttackDamage => attackDamage;
    public int Level => currentLevel;
    public Transform TowerTransform => transform;
    public GameObject TowerGameObject => gameObject;
    public string DamageDisplay => attackDamage.ToString();
    public string RateDisplay => attackRate.ToString("0.##");
    public string RangeDisplay => attackRange.ToString("0.##");
    public Sprite PanelSprite => towerData != null ? towerData.GetLevelData(currentLevel).PanelSprite : null;
    public TowerPanelVisual PanelVisual => towerData != null
        ? towerData.GetLevelData(currentLevel).PanelVisual
        : TowerPanelVisual.FromSprite(null);
    public float SelectionRange => attackRange;
    public bool IsMaxLevel
    {
        get
        {
            TowerRuntimeState runtimeState = GetComponent<TowerRuntimeState>();
            return runtimeState == null || runtimeState.IsMaxLevel;
        }
    }
    public int NextUpgradeCost
    {
        get
        {
            TowerRuntimeState runtimeState = GetComponent<TowerRuntimeState>();
            return runtimeState != null ? runtimeState.NextUpgradeCost : 0;
        }
    }
    public int SellValue
    {
        get
        {
            TowerRuntimeState runtimeState = GetComponent<TowerRuntimeState>();
            return runtimeState != null ? runtimeState.CurrentSellValue : 0;
        }
    }
    public bool CanUpgrade
    {
        get
        {
            TowerRuntimeState runtimeState = GetComponent<TowerRuntimeState>();
            return runtimeState != null && runtimeState.IsMaxLevel == false && runtimeState.NextUpgradeCost > 0;
        }
    }
    public bool CanSell
    {
        get
        {
            TowerRuntimeState runtimeState = GetComponent<TowerRuntimeState>();
            return runtimeState != null && runtimeState.IsSold == false;
        }
    }
    public event Action<Vector3> AttackSucceeded;
    public event Action<TowerWeapon> StatsChanged;
    public event Action<ISelectableTower> InfoChanged;

    private void Awake()
    {
        aimController.Initialize(bowOrbitAim, characterAim);
    }

    public void Setup(EnemySpawner enemySpawner, TowerData towerData, GameAudioService audioService)
    {
        attackTimingPolicy.Reset();
        this.enemySpawner = enemySpawner;
        this.towerData = towerData;
        aimController.Initialize(bowOrbitAim, characterAim);
        ResolveAttackProfileController();

        if (towerData == null)
        {
            ClearTarget();
            return;
        }

        if (attackPoint == null)
        {
            attackPoint = ResolveAttackPoint();
        }
        if (attackProfileController != null && towerData is ITowerAttackModeProfileProvider profileProvider)
        {
            attackProfileController.Initialize(profileProvider, 1);
            BindAttackProfileController();
        }

        ConfigureStatsForLevel(1);
        audioResponder.Initialize(audioService, attackSoundId);
        audioResponder.Bind(this);
        hasSetup = true;

        ClearTarget();
        ChangeState(WeaponState.SearchTarget);
    }

    public void ApplyTowerLevel(int level)
    {
        if (towerData == null)
        {
            return;
        }

        ConfigureStatsForLevel(level);

        StatsChanged?.Invoke(this);
        InfoChanged?.Invoke(this);
    }

    public bool TryUpgrade()
    {
        TowerRuntimeState runtimeState = GetComponent<TowerRuntimeState>();
        bool upgraded = runtimeState != null && runtimeState.TryUpgrade();
        if (upgraded)
        {
            InfoChanged?.Invoke(this);
        }

        return upgraded;
    }

    public bool Sell()
    {
        TowerRuntimeState runtimeState = GetComponent<TowerRuntimeState>();
        return runtimeState != null && runtimeState.Sell();
    }

    public void OnSelected()
    {
    }

    public void OnDeselected()
    {
    }

    public void CancelAttacks()
    {
        StopCoroutine(nameof(SearchTarget));
        StopCoroutine(nameof(AttackToTarget));
        attackAnimation?.Cancel();
        ClearTarget();
    }

    private void ChangeState(WeaponState newState)
    {
        StopCoroutine(weaponState.ToString());

        weaponState = newState;

        StartCoroutine(weaponState.ToString());
    }

    private IEnumerator SearchTarget()
    {
        while (true)
        {
            TowerTargetSelection targetSelection = FindTarget();
            attackTargetEnemy = targetSelection.Enemy;
            attackTarget = targetSelection.Target;
            attackTargetHp = targetSelection.EnemyHp;

            if (attackTarget != null)
            {
                aimController.SetTarget(attackTarget);
                ChangeState(WeaponState.AttackToTarget);
                yield break;
            }

            yield return null;
        }
    }

    private IEnumerator AttackToTarget()
    {
        attackTimingPolicy.BeginAttackSequence(Time.time, attackRate, firstAttackTime);

        while (true)
        {
            if (IsValidTarget(attackTarget) == false)
            {
                ClearTarget();
                ChangeState(WeaponState.SearchTarget);
                yield break;
            }

            float currentAttackPeriod = attackTimingPolicy.GetCurrentAttackPeriod(attackRate);
            PrepareAttackPresentation();

            if (attackAnimation == null || attackAnimation.CanPlay == false)
            {
                yield return new WaitForSeconds(currentAttackPeriod);

                if (IsValidTarget(attackTarget) == false || TryCompleteAttack() == false)
                {
                    ClearTarget();
                    ChangeState(WeaponState.SearchTarget);
                    yield break;
                }

                continue;
            }

            bool attackFinished = false;
            bool projectileFired = false;
            bool attackFailed = false;
            float attackStartedAt = Time.time;

            attackAnimation.Play(
                currentAttackPeriod,
                () =>
                {
                    if (projectileFired)
                    {
                        return;
                    }

                    projectileFired = true;
                    if (IsValidTarget(attackTarget) == false || TryCompleteAttack() == false)
                    {
                        attackFailed = true;
                    }
                },
                () => attackFinished = true
            );

            while (attackFinished == false)
            {
                if (projectileFired == false && IsValidTarget(attackTarget) == false)
                {
                    attackFailed = true;
                    attackAnimation.Cancel();
                    break;
                }

                yield return null;
            }

            if (attackFailed || projectileFired == false)
            {
                ClearTarget();
                ChangeState(WeaponState.SearchTarget);
                yield break;
            }

            float remainingCooldown = currentAttackPeriod - (Time.time - attackStartedAt);
            if (remainingCooldown > 0f)
            {
                yield return new WaitForSeconds(remainingCooldown);
            }
        }
    }

    private TowerTargetSelection FindTarget()
    {
        if (enemySpawner == null || enemySpawner.EnemyList == null)
        {
            return default;
        }

        return targetSearcher.FindClosestTarget(
            enemySpawner.EnemyList,
            transform.position,
            attackRange,
            attackDamage,
            currentAttackProfile.TargetPolicy
        );
    }

    private bool IsValidTarget(Transform target)
    {
        return damageReservationHandler.IsAttackable(
            target,
            attackTargetEnemy,
            attackTargetHp,
            transform.position,
            attackRange,
            attackDamage,
            currentAttackProfile.TargetPolicy
        );
    }

    private bool TrySpawnProjectile()
    {
        if (attackTarget == null) return false;

        if (damageReservationHandler.TryReserve(attackTargetHp, attackDamage) == false)
        {
            return false;
        }

        Vector3 spawnPosition = projectileLauncher.GetSpawnPosition();

        ProjectileLaunchContext launchContext = new ProjectileLaunchContext(
            attackTarget,
            attackTargetEnemy,
            attackTargetHp,
            attackDamage,
            towerData,
            currentLevel,
            enemySpawner != null ? enemySpawner.EnemyList : null,
            currentAttackProfile);

        if (projectileLauncher.TryLaunch(launchContext) == false)
        {
            damageReservationHandler.Release(attackTargetHp, attackDamage);
            return false;
        }

        AttackSucceeded?.Invoke(spawnPosition);
        return true;
    }

    private bool TryCompleteAttack()
    {
        if (TrySpawnProjectile() == false)
        {
            return false;
        }

        attackTimingPolicy.RecordSuccessfulAttack(Time.time);
        return true;
    }

    private void ConfigureStatsForLevel(int level)
    {
        currentLevel = Mathf.Clamp(level, 1, towerData.MaxLevel);
        TowerLevelData levelData = towerData.GetLevelData(currentLevel);
        TowerLevelData baseLevelData = towerData.GetLevelData(1);

        attackProfileController?.ApplyLevel(currentLevel);
        currentAttackProfile = attackProfileController != null
            ? attackProfileController.GetProfile()
            : TowerAttackProfile.FromLevel(levelData);

        projectilePrefab = towerData.ProjectilePrefab;
        baseAttackRate = Mathf.Max(0.01f, baseLevelData.AttackRate);
        attackRate = currentAttackProfile.AttackRate;
        firstAttackTime = currentAttackProfile.FirstAttackTime;
        attackRange = currentAttackProfile.AttackRange;
        attackDamage = currentAttackProfile.Damage;
        attackSoundId = towerData.AttackSoundId;
        levelVisual?.Apply(levelData.WorldSprite, currentLevel);
        bowOrbitAim?.RefreshVisualState();
        characterAim?.RefreshVisualState();

        Transform projectileSpawnPoint = GetProjectileSpawnPoint();
        projectileLauncher.Initialize(projectilePrefab, projectileSpawnPoint, transform);
        attackAnimation = ResolveAttackAnimation(projectileSpawnPoint);
        attackAnimation?.ConfigureAttackTiming(attackRate, baseAttackRate);
        audioResponder.SetAttackSound(attackSoundId);
    }

    private Transform GetProjectileSpawnPoint()
    {
        if (attackPoint != null && attackPoint.ProjectileSpawnPoint != null)
        {
            return attackPoint.ProjectileSpawnPoint;
        }

        return spawnPoints;
    }

    private void PrepareAttackPresentation()
    {
        attackPoint?.SelectAttackSlot();

        Transform projectileSpawnPoint = GetProjectileSpawnPoint();
        projectileLauncher.Initialize(projectilePrefab, projectileSpawnPoint, transform);
        attackAnimation = ResolveAttackAnimation(projectileSpawnPoint);
        attackAnimation?.ConfigureAttackTiming(attackRate, baseAttackRate);
    }

    private TowerAttackPoint ResolveAttackPoint()
    {
        TowerAttackPoint point = GetComponentInChildren<TowerAttackPoint>(true);
        if (point != null)
        {
            return point;
        }

        if (spawnPoints != null)
        {
            return spawnPoints.GetComponent<TowerAttackPoint>();
        }

        return null;
    }

    private TowerAttackAnimation ResolveAttackAnimation(Transform projectileSpawnPoint)
    {
        TowerAttackAnimation animation = null;

        if (attackPoint != null && attackPoint.AttackAnimation != null)
        {
            return attackPoint.AttackAnimation;
        }

        if (projectileSpawnPoint != null)
        {
            animation = projectileSpawnPoint.GetComponent<TowerAttackAnimation>();

            if (animation == null)
            {
                animation = projectileSpawnPoint.GetComponentInChildren<TowerAttackAnimation>(true);
            }

            if (animation == null)
            {
                Animator spawnAnimator = projectileSpawnPoint.GetComponent<Animator>();
                if (spawnAnimator == null)
                {
                    spawnAnimator = projectileSpawnPoint.GetComponentInChildren<Animator>(true);
                }

                if (spawnAnimator != null)
                {
                    animation = spawnAnimator.GetComponent<TowerAttackAnimation>();
                    if (animation == null)
                    {
                        animation = spawnAnimator.gameObject.AddComponent<TowerAttackAnimation>();
                    }

                    animation.Initialize(spawnAnimator);
                }
            }
        }

        if (animation == null)
        {
            animation = GetComponentInChildren<TowerAttackAnimation>(true);
        }

        if (animation == null)
        {
            Animator childAnimator = GetComponentInChildren<Animator>(true);
            if (childAnimator != null)
            {
                animation = childAnimator.GetComponent<TowerAttackAnimation>();
                if (animation == null)
                {
                    animation = childAnimator.gameObject.AddComponent<TowerAttackAnimation>();
                }

                animation.Initialize(childAnimator);
            }
        }

        return animation;
    }

    private void ClearTarget()
    {
        attackTarget = null;
        attackTargetEnemy = null;
        attackTargetHp = null;
        aimController.SetTarget(null);
    }

    private void ResolveAttackProfileController()
    {
        attackProfileController = null;
        MonoBehaviour[] behaviours = GetComponents<MonoBehaviour>();
        for (int i = 0; i < behaviours.Length; i++)
        {
            if (behaviours[i] is ITowerAttackProfileController controller)
            {
                attackProfileController = controller;
                return;
            }
        }
    }

    private void BindAttackProfileController()
    {
        if (attackProfileController == null)
        {
            return;
        }

        attackProfileController.ProfileChanged -= HandleAttackProfileChanged;
        attackProfileController.ProfileChanged += HandleAttackProfileChanged;
    }

    private void UnbindAttackProfileController()
    {
        if (attackProfileController != null)
        {
            attackProfileController.ProfileChanged -= HandleAttackProfileChanged;
        }
    }

    private void HandleAttackProfileChanged()
    {
        if (towerData == null)
        {
            return;
        }

        CancelAttacks();
        attackTimingPolicy.Reset();
        ConfigureStatsForLevel(currentLevel);
        StatsChanged?.Invoke(this);
        InfoChanged?.Invoke(this);

        if (isActiveAndEnabled && hasSetup)
        {
            ChangeState(WeaponState.SearchTarget);
        }
    }

    private void OnDisable()
    {
        CancelAttacks();
        audioResponder.Unbind();
        UnbindAttackProfileController();
    }

    private void OnEnable()
    {
        if (hasSetup)
        {
            audioResponder.Bind(this);
            BindAttackProfileController();
            ClearTarget();
            ChangeState(WeaponState.SearchTarget);
        }
    }
}


