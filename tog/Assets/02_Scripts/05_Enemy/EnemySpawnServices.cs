using _02_Scripts._01_Datas;
using _02_Scripts._05_Enemy;
using UnityEngine;

public sealed class EnemySpawnService
{
    private EnemySpawner enemySpawner;
    private PoolManager poolManager;
    private GameAudioService audioService;
    private bool warnedMissingPoolManager;

    public void Initialize(
        EnemySpawner spawner,
        PoolManager pool,
        GameAudioService audio)
    {
        enemySpawner = spawner;
        poolManager = pool;
        audioService = audio;
    }

    public bool TrySpawn(EnemyData enemyData, out Enemy enemy)
    {
        return TrySpawn(enemyData, null, StagePathId.Ground, false, out enemy);
    }

    public bool TrySpawn(EnemyData enemyData, bool startPausedForIntro, out Enemy enemy)
    {
        return TrySpawn(enemyData, null, StagePathId.Ground, startPausedForIntro, out enemy);
    }

    public bool TrySpawn(
        EnemyData enemyData,
        Transform[] wayPoints,
        StagePathId pathId,
        bool startPausedForIntro,
        out Enemy enemy)
    {
        enemy = null;

        if (enemyData == null || enemyData.EnemyPrefab == null)
        {
            return false;
        }

        GameObject enemyObject = CreateEnemyObject(enemyData);
        if (enemyObject == null)
        {
            return false;
        }

        enemy = enemyObject.GetComponent<Enemy>();
        if (enemy == null)
        {
            Release(enemyData.MonsterType, enemyObject);
            return false;
        }

        enemy.Setup(enemySpawner, wayPoints, enemyData, audioService, pathId, startPausedForIntro);
        return true;
    }

    public void Release(Enemy enemy)
    {
        if (enemy == null)
        {
            return;
        }

        Release(enemy.MonsterType, enemy.gameObject);
    }

    private GameObject CreateEnemyObject(EnemyData enemyData)
    {
        if (poolManager != null)
        {
            return poolManager.Get(enemyData.MonsterType, enemyData.EnemyPrefab);
        }

        WarnMissingPoolManager("Enemy will be instantiated without pooling.");
        return Object.Instantiate(enemyData.EnemyPrefab);
    }

    private void Release(MonsterType monsterType, GameObject enemyObject)
    {
        if (enemyObject == null)
        {
            return;
        }

        if (poolManager != null)
        {
            poolManager.Release(monsterType, enemyObject);
            return;
        }

        WarnMissingPoolManager("Enemy will be destroyed instead of pooled.");
        Object.Destroy(enemyObject);
    }

    private void WarnMissingPoolManager(string detail)
    {
        if (warnedMissingPoolManager)
        {
            return;
        }

        Debug.LogWarning($"{nameof(EnemySpawner)} has no PoolManager reference. {detail}");
        warnedMissingPoolManager = true;
    }
}

public sealed class EnemyRewardHandler
{
    private PlayerGold playerGold;

    public void Initialize(PlayerGold gold)
    {
        playerGold = gold;
    }

    public bool TryGrantKillReward(int gold)
    {
        if (playerGold == null || gold <= 0)
        {
            return false;
        }

        playerGold.CurrentGold += gold;
        return true;
    }
}

public sealed class EnemyBaseDamageHandler
{
    private PlayerHP playerHp;

    public void Initialize(PlayerHP hp)
    {
        playerHp = hp;
    }

    public bool ApplyBaseDamage(int damage)
    {
        if (playerHp == null)
        {
            return false;
        }

        playerHp.TakeDamage(damage);
        return playerHp.CurrentHp <= 0f;
    }
}

public sealed class EnemyAudioResponder
{
    private GameAudioService audioService;

    public void Initialize(GameAudioService audio)
    {
        audioService = audio;
    }

    public void PlaySpawn(Enemy enemy)
    {
        if (enemy == null)
        {
            return;
        }

        audioService?.PlayWorld(SoundId.EnemySpawn, enemy.transform.position);
    }

    public void PlayBaseReached()
    {
        audioService?.PlayImportant(SoundId.EnemyReachBase);
    }

    public void PlayDefeat()
    {
        audioService?.PlayBGM(SoundId.DefeatMusic);
    }

    public void PlayGoldReward()
    {
        audioService?.PlayUI(SoundId.GoldGain);
    }
}
