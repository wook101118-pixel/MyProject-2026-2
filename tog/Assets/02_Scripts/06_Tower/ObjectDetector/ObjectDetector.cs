using UnityEngine;

[DisallowMultipleComponent]
public class ObjectDetector : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private TowerSpawner towerSpawner;
    [SerializeField] private StageGameplayInputGate inputGate;
    [SerializeField] private GameAudioService audioService;

    [Header("Input")]
    [SerializeField] private PlacementInputReader inputReader = new PlacementInputReader();

    [Header("Detection")]
    [SerializeField] private PlacementTargetDetector2D targetDetector = new PlacementTargetDetector2D();

    [Header("Placement Flow")]
    [SerializeField] private TowerPlacementClickController clickController = new TowerPlacementClickController();

    private bool warnedMissingTowerSpawner;
    private readonly TowerPlacementValidator placementValidator = new TowerPlacementValidator();

    private void Awake()
    {
        ResolveReferences();
        targetDetector.Initialize(this);
    }

    private void OnEnable()
    {
        ResolveReferences();
        targetDetector.Initialize(this);
        clickController.Initialize(this, inputReader, targetDetector, towerSpawner, inputGate, audioService);
        inputReader.Enable(this);
    }

    private void OnDisable()
    {
        inputReader.Disable();
        clickController.Disable();
    }

    private void Update()
    {
        inputReader.Tick();
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (hasFocus)
        {
            return;
        }

        inputReader.ResetState();
        clickController.ResetState();
    }

    public bool TryGetBuildableTileUnderPointer(Vector2 screenPosition, out Transform tileTransform)
    {
        tileTransform = null;

        if (targetDetector.TryDetect(screenPosition, out TowerPlacementDetectionResult detectionResult) == false)
        {
            return false;
        }

        TowerPlacementValidationResult validationResult = placementValidator.Validate(detectionResult, towerSpawner);
        if (validationResult.FailureReason == TowerPlacementFailureReason.MissingTowerSpawner)
        {
            WarnMissingTowerSpawner();
        }

        if (validationResult.CanPlace == false)
        {
            return false;
        }

        tileTransform = validationResult.PlacementTransform;
        return true;
    }

    public bool TryGetAvailablePlacementTileUnderPointer(Vector2 screenPosition, out Transform tileTransform)
    {
        tileTransform = null;
        if (targetDetector.TryGetPlacementTarget(screenPosition, out Transform detectedTransform) == false)
        {
            return false;
        }

        Tile tile = detectedTransform != null ? detectedTransform.GetComponent<Tile>() : null;
        if (tile == null || tile.IsBuildTower)
        {
            return false;
        }

        tileTransform = detectedTransform;
        return true;
    }

    private void ResolveReferences()
    {
        if (towerSpawner == null)
        {
            WarnMissingTowerSpawner();
        }
    }

    private void WarnMissingTowerSpawner()
    {
        if (warnedMissingTowerSpawner)
        {
            return;
        }

        Debug.LogWarning($"{nameof(ObjectDetector)} on {name} needs a TowerSpawner reference.", this);
        warnedMissingTowerSpawner = true;
    }

    private void OnValidate()
    {
        inputReader?.OnValidate();
        targetDetector?.OnValidate();
    }
}
