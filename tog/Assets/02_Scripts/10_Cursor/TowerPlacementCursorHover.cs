using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
public class TowerPlacementCursorHover : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameCursorController cursorController;
    [SerializeField] private ObjectDetector objectDetector;
    [SerializeField] private CameraPanController cameraPanController;

    [Header("Blocking")]
    [Tooltip("Do not show Cursor_02 while the pointer is over UI.")]
    [SerializeField] private bool blockWhenPointerOverUI = true;

    [Tooltip("Deprecated. Kept for existing scene data; hover must still combine with middle-button drag for Cursor_03.")]
    [SerializeField] private bool blockWhileCameraDragging = true;

    private bool isRequestingCursor;
    private GameCursorType requestedCursorType;
    private bool warnedMissingCursorController;
    private bool warnedMissingObjectDetector;

    private void Reset()
    {
        objectDetector = GetComponent<ObjectDetector>();
    }

    private void Awake()
    {
        ValidateReferences();
    }

    private void OnDisable()
    {
        ClearHoverRequest();
    }

    private void OnDestroy()
    {
        ClearHoverRequest();
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (hasFocus == false)
        {
            ClearHoverRequest();
        }
    }

    private void Update()
    {
        if (cursorController == null)
        {
            ValidateReferences();
            ClearHoverRequest();
            return;
        }

        ValidateReferences();
        RefreshCursor(IsPointerOverTowerPlacement(), IsMiddleMouseHeld());
    }

    private bool IsPointerOverTowerPlacement()
    {
        if (objectDetector == null || ShouldBlockTowerPlacementHover()) return false;
        
        Vector2 pointerPosition = ReadPointerPosition();
        return objectDetector.TryGetBuildableTileUnderPointer(pointerPosition, out _);
    }

    private bool ShouldBlockTowerPlacementHover()
    {
        _ = blockWhileCameraDragging;

        if (blockWhenPointerOverUI == false)
        {
            return false;
        }

        EventSystem currentEventSystem = EventSystem.current;
        return currentEventSystem != null && currentEventSystem.IsPointerOverGameObject();
    }

    private bool IsMiddleMouseHeld()
    {
        return cameraPanController != null && cameraPanController.IsPanButtonHeld;
    }

    private Vector2 ReadPointerPosition()
    {
        if (Mouse.current != null)
        {
            return Mouse.current.position.ReadValue();
        }

        return Input.mousePosition;
    }

    private void RefreshCursor(bool isPointerOverTowerPlacement, bool isMiddleMouseHeld)
    {
        if (isPointerOverTowerPlacement && isMiddleMouseHeld)
        {
            RequestCursor(GameCursorType.InteractionBlocked);
            return;
        }

        if (isPointerOverTowerPlacement || isMiddleMouseHeld)
        {
            RequestCursor(GameCursorType.Interaction);
            return;
        }

        ClearHoverRequest();
    }

    private void RequestCursor(GameCursorType cursorType)
    {
        if (isRequestingCursor && requestedCursorType == cursorType)
        {
            return;
        }

        cursorController.RequestCursor(cursorType, this);
        requestedCursorType = cursorType;
        isRequestingCursor = true;
    }

    private void ClearHoverRequest()
    {
        if (isRequestingCursor == false)
        {
            return;
        }

        if (cursorController != null)
        {
            cursorController.ClearCursorRequest(this);
        }

        isRequestingCursor = false;
        requestedCursorType = GameCursorType.Default;
    }

    private void ValidateReferences()
    {
        if (objectDetector == null)
        {
            objectDetector = GetComponent<ObjectDetector>();
        }

        if (cursorController == null)
        {
            WarnMissingCursorController();
        }

        if (objectDetector == null)
        {
            WarnMissingObjectDetector();
        }
    }

    private void WarnMissingCursorController()
    {
        if (warnedMissingCursorController)
        {
            return;
        }

        Debug.LogWarning($"{nameof(TowerPlacementCursorHover)} on {name} needs a GameCursorController reference.", this);
        warnedMissingCursorController = true;
    }

    private void WarnMissingObjectDetector()
    {
        if (warnedMissingObjectDetector)
        {
            return;
        }

        Debug.LogWarning($"{nameof(TowerPlacementCursorHover)} on {name} needs an ObjectDetector reference.", this);
        warnedMissingObjectDetector = true;
    }
}
