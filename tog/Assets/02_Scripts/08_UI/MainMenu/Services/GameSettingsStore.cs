using System;
using UnityEngine;

[Serializable]
public struct GameSettingsData
{
    public float masterVolume;
    public float bgmVolume;
    public float sfxVolume;
    public float uiVolume;
    public float environmentVolume;
    public bool fullscreen;
    public int resolutionWidth;
    public int resolutionHeight;

    public static GameSettingsData Default => new GameSettingsData
    {
        masterVolume = 1f,
        bgmVolume = 1f,
        sfxVolume = 1f,
        uiVolume = 1f,
        environmentVolume = 1f,
        fullscreen = true,
        resolutionWidth = 1920,
        resolutionHeight = 1080
    };

    public void Clamp()
    {
        masterVolume = Mathf.Clamp01(masterVolume);
        bgmVolume = Mathf.Clamp01(bgmVolume);
        sfxVolume = Mathf.Clamp01(sfxVolume);
        uiVolume = Mathf.Clamp01(uiVolume);
        environmentVolume = Mathf.Clamp01(environmentVolume);
        resolutionWidth = Mathf.Max(640, resolutionWidth);
        resolutionHeight = Mathf.Max(360, resolutionHeight);
    }
}

public interface IGameSettingsStore
{
    GameSettingsData Load(GameSettingsData fallback);
    void Save(GameSettingsData settings);
}

public sealed class PlayerPrefsGameSettingsStore : IGameSettingsStore
{
    private const string Prefix = "TowerOfGuardians.Settings.";

    public GameSettingsData Load(GameSettingsData fallback)
    {
        GameSettingsData settings = fallback;
        settings.masterVolume = PlayerPrefs.GetFloat(Prefix + "Master", fallback.masterVolume);
        settings.bgmVolume = PlayerPrefs.GetFloat(Prefix + "BGM", fallback.bgmVolume);
        settings.sfxVolume = PlayerPrefs.GetFloat(Prefix + "SFX", fallback.sfxVolume);
        settings.uiVolume = PlayerPrefs.GetFloat(Prefix + "UI", fallback.uiVolume);
        settings.environmentVolume = PlayerPrefs.GetFloat(Prefix + "Environment", fallback.environmentVolume);
        settings.fullscreen = PlayerPrefs.GetInt(Prefix + "Fullscreen", fallback.fullscreen ? 1 : 0) != 0;
        settings.resolutionWidth = PlayerPrefs.GetInt(Prefix + "ResolutionWidth", fallback.resolutionWidth);
        settings.resolutionHeight = PlayerPrefs.GetInt(Prefix + "ResolutionHeight", fallback.resolutionHeight);
        settings.Clamp();
        return settings;
    }

    public void Save(GameSettingsData settings)
    {
        settings.Clamp();
        PlayerPrefs.SetFloat(Prefix + "Master", settings.masterVolume);
        PlayerPrefs.SetFloat(Prefix + "BGM", settings.bgmVolume);
        PlayerPrefs.SetFloat(Prefix + "SFX", settings.sfxVolume);
        PlayerPrefs.SetFloat(Prefix + "UI", settings.uiVolume);
        PlayerPrefs.SetFloat(Prefix + "Environment", settings.environmentVolume);
        PlayerPrefs.SetInt(Prefix + "Fullscreen", settings.fullscreen ? 1 : 0);
        PlayerPrefs.SetInt(Prefix + "ResolutionWidth", settings.resolutionWidth);
        PlayerPrefs.SetInt(Prefix + "ResolutionHeight", settings.resolutionHeight);
        PlayerPrefs.Save();
    }
}

public static class GameSettingsApplicator
{
    public static void ApplyAudio(GameSettingsData settings, GameAudioVolumeController volumeController)
    {
        if (volumeController == null)
        {
            return;
        }

        volumeController.SetMasterVolume(settings.masterVolume);
        volumeController.SetBGMVolume(settings.bgmVolume);
        volumeController.SetSFXVolume(settings.sfxVolume);
        volumeController.SetUIVolume(settings.uiVolume);
        volumeController.SetEnvironmentVolume(settings.environmentVolume);
    }

    public static void ApplyDisplay(GameSettingsData settings)
    {
        FullScreenMode mode = settings.fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
        Screen.SetResolution(settings.resolutionWidth, settings.resolutionHeight, mode);
    }
}
