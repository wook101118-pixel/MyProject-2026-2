using System.Collections.Generic;
using UnityEngine;

public interface IHealthBarSpawner
{
    HealthBarViewer Spawn(
        IHealthValueProvider provider,
        Transform target,
        bool overrideOffset,
        Vector3 screenOffset);

    HealthBarViewer SpawnForSpriteBounds(
        IHealthValueProvider provider,
        Transform target,
        SpriteRenderer spriteRenderer);

    HealthBarViewer Spawn(
        IHealthValueProvider provider,
        Transform target,
        SpriteRenderer spriteRenderer);
}

public sealed class HealthBarSpawner : IHealthBarSpawner
{
    private GameObject healthBarPrefab;
    private Transform canvasTransform;
    private Camera worldCamera;
    private readonly Dictionary<Transform, HealthBarViewer> activeViewers =
        new Dictionary<Transform, HealthBarViewer>();

    public void Initialize(GameObject prefab, Transform canvas, Camera camera)
    {
        healthBarPrefab = prefab;
        canvasTransform = canvas;
        worldCamera = camera;
    }

    public HealthBarViewer Spawn(
        IHealthValueProvider provider,
        Transform target,
        bool overrideOffset = false,
        Vector3 screenOffset = default)
    {
        if (TryCreateHealthBar(provider, target, out GameObject healthBarObject,
                out SliderPositionAutoSetter positionSetter, out HealthBarViewer viewer) == false)
        {
            return null;
        }

        if (positionSetter != null)
        {
            if (overrideOffset)
            {
                positionSetter.Setup(target, worldCamera, screenOffset);
            }
            else
            {
                positionSetter.Setup(target, worldCamera);
            }
        }

        viewer.Setup(provider);
        activeViewers[target] = viewer;
        return viewer;
    }

    public HealthBarViewer SpawnForSpriteBounds(
        IHealthValueProvider provider,
        Transform target,
        SpriteRenderer spriteRenderer)
    {
        if (TryCreateHealthBar(provider, target, out GameObject healthBarObject,
                out SliderPositionAutoSetter positionSetter, out HealthBarViewer viewer) == false)
        {
            return null;
        }

        if (positionSetter != null)
        {
            positionSetter.SetupForSpriteBounds(target, worldCamera, spriteRenderer);
        }

        viewer.Setup(provider);
        activeViewers[target] = viewer;
        return viewer;
    }

    public HealthBarViewer Spawn(
        IHealthValueProvider provider,
        Transform target,
        SpriteRenderer spriteRenderer)
    {
        return SpawnForSpriteBounds(provider, target, spriteRenderer);
    }

    private bool TryCreateHealthBar(
        IHealthValueProvider provider,
        Transform target,
        out GameObject healthBarObject,
        out SliderPositionAutoSetter positionSetter,
        out HealthBarViewer viewer)
    {
        healthBarObject = null;
        positionSetter = null;
        viewer = null;

        if (provider == null ||
            target == null ||
            healthBarPrefab == null ||
            canvasTransform == null ||
            worldCamera == null)
        {
            return false;
        }

        CloseExistingViewer(target);
        healthBarObject = Object.Instantiate(healthBarPrefab, canvasTransform, false);
        healthBarObject.transform.localScale = Vector3.one;
        positionSetter = healthBarObject.GetComponent<SliderPositionAutoSetter>();
        viewer = healthBarObject.GetComponent<HealthBarViewer>();
        if (viewer != null)
        {
            return true;
        }

        Object.Destroy(healthBarObject);
        healthBarObject = null;
        positionSetter = null;
        return false;
    }

    private void CloseExistingViewer(Transform target)
    {
        if (activeViewers.TryGetValue(target, out HealthBarViewer viewer))
        {
            if (viewer != null)
            {
                viewer.Close();
            }

            activeViewers.Remove(target);
        }
    }
}
