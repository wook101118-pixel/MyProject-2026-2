using System;
using UnityEngine;
using UnityEngine.EventSystems;

public interface IZoomValueSource
{
    float NormalizedZoom { get; }
    event Action<float> ZoomChanged;
}

[DisallowMultipleComponent]
public class OrthographicZoomController : MonoBehaviour, IZoomValueSource
{
    private const float SizeEpsilon = 0.0001f;
    private const float NormalizedEpsilon = 0.0001f;

    [Header("Camera")]
    [Tooltip("Orthographic camera controlled by this zoom component.")]
    [SerializeField] private Camera targetCamera;

    [Tooltip("Most zoomed-in orthographic size.")]
    [Min(0.01f)]
    [SerializeField] private float minimumOrthographicSize = 4f;

    [Tooltip("Most zoomed-out orthographic size. Set to 17 for the current gameplay scenes.")]
    [Min(0.01f)]
    [SerializeField] private float maximumOrthographicSize = 17f;

    [Tooltip("How much the target orthographic size changes per wheel step.")]
    [Min(0f)]
    [SerializeField] private float zoomSpeed = 1f;

    [Tooltip("Higher values make the camera reach the target zoom faster.")]
    [Min(0f)]
    [SerializeField] private float smoothSpeed = 10f;

    [Tooltip("Use unscaled time so zoom can still respond while Time.timeScale is 0.")]
    [SerializeField] private bool useUnscaledDeltaTime = true;

    [Header("Input")]
    [Tooltip("Reads mouse wheel or Input Action values. This component never edits camera or UI by itself.")]
    [SerializeField] private ZoomInputReader zoomInputReader;

    [Header("Pointer Zoom")]
    [Tooltip("Keep the world position under the mouse pointer anchored while zooming.")]
    [SerializeField] private bool zoomToPointer = true;

    [Tooltip("Ignore wheel zoom while the pointer is over UI.")]
    [SerializeField] private bool blockZoomOverUI = true;

    [Header("Bounds")]
    [Tooltip("Optional limiter that clamps the final camera position after zoom compensation.")]
    [SerializeField] private CameraBoundsLimiter boundsLimiter;

    private float currentOrthographicSize;
    private float targetOrthographicSize;
    private float lastNotifiedNormalizedZoom = -1f;
    private Vector2 zoomAnchorScreenPosition;
    private bool initialized;
    private bool warnedMissingCamera;
    private bool warnedMissingInput;
    private bool warnedPerspectiveCamera;
    private bool warnedMissingPointerInput;
    private bool zoomInputBlocked;
    private bool hasZoomAnchorScreenPosition;

    public event Action<float> ZoomChanged;

    public float NormalizedZoom { get; private set; }
    public float CurrentOrthographicSize => currentOrthographicSize;
    public float TargetOrthographicSize => targetOrthographicSize;
    public bool ZoomInputBlocked => zoomInputBlocked;

    private void Reset()
    {
        targetCamera = GetComponent<Camera>();
        zoomInputReader = GetComponent<ZoomInputReader>();
        boundsLimiter = GetComponent<CameraBoundsLimiter>();
    }

    private void Awake()
    {
        ResolveReferences();
        ValidateSettings();
        InitializeZoomFromCamera();
    }

    private void OnEnable()
    {
        if (initialized == false)
        {
            ResolveReferences();
            ValidateSettings();
            InitializeZoomFromCamera();
        }

        NotifyZoomChanged(true);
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

        HandleZoomInput();

        float deltaTime = useUnscaledDeltaTime ? Time.unscaledDeltaTime : Time.deltaTime;
        currentOrthographicSize = SmoothSize(currentOrthographicSize, targetOrthographicSize, deltaTime);

        if (Mathf.Abs(targetCamera.orthographicSize - currentOrthographicSize) > SizeEpsilon)
        {
            ApplyOrthographicSize(currentOrthographicSize);
        }

        ClearZoomAnchorIfSettled();

        UpdateNormalizedZoom();
        NotifyZoomChanged(false);
    }

    public void SetTargetOrthographicSize(float orthographicSize)
    {
        targetOrthographicSize = Mathf.Clamp(orthographicSize, minimumOrthographicSize, maximumOrthographicSize);
    }

    public void SetZoomInputBlocked(bool blocked)
    {
        zoomInputBlocked = blocked;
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

        if (zoomInputReader == null)
        {
            zoomInputReader = GetComponent<ZoomInputReader>();
        }

        if (boundsLimiter == null)
        {
            boundsLimiter = GetComponent<CameraBoundsLimiter>();
        }
    }

    private void InitializeZoomFromCamera()
    {
        if (targetCamera == null)
        {
            WarnMissingCamera();
            initialized = false;
            return;
        }

        if (targetCamera.orthographic == false)
        {
            WarnPerspectiveCamera();
            initialized = false;
            return;
        }

        currentOrthographicSize = Mathf.Clamp(
            targetCamera.orthographicSize,
            minimumOrthographicSize,
            maximumOrthographicSize);

        targetOrthographicSize = currentOrthographicSize;
        targetCamera.orthographicSize = currentOrthographicSize;
        UpdateNormalizedZoom();
        initialized = true;
    }

    private float SmoothSize(float current, float target, float deltaTime)
    {
        if (smoothSpeed <= 0f || deltaTime <= 0f)
        {
            return target;
        }

        float t = 1f - Mathf.Exp(-smoothSpeed * deltaTime);
        return Mathf.Lerp(current, target, t);
    }

    private void HandleZoomInput()
    {
        if (zoomInputBlocked)
        {
            return;
        }

        if (zoomInputReader == null)
        {
            WarnMissingInput();
            return;
        }

        float zoomInput = zoomInputReader.ReadZoomInput();
        if (Mathf.Abs(zoomInput) <= SizeEpsilon)
        {
            return;
        }

        if (blockZoomOverUI && IsPointerOverUI())
        {
            return;
        }

        float nextTargetSize = CalculateTargetOrthographicSize(zoomInput);
        if (Mathf.Abs(nextTargetSize - targetOrthographicSize) <= SizeEpsilon)
        {
            return;
        }

        targetOrthographicSize = nextTargetSize;
        CaptureZoomAnchorScreenPosition();
    }

    private float CalculateTargetOrthographicSize(float zoomInput)
    {
        return Mathf.Clamp(
            targetOrthographicSize - zoomInput * zoomSpeed,
            minimumOrthographicSize,
            maximumOrthographicSize);
    }

    private void CaptureZoomAnchorScreenPosition()
    {
        hasZoomAnchorScreenPosition = false;

        if (zoomToPointer == false)
        {
            return;
        }

        if (zoomInputReader == null ||
            zoomInputReader.TryReadPointerPosition(out Vector2 pointerPosition) == false)
        {
            WarnMissingPointerInput();
            return;
        }

        if (IsPointerInsideScreen(pointerPosition) == false)
        {
            return;
        }

        zoomAnchorScreenPosition = pointerPosition;
        hasZoomAnchorScreenPosition = true;
    }

    private void ApplyOrthographicSize(float orthographicSize)
    {
        // 줌 전 마우스가 가리키는 월드 좌표 저장
        bool hasWorldPositionBeforeZoom =
            TryGetZoomAnchorWorldPosition(out Vector3 worldPositionBeforeZoom);

        // 줌 값 적용
        targetCamera.orthographicSize = orthographicSize;

        // 줌 후 발생한 월드 좌표 차이만큼 카메라 위치 보정
        if (hasWorldPositionBeforeZoom)
        {
            CompensateCameraPositionAfterZoom(worldPositionBeforeZoom);
        }

        // 최종 카메라 이동 범위 제한
        targetCamera.transform.position = ClampCameraPosition(targetCamera.transform.position);
    }

    private bool TryGetZoomAnchorWorldPosition(out Vector3 worldPosition)
    {
        if (hasZoomAnchorScreenPosition == false)
        {
            worldPosition = Vector3.zero;
            return false;
        }

        worldPosition = GetWorldPositionFromScreenPoint(zoomAnchorScreenPosition);
        return true;
    }

    private void CompensateCameraPositionAfterZoom(Vector3 worldPositionBeforeZoom)
    {
        Vector3 worldPositionAfterZoom = GetWorldPositionFromScreenPoint(zoomAnchorScreenPosition);
        Vector3 cameraPositionDelta = worldPositionBeforeZoom - worldPositionAfterZoom;
        cameraPositionDelta.z = 0f;

        targetCamera.transform.position += cameraPositionDelta;
    }

    private Vector3 GetWorldPositionFromScreenPoint(Vector2 screenPosition)
    {
        float cameraDepthToWorldPlane = Mathf.Abs(targetCamera.transform.position.z);
        Vector3 screenPoint = new Vector3(screenPosition.x, screenPosition.y, cameraDepthToWorldPlane);
        return targetCamera.ScreenToWorldPoint(screenPoint);
    }

    private Vector3 ClampCameraPosition(Vector3 desiredPosition)
    {
        return boundsLimiter != null ? boundsLimiter.ClampPosition(desiredPosition, targetCamera) : desiredPosition;
    }

    private void ClearZoomAnchorIfSettled()
    {
        if (Mathf.Abs(currentOrthographicSize - targetOrthographicSize) <= SizeEpsilon)
        {
            currentOrthographicSize = targetOrthographicSize;
            hasZoomAnchorScreenPosition = false;
        }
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

    private void UpdateNormalizedZoom()
    {
        NormalizedZoom = Mathf.InverseLerp(maximumOrthographicSize, minimumOrthographicSize, currentOrthographicSize);
    }

    private void NotifyZoomChanged(bool force)
    {
        if (force || Mathf.Abs(NormalizedZoom - lastNotifiedNormalizedZoom) > NormalizedEpsilon)
        {
            lastNotifiedNormalizedZoom = NormalizedZoom;
            ZoomChanged?.Invoke(NormalizedZoom);
        }
    }

    private void ValidateSettings()
    {
        minimumOrthographicSize = Mathf.Max(0.01f, minimumOrthographicSize);
        maximumOrthographicSize = Mathf.Max(0.01f, maximumOrthographicSize);

        if (minimumOrthographicSize > maximumOrthographicSize)
        {
            float previousMinimum = minimumOrthographicSize;
            minimumOrthographicSize = maximumOrthographicSize;
            maximumOrthographicSize = previousMinimum;
        }

        zoomSpeed = Mathf.Max(0f, zoomSpeed);
        smoothSpeed = Mathf.Max(0f, smoothSpeed);
    }

    private void WarnMissingCamera()
    {
        if (warnedMissingCamera) return;

        Debug.LogWarning($"{nameof(OrthographicZoomController)} on {name} needs an orthographic Target Camera.", this);
        warnedMissingCamera = true;
    }

    private void WarnMissingInput()
    {
        if (warnedMissingInput) return;

        Debug.LogWarning($"{nameof(OrthographicZoomController)} on {name} has no ZoomInputReader assigned.", this);
        warnedMissingInput = true;
    }

    private void WarnPerspectiveCamera()
    {
        if (warnedPerspectiveCamera) return;

        Debug.LogWarning($"{nameof(OrthographicZoomController)} on {name} only supports orthographic cameras.", this);
        warnedPerspectiveCamera = true;
    }

    private void WarnMissingPointerInput()
    {
        if (warnedMissingPointerInput) return;

        Debug.LogWarning($"{nameof(OrthographicZoomController)} on {name} cannot zoom toward the pointer because no pointer input is available.", this);
        warnedMissingPointerInput = true;
    }

    private void OnValidate()
    {
        ValidateSettings();
    }
}
