using System.Collections.Generic;
using _02_Scripts._05_Enemy;
using UnityEngine;

[DisallowMultipleComponent]
public class SoldierSpawnController : MonoBehaviour
{
    [SerializeField] private Transform inactiveRoot;

    private readonly Dictionary<GameObject, Queue<SoldierUnit>> pools = new Dictionary<GameObject, Queue<SoldierUnit>>();

    public SoldierUnit Spawn(
        ISoldierDeploymentOwner owner,
        int slotIndex,
        BarracksLevelData levelData,
        EnemySpawner enemySpawner,
        Vector2 spawnPosition)
    {
        if (levelData == null || levelData.SoldierPrefab == null || levelData.SoldierData == null)
        {
            return null;
        }

        SoldierUnit soldier = Get(levelData.SoldierPrefab, spawnPosition);
        if (soldier == null)
        {
            return null;
        }

        soldier.Initialize(
            owner,
            slotIndex,
            levelData.SoldierData,
            enemySpawner,
            spawnPosition,
            levelData.SoldierAnimatorController,
            levelData.SoldierIdleSprite);

        return soldier;
    }

    public SoldierUnit Spawn(
        ISoldierDeploymentOwner owner,
        int slotIndex,
        GameObject soldierPrefab,
        SoldierData soldierData,
        EnemySpawner enemySpawner,
        Vector2 spawnPosition,
        RuntimeAnimatorController animatorController,
        Sprite idleSprite)
    {
        if (owner == null || soldierPrefab == null || soldierData == null)
        {
            return null;
        }

        SoldierUnit soldier = Get(soldierPrefab, spawnPosition);
        if (soldier == null)
        {
            return null;
        }

        soldier.Initialize(
            owner,
            slotIndex,
            soldierData,
            enemySpawner,
            spawnPosition,
            animatorController,
            idleSprite);
        return soldier;
    }

    public void Release(SoldierUnit soldier, SoldierDespawnReason reason)
    {
        if (soldier == null)
        {
            return;
        }

        GameObject sourcePrefab = SoldierPoolIdentity.GetSourcePrefab(soldier.gameObject);
        soldier.OnReturnedToPool();

        if (reason == SoldierDespawnReason.TowerSold ||
            reason == SoldierDespawnReason.TowerDestroyed ||
            reason == SoldierDespawnReason.SceneCleanup)
        {
            Destroy(soldier.gameObject);
            return;
        }

        if (sourcePrefab == null)
        {
            Destroy(soldier.gameObject);
            return;
        }

        EnsureInactiveRoot();
        soldier.gameObject.SetActive(false);
        soldier.transform.SetParent(inactiveRoot, false);
        GetPool(sourcePrefab).Enqueue(soldier);
    }

    private SoldierUnit Get(GameObject prefab, Vector2 position)
    {
        Queue<SoldierUnit> pool = GetPool(prefab);
        while (pool.Count > 0)
        {
            SoldierUnit soldier = pool.Dequeue();
            if (soldier == null)
            {
                continue;
            }

            soldier.transform.SetParent(null);
            soldier.transform.position = new Vector3(position.x, position.y, soldier.transform.position.z);
            soldier.gameObject.SetActive(true);
            return soldier;
        }

        GameObject instance = Instantiate(prefab, new Vector3(position.x, position.y, 0f), Quaternion.identity);
        SoldierPoolIdentity.SetSourcePrefab(instance, prefab);
        SoldierUnit newSoldier = instance.GetComponent<SoldierUnit>();
        if (newSoldier == null)
        {
            newSoldier = instance.AddComponent<SoldierUnit>();
        }

        return newSoldier;
    }

    private Queue<SoldierUnit> GetPool(GameObject prefab)
    {
        if (pools.TryGetValue(prefab, out Queue<SoldierUnit> pool))
        {
            return pool;
        }

        pool = new Queue<SoldierUnit>();
        pools.Add(prefab, pool);
        return pool;
    }

    private void EnsureInactiveRoot()
    {
        if (inactiveRoot != null)
        {
            return;
        }

        GameObject root = new GameObject("Inactive Barracks Soldier Pool");
        root.transform.SetParent(transform, false);
        inactiveRoot = root.transform;
    }
}

public sealed class SoldierPoolIdentity : MonoBehaviour
{
    [SerializeField] private GameObject sourcePrefab;

    public static GameObject GetSourcePrefab(GameObject instance)
    {
        if (instance == null)
        {
            return null;
        }

        SoldierPoolIdentity identity = instance.GetComponent<SoldierPoolIdentity>();
        return identity != null ? identity.sourcePrefab : null;
    }

    public static void SetSourcePrefab(GameObject instance, GameObject prefab)
    {
        if (instance == null)
        {
            return;
        }

        SoldierPoolIdentity identity = instance.GetComponent<SoldierPoolIdentity>();
        if (identity == null)
        {
            identity = instance.AddComponent<SoldierPoolIdentity>();
        }

        identity.sourcePrefab = prefab;
    }
}
