using System;
using UnityEngine;

[Serializable]
public class TowerPlacementClickController
{
    [Tooltip("Optional. Used to block placement while middle-button camera dragging is active.")]
    [SerializeField] private CameraPanController cameraPanController;

    [Tooltip("Cancel placement when the press started over UI or ended over UI.")]
    [SerializeField] private bool blockPlacementOverUI = true;

    [Tooltip("Cancel placement while the camera is being panned.")]
    [SerializeField] private bool blockWhileCameraDragging = true;

    [Header("Debug")]
    [SerializeField] private bool logMissingReferences = true;

    private MonoBehaviour owner;
    private PlacementInputReader inputReader;
    private PlacementTargetDetector2D targetDetector;
    private TowerSpawner towerSpawner;
    private StageGameplayInputGate inputGate;
    private GameAudioService audioService;
    private readonly PlacementInputBlocker inputBlocker = new PlacementInputBlocker();
    private readonly TowerPlacementController placementController = new TowerPlacementController();
    private bool pressStarted;
    private bool pressStartedOverUI;
    private bool pressStartedWhileCameraDragging;
    private bool warnedMissingTowerSpawner;
    private bool warnedMissingTargetDetector;

    public void Initialize(
        MonoBehaviour ownerContext,
        PlacementInputReader input,
        PlacementTargetDetector2D detector,
        TowerSpawner spawner,
        StageGameplayInputGate gameplayInputGate,
        GameAudioService gameAudioService)
    {
        Disable();

        owner = ownerContext;
        inputReader = input;
        targetDetector = detector;
        towerSpawner = spawner;
        inputGate = gameplayInputGate;
        audioService = gameAudioService;
        inputBlocker.Configure(cameraPanController, blockPlacementOverUI, blockWhileCameraDragging);

        if (inputReader == null)
        {
            return;
        }

        inputReader.PressStarted += HandlePressStarted;
        inputReader.PressReleased += HandlePressReleased;
    }

    public void Disable()
    {
        if (inputReader != null)
        {
            inputReader.PressStarted -= HandlePressStarted;
            inputReader.PressReleased -= HandlePressReleased;
        }

        inputReader = null;
        targetDetector = null;
        towerSpawner = null;
        inputGate = null;
        audioService = null;
        owner = null;
        ResetState();
    }

    public void ResetState()
    {
        pressStarted = false;
        pressStartedOverUI = false;
        pressStartedWhileCameraDragging = false;
    }

    private void HandlePressStarted(Vector2 screenPosition)
    {
        if (inputGate != null && inputGate.BlocksWorldInput)
        {
            ResetState();
            return;
        }

        pressStarted = true;
        inputBlocker.Configure(cameraPanController, blockPlacementOverUI, blockWhileCameraDragging);
        pressStartedOverUI = inputBlocker.IsPointerOverUI();
        pressStartedWhileCameraDragging = inputBlocker.IsCameraDragging();
    }

    private void HandlePressReleased(Vector2 screenPosition)
    {
        if (inputGate != null && inputGate.BlocksWorldInput)
        {
            ResetState();
            return;
        }

        inputBlocker.Configure(cameraPanController, blockPlacementOverUI, blockWhileCameraDragging);
        bool shouldCancelPlacement = inputBlocker.ShouldCancelPlacement(
            pressStarted,
            pressStartedOverUI,
            pressStartedWhileCameraDragging
        );

        ResetState();

        if (shouldCancelPlacement)
        {
            return;
        }

        if (placementController.TryPlace(
                screenPosition,
                targetDetector,
                towerSpawner,
                out TowerPlacementFailureReason failureReason) == false)
        {
            WarnIfPlacementDependencyMissing(failureReason);
            if ((failureReason == TowerPlacementFailureReason.CannotBuildHere ||
                 failureReason == TowerPlacementFailureReason.InstallFailed) &&
                towerSpawner != null &&
                towerSpawner.SelectedTowerData != null)
            {
                audioService?.PlayUI(SoundId.InvalidTowerPlacement);
            }
        }
    }

    private void WarnIfPlacementDependencyMissing(TowerPlacementFailureReason failureReason)
    {
        if (failureReason == TowerPlacementFailureReason.MissingDetector)
        {
            WarnMissingTargetDetector();
        }
        else if (failureReason == TowerPlacementFailureReason.MissingTowerSpawner)
        {
            WarnMissingTowerSpawner();
        }
    }

    private void WarnMissingTowerSpawner()
    {
        if (logMissingReferences == false || warnedMissingTowerSpawner)
        {
            return;
        }

        Debug.LogWarning($"{nameof(TowerPlacementClickController)} needs a TowerSpawner reference.", owner);
        warnedMissingTowerSpawner = true;
    }

    private void WarnMissingTargetDetector()
    {
        if (logMissingReferences == false || warnedMissingTargetDetector)
        {
            return;
        }

        Debug.LogWarning($"{nameof(TowerPlacementClickController)} needs a PlacementTargetDetector2D reference.", owner);
        warnedMissingTargetDetector = true;
    }
}
