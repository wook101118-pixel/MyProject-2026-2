using System;
using UnityEngine;
using UnityEngine.Audio;

[Serializable]
public class SoundEntry
{
    [Header("Identity")]
    [SerializeField] private SoundId soundId;
    [SerializeField] private SoundGroup group = SoundGroup.WorldSFX;

    [Header("Clip")]
    [SerializeField] private AudioClip audioClip;
    [SerializeField] private AudioMixerGroup mixerGroup;

    [Header("Playback")]
    [Range(0f, 1f)]
    [SerializeField] private float volume = 1f;

    [Range(0.1f, 3f)]
    [SerializeField] private float pitch = 1f;

    [Tooltip("Random pitch range applied around the base pitch. Use 1/1 for no random pitch.")]
    [Range(0.1f, 3f)]
    [SerializeField] private float minimumPitch = 1f;

    [Tooltip("Random pitch range applied around the base pitch. Use 1/1 for no random pitch.")]
    [Range(0.1f, 3f)]
    [SerializeField] private float maximumPitch = 1f;

    [SerializeField] private bool loop;

    [Range(0f, 1f)]
    [SerializeField] private float spatialBlend;

    [Min(0f)]
    [SerializeField] private float minimumDistance = 1f;

    [Min(0.01f)]
    [SerializeField] private float maximumDistance = 20f;

    [Header("Limits")]
    [Tooltip("Smallest time gap before the same sound can play again.")]
    [Min(0f)]
    [SerializeField] private float minimumPlayInterval;

    [Tooltip("0 means unlimited simultaneous plays.")]
    [Min(0)]
    [SerializeField] private int maximumSimultaneousCount;

    public SoundId SoundId => soundId;
    public SoundGroup Group => group;
    public AudioClip AudioClip => audioClip;
    public AudioMixerGroup MixerGroup => mixerGroup;
    public float Volume => volume;
    public float Pitch => pitch;
    public float MinimumPitch => minimumPitch;
    public float MaximumPitch => maximumPitch;
    public bool Loop => loop;
    public float SpatialBlend => spatialBlend;
    public float MinimumDistance => minimumDistance;
    public float MaximumDistance => maximumDistance;
    public float MinimumPlayInterval => minimumPlayInterval;
    public int MaximumSimultaneousCount => maximumSimultaneousCount;

    public float GetRandomizedPitch()
    {
        float randomPitch = minimumPitch >= maximumPitch
            ? minimumPitch
            : UnityEngine.Random.Range(minimumPitch, maximumPitch);

        return Mathf.Clamp(pitch * randomPitch, 0.1f, 3f);
    }

    public void Validate()
    {
        volume = Mathf.Clamp01(volume);
        pitch = Mathf.Clamp(pitch, 0.1f, 3f);
        minimumPitch = Mathf.Clamp(minimumPitch, 0.1f, 3f);
        maximumPitch = Mathf.Clamp(maximumPitch, 0.1f, 3f);

        if (minimumPitch > maximumPitch)
        {
            float previousMinimum = minimumPitch;
            minimumPitch = maximumPitch;
            maximumPitch = previousMinimum;
        }

        spatialBlend = Mathf.Clamp01(spatialBlend);
        minimumDistance = Mathf.Max(0f, minimumDistance);
        maximumDistance = Mathf.Max(0.01f, maximumDistance);

        if (minimumDistance > maximumDistance)
        {
            maximumDistance = minimumDistance;
        }

        minimumPlayInterval = Mathf.Max(0f, minimumPlayInterval);
        maximumSimultaneousCount = Mathf.Max(0, maximumSimultaneousCount);
    }
}
