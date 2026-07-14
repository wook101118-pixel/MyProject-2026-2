using System.Collections.Generic;
using _02_Scripts._05_Enemy;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class BarracksBlockadeController : MonoBehaviour
{
    private readonly List<SoldierUnit> soldierBuffer = new List<SoldierUnit>(3);
    private readonly List<BlockadeCandidate> candidateBuffer = new List<BlockadeCandidate>();
    private readonly HashSet<Enemy> waitingEnemies = new HashSet<Enemy>();
    private readonly HashSet<Enemy> desiredWaitingEnemies = new HashSet<Enemy>();
    private readonly HashSet<Enemy> seenCandidates = new HashSet<Enemy>();
    private readonly List<Enemy> releaseBuffer = new List<Enemy>();
    private readonly List<Enemy> arrivalCleanupBuffer = new List<Enemy>();
    private readonly Dictionary<Enemy, ArrivalStamp> arrivalStamps = new Dictionary<Enemy, ArrivalStamp>();

    private BarracksTower owner;
    private EnemySpawner enemySpawner;
    private SoldierData soldierData;
    private float nextCheckTime;
    private long nextArrivalSequence;
    private bool initialized;

    public int WaitingEnemyCount => waitingEnemies.Count;

    public void Initialize(BarracksTower barracksOwner, EnemySpawner spawner, SoldierData data)
    {
        ReleaseAllWaiting();
        owner = barracksOwner;
        enemySpawner = spawner;
        soldierData = data;
        nextCheckTime = 0f;
        initialized = owner != null && enemySpawner != null && soldierData != null;
    }

    public void ApplyData(SoldierData data)
    {
        soldierData = data;
        RequestImmediateRefresh(true);
    }

    public void RequestImmediateRefresh(bool releaseCurrentWaits = false)
    {
        if (releaseCurrentWaits)
        {
            ReleaseAllWaiting();
        }

        nextCheckTime = 0f;
    }

    public void ReleaseAllWaiting()
    {
        foreach (Enemy enemy in waitingEnemies)
        {
            enemy?.ReleaseBarracksQueueWait(this);
        }

        waitingEnemies.Clear();
        desiredWaitingEnemies.Clear();
        candidateBuffer.Clear();
        arrivalStamps.Clear();
        seenCandidates.Clear();
    }

    private void Update()
    {
        if (initialized == false || Time.time < nextCheckTime)
        {
            return;
        }

        float interval = soldierData != null ? soldierData.BlockadeCheckInterval : 0.1f;
        nextCheckTime = Time.time + interval;
        RefreshBlockade();
    }

    private void RefreshBlockade()
    {
        if (owner == null ||
            enemySpawner == null ||
            soldierData == null ||
            owner.IsAvailableForSoldiers == false ||
            enemySpawner.EnemyList == null)
        {
            ReleaseAllWaiting();
            return;
        }

        soldierBuffer.Clear();
        owner.CollectBlockadeSoldiers(soldierBuffer);
        if (soldierBuffer.Count == 0)
        {
            ReleaseAllWaiting();
            return;
        }

        candidateBuffer.Clear();
        seenCandidates.Clear();
        float maxInfluenceDistance = soldierData.ActivityRange + soldierData.BlockadeRadius;
        float maxInfluenceDistanceSqr = maxInfluenceDistance * maxInfluenceDistance;

        IReadOnlyList<Enemy> enemies = enemySpawner.EnemyList;
        for (int i = 0; i < enemies.Count; i++)
        {
            Enemy enemy = enemies[i];
            if (IsQueueCandidate(enemy) == false ||
                enemy.TryGetPathProgress(out float enemyProgress, out Vector2 forwardDirection) == false)
            {
                continue;
            }

            float nearestDefenseGap = Mathf.Infinity;
            Vector2 enemyPosition = enemy.transform.position;
            for (int soldierIndex = 0; soldierIndex < soldierBuffer.Count; soldierIndex++)
            {
                SoldierUnit soldier = soldierBuffer[soldierIndex];
                Vector2 soldierPosition = soldier.transform.position;
                Vector2 enemyToSoldier = soldierPosition - enemyPosition;
                if (Vector2.Dot(enemyToSoldier, forwardDirection) <= 0.01f ||
                    enemyToSoldier.sqrMagnitude > maxInfluenceDistanceSqr ||
                    enemy.TryProjectPathProgress(soldierPosition, out float soldierProgress) == false)
                {
                    continue;
                }

                float defenseGap = soldierProgress - enemyProgress;
                if (defenseGap > 0f && defenseGap < nearestDefenseGap)
                {
                    nearestDefenseGap = defenseGap;
                }
            }

            if (float.IsInfinity(nearestDefenseGap) || nearestDefenseGap > maxInfluenceDistance)
            {
                continue;
            }

            long arrivalSequence = GetArrivalSequence(enemy);
            candidateBuffer.Add(new BlockadeCandidate(enemy, enemyProgress, nearestDefenseGap, arrivalSequence));
            seenCandidates.Add(enemy);
        }

        CleanupArrivalStamps();
        candidateBuffer.Sort(CompareCandidates);
        desiredWaitingEnemies.Clear();

        int waitingRank = 0;
        for (int i = 0; i < candidateBuffer.Count; i++)
        {
            BlockadeCandidate candidate = candidateBuffer[i];
            float holdDistance = soldierData.BlockadeRadius + soldierData.WaitingSpacing * waitingRank;
            if (candidate.DefenseGap > holdDistance)
            {
                continue;
            }

            if (candidate.Enemy.TryWaitAtBarracksBlockade(this))
            {
                desiredWaitingEnemies.Add(candidate.Enemy);
                waitingRank++;
            }
        }

        releaseBuffer.Clear();
        foreach (Enemy enemy in waitingEnemies)
        {
            if (enemy == null || desiredWaitingEnemies.Contains(enemy) == false)
            {
                releaseBuffer.Add(enemy);
            }
        }

        for (int i = 0; i < releaseBuffer.Count; i++)
        {
            releaseBuffer[i]?.ReleaseBarracksQueueWait(this);
        }

        waitingEnemies.Clear();
        foreach (Enemy enemy in desiredWaitingEnemies)
        {
            waitingEnemies.Add(enemy);
        }
    }

    private static bool IsQueueCandidate(Enemy enemy)
    {
        return enemy != null &&
               enemy.gameObject.activeInHierarchy &&
               enemy.State == EnemyState.Moving &&
               enemy.IsAlive &&
               enemy.CanBeBlocked &&
               enemy.IsFlying == false &&
               enemy.IsReservedByBarracks == false &&
               enemy.IsBlockedByBarracks == false;
    }

    private long GetArrivalSequence(Enemy enemy)
    {
        int lifeVersion = enemy.Health != null ? enemy.Health.LifeVersion : 0;
        if (arrivalStamps.TryGetValue(enemy, out ArrivalStamp stamp) && stamp.LifeVersion == lifeVersion)
        {
            return stamp.Sequence;
        }

        long sequence = ++nextArrivalSequence;
        arrivalStamps[enemy] = new ArrivalStamp(lifeVersion, sequence);
        return sequence;
    }

    private void CleanupArrivalStamps()
    {
        arrivalCleanupBuffer.Clear();
        foreach (KeyValuePair<Enemy, ArrivalStamp> pair in arrivalStamps)
        {
            if (pair.Key == null || seenCandidates.Contains(pair.Key) == false)
            {
                arrivalCleanupBuffer.Add(pair.Key);
            }
        }

        for (int i = 0; i < arrivalCleanupBuffer.Count; i++)
        {
            arrivalStamps.Remove(arrivalCleanupBuffer[i]);
        }
    }

    private static int CompareCandidates(BlockadeCandidate left, BlockadeCandidate right)
    {
        int progressComparison = right.PathProgress.CompareTo(left.PathProgress);
        if (progressComparison != 0)
        {
            return progressComparison;
        }

        return left.ArrivalSequence.CompareTo(right.ArrivalSequence);
    }

    private void OnDisable()
    {
        ReleaseAllWaiting();
    }

    private readonly struct BlockadeCandidate
    {
        public BlockadeCandidate(Enemy enemy, float pathProgress, float defenseGap, long arrivalSequence)
        {
            Enemy = enemy;
            PathProgress = pathProgress;
            DefenseGap = defenseGap;
            ArrivalSequence = arrivalSequence;
        }

        public Enemy Enemy { get; }
        public float PathProgress { get; }
        public float DefenseGap { get; }
        public long ArrivalSequence { get; }
    }

    private readonly struct ArrivalStamp
    {
        public ArrivalStamp(int lifeVersion, long sequence)
        {
            LifeVersion = lifeVersion;
            Sequence = sequence;
        }

        public int LifeVersion { get; }
        public long Sequence { get; }
    }
}
