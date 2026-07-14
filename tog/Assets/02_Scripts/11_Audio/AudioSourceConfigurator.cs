using UnityEngine;

public static class AudioSourceConfigurator
{
    public static void Apply(AudioSource source, SoundEntry entry, bool loop)
    {
        if (source == null || entry == null) return;

        source.clip = entry.AudioClip;
        source.outputAudioMixerGroup = entry.MixerGroup;
        source.loop = loop;
        source.pitch = entry.GetRandomizedPitch();
        source.spatialBlend = entry.SpatialBlend;
        source.minDistance = entry.MinimumDistance;
        source.maxDistance = entry.MaximumDistance;
        source.playOnAwake = false;
    }
}
