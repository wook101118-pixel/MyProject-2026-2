using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class SoundPlaybackLimiter : MonoBehaviour
{
    private readonly Dictionary<SoundId, float> lastPlayTimes = new Dictionary<SoundId, float>();
    private readonly Dictionary<SoundId, int> activeCounts = new Dictionary<SoundId, int>();

    public bool TryBeginPlayback(SoundEntry entry)
    {
        if (entry == null) return false;

        float now = Time.unscaledTime;

        if (entry.MinimumPlayInterval > 0f &&
            lastPlayTimes.TryGetValue(entry.SoundId, out float lastPlayTime) &&
            now - lastPlayTime < entry.MinimumPlayInterval)
        {
            return false;
        }

        if (entry.MaximumSimultaneousCount > 0 &&
            activeCounts.TryGetValue(entry.SoundId, out int activeCount) &&
            activeCount >= entry.MaximumSimultaneousCount)
        {
            return false;
        }

        lastPlayTimes[entry.SoundId] = now;

        if (activeCounts.TryGetValue(entry.SoundId, out activeCount))
        {
            activeCounts[entry.SoundId] = activeCount + 1;
        }
        else
        {
            activeCounts.Add(entry.SoundId, 1);
        }

        return true;
    }

    public void EndPlayback(SoundId id)
    {
        if (activeCounts.TryGetValue(id, out int activeCount) == false)
        {
            return;
        }

        activeCount--;

        if (activeCount <= 0)
        {
            activeCounts.Remove(id);
        }
        else
        {
            activeCounts[id] = activeCount;
        }
    }

    public void ResetAll()
    {
        lastPlayTimes.Clear();
        activeCounts.Clear();
    }
}
