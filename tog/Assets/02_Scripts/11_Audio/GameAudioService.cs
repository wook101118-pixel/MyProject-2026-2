using UnityEngine;

[DisallowMultipleComponent]
public class GameAudioService : MonoBehaviour
{
    [Header("Playback")]
    [SerializeField] private BgmAudioPlayer bgmPlayer;
    [SerializeField] private OneShotAudioPlayer uiAudioPlayer;
    [SerializeField] private OneShotAudioPlayer importantAudioPlayer;
    [SerializeField] private WorldSfxPoolPlayer worldSfxPlayer;
    [SerializeField] private EnvironmentAudioPlayer environmentAudioPlayer;

    [Header("Volume")]
    [SerializeField] private GameAudioVolumeController volumeController;

    /// <summary>True while a BGM track is currently audible. Used by scene transitions
    /// to wait until the outgoing BGM has fully faded to silence and stopped.</summary>
    public bool IsBgmPlaying => bgmPlayer != null && bgmPlayer.IsPlaying;

    public void PlayBGM(SoundId id)
    {
        if (bgmPlayer == null) return;

        bgmPlayer.Play(id);
    }

    public void PlayBGM(SoundId id, float fadeDuration)
    {
        if (bgmPlayer == null) return;

        bgmPlayer.Play(id, fadeDuration);
    }

    public void StopBGM(float fadeDuration = 0f)
    {
        if (bgmPlayer == null) return;

        bgmPlayer.Stop(fadeDuration);
    }

    public void PlayUI(SoundId id)
    {
        if (uiAudioPlayer == null) return;

        uiAudioPlayer.Play(id);
    }

    public void PlayImportant(SoundId id)
    {
        if (importantAudioPlayer == null) return;

        importantAudioPlayer.Play(id);
    }

    public void PlayWorld(SoundId id, Vector3 worldPosition)
    {
        if (worldSfxPlayer == null) return;

        worldSfxPlayer.Play(id, worldPosition);
    }

    public void PlayWorld(SoundId id, Transform followTarget)
    {
        if (worldSfxPlayer == null) return;

        worldSfxPlayer.Play(id, followTarget);
    }

    public void PlayEnvironment(SoundId id)
    {
        if (environmentAudioPlayer == null) return;

        environmentAudioPlayer.Play(id);
    }

    public void StopEnvironment(SoundId id)
    {
        if (environmentAudioPlayer == null) return;

        environmentAudioPlayer.Stop(id);
    }

    public void SetMasterVolume(float volume)
    {
        if (volumeController == null) return;

        volumeController.SetMasterVolume(volume);
    }

    public void SetBGMVolume(float volume)
    {
        if (volumeController == null) return;

        volumeController.SetBGMVolume(volume);
    }

    public void SetSFXVolume(float volume)
    {
        if (volumeController == null) return;

        volumeController.SetSFXVolume(volume);
    }

    public void SetUIVolume(float volume)
    {
        if (volumeController == null) return;

        volumeController.SetUIVolume(volume);
    }

    public void SetEnvironmentVolume(float volume)
    {
        if (volumeController == null) return;

        volumeController.SetEnvironmentVolume(volume);
    }
}
