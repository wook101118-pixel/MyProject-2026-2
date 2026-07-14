using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class EnvironmentAudioPlayer : MonoBehaviour
{
    [SerializeField] private SoundCatalogProvider catalogProvider;
    [SerializeField] private SoundPlaybackLimiter playbackLimiter;
    [SerializeField] private GameAudioVolumeController volumeController;
    [SerializeField] private ZoomAudioController zoomAudioController;
    [SerializeField] private AudioSource environmentSource;

    [Tooltip("Environment loops normally ignore zoom. Enable only for sounds that should follow world zoom.")]
    [SerializeField] private bool environmentUsesZoomVolume;

    private readonly Dictionary<SoundId, EnvironmentSourceState> environmentSources = new Dictionary<SoundId, EnvironmentSourceState>();
    private float zoomVolumeMultiplier = 1f;
    private bool warnedMissingAudioSource;

    private void Awake()
    {
        PrepareSource();
    }

    private void OnEnable()
    {
        SubscribeVolume();
        SubscribeZoom();
    }

    private void OnDisable()
    {
        UnsubscribeVolume();
        UnsubscribeZoom();
        StopAllEnvironment();
    }

    public void Play(SoundId id)
    {
        if (catalogProvider == null || catalogProvider.TryGetPlayableEntry(id, out SoundEntry entry) == false)
        {
            return;
        }

        if (environmentSources.TryGetValue(id, out EnvironmentSourceState state) &&
            state.Source != null)
        {
            if (state.Source.isPlaying)
            {
                return;
            }

            ReleasePlaybackLimit(id, state);
        }

        if (playbackLimiter != null && playbackLimiter.TryBeginPlayback(entry) == false)
        {
            return;
        }

        AudioSource source = GetEnvironmentSource(id);
        if (source == null)
        {
            if (playbackLimiter != null)
            {
                playbackLimiter.EndPlayback(id);
            }

            return;
        }

        AudioSourceConfigurator.Apply(source, entry, entry.Loop);
        source.volume = GetVolume(entry);
        source.Play();

        environmentSources[id] = new EnvironmentSourceState(source, entry);
    }

    public void Stop(SoundId id)
    {
        if (environmentSources.TryGetValue(id, out EnvironmentSourceState state) == false)
        {
            return;
        }

        if (state.Source != null)
        {
            state.Source.Stop();
            state.Source.clip = null;
        }

        ReleasePlaybackLimit(id, state);

        environmentSources.Remove(id);
    }

    private AudioSource GetEnvironmentSource(SoundId id)
    {
        if (environmentSources.TryGetValue(id, out EnvironmentSourceState state) && state.Source != null)
        {
            return state.Source;
        }

        PrepareSource();

        if (environmentSource != null && environmentSource.isPlaying == false)
        {
            return environmentSource;
        }

        GameObject sourceObject = new GameObject($"Environment Source - {id}");
        sourceObject.transform.SetParent(transform, false);
        AudioSource source = sourceObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        return source;
    }

    private void UpdateEnvironmentVolumes()
    {
        foreach (KeyValuePair<SoundId, EnvironmentSourceState> pair in environmentSources)
        {
            EnvironmentSourceState state = pair.Value;
            if (state.Source == null || state.Entry == null) continue;

            state.Source.volume = GetVolume(state.Entry);
        }
    }

    private void StopAllEnvironment()
    {
        foreach (KeyValuePair<SoundId, EnvironmentSourceState> pair in environmentSources)
        {
            AudioSource source = pair.Value.Source;
            if (source == null) continue;

            source.Stop();
            source.clip = null;

            ReleasePlaybackLimit(pair.Key, pair.Value);
        }

        environmentSources.Clear();
    }

    private float GetVolume(SoundEntry entry)
    {
        float volumeMultiplier = volumeController != null ? volumeController.EnvironmentMultiplier : 1f;
        float zoomMultiplier = environmentUsesZoomVolume ? zoomVolumeMultiplier : 1f;
        return entry.Volume * volumeMultiplier * zoomMultiplier;
    }

    private void PrepareSource()
    {
        if (environmentSource == null)
        {
            environmentSource = GetComponent<AudioSource>();
        }

        if (environmentSource != null)
        {
            environmentSource.playOnAwake = false;
            environmentSource.spatialBlend = 0f;
            warnedMissingAudioSource = false;
            return;
        }

        WarnMissingAudioSource();
    }

    private void SubscribeVolume()
    {
        if (volumeController == null) return;

        volumeController.VolumeChanged -= UpdateEnvironmentVolumes;
        volumeController.VolumeChanged += UpdateEnvironmentVolumes;
    }

    private void UnsubscribeVolume()
    {
        if (volumeController == null) return;

        volumeController.VolumeChanged -= UpdateEnvironmentVolumes;
    }

    private void SubscribeZoom()
    {
        if (zoomAudioController == null) return;

        zoomAudioController.WorldVolumeMultiplierChanged -= HandleWorldVolumeMultiplierChanged;
        zoomAudioController.WorldVolumeMultiplierChanged += HandleWorldVolumeMultiplierChanged;
        zoomVolumeMultiplier = zoomAudioController.CurrentWorldVolumeMultiplier;
    }

    private void UnsubscribeZoom()
    {
        if (zoomAudioController == null) return;

        zoomAudioController.WorldVolumeMultiplierChanged -= HandleWorldVolumeMultiplierChanged;
    }

    private void HandleWorldVolumeMultiplierChanged(float multiplier)
    {
        zoomVolumeMultiplier = multiplier;
        if (environmentUsesZoomVolume)
        {
            UpdateEnvironmentVolumes();
        }
    }

    private class EnvironmentSourceState
    {
        public EnvironmentSourceState(AudioSource source, SoundEntry entry)
        {
            Source = source;
            Entry = entry;
            PlaybackLimitIsActive = true;
        }

        public AudioSource Source { get; }
        public SoundEntry Entry { get; }
        public bool PlaybackLimitIsActive { get; set; }
    }

    private void ReleasePlaybackLimit(SoundId id, EnvironmentSourceState state)
    {
        if (state == null || state.PlaybackLimitIsActive == false) return;

        if (playbackLimiter != null)
        {
            playbackLimiter.EndPlayback(id);
        }

        state.PlaybackLimitIsActive = false;
    }

    private void WarnMissingAudioSource()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (warnedMissingAudioSource) return;

        Debug.LogWarning($"{nameof(EnvironmentAudioPlayer)} on {name} needs an AudioSource.", this);
        warnedMissingAudioSource = true;
#endif
    }
}
