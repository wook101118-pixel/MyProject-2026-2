using System;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class GameTimeController : MonoBehaviour
{
    [SerializeField] private float[] speedMultipliers = { 1f, 2f, 3f };
    [SerializeField] private int defaultSpeedIndex;

    private readonly HashSet<UnityEngine.Object> pauseSources = new HashSet<UnityEngine.Object>();
    private int userSpeedIndex;

    public event Action<float> UserSpeedChanged;
    public event Action<bool> PauseStateChanged;
    public event Action<float> EffectiveTimeScaleChanged;

    public float UserSpeed => GetSpeedAt(userSpeedIndex);
    public float EffectiveTimeScale => pauseSources.Count > 0 ? 0f : UserSpeed;
    public bool IsPaused => pauseSources.Count > 0;
    public int UserSpeedIndex => userSpeedIndex;
    public IReadOnlyList<float> SpeedMultipliers => speedMultipliers;

    private void Awake()
    {
        ValidateSettings();
        ResetRuntimeState();
    }

    private void LateUpdate()
    {
        RemoveDestroyedPauseSources();
    }

    public void ResetRuntimeState()
    {
        pauseSources.Clear();
        userSpeedIndex = Mathf.Clamp(defaultSpeedIndex, 0, speedMultipliers.Length - 1);
        ApplyTimeScale(true);
    }

    public void CycleUserSpeed()
    {
        SetUserSpeedIndex((userSpeedIndex + 1) % speedMultipliers.Length);
    }

    public void SetUserSpeedIndex(int index)
    {
        int clampedIndex = Mathf.Clamp(index, 0, speedMultipliers.Length - 1);
        if (userSpeedIndex == clampedIndex)
        {
            return;
        }

        userSpeedIndex = clampedIndex;
        UserSpeedChanged?.Invoke(UserSpeed);
        ApplyTimeScale(false);
    }

    public bool RequestPause(UnityEngine.Object source)
    {
        if (source == null || pauseSources.Add(source) == false)
        {
            return false;
        }

        PauseStateChanged?.Invoke(true);
        ApplyTimeScale(false);
        return true;
    }

    public bool ReleasePause(UnityEngine.Object source)
    {
        if (source == null || pauseSources.Remove(source) == false)
        {
            return false;
        }

        PauseStateChanged?.Invoke(IsPaused);
        ApplyTimeScale(false);
        return true;
    }

    private void RemoveDestroyedPauseSources()
    {
        if (pauseSources.Count == 0)
        {
            return;
        }

        List<UnityEngine.Object> destroyedSources = null;
        foreach (UnityEngine.Object source in pauseSources)
        {
            if (source != null)
            {
                continue;
            }

            destroyedSources ??= new List<UnityEngine.Object>();
            destroyedSources.Add(source);
        }

        if (destroyedSources == null)
        {
            return;
        }

        for (int i = 0; i < destroyedSources.Count; i++)
        {
            pauseSources.Remove(destroyedSources[i]);
        }

        PauseStateChanged?.Invoke(IsPaused);
        ApplyTimeScale(false);
    }

    private void ApplyTimeScale(bool force)
    {
        float targetScale = EffectiveTimeScale;
        if (force == false && Mathf.Approximately(Time.timeScale, targetScale))
        {
            return;
        }

        Time.timeScale = targetScale;
        EffectiveTimeScaleChanged?.Invoke(targetScale);
    }

    private float GetSpeedAt(int index)
    {
        if (speedMultipliers == null || speedMultipliers.Length == 0)
        {
            return 1f;
        }

        return Mathf.Max(0.01f, speedMultipliers[Mathf.Clamp(index, 0, speedMultipliers.Length - 1)]);
    }

    private void OnDisable()
    {
        pauseSources.Clear();
        Time.timeScale = 1f;
    }

    private void OnDestroy()
    {
        pauseSources.Clear();
        Time.timeScale = 1f;
    }

    private void ValidateSettings()
    {
        if (speedMultipliers == null || speedMultipliers.Length == 0)
        {
            speedMultipliers = new[] { 1f, 2f, 3f };
        }

        for (int i = 0; i < speedMultipliers.Length; i++)
        {
            speedMultipliers[i] = Mathf.Max(0.01f, speedMultipliers[i]);
        }

        defaultSpeedIndex = Mathf.Clamp(defaultSpeedIndex, 0, speedMultipliers.Length - 1);
    }

    private void OnValidate()
    {
        ValidateSettings();
    }
}
