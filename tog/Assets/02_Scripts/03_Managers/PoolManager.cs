using System.Collections.Generic;
using UnityEngine;

public interface IMonsterPool
{
    GameObject Get(MonsterType monsterType, GameObject prefab);
    public void Release(MonsterType monsterType, GameObject instance);
}

public class PoolManager : MonoBehaviour, IMonsterPool
{
    [Header("Pool Settings")]
    [SerializeField] private int maxInactiveCountPerMonsterType = 10;

    [Header("Manual References")]
    [SerializeField] private Transform inactiveRoot;

    private readonly Dictionary<MonsterType, Queue<GameObject>> pools = new Dictionary<MonsterType, Queue<GameObject>>();

    private void Awake()
    {
        EnsureInactiveRoot();
    }

    public GameObject Get(MonsterType monsterType, GameObject prefab)
    {
        if (prefab == null)
        {
            Debug.LogWarning($"{nameof(PoolManager)} cannot spawn {monsterType} because prefab is missing.");
            return null;
        }

        Queue<GameObject> pool = GetPool(monsterType);

        while (pool.Count > 0)
        {
            GameObject instance = pool.Dequeue();
            if (instance == null) continue;

            instance.transform.SetParent(null);
            instance.SetActive(true);
            Debug.Log("Pop");
            return instance;
        }

        return Instantiate(prefab);
    }

    public void Release(MonsterType monsterType, GameObject instance)
    {
        if (instance == null) return;

        Queue<GameObject> pool = GetPool(monsterType);
        RemoveDestroyedInstances(pool);

        if (pool.Contains(instance))
        {
            return;
        }

        if (maxInactiveCountPerMonsterType <= 0 || pool.Count >= maxInactiveCountPerMonsterType)
        {
            Destroy(instance);
            return;
        }

        EnsureInactiveRoot();
        instance.SetActive(false);
        instance.transform.SetParent(inactiveRoot, false);
        pool.Enqueue(instance);
        Debug.Log("Push");
    }

    private Queue<GameObject> GetPool(MonsterType monsterType)
    {
        if (pools.TryGetValue(monsterType, out Queue<GameObject> pool))
        {
            return pool;
        }

        pool = new Queue<GameObject>();
        pools.Add(monsterType, pool);
        return pool;
    }

    private void RemoveDestroyedInstances(Queue<GameObject> pool)
    {
        int count = pool.Count;

        for (int i = 0; i < count; i++)
        {
            GameObject instance = pool.Dequeue();
            if (instance != null)
            {
                pool.Enqueue(instance);
            }
        }
    }

    private void EnsureInactiveRoot()
    {
        if (inactiveRoot != null) return;

        GameObject root = new GameObject("Inactive Monster Pool");
        root.transform.SetParent(transform, false);
        inactiveRoot = root.transform;
    }
}
