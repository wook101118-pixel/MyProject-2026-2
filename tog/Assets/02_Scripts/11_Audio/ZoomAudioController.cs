using System;
using UnityEngine;

[DisallowMultipleComponent]
public class ZoomAudioController : MonoBehaviour
{
    private const float VolumeEpsilon = 0.0001f;

    [Tooltip("Zoom controller that emits 0 at max zoom-out and 1 at max zoom-in.")]
    [SerializeField] private OrthographicZoomController zoomSource;

    [Range(0f, 1f)]
    [SerializeField] private float minimumZoomVolume = 0.5f;

    [Range(0f, 1f)]
    [SerializeField] private float maximumZoomVolume = 1f;

    [Min(0f)]
    [SerializeField] private float zoomVolumeSmoothSpeed = 8f;

    private bool zoomSubscribed;
    private bool warnedMissingZoomSource;
    private float currentWorldVolumeMultiplier = 1f;
    private float targetWorldVolumeMultiplier = 1f;

    public event Action<float> WorldVolumeMultiplierChanged;

    public float CurrentWorldVolumeMultiplier => currentWorldVolumeMultiplier;

    private void Awake()
    {
        ValidateSettings();
        ApplyZoomValue(zoomSource != null ? zoomSource.NormalizedZoom : 1f, true);
    }

    private void OnEnable()
    {
        SubscribeZoom();
    }

    private void OnDisable()
    {
        UnsubscribeZoom();
    }

    private void Update()
    {
        UpdateZoomVolume();
    }

    private void SubscribeZoom()
    {
        if (zoomSource == null)
        {
            WarnMissingZoomSource();
            return;
        }

        zoomSource.ZoomChanged -= HandleZoomChanged;
        zoomSource.ZoomChanged += HandleZoomChanged;
        zoomSubscribed = true;
        ApplyZoomValue(zoomSource.NormalizedZoom, true);
    }

    private void UnsubscribeZoom()
    {
        if (zoomSubscribed && zoomSource != null)
        {
            zoomSource.ZoomChanged -= HandleZoomChanged;
        }

        zoomSubscribed = false;
    }

    private void HandleZoomChanged(float normalizedZoom)
    {
        ApplyZoomValue(normalizedZoom, false);
    }

    private void ApplyZoomValue(float normalizedZoom, bool immediate)
    {
        targetWorldVolumeMultiplier = Mathf.Lerp(minimumZoomVolume, maximumZoomVolume, Mathf.Clamp01(normalizedZoom));

        if (immediate)
        {
            SetCurrentWorldVolumeMultiplier(targetWorldVolumeMultiplier);
        }
    }

    private void UpdateZoomVolume()
    {
        if (Mathf.Abs(currentWorldVolumeMultiplier - targetWorldVolumeMultiplier) <= VolumeEpsilon)
        {
            SetCurrentWorldVolumeMultiplier(targetWorldVolumeMultiplier);
            return;
        }

        if (zoomVolumeSmoothSpeed <= 0f)
        {
            SetCurrentWorldVolumeMultiplier(targetWorldVolumeMultiplier);
            return;
        }

        float t = 1f - Mathf.Exp(-zoomVolumeSmoothSpeed * Time.unscaledDeltaTime);
        SetCurrentWorldVolumeMultiplier(Mathf.Lerp(currentWorldVolumeMultiplier, targetWorldVolumeMultiplier, t));
    }

    private void SetCurrentWorldVolumeMultiplier(float value)
    {
        if (Mathf.Abs(currentWorldVolumeMultiplier - value) <= VolumeEpsilon)
        {
            currentWorldVolumeMultiplier = value;
            return;
        }

        currentWorldVolumeMultiplier = value;
        WorldVolumeMultiplierChanged?.Invoke(currentWorldVolumeMultiplier);
    }

    private void WarnMissingZoomSource()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (warnedMissingZoomSource) return;

        Debug.LogWarning($"{nameof(ZoomAudioController)} on {name} has no Zoom Source. World SFX will use full zoom volume.", this);
        warnedMissingZoomSource = true;
#endif
    }

    private void ValidateSettings()
    {
        minimumZoomVolume = Mathf.Clamp01(minimumZoomVolume);
        maximumZoomVolume = Mathf.Clamp01(maximumZoomVolume);

        if (minimumZoomVolume > maximumZoomVolume)
        {
            float previousMinimum = minimumZoomVolume;
            minimumZoomVolume = maximumZoomVolume;
            maximumZoomVolume = previousMinimum;
        }

        zoomVolumeSmoothSpeed = Mathf.Max(0f, zoomVolumeSmoothSpeed);
    }

    private void OnValidate()
    {
        ValidateSettings();
    }
}
