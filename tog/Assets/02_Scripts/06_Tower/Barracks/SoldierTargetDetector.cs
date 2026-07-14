using _02_Scripts._05_Enemy;
using UnityEngine;

[DisallowMultipleComponent]
public class SoldierTargetDetector : MonoBehaviour
{
    private float nextScanTime;

    public Enemy FindTarget(
        EnemySpawner enemySpawner,
        SoldierData data,
        Vector2 soldierPosition,
        Vector2 activityCenter)
    {
        if (enemySpawner == null || enemySpawner.EnemyList == null || data == null)
        {
            return null;
        }

        if (Time.time < nextScanTime)
        {
            return null;
        }

        nextScanTime = Time.time + data.TargetScanInterval;
        float detectionRangeSqr = data.DetectionRange * data.DetectionRange;
        float activityRangeSqr = data.ActivityRange * data.ActivityRange;
        float closestDistanceSqr = Mathf.Infinity;
        Enemy closestEnemy = null;

        for (int i = 0; i < enemySpawner.EnemyList.Count; i++)
        {
            Enemy enemy = enemySpawner.EnemyList[i];
            if (enemy == null ||
                enemy.gameObject.activeInHierarchy == false ||
                enemy.IsAlive == false ||
                enemy.IsFlying ||
                enemy.CanBeBlocked == false ||
                enemy.IsReservedByBarracks ||
                enemy.IsBlockedByBarracks)
            {
                continue;
            }

            Vector2 enemyPosition = enemy.transform.position;
            if ((enemyPosition - soldierPosition).sqrMagnitude > detectionRangeSqr)
            {
                continue;
            }

            if ((enemyPosition - activityCenter).sqrMagnitude > activityRangeSqr)
            {
                continue;
            }

            float distanceSqr = (enemyPosition - soldierPosition).sqrMagnitude;
            if (distanceSqr < closestDistanceSqr)
            {
                closestDistanceSqr = distanceSqr;
                closestEnemy = enemy;
            }
        }

        return closestEnemy;
    }

    public void ResetScanTimer()
    {
        nextScanTime = 0f;
    }
}
