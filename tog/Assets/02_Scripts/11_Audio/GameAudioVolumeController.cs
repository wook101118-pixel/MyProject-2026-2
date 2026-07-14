using System;
using UnityEngine;

[DisallowMultipleComponent]
public class GameAudioVolumeController : MonoBehaviour
{
    [Range(0f, 1f)]
    [SerializeField] private float masterVolume = 1f;

    [Range(0f, 1f)]
    [SerializeField] private float bgmVolume = 1f;

    [Range(0f, 1f)]
    [SerializeField] private float sfxVolume = 1f;

    [Range(0f, 1f)]
    [SerializeField] private float uiVolume = 1f;

    [Range(0f, 1f)]
    [SerializeField] private float environmentVolume = 1f;

    public event Action VolumeChanged;

    public float MasterVolume => masterVolume;
    public float BgmMultiplier => masterVolume * bgmVolume;
    public float UiMultiplier => masterVolume * uiVolume;
    public float SfxMultiplier => masterVolume * sfxVolume;
    public float EnvironmentMultiplier => masterVolume * environmentVolume;

    public void SetMasterVolume(float volume)
    {
        SetVolume(ref masterVolume, volume);
    }

    public void SetBGMVolume(float volume)
    {
        SetVolume(ref bgmVolume, volume);
    }

    public void SetSFXVolume(float volume)
    {
        SetVolume(ref sfxVolume, volume);
    }

    public void SetUIVolume(float volume)
    {
        SetVolume(ref uiVolume, volume);
    }

    public void SetEnvironmentVolume(float volume)
    {
        SetVolume(ref environmentVolume, volume);
    }

    private void SetVolume(ref float field, float value)
    {
        float clampedValue = Mathf.Clamp01(value);
        if (Mathf.Approximately(field, clampedValue)) return;

        field = clampedValue;
        VolumeChanged?.Invoke();
    }

    private void OnValidate()
    {
        masterVolume = Mathf.Clamp01(masterVolume);
        bgmVolume = Mathf.Clamp01(bgmVolume);
        sfxVolume = Mathf.Clamp01(sfxVolume);
        uiVolume = Mathf.Clamp01(uiVolume);
        environmentVolume = Mathf.Clamp01(environmentVolume);
    }
}
