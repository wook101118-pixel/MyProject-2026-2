using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class OneShotAudioPlayer : MonoBehaviour
{
    [SerializeField] private SoundCatalogProvider catalogProvider;
    [SerializeField] private SoundPlaybackLimiter playbackLimiter;
    [SerializeField] private GameAudioVolumeController volumeController;
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private SoundGroup soundGroup = SoundGroup.UI;

    private readonly List<SoundId> activePlaybackIds = new List<SoundId>();
    private bool warnedMissingAudioSource;

    private void Awake()
    {
        PrepareSource();
    }

    private void OnDisable()
    {
        StopReleaseRoutines();

        if (audioSource != null)
        {
            audioSource.Stop();
            audioSource.clip = null;
        }
    }

    public void Play(SoundId id)
    {
        if (catalogProvider == null || catalogProvider.TryGetPlayableEntry(id, out SoundEntry entry) == false)
        {
            return;
        }

        if (playbackLimiter != null && playbackLimiter.TryBeginPlayback(entry) == false)
        {
            return;
        }

        PrepareSource();

        if (audioSource == null)
        {
            EndPlayback(id);
            return;
        }

        AudioSourceConfigurator.Apply(audioSource, entry, false);
        audioSource.volume = 1f;
        audioSource.PlayOneShot(entry.AudioClip, GetVolume(entry));
        activePlaybackIds.Add(id);

        StartCoroutine(ReleaseAfterDelay(id, entry.AudioClip.length));
    }

    private IEnumerator ReleaseAfterDelay(SoundId id, float delay)
    {
        if (delay > 0f)
        {
            yield return new WaitForSecondsRealtime(delay);
        }

        EndPlayback(id);
    }

    private void EndPlayback(SoundId id)
    {
        if (playbackLimiter != null)
        {
            playbackLimiter.EndPlayback(id);
        }

        activePlaybackIds.Remove(id);
    }

    private float GetVolume(SoundEntry entry)
    {
        if (volumeController == null)
        {
            return entry.Volume;
        }

        float multiplier = soundGroup == SoundGroup.UI
            ? volumeController.UiMultiplier
            : volumeController.SfxMultiplier;

        return entry.Volume * multiplier;
    }

    private void PrepareSource()
    {
        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
        }

        if (audioSource != null)
        {
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f;
            warnedMissingAudioSource = false;
            return;
        }

        WarnMissingAudioSource();
    }

    private void StopReleaseRoutines()
    {
        StopAllCoroutines();

        for (int i = 0; i < activePlaybackIds.Count; i++)
        {
            if (playbackLimiter != null)
            {
                playbackLimiter.EndPlayback(activePlaybackIds[i]);
            }
        }

        activePlaybackIds.Clear();
    }

    private void WarnMissingAudioSource()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (warnedMissingAudioSource) return;

        Debug.LogWarning($"{nameof(OneShotAudioPlayer)} on {name} needs an AudioSource.", this);
        warnedMissingAudioSource = true;
#endif
    }
}
