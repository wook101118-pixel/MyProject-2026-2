using UnityEngine;
using UnityEngine.EventSystems;

public enum TowerPlacementFailureReason
{
    None,
    InputBlocked,
    MissingDetector,
    MissingTowerSpawner,
    NoPlacementTarget,
    CannotBuildHere,
    InstallFailed
}

public readonly struct TowerPlacementDetectionResult
{
    public TowerPlacementDetectionResult(
        bool hasPlacementTarget,
        Transform placementTransform,
        Vector3 placementPosition,
        TowerPlacementFailureReason failureReason)
    {
        HasPlacementTarget = hasPlacementTarget;
        PlacementTransform = placementTransform;
        PlacementPosition = placementPosition;
        FailureReason = failureReason;
    }

    public bool HasPlacementTarget { get; }
    public Transform PlacementTransform { get; }
    public Vector3 PlacementPosition { get; }
    public TowerPlacementFailureReason FailureReason { get; }

    public static TowerPlacementDetectionResult Success(Transform placementTransform)
    {
        Vector3 placementPosition = placementTransform != null ? placementTransform.position : Vector3.zero;
        return new TowerPlacementDetectionResult(
            placementTransform != null,
            placementTransform,
            placementPosition,
            placementTransform != null ? TowerPlacementFailureReason.None : TowerPlacementFailureReason.NoPlacementTarget
        );
    }

    public static TowerPlacementDetectionResult Failure(TowerPlacementFailureReason reason)
    {
        return new TowerPlacementDetectionResult(false, null, Vector3.zero, reason);
    }
}

public readonly struct TowerPlacementValidationResult
{
    public TowerPlacementValidationResult(
        bool canPlace,
        Transform placementTransform,
        TowerPlacementFailureReason failureReason)
    {
        CanPlace = canPlace;
        PlacementTransform = placementTransform;
        FailureReason = failureReason;
    }

    public bool CanPlace { get; }
    public Transform PlacementTransform { get; }
    public TowerPlacementFailureReason FailureReason { get; }
}

public sealed class PlacementInputBlocker
{
    private CameraPanController cameraPanController;
    private bool blockPlacementOverUI;
    private bool blockWhileCameraDragging;

    public void Configure(
        CameraPanController panController,
        bool blockOverUI,
        bool blockDragging)
    {
        cameraPanController = panController;
        blockPlacementOverUI = blockOverUI;
        blockWhileCameraDragging = blockDragging;
    }

    public bool IsPointerOverUI()
    {
        if (blockPlacementOverUI == false)
        {
            return false;
        }

        EventSystem currentEventSystem = EventSystem.current;
        return currentEventSystem != null && currentEventSystem.IsPointerOverGameObject();
    }

    public bool IsCameraDragging()
    {
        return blockWhileCameraDragging &&
               cameraPanController != null &&
               cameraPanController.IsDragging;
    }

    public bool ShouldCancelPlacement(
        bool pressStarted,
        bool pressStartedOverUI,
        bool pressStartedWhileCameraDragging)
    {
        return pressStarted == false ||
               pressStartedOverUI ||
               pressStartedWhileCameraDragging ||
               IsCameraDragging() ||
               IsPointerOverUI();
    }
}

public sealed class TowerPlacementValidator
{
    public TowerPlacementValidationResult Validate(
        TowerPlacementDetectionResult detectionResult,
        TowerSpawner towerSpawner)
    {
        if (detectionResult.HasPlacementTarget == false)
        {
            return new TowerPlacementValidationResult(
                false,
                null,
                detectionResult.FailureReason == TowerPlacementFailureReason.None
                    ? TowerPlacementFailureReason.NoPlacementTarget
                    : detectionResult.FailureReason
            );
        }

        if (towerSpawner == null)
        {
            return new TowerPlacementValidationResult(
                false,
                detectionResult.PlacementTransform,
                TowerPlacementFailureReason.MissingTowerSpawner
            );
        }

        if (towerSpawner.CanSpawnTower(detectionResult.PlacementTransform) == false)
        {
            return new TowerPlacementValidationResult(
                false,
                detectionResult.PlacementTransform,
                TowerPlacementFailureReason.CannotBuildHere
            );
        }

        return new TowerPlacementValidationResult(
            true,
            detectionResult.PlacementTransform,
            TowerPlacementFailureReason.None
        );
    }
}

public sealed class TowerInstaller
{
    public bool TryInstall(TowerPlacementValidationResult validationResult, TowerSpawner towerSpawner)
    {
        if (validationResult.CanPlace == false ||
            validationResult.PlacementTransform == null ||
            towerSpawner == null)
        {
            return false;
        }

        return towerSpawner.TrySpawnTower(validationResult.PlacementTransform);
    }
}

public sealed class TowerPlacementController
{
    private readonly TowerPlacementValidator validator = new TowerPlacementValidator();
    private readonly TowerInstaller installer = new TowerInstaller();

    public bool TryPlace(
        Vector2 screenPosition,
        PlacementTargetDetector2D detector,
        TowerSpawner towerSpawner,
        out TowerPlacementFailureReason failureReason)
    {
        failureReason = TowerPlacementFailureReason.None;

        if (detector == null)
        {
            failureReason = TowerPlacementFailureReason.MissingDetector;
            return false;
        }

        if (detector.TryDetect(screenPosition, out TowerPlacementDetectionResult detectionResult) == false)
        {
            failureReason = detectionResult.FailureReason;
            return false;
        }

        TowerPlacementValidationResult validationResult = validator.Validate(detectionResult, towerSpawner);
        if (validationResult.CanPlace == false)
        {
            failureReason = validationResult.FailureReason;
            return false;
        }

        if (installer.TryInstall(validationResult, towerSpawner))
        {
            return true;
        }

        failureReason = TowerPlacementFailureReason.InstallFailed;
        return false;
    }
}
