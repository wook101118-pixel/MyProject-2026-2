using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class PlacementTargetDetector2D
{
    [Tooltip("Camera used to convert screen coordinates to world coordinates.")]
    [SerializeField] private Camera targetCamera;

    [Tooltip("Only Collider2D objects on these layers are considered placement tiles.")]
    [SerializeField] private LayerMask placementTileMask;

    [Tooltip("Maximum number of overlapping Collider2D results checked per detection.")]
    [Min(1)]
    [SerializeField] private int detectionBufferSize = 8;

    [Tooltip("Keep this enabled when placement tiles use trigger colliders.")]
    [SerializeField] private bool includeTriggerColliders = true;

    [Header("Debug")]
    [SerializeField] private bool logMissingReferences = true;
    [SerializeField] private bool logDetectionBufferFull = true;

    private readonly Dictionary<Collider2D, Transform> placementTransformCache = new Dictionary<Collider2D, Transform>();
    private Collider2D[] detectionBuffer;
    private ContactFilter2D contactFilter;
    private MonoBehaviour owner;
    private bool warnedMissingCamera;
    private bool warnedMissingLayerMask;

    public void Initialize(MonoBehaviour ownerContext)
    {
        owner = ownerContext;
        EnsureBuffer();
        ResolveCamera();
        RebuildContactFilter();
    }

    public bool TryGetPlacementTarget(Vector2 screenPosition, out Transform placementTransform)
    {
        placementTransform = null;

        EnsureBuffer();

        if (ResolveCamera() == false)
        {
            return false;
        }

        if (placementTileMask.value == 0)
        {
            WarnMissingLayerMask();
            return false;
        }

        RebuildContactFilter();

        Vector2 worldPoint = ScreenToWorldPoint(screenPosition);
        int hitCount = Physics2D.OverlapPoint(worldPoint, contactFilter, detectionBuffer);

        WarnIfBufferFull(hitCount);

        for (int i = 0; i < hitCount; i++)
        {
            Collider2D candidate = detectionBuffer[i];
            if (candidate == null)
            {
                continue;
            }

            if (TryGetPlacementTransform(candidate, out placementTransform))
            {
                ClearDetectionBuffer(hitCount);
                return true;
            }
        }

        ClearDetectionBuffer(hitCount);
        return false;
    }

    public bool TryDetect(Vector2 screenPosition, out TowerPlacementDetectionResult detectionResult)
    {
        if (TryGetPlacementTarget(screenPosition, out Transform placementTransform))
        {
            detectionResult = TowerPlacementDetectionResult.Success(placementTransform);
            return true;
        }

        detectionResult = TowerPlacementDetectionResult.Failure(TowerPlacementFailureReason.NoPlacementTarget);
        return false;
    }

    public void OnValidate()
    {
        detectionBufferSize = Mathf.Max(1, detectionBufferSize);
    }

    private bool ResolveCamera()
    {
        if (targetCamera != null)
        {
            return true;
        }

        targetCamera = Camera.main;

        if (targetCamera != null)
        {
            return true;
        }

        WarnMissingCamera();
        return false;
    }

    private void EnsureBuffer()
    {
        detectionBufferSize = Mathf.Max(1, detectionBufferSize);

        if (detectionBuffer == null || detectionBuffer.Length != detectionBufferSize)
        {
            detectionBuffer = new Collider2D[detectionBufferSize];
        }
    }

    private void RebuildContactFilter()
    {
        contactFilter = new ContactFilter2D
        {
            useLayerMask = true,
            useTriggers = includeTriggerColliders
        };

        contactFilter.SetLayerMask(placementTileMask);
    }

    private Vector2 ScreenToWorldPoint(Vector2 screenPosition)
    {
        float distanceToWorldPlane = 0f - targetCamera.transform.position.z;
        Vector3 worldPosition = targetCamera.ScreenToWorldPoint(
            new Vector3(screenPosition.x, screenPosition.y, distanceToWorldPlane));

        return worldPosition;
    }

    private bool TryGetPlacementTransform(Collider2D candidate, out Transform placementTransform)
    {
        placementTransform = null;

        if (placementTransformCache.TryGetValue(candidate, out Transform cachedTransform))
        {
            placementTransform = cachedTransform;
            return placementTransform != null;
        }

        Tile tile = null;
        if (candidate.TryGetComponent(out Tile directTile))
        {
            tile = directTile;
        }
        else
        {
            tile = candidate.GetComponentInParent<Tile>();
        }

        if (tile == null)
        {
            placementTransformCache[candidate] = null;
            return false;
        }

        placementTransform = tile.transform;
        placementTransformCache[candidate] = placementTransform;
        return true;
    }

    private void ClearDetectionBuffer(int hitCount)
    {
        int count = Mathf.Min(hitCount, detectionBuffer.Length);
        for (int i = 0; i < count; i++)
        {
            detectionBuffer[i] = null;
        }
    }

    private void WarnMissingCamera()
    {
        if (logMissingReferences == false || warnedMissingCamera)
        {
            return;
        }

        Debug.LogWarning($"{nameof(PlacementTargetDetector2D)} needs a Target Camera or a Main Camera.", owner);
        warnedMissingCamera = true;
    }

    private void WarnMissingLayerMask()
    {
        if (logMissingReferences == false || warnedMissingLayerMask)
        {
            return;
        }

        Debug.LogWarning($"{nameof(PlacementTargetDetector2D)} needs a Placement Tile Mask.", owner);
        warnedMissingLayerMask = true;
    }

    private void WarnIfBufferFull(int hitCount)
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (logDetectionBufferFull && hitCount >= detectionBuffer.Length)
        {
            Debug.LogWarning(
                $"{nameof(PlacementTargetDetector2D)} filled its detection buffer. Increase Detection Buffer Size if placement clicks miss overlapped tiles.",
                owner);
        }
#endif
    }
}
