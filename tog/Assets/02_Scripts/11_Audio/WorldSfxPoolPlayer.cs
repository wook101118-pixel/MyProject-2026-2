using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class WorldSfxPoolPlayer : MonoBehaviour
{
    [SerializeField] private SoundCatalogProvider catalogProvider;
    [SerializeField] private SoundPlaybackLimiter playbackLimiter;
    [SerializeField] private GameAudioVolumeController volumeController;
    [SerializeField] private ZoomAudioController zoomAudioController;
    [SerializeField] private Transform poolRoot;

    [Tooltip("Optional template used when prewarming or expanding the world SFX pool.")]
    [SerializeField] private AudioSource worldSourceTemplate;

    [Min(0)]
    [SerializeField] private int initialPoolSize = 12;

    [Min(1)]
    [SerializeField] private int maximumPoolSize = 32;

    [SerializeField] private bool logPoolExhaustion = true;

    private readonly List<PooledWorldSource> worldPool = new List<PooledWorldSource>();
    private readonly HashSet<SoundId> warnedPoolExhaustion = new HashSet<SoundId>();
    private float zoomVolumeMultiplier = 1f;
    private bool warnedMissingPoolRoot;

    private void Awake()
    {
        ValidateSettings();
        PrewarmWorldPool();
    }

    private void OnEnable()
    {
        SubscribeZoom();
    }

    private void OnDisable()
    {
        UnsubscribeZoom();
        StopAllWorldSources();
    }

    private void Update()
    {
        UpdateWorldSources();
    }

    public void Play(SoundId id, Vector3 worldPosition)
    {
        PlayInternal(id, worldPosition, null);
    }

    public void Play(SoundId id, Transform followTarget)
    {
        if (followTarget == null)
        {
            return;
        }

        PlayInternal(id, followTarget.position, followTarget);
    }

    private void PlayInternal(SoundId id, Vector3 worldPosition, Transform followTarget)
    {
        if (catalogProvider == null || catalogProvider.TryGetPlayableEntry(id, out SoundEntry entry) == false)
        {
            return;
        }

        if (playbackLimiter != null && playbackLimiter.TryBeginPlayback(entry) == false)
        {
            return;
        }

        PooledWorldSource pooledSource = GetAvailableWorldSource();
        if (pooledSource == null)
        {
            if (playbackLimiter != null)
            {
                playbackLimiter.EndPlayback(id);
            }

            WarnPoolExhausted(id);
            return;
        }

        AudioSource source = pooledSource.Source;
        AudioSourceConfigurator.Apply(source, entry, false);
        source.transform.position = worldPosition;
        source.volume = GetVolume(entry);
        source.Play();

        pooledSource.Activate(entry, followTarget);
    }

    private void UpdateWorldSources()
    {
        for (int i = 0; i < worldPool.Count; i++)
        {
            PooledWorldSource pooledSource = worldPool[i];
            if (pooledSource.IsActive == false)
            {
                continue;
            }

            AudioSource source = pooledSource.Source;
            if (source == null || source.isPlaying == false)
            {
                EndPooledPlayback(pooledSource);
                continue;
            }

            if (pooledSource.FollowTarget != null)
            {
                source.transform.position = pooledSource.FollowTarget.position;
            }

            if (pooledSource.Entry != null)
            {
                source.volume = GetVolume(pooledSource.Entry);
            }
        }
    }

    private PooledWorldSource GetAvailableWorldSource()
    {
        for (int i = 0; i < worldPool.Count; i++)
        {
            PooledWorldSource pooledSource = worldPool[i];
            if (pooledSource.Source == null)
            {
                continue;
            }

            if (pooledSource.IsActive == false || pooledSource.Source.isPlaying == false)
            {
                if (pooledSource.IsActive)
                {
                    EndPooledPlayback(pooledSource);
                }

                return pooledSource;
            }
        }

        if (worldPool.Count >= maximumPoolSize)
        {
            return null;
        }

        return CreateWorldSource(worldPool.Count);
    }

    private void PrewarmWorldPool()
    {
        if (poolRoot == null)
        {
            WarnMissingPoolRoot();
            return;
        }

        int targetCount = Mathf.Min(initialPoolSize, maximumPoolSize);
        while (worldPool.Count < targetCount)
        {
            CreateWorldSource(worldPool.Count);
        }
    }

    private PooledWorldSource CreateWorldSource(int index)
    {
        if (poolRoot == null)
        {
            WarnMissingPoolRoot();
            return null;
        }

        AudioSource source;

        if (worldSourceTemplate != null)
        {
            source = Instantiate(worldSourceTemplate, poolRoot);
            source.gameObject.name = $"World SFX Source {index:00}";
        }
        else
        {
            GameObject sourceObject = new GameObject($"World SFX Source {index:00}");
            sourceObject.transform.SetParent(poolRoot, false);
            source = sourceObject.AddComponent<AudioSource>();
        }

        source.playOnAwake = false;
        source.loop = false;
        source.spatialBlend = 0f;
        source.gameObject.SetActive(true);

        PooledWorldSource pooledSource = new PooledWorldSource(source);
        worldPool.Add(pooledSource);
        return pooledSource;
    }

    private void StopAllWorldSources()
    {
        for (int i = 0; i < worldPool.Count; i++)
        {
            PooledWorldSource pooledSource = worldPool[i];
            if (pooledSource.Source != null)
            {
                pooledSource.Source.Stop();
                pooledSource.Source.clip = null;
            }

            if (pooledSource.IsActive)
            {
                EndPooledPlayback(pooledSource);
            }
        }
    }

    private void EndPooledPlayback(PooledWorldSource pooledSource)
    {
        if (pooledSource == null) return;

        if (playbackLimiter != null && pooledSource.IsActive)
        {
            playbackLimiter.EndPlayback(pooledSource.SoundId);
        }

        pooledSource.Deactivate();
    }

    private float GetVolume(SoundEntry entry)
    {
        float multiplier = volumeController != null ? volumeController.SfxMultiplier : 1f;
        return entry.Volume * multiplier * zoomVolumeMultiplier;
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
    }

    private void WarnPoolExhausted(SoundId id)
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (logPoolExhaustion == false || warnedPoolExhaustion.Contains(id)) return;

        Debug.LogWarning($"{nameof(WorldSfxPoolPlayer)} skipped {id} because the World SFX pool is exhausted.", this);
        warnedPoolExhaustion.Add(id);
#endif
    }

    private void WarnMissingPoolRoot()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (warnedMissingPoolRoot) return;

        Debug.LogWarning($"{nameof(WorldSfxPoolPlayer)} on {name} needs a Pool Root.", this);
        warnedMissingPoolRoot = true;
#endif
    }

    private void ValidateSettings()
    {
        maximumPoolSize = Mathf.Max(1, maximumPoolSize);
        initialPoolSize = Mathf.Clamp(initialPoolSize, 0, maximumPoolSize);
    }

    private void OnValidate()
    {
        ValidateSettings();
    }

    private class PooledWorldSource
    {
        public PooledWorldSource(AudioSource source)
        {
            Source = source;
        }

        public AudioSource Source { get; }
        public SoundId SoundId { get; private set; }
        public SoundEntry Entry { get; private set; }
        public Transform FollowTarget { get; private set; }
        public bool IsActive { get; private set; }

        public void Activate(SoundEntry entry, Transform followTarget)
        {
            SoundId = entry.SoundId;
            Entry = entry;
            FollowTarget = followTarget;
            IsActive = true;
        }

        public void Deactivate()
        {
            Entry = null;
            FollowTarget = null;
            IsActive = false;
        }
    }
}
