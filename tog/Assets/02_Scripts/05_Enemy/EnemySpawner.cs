using System.Collections;
using System.Collections.Generic;
using System;
using _02_Scripts._01_Datas;
using _02_Scripts._05_Enemy;
using UnityEngine;

public class EnemySpawner : MonoBehaviour, IStagePathProvider, IStagePathIdProvider
{
    [SerializeField] private GameObject hpSliderPrefab;
    [SerializeField] private Transform canvasTransform;
    [SerializeField] private Camera worldCamera;
    [SerializeField] private PlayerHP playerHp;
    [SerializeField] private PlayerGold playerGold;
    [SerializeField] private Transform[] wayPoints;
    [Tooltip("Optional typed paths. When empty, legacy wayPoints remains Ground/path 0.")]
    [SerializeField] private StagePathDefinition[] stagePaths;

    [Header("Manual References")]
    [SerializeField] private PoolManager poolManager;
    [SerializeField] private GameAudioService audioService;
    [SerializeField] private BossIntroSpawnCoordinator bossIntroCoordinator;
    [SerializeField] private TowerSpawner towerSpawner;
    [SerializeField] private GameTimeController gameTimeController;
    [SerializeField] private _02_Scripts._03_Manager.WaveManager waveManager;
    [SerializeField] private bool waitForBossIntroBeforeNextSpawn = true;

    private List<Enemy> enemyList;
    private int activeSpawnRoutineCount;
    private bool hasStartedAnyWave;
    private bool waveClearNotified;
    private bool defeatMusicPlayed;
    private readonly EnemySpawnService spawnService = new EnemySpawnService();
    private readonly HealthBarSpawner healthBarSpawner = new HealthBarSpawner();
    private readonly EnemyRewardHandler rewardHandler = new EnemyRewardHandler();
    private readonly EnemyBaseDamageHandler baseDamageHandler = new EnemyBaseDamageHandler();
    private readonly EnemyAudioResponder audioResponder = new EnemyAudioResponder();

    public IReadOnlyList<Enemy> EnemyList => enemyList;
    public int ActiveSpawnRoutineCount => activeSpawnRoutineCount;
    public bool HasActiveWaveWork => activeSpawnRoutineCount > 0 || (enemyList != null && enemyList.Count > 0);
    public IHealthBarSpawner HealthBars => healthBarSpawner;
    public TowerSpawner TowerSpawner => towerSpawner;
    public GameTimeController GameTimeController => gameTimeController;
    public _02_Scripts._03_Manager.WaveManager WaveManager => waveManager;
    public int PathCount => HasTypedPaths ? stagePaths.Length : IsPathValid(wayPoints) ? 1 : 0;
    public event Action WaveCleared;
    public event Action WaveSpawnCompleted;
    public event Action<Enemy> EnemySpawned;
    public event Action<Enemy> EnemyKilled;
    public event Action<Enemy> EnemyReachedBase;
    public event Action BaseDefeated;

    public bool TryGetPath(int pathIndex, out IReadOnlyList<Transform> points)
    {
        points = null;
        if (HasTypedPaths)
        {
            if (pathIndex < 0 || pathIndex >= stagePaths.Length || stagePaths[pathIndex] == null ||
                stagePaths[pathIndex].IsValid == false)
            {
                return false;
            }

            points = stagePaths[pathIndex].WayPoints;
            return true;
        }

        if (pathIndex != 0 || IsPathValid(wayPoints) == false)
        {
            return false;
        }

        points = wayPoints;
        return true;
    }

    public bool TryGetPath(StagePathId pathId, out IReadOnlyList<Transform> points)
    {
        points = null;
        if (HasTypedPaths)
        {
            for (int i = 0; i < stagePaths.Length; i++)
            {
                StagePathDefinition definition = stagePaths[i];
                if (definition == null || definition.Id != pathId || definition.IsValid == false)
                {
                    continue;
                }

                points = definition.WayPoints;
                return true;
            }

            return false;
        }

        return pathId == StagePathId.Ground && TryGetPath(0, out points);
    }

    private void Awake()
    {
        enemyList = new List<Enemy>();
        InitializeServices();
    }

    private void OnEnable()
    {
        InitializeServices();
    }

    public void StartWave(WaveInfo waveInfo)
    {
        TryStartWave(waveInfo);
    }

    public bool TryStartWave(WaveInfo waveInfo)
    {
        if (waveInfo == null)
        {
            return false;
        }

        if (TryResolvePath(waveInfo.PathId, out Transform[] spawnPath) == false)
        {
            Debug.LogWarning(
                $"{nameof(EnemySpawner)} cannot start {waveInfo.PathId}: its path is missing, contains nulls, or has fewer than two WayPoints.",
                this);
            return false;
        }

        hasStartedAnyWave = true;
        waveClearNotified = false;
        activeSpawnRoutineCount++;
        StartCoroutine(SpawnEnemy(waveInfo, spawnPath));
        return true;
    }

    private IEnumerator SpawnEnemy(WaveInfo waveInfo, Transform[] spawnPath)
    {
        bool spawnedEveryScheduledEnemy = false;
        try
        {
            for (int i = 0; i < waveInfo.MaxEnemyCount; i++)
            {
                EnemyData enemyData = waveInfo.GetRandomEnemy();
                BossIntroData bossIntroData = enemyData != null ? enemyData.BossIntroData : null;
                bool shouldStartPausedForIntro = bossIntroData != null && bossIntroData.HasValidBossId;

                if (spawnService.TrySpawn(
                        enemyData,
                        spawnPath,
                        waveInfo.PathId,
                        shouldStartPausedForIntro,
                        out Enemy enemy) == false)
                {
                    Debug.LogWarning($"{nameof(EnemySpawner)} failed to spawn an enemy for {waveInfo.PathId}.", this);
                    yield break;
                }

                enemyList.Add(enemy);
                healthBarSpawner.SpawnForSpriteBounds(
                    enemy.Health,
                    enemy.transform,
                    enemy.RootSpriteRenderer);
                audioResponder.PlaySpawn(enemy);
                EnemySpawned?.Invoke(enemy);

                bool introStarted = HandleBossIntroAfterSpawn(bossIntroData, enemy);
                if (introStarted && waitForBossIntroBeforeNextSpawn)
                {
                    while (bossIntroCoordinator != null && bossIntroCoordinator.IsPlaying)
                    {
                        yield return null;
                    }
                }

                if (i < waveInfo.MaxEnemyCount - 1)
                {
                    yield return new WaitForSeconds(waveInfo.SpawnTime);
                }
            }

            spawnedEveryScheduledEnemy = true;
        }
        finally
        {
            activeSpawnRoutineCount = Mathf.Max(0, activeSpawnRoutineCount - 1);
            if (spawnedEveryScheduledEnemy)
            {
                WaveSpawnCompleted?.Invoke();
            }

            TryNotifyWaveCleared();
        }
    }

    public void DestroyEnemy(EnemyDestroyType type, Enemy enemy, int gold, int damageToPlayer)
    {
        if (enemy == null) return;

        enemyList.Remove(enemy);

        if (type == EnemyDestroyType.Arrive)
        {
            bool baseDefeated = baseDamageHandler.ApplyBaseDamage(damageToPlayer);
            audioResponder.PlayBaseReached();
            EnemyReachedBase?.Invoke(enemy);

            if (baseDefeated && defeatMusicPlayed == false)
            {
                defeatMusicPlayed = true;
                audioResponder.PlayDefeat();
                BaseDefeated?.Invoke();
            }
        }
        else if (type == EnemyDestroyType.Kill)
        {
            if (rewardHandler.TryGrantKillReward(gold))
            {
                audioResponder.PlayGoldReward();
            }

            EnemyKilled?.Invoke(enemy);
        }

        spawnService.Release(enemy);
        TryNotifyWaveCleared();
    }

    public bool ApplyBaseAttackDamage(Enemy enemy, int damageToPlayer)
    {
        bool baseDefeated = baseDamageHandler.ApplyBaseDamage(damageToPlayer);
        audioResponder.PlayBaseReached();
        EnemyReachedBase?.Invoke(enemy);

        if (baseDefeated && defeatMusicPlayed == false)
        {
            defeatMusicPlayed = true;
            audioResponder.PlayDefeat();
            BaseDefeated?.Invoke();
        }

        return baseDefeated;
    }

    public void CompleteEnemyBaseInteraction(Enemy enemy)
    {
        if (enemy == null) return;

        enemyList.Remove(enemy);
        spawnService.Release(enemy);
        TryNotifyWaveCleared();
    }

    private void InitializeServices()
    {
        Camera healthBarCamera = worldCamera;
        if (healthBarCamera == null && canvasTransform != null)
        {
            Canvas canvas = canvasTransform.GetComponentInParent<Canvas>();
            healthBarCamera = canvas != null && canvas.worldCamera != null ? canvas.worldCamera : Camera.main;
        }

        spawnService.Initialize(this, poolManager, audioService);
        healthBarSpawner.Initialize(hpSliderPrefab, canvasTransform, healthBarCamera);
        rewardHandler.Initialize(playerGold);
        baseDamageHandler.Initialize(playerHp);
        audioResponder.Initialize(audioService);
    }

    private bool TryResolvePath(StagePathId pathId, out Transform[] path)
    {
        path = null;
        if (TryGetPath(pathId, out IReadOnlyList<Transform> points) == false || points == null || points.Count < 2)
        {
            return false;
        }

        path = points as Transform[];
        if (path == null)
        {
            path = new Transform[points.Count];
            for (int i = 0; i < points.Count; i++)
            {
                path[i] = points[i];
            }
        }

        return IsPathValid(path);
    }

    private bool HasTypedPaths => stagePaths != null && stagePaths.Length > 0;

    private static bool IsPathValid(Transform[] path)
    {
        if (path == null || path.Length < 2)
        {
            return false;
        }

        for (int i = 0; i < path.Length; i++)
        {
            if (path[i] == null)
            {
                return false;
            }
        }

        return true;
    }

    private void OnValidate()
    {
        if (HasTypedPaths == false)
        {
            return;
        }

        HashSet<StagePathId> ids = new HashSet<StagePathId>();
        for (int i = 0; i < stagePaths.Length; i++)
        {
            StagePathDefinition definition = stagePaths[i];
            if (definition == null || definition.IsValid == false)
            {
                Debug.LogWarning($"{nameof(EnemySpawner)} stagePaths[{i}] needs at least two non-null WayPoints.", this);
                continue;
            }

            if (ids.Add(definition.Id) == false)
            {
                Debug.LogWarning($"{nameof(EnemySpawner)} has duplicate path id {definition.Id}.", this);
            }
        }
    }

    private bool HandleBossIntroAfterSpawn(BossIntroData bossIntroData, Enemy enemy)
    {
        if (bossIntroData == null || enemy == null)
        {
            return false;
        }

        if (bossIntroCoordinator == null)
        {
            enemy.ResumeAfterIntro();
            return false;
        }

        BossIntroRequest request = new BossIntroRequest(bossIntroData, enemy.gameObject);
        return bossIntroCoordinator.HandleSpawnedBoss(request, enemy);
    }

    private void TryNotifyWaveCleared()
    {
        if (waveClearNotified || hasStartedAnyWave == false || activeSpawnRoutineCount > 0)
        {
            return;
        }

        if (enemyList != null && enemyList.Count > 0)
        {
            return;
        }

        waveClearNotified = true;
        WaveCleared?.Invoke();
    }
}
