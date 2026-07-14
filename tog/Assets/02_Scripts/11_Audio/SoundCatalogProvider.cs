using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class SoundCatalogProvider : MonoBehaviour
{
    [SerializeField] private SoundCatalog soundCatalog;
    [SerializeField] private bool logMissingClips = true;

    private readonly HashSet<SoundId> warnedMissingEntries = new HashSet<SoundId>();
    private readonly HashSet<SoundId> warnedMissingClips = new HashSet<SoundId>();
    private bool warnedMissingCatalog;

    public bool TryGetPlayableEntry(SoundId id, out SoundEntry entry)
    {
        entry = null;

        if (soundCatalog == null)
        {
            WarnMissingCatalog();
            return false;
        }

        if (soundCatalog.TryGetEntry(id, out entry) == false || entry == null)
        {
            WarnMissingEntry(id);
            return false;
        }

        entry.Validate();

        if (entry.AudioClip == null)
        {
            WarnMissingClip(id);
            return false;
        }

        return true;
    }

    private void WarnMissingCatalog()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (warnedMissingCatalog) return;

        Debug.LogWarning($"{nameof(SoundCatalogProvider)} on {name} needs a SoundCatalog.", this);
        warnedMissingCatalog = true;
#endif
    }

    private void WarnMissingEntry(SoundId id)
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (warnedMissingEntries.Contains(id)) return;

        Debug.LogWarning($"{nameof(SoundCatalogProvider)} has no SoundEntry for {id}.", this);
        warnedMissingEntries.Add(id);
#endif
    }

    private void WarnMissingClip(SoundId id)
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (logMissingClips == false || warnedMissingClips.Contains(id)) return;

        Debug.LogWarning($"{nameof(SoundCatalogProvider)} skipped {id} because its AudioClip is empty.", this);
        warnedMissingClips.Add(id);
#endif
    }
}
