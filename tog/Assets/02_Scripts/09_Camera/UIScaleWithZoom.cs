using UnityEngine;

[DisallowMultipleComponent]
public class UIScaleWithZoom : MonoBehaviour
{
    [Header("Zoom Source")]
    [Tooltip("Zoom controller that raises normalized zoom events.")]
    [SerializeField] private OrthographicZoomController zoomController;

    [Header("UI")]
    [Tooltip("Only these UI parents are scaled. Canvas, anchors, pivots and positions are not modified.")]
    [SerializeField] private RectTransform[] uiScaleTargets;

    [Tooltip("Scale used when the camera is fully zoomed in.")]
    [Range(0.1f, 5f)]
    [SerializeField] private float minimumUIScale = 0.7f;

    [Tooltip("Scale used when the camera is fully zoomed out.")]
    [Range(0.1f, 5f)]
    [SerializeField] private float maximumUIScale = 1f;

    [Tooltip("When enabled, the UI gets larger while the camera zooms in.")]
    [SerializeField] private bool invertUIScale;

    private RectTransform[] cachedTargets;
    private Vector3[] initialLocalScales;
    private bool subscribed;
    private bool warnedMissingController;

    private void Reset()
    {
        zoomController = GetComponent<OrthographicZoomController>();
    }

    private void Awake()
    {
        ResolveReferences();
        CacheInitialScalesIfNeeded();
    }

    private void OnEnable()
    {
        ResolveReferences();
        CacheInitialScalesIfNeeded();
        Subscribe();

        if (zoomController != null)
        {
            ApplyScale(zoomController.NormalizedZoom);
        }
    }

    private void OnDisable()
    {
        Unsubscribe();
    }

    private void Subscribe()
    {
        if (zoomController == null)
        {
            WarnMissingController();
            return;
        }

        zoomController.ZoomChanged -= HandleZoomChanged;
        zoomController.ZoomChanged += HandleZoomChanged;
        subscribed = true;
    }

    private void Unsubscribe()
    {
        if (subscribed && zoomController != null)
        {
            zoomController.ZoomChanged -= HandleZoomChanged;
        }

        subscribed = false;
    }

    private void HandleZoomChanged(float normalizedZoom)
    {
        ApplyScale(normalizedZoom);
    }

    private void ApplyScale(float normalizedZoom)
    {
        if (uiScaleTargets == null || uiScaleTargets.Length == 0)
        {
            return;
        }

        CacheInitialScalesIfNeeded();

        float t = Mathf.Clamp01(normalizedZoom);
        if (invertUIScale)
        {
            t = 1f - t;
        }

        float scaleMultiplier = Mathf.Lerp(maximumUIScale, minimumUIScale, t);

        for (int i = 0; i < uiScaleTargets.Length; i++)
        {
            RectTransform target = uiScaleTargets[i];
            if (target == null) continue;

            Vector3 initialScale = initialLocalScales[i];
            target.localScale = new Vector3(
                initialScale.x * scaleMultiplier,
                initialScale.y * scaleMultiplier,
                initialScale.z * scaleMultiplier);
        }
    }

    private void ResolveReferences()
    {
        if (zoomController == null)
        {
            zoomController = GetComponent<OrthographicZoomController>();
        }
    }

    private void CacheInitialScalesIfNeeded()
    {
        int targetCount = uiScaleTargets != null ? uiScaleTargets.Length : 0;

        if (cachedTargets != null && initialLocalScales != null &&
            cachedTargets.Length == targetCount && initialLocalScales.Length == targetCount)
        {
            bool sameTargets = true;
            for (int i = 0; i < targetCount; i++)
            {
                if (cachedTargets[i] != uiScaleTargets[i])
                {
                    sameTargets = false;
                    break;
                }
            }

            if (sameTargets)
            {
                return;
            }
        }

        cachedTargets = new RectTransform[targetCount];
        initialLocalScales = new Vector3[targetCount];

        for (int i = 0; i < targetCount; i++)
        {
            RectTransform target = uiScaleTargets[i];
            cachedTargets[i] = target;
            initialLocalScales[i] = target != null ? target.localScale : Vector3.one;
        }
    }

    private void WarnMissingController()
    {
        if (warnedMissingController) return;

        Debug.LogWarning($"{nameof(UIScaleWithZoom)} on {name} needs an OrthographicZoomController.", this);
        warnedMissingController = true;
    }

    private void OnValidate()
    {
        minimumUIScale = Mathf.Max(0.1f, minimumUIScale);
        maximumUIScale = Mathf.Max(0.1f, maximumUIScale);

        if (minimumUIScale > maximumUIScale)
        {
            float previousMinimum = minimumUIScale;
            minimumUIScale = maximumUIScale;
            maximumUIScale = previousMinimum;
        }
    }
}
