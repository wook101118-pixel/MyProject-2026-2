using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
public class BgmAudioPlayer : MonoBehaviour
{
    [SerializeField] private SoundCatalogProvider catalogProvider;
    [SerializeField] private GameAudioVolumeController volumeController;
    [SerializeField] private AudioSource bgmSource;

    [Min(0f)]
    [SerializeField] private float defaultBgmFadeDuration;

    private Coroutine bgmFadeRoutine;
    private SoundId currentBgmId;
    private bool hasCurrentBgm;
    private bool warnedMissingAudioSource;

    /// <summary>True while the BGM AudioSource is actively producing sound.</summary>
    public bool IsPlaying => bgmSource != null && bgmSource.isPlaying;

    /// <summary>True while a fade-in/fade-out/cross-fade coroutine is animating the live volume.</summary>
    public bool IsFading => bgmFadeRoutine != null;

    private void Awake()
    {
        PrepareSource();
    }

    private void OnEnable()
    {
        if (volumeController != null)
        {
            volumeController.VolumeChanged -= RefreshCurrentBgmVolume;
            volumeController.VolumeChanged += RefreshCurrentBgmVolume;
        }
    }

    private void OnDisable()
    {
        if (volumeController != null)
        {
            volumeController.VolumeChanged -= RefreshCurrentBgmVolume;
        }

        Stop(0f);
    }

    public void Play(SoundId id)
    {
        Play(id, defaultBgmFadeDuration);
    }

    public void Play(SoundId id, float fadeDuration)
    {
        if (catalogProvider == null || catalogProvider.TryGetPlayableEntry(id, out SoundEntry entry) == false)
        {
            return;
        }

        PrepareSource();
        if (bgmSource == null) return;

        if (hasCurrentBgm && currentBgmId == id && bgmSource.clip == entry.AudioClip && bgmSource.isPlaying)
        {
            return;
        }

        StopFadeRoutine();
        currentBgmId = id;
        hasCurrentBgm = true;

        if (fadeDuration > 0f)
        {
            // Fade in from silence even when nothing is currently playing, so a fresh
            // track never starts at full volume. If something is already playing it is
            // first faded out inside the routine before the new clip starts.
            bgmFadeRoutine = StartCoroutine(PlayBgmRoutine(entry, fadeDuration));
            return;
        }

        AudioSourceConfigurator.Apply(bgmSource, entry, entry.Loop);
        bgmSource.volume = GetVolume(entry);
        bgmSource.Play();
    }

    public void Stop(float fadeDuration = 0f)
    {
        StopFadeRoutine();

        if (bgmSource == null)
        {
            hasCurrentBgm = false;
            return;
        }

        if (fadeDuration > 0f && bgmSource.isPlaying)
        {
            bgmFadeRoutine = StartCoroutine(StopBgmRoutine(fadeDuration));
            return;
        }

        bgmSource.Stop();
        bgmSource.clip = null;
        hasCurrentBgm = false;
    }

    private IEnumerator PlayBgmRoutine(SoundEntry nextEntry, float fadeDuration)
    {
        // Fade any currently playing track down to silence before swapping clips.
        if (bgmSource.isPlaying)
        {
            yield return FadeBgmVolume(0f, fadeDuration);
        }

        // Always (re)start from volume 0 and ramp up to the catalog/controller target.
        AudioSourceConfigurator.Apply(bgmSource, nextEntry, nextEntry.Loop);
        bgmSource.volume = 0f;
        bgmSource.Play();

        yield return FadeBgmVolume(GetVolume(nextEntry), fadeDuration);
        bgmFadeRoutine = null;
    }

    private IEnumerator StopBgmRoutine(float fadeDuration)
    {
        yield return FadeBgmVolume(0f, fadeDuration);

        if (bgmSource != null)
        {
            bgmSource.Stop();
            bgmSource.clip = null;
        }

        hasCurrentBgm = false;
        bgmFadeRoutine = null;
    }

    private IEnumerator FadeBgmVolume(float targetVolume, float duration)
    {
        float startVolume = bgmSource != null ? bgmSource.volume : 0f;
        float elapsedTime = 0f;

        while (elapsedTime < duration)
        {
            elapsedTime += Time.unscaledDeltaTime;
            float t = duration <= 0f ? 1f : Mathf.Clamp01(elapsedTime / duration);

            if (bgmSource != null)
            {
                bgmSource.volume = Mathf.Lerp(startVolume, targetVolume, t);
            }

            yield return null;
        }

        if (bgmSource != null)
        {
            bgmSource.volume = targetVolume;
        }
    }

    private void RefreshCurrentBgmVolume()
    {
        if (bgmSource == null || hasCurrentBgm == false || catalogProvider == null)
        {
            return;
        }

        // While a fade is animating the live output volume (e.g. a scene transition),
        // leave it untouched so a Master/BGM slider change cannot snap it to full.
        if (bgmFadeRoutine != null)
        {
            return;
        }

        if (catalogProvider.TryGetPlayableEntry(currentBgmId, out SoundEntry entry))
        {
            bgmSource.volume = GetVolume(entry);
        }
    }

    private float GetVolume(SoundEntry entry)
    {
        float multiplier = volumeController != null ? volumeController.BgmMultiplier : 1f;
        return entry.Volume * multiplier;
    }

    private void PrepareSource()
    {
        if (bgmSource == null)
        {
            bgmSource = GetComponent<AudioSource>();
        }

        if (bgmSource != null)
        {
            bgmSource.playOnAwake = false;
            warnedMissingAudioSource = false;
            return;
        }

        WarnMissingAudioSource();
    }

    private void StopFadeRoutine()
    {
        if (bgmFadeRoutine == null) return;

        StopCoroutine(bgmFadeRoutine);
        bgmFadeRoutine = null;
    }

    private void OnValidate()
    {
        defaultBgmFadeDuration = Mathf.Max(0f, defaultBgmFadeDuration);
    }

    private void WarnMissingAudioSource()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (warnedMissingAudioSource) return;

        Debug.LogWarning($"{nameof(BgmAudioPlayer)} on {name} needs an AudioSource.", this);
        warnedMissingAudioSource = true;
#endif
    }
}
