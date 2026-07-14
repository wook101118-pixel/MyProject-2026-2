using System;
using UnityEngine;

public interface IProjectileImpactVisual
{
    void Initialize(float size);
}

public static class ProjectileImpactVisualSpawner
{
    public static event Action<GameObject, GameObject> VisualSpawned;

    public static GameObject Spawn(GameObject prefab, Vector3 position, float size)
    {
        if (prefab == null || size <= 0f)
        {
            return null;
        }

        GameObject instance = UnityEngine.Object.Instantiate(prefab, position, Quaternion.identity);
        MonoBehaviour[] behaviours = instance.GetComponents<MonoBehaviour>();
        for (int i = 0; i < behaviours.Length; i++)
        {
            if (behaviours[i] is IProjectileImpactVisual visual)
            {
                visual.Initialize(size);
                VisualSpawned?.Invoke(prefab, instance);
                return instance;
            }
        }

        Debug.LogWarning($"{prefab.name} needs a component implementing {nameof(IProjectileImpactVisual)}.", instance);
        UnityEngine.Object.Destroy(instance);
        return null;
    }
}
