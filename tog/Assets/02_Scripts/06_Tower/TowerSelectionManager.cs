using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
public class TowerSelectionManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private TowerSelectionPresentationController presentationController;
    [SerializeField] private Camera targetCamera;
    [SerializeField] private GameCursorController cursorController;
    [SerializeField] private CameraPanController cameraPanController;
    [SerializeField] private TowerSpawner towerSpawner;
    [SerializeField] private ObjectDetector objectDetector;
    [SerializeField] private StageGameplayInputGate inputGate;
    [SerializeField] private GameAudioService audioService;

    [Header("Empty Click")]
    [SerializeField] private bool clearSelectionOnEmptyClick = true;
    [SerializeField] private LayerMask selectableTowerMask = ~0;
    [Min(1)]
    [SerializeField] private int hitBufferSize = 8;

    [Header("Hover")]
    [SerializeField] private bool showTowerHoverCursor = true;

    private ISelectableTower selectedTower;
    private Collider2D[] hitBuffer;
    private ContactFilter2D contactFilter;
    private bool isRequestingHoverCursor;

    public event Action<ISelectableTower> SelectionChanged;

    public ISelectableTower SelectedTower => selectedTower;
    public bool HasSelection => selectedTower != null;

    private void Awake()
    {
        EnsureBuffer();
        RebuildContactFilter();
        ResolveCamera();
        ResolveOptionalReferences();
        ResolvePresentationController();
        presentationController?.Initialize(this);
    }

    private void OnDisable()
    {
        ClearHoverCursor();
        ClearSelection();
    }

    private void OnValidate()
    {
        hitBufferSize = Mathf.Max(1, hitBufferSize);
    }

    private void Update()
    {
        ResolveOptionalReferences();
        RefreshHoverCursor();

        if (selectedTower != null &&
            (selectedTower.TowerGameObject == null || selectedTower.TowerGameObject.activeInHierarchy == false))
        {
            ClearSelection();
        }

        if (clearSelectionOnEmptyClick == false ||
            inputGate != null && inputGate.BlocksWorldInput ||
            Mouse.current == null ||
            Mouse.current.leftButton.wasPressedThisFrame == false)
        {
            return;
        }

        Vector2 pointerPosition = Mouse.current.position.ReadValue();
        if (TrySelectFromPointer(pointerPosition))
        {
            return;
        }

        TryClearSelectionFromPointer(pointerPosition);
    }

    public void Select(ISelectableTower tower)
    {
        if (tower == null)
        {
            ClearSelection();
            return;
        }

        UnsubscribeSelectedTower();
        selectedTower?.OnDeselected();
        selectedTower = tower;
        selectedTower.InfoChanged -= HandleSelectedTowerStatsChanged;
        selectedTower.InfoChanged += HandleSelectedTowerStatsChanged;
        selectedTower.OnSelected();
        presentationController?.Show(tower);
        SetPurchaseSelectionBlocked(true);
        SelectionChanged?.Invoke(selectedTower);
    }

    public void ClearSelection()
    {
        bool hadSelection = selectedTower != null;

        UnsubscribeSelectedTower();
        selectedTower?.OnDeselected();
        selectedTower = null;
        presentationController?.Hide();
        SetPurchaseSelectionBlocked(false);

        if (hadSelection)
        {
            SelectionChanged?.Invoke(null);
        }
    }

    public bool TryClearSelectionFromPointer(Vector2 screenPosition)
    {
        bool hasAnySelection = selectedTower != null || towerSpawner != null && towerSpawner.SelectedTowerData != null;
        if (hasAnySelection == false ||
            inputGate != null && inputGate.BlocksWorldInput ||
            IsPointerOverUI() ||
            IsCameraSelectionBlocked() ||
            TryGetTowerUnderPointer(screenPosition, out _) ||
            objectDetector != null && objectDetector.TryGetAvailablePlacementTileUnderPointer(screenPosition, out _))
        {
            return false;
        }

        ClearAllSelections(true);
        return true;
    }

    public bool TrySelectFromPointer(Vector2 screenPosition)
    {
        if (inputGate != null && inputGate.BlocksWorldInput || IsPointerOverUI() || IsCameraSelectionBlocked())
        {
            return false;
        }

        if (TryGetTowerUnderPointer(screenPosition, out ISelectableTower tower) == false)
        {
            return false;
        }

        Select(tower);
        return true;
    }

    public void RefreshSelectedTower()
    {
        if (selectedTower == null)
        {
            ClearSelection();
            return;
        }

        presentationController?.Show(selectedTower);
        SetPurchaseSelectionBlocked(true);
    }

    public void ClearAllSelections(bool playSound)
    {
        bool hadSelection = selectedTower != null || towerSpawner != null && towerSpawner.SelectedTowerData != null;
        ClearSelection();
        towerSpawner?.ClearSelectedTowerData();

        if (hadSelection && playSound)
        {
            audioService?.PlayUI(SoundId.TowerDeselect);
        }
    }

    private bool TryGetTowerUnderPointer(Vector2 screenPosition, out ISelectableTower tower)
    {
        tower = null;
        EnsureBuffer();

        if (ResolveCamera() == false)
        {
            return false;
        }

        RebuildContactFilter();

        Vector2 worldPoint = ScreenToWorldPoint(screenPosition);
        int hitCount = Physics2D.OverlapPoint(worldPoint, contactFilter, hitBuffer);
        float bestSort = float.NegativeInfinity;
        float bestDistanceSqr = float.PositiveInfinity;

        for (int i = 0; i < hitCount; i++)
        {
            Collider2D hit = hitBuffer[i];
            if (hit == null)
            {
                continue;
            }

            ISelectableTower candidateTower = ResolveTowerFromHit(hit);
            if (candidateTower == null ||
                candidateTower.TowerGameObject == null ||
                candidateTower.TowerGameObject.activeInHierarchy == false)
            {
                continue;
            }

            float sortValue = GetTowerSortValue(candidateTower);
            float distanceSqr = ((Vector2)candidateTower.TowerTransform.position - worldPoint).sqrMagnitude;

            if (sortValue > bestSort ||
                Mathf.Approximately(sortValue, bestSort) && distanceSqr < bestDistanceSqr)
            {
                bestSort = sortValue;
                bestDistanceSqr = distanceSqr;
                tower = candidateTower;
            }
        }

        ClearHitBuffer(hitCount);
        return tower != null;
    }

    private bool ResolveCamera()
    {
        if (targetCamera != null)
        {
            return true;
        }

        targetCamera = Camera.main;
        return targetCamera != null;
    }

    private void ResolveOptionalReferences()
    {
        if (cursorController == null)
        {
            cursorController = FindFirstObjectByType<GameCursorController>();
        }

        if (cameraPanController == null)
        {
            cameraPanController = FindFirstObjectByType<CameraPanController>();
        }
    }

    private void RefreshHoverCursor()
    {
        if (showTowerHoverCursor == false || cursorController == null || Mouse.current == null)
        {
            ClearHoverCursor();
            return;
        }

        if (IsPointerOverUI())
        {
            ClearHoverCursor();
            return;
        }

        if (IsCameraSelectionBlocked())
        {
            ClearHoverCursor();
            return;
        }

        bool pointerOverTower = TryGetTowerUnderPointer(Mouse.current.position.ReadValue(), out _);
        if (pointerOverTower)
        {
            cursorController.RequestCursor(GameCursorType.Interaction, this);
            isRequestingHoverCursor = true;
            return;
        }

        ClearHoverCursor();
    }

    private void ClearHoverCursor()
    {
        if (isRequestingHoverCursor == false)
        {
            return;
        }

        if (cursorController != null)
        {
            cursorController.ClearCursorRequest(this);
        }

        isRequestingHoverCursor = false;
    }

    private void HandleSelectedTowerStatsChanged(ISelectableTower tower)
    {
        if (tower != selectedTower)
        {
            return;
        }

        RefreshSelectedTower();
    }

    private void SetPurchaseSelectionBlocked(bool isBlocked)
    {
        towerSpawner?.SetPurchaseSelectionBlocked(isBlocked);
    }

    private void ResolvePresentationController()
    {
        if (presentationController != null)
        {
            return;
        }

        presentationController = GetComponent<TowerSelectionPresentationController>();
    }

    private void UnsubscribeSelectedTower()
    {
        if (selectedTower != null)
        {
            selectedTower.InfoChanged -= HandleSelectedTowerStatsChanged;
        }
    }

    private Vector2 ScreenToWorldPoint(Vector2 screenPosition)
    {
        float distanceToWorldPlane = 0f - targetCamera.transform.position.z;
        Vector3 worldPosition = targetCamera.ScreenToWorldPoint(
            new Vector3(screenPosition.x, screenPosition.y, distanceToWorldPlane));

        return worldPosition;
    }

    private bool IsPointerOverUI()
    {
        return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
    }

    private bool IsCameraSelectionBlocked()
    {
        return cameraPanController != null &&
               (cameraPanController.IsDragging || cameraPanController.IsPanButtonHeld);
    }

    private ISelectableTower ResolveTowerFromHit(Collider2D hit)
    {
        TowerSelectionHitbox hitbox = hit.GetComponentInParent<TowerSelectionHitbox>();
        if (hitbox != null && hitbox.SelectionTarget != null)
        {
            return hitbox.SelectionTarget;
        }

        _02_Scripts._06_Tower.TowerPanelClick panelClick = hit.GetComponentInParent<_02_Scripts._06_Tower.TowerPanelClick>();
        return panelClick != null ? panelClick.TowerWeapon : null;
    }

    private float GetTowerSortValue(ISelectableTower tower)
    {
        if (tower == null || tower.TowerGameObject == null)
        {
            return 0f;
        }

        SpriteRenderer[] renderers = tower.TowerGameObject.GetComponentsInChildren<SpriteRenderer>(true);
        int bestSortingOrder = int.MinValue;
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] != null && renderers[i].sortingOrder > bestSortingOrder)
            {
                bestSortingOrder = renderers[i].sortingOrder;
            }
        }

        return bestSortingOrder == int.MinValue ? 0f : bestSortingOrder;
    }

    private void EnsureBuffer()
    {
        if (hitBuffer == null || hitBuffer.Length != hitBufferSize)
        {
            hitBuffer = new Collider2D[hitBufferSize];
        }
    }

    private void RebuildContactFilter()
    {
        contactFilter = new ContactFilter2D
        {
            useLayerMask = true,
            useTriggers = true
        };

        contactFilter.SetLayerMask(selectableTowerMask);
    }

    private void ClearHitBuffer(int hitCount)
    {
        int count = Mathf.Min(hitCount, hitBuffer.Length);
        for (int i = 0; i < count; i++)
        {
            hitBuffer[i] = null;
        }
    }
}
