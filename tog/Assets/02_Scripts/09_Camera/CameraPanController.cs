using UnityEngine;
using UnityEngine.EventSystems;

[DisallowMultipleComponent]
public class CameraPanController : MonoBehaviour
{
    [Header("Camera")]
    [Tooltip("Orthographic camera to move.")]
    [SerializeField] private Camera targetCamera;

    [Header("Input")]
    [Tooltip("Reads middle mouse button and pointer position.")]
    [SerializeField] private CameraDragInputReader dragInputReader;

    [Tooltip("Do not start camera drag when the pointer is over UI.")]
    [SerializeField] private bool blockDragOverUI = true;

    [Header("Movement")]
    [Tooltip("Multiplier applied to world-space drag delta.")]
    [Min(0f)]
    [SerializeField] private float panSensitivity = 1f;

    [Tooltip("Invert camera movement direction if the drag feels backward.")]
    [SerializeField] private bool invertDragDirection;

    [Tooltip("When disabled, wheel zoom input is blocked while the middle button drag is active.")]
    [SerializeField] private bool allowZoomWhileDragging = true;

    [Header("Bounds")]
    [Tooltip("Optional limiter that clamps the final camera position.")]
    [SerializeField] private CameraBoundsLimiter boundsLimiter;

    [Header("Zoom Integration")]
    [Tooltip("Optional zoom controller used for zoom event clamping and temporary input blocking.")]
    [SerializeField] private OrthographicZoomController zoomController;

    private Vector3 lastPointerWorldPosition;
    private bool hasLastPointerWorldPosition;
    private bool isDragging;
    private bool subscribedToZoom;
    private bool warnedMissingCamera;
    private bool warnedMissingInput;
    private bool warnedPerspectiveCamera;

    public bool IsDragging => isDragging;
    public bool IsPanButtonHeld => dragInputReader != null && dragInputReader.IsPanButtonPressed;

    private void Reset()
    {
        targetCamera = GetComponent<Camera>();
        dragInputReader = GetComponent<CameraDragInputReader>();
        boundsLimiter = GetComponent<CameraBoundsLimiter>();
        zoomController = GetComponent<OrthographicZoomController>();
    }

    private void Awake()
    {
        ResolveReferences();
        ValidateSettings();
    }

    private void OnEnable()
    {
        ResolveReferences();
        SubscribeToZoom();
    }

    private void OnDisable()
    {
        CancelDrag();
        UnsubscribeFromZoom();
    }

    private void Update()
    {
        if (targetCamera == null)
        {
            WarnMissingCamera();
            return;
        }

        if (targetCamera.orthographic == false)
        {
            WarnPerspectiveCamera();
            return;
        }

        if (dragInputReader == null)
        {
            StopDragging();
            WarnMissingInput();
            return;
        }

        dragInputReader.RefreshInputState();

        if (dragInputReader.DragStarted)
        {
            TryBeginDrag();
            return;
        }

        if (isDragging == false)
        {
            hasLastPointerWorldPosition = false;
            return;
        }

        if (dragInputReader.DragCanceled || dragInputReader.Dragging == false)
        {
            StopDragging();
            return;
        }

        ContinueDrag();
    }

    private void TryBeginDrag()
    {
        if (blockDragOverUI && IsPointerOverUI())
        {
            return;
        }

        if (IsPointerInsideScreen(dragInputReader.PointerPosition) == false)
        {
            return;
        }

        isDragging = true;
        SetZoomInputBlockedIfNeeded(true);
        CapturePointerWorldPosition(dragInputReader.PointerPosition);
    }

    private void ContinueDrag()
    {
        Vector2 pointerPosition = dragInputReader.PointerPosition;

        if (IsPointerInsideScreen(pointerPosition) == false)
        {
            hasLastPointerWorldPosition = false;
            return;
        }

        Vector3 currentPointerWorldPosition = GetPointerWorldPosition(pointerPosition);

        if (hasLastPointerWorldPosition == false)
        {
            lastPointerWorldPosition = currentPointerWorldPosition;
            hasLastPointerWorldPosition = true;
            return;
        }

        Vector3 worldDelta = lastPointerWorldPosition - currentPointerWorldPosition;

        if (invertDragDirection)
        {
            worldDelta = -worldDelta;
        }

        worldDelta *= panSensitivity;
        worldDelta.z = 0f;

        Vector3 cameraPosition = targetCamera.transform.position;
        Vector3 desiredPosition = new Vector3(
            cameraPosition.x + worldDelta.x,
            cameraPosition.y + worldDelta.y,
            cameraPosition.z);

        targetCamera.transform.position = ClampCameraPosition(desiredPosition);
        CapturePointerWorldPosition(pointerPosition);
    }

    private void StopDragging()
    {
        isDragging = false;
        hasLastPointerWorldPosition = false;
        SetZoomInputBlockedIfNeeded(false);
    }

    private void CancelDrag()
    {
        if (dragInputReader != null)
        {
            dragInputReader.ResetState();
        }

        StopDragging();
    }

    private void CapturePointerWorldPosition(Vector2 pointerPosition)
    {
        lastPointerWorldPosition = GetPointerWorldPosition(pointerPosition);
        hasLastPointerWorldPosition = true;
    }

    private Vector3 GetPointerWorldPosition(Vector2 pointerPosition)
    {
        float cameraDepthToWorldPlane = Mathf.Abs(targetCamera.transform.position.z);
        Vector3 screenPosition = new Vector3(pointerPosition.x, pointerPosition.y, cameraDepthToWorldPlane);
        return targetCamera.ScreenToWorldPoint(screenPosition);
    }

    private Vector3 ClampCameraPosition(Vector3 desiredPosition)
    {
        return boundsLimiter != null ? boundsLimiter.ClampPosition(desiredPosition, targetCamera) : desiredPosition;
    }

    private void HandleZoomChanged(float normalizedZoom)
    {
        if (targetCamera == null)
        {
            return;
        }

        targetCamera.transform.position = ClampCameraPosition(targetCamera.transform.position);
    }

    private void SetZoomInputBlockedIfNeeded(bool blocked)
    {
        if (zoomController == null || allowZoomWhileDragging)
        {
            return;
        }

        zoomController.SetZoomInputBlocked(blocked);
    }

    private bool IsPointerOverUI()
    {
        EventSystem currentEventSystem = EventSystem.current;
        return currentEventSystem != null && currentEventSystem.IsPointerOverGameObject();
    }

    private bool IsPointerInsideScreen(Vector2 pointerPosition)
    {
        return pointerPosition.x >= 0f &&
               pointerPosition.y >= 0f &&
               pointerPosition.x <= Screen.width &&
               pointerPosition.y <= Screen.height;
    }

    private void ResolveReferences()
    {
        if (targetCamera == null)
        {
            targetCamera = GetComponent<Camera>();
        }

        if (targetCamera == null)
        {
            targetCamera = Camera.main;
        }

        if (dragInputReader == null)
        {
            dragInputReader = GetComponent<CameraDragInputReader>();
        }

        if (boundsLimiter == null)
        {
            boundsLimiter = GetComponent<CameraBoundsLimiter>();
        }

        if (zoomController == null)
        {
            zoomController = GetComponent<OrthographicZoomController>();
        }
    }

    private void SubscribeToZoom()
    {
        if (zoomController == null)
        {
            return;
        }

        zoomController.ZoomChanged -= HandleZoomChanged;
        zoomController.ZoomChanged += HandleZoomChanged;
        subscribedToZoom = true;
    }

    private void UnsubscribeFromZoom()
    {
        if (subscribedToZoom && zoomController != null)
        {
            zoomController.ZoomChanged -= HandleZoomChanged;
        }

        subscribedToZoom = false;
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (hasFocus == false)
        {
            CancelDrag();
        }
    }

    private void ValidateSettings()
    {
        panSensitivity = Mathf.Max(0f, panSensitivity);
    }

    private void WarnMissingCamera()
    {
        if (warnedMissingCamera) return;

        Debug.LogWarning($"{nameof(CameraPanController)} on {name} needs an orthographic Target Camera.", this);
        warnedMissingCamera = true;
    }

    private void WarnMissingInput()
    {
        if (warnedMissingInput) return;

        Debug.LogWarning($"{nameof(CameraPanController)} on {name} needs a CameraDragInputReader.", this);
        warnedMissingInput = true;
    }

    private void WarnPerspectiveCamera()
    {
        if (warnedPerspectiveCamera) return;

        Debug.LogWarning($"{nameof(CameraPanController)} on {name} only supports orthographic cameras.", this);
        warnedPerspectiveCamera = true;
    }

    private void OnValidate()
    {
        ValidateSettings();
    }
}
