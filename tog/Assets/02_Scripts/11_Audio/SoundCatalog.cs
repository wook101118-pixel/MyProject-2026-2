using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "GameData/Audio/SoundCatalog")]
public class SoundCatalog : ScriptableObject
{
    [SerializeField] private List<SoundEntry> entries = new List<SoundEntry>();

    private readonly Dictionary<SoundId, SoundEntry> lookup = new Dictionary<SoundId, SoundEntry>();
    private bool lookupDirty = true;

    public IReadOnlyList<SoundEntry> Entries => entries;

    public bool TryGetEntry(SoundId soundId, out SoundEntry entry)
    {
        EnsureLookup();
        return lookup.TryGetValue(soundId, out entry);
    }

    private void OnEnable()
    {
        lookupDirty = true;
    }

    private void EnsureLookup()
    {
        if (lookupDirty == false)
        {
            return;
        }

        lookup.Clear();

        if (entries != null)
        {
            for (int i = 0; i < entries.Count; i++)
            {
                SoundEntry entry = entries[i];
                if (entry == null) continue;

                entry.Validate();

                if (lookup.ContainsKey(entry.SoundId) == false)
                {
                    lookup.Add(entry.SoundId, entry);
                }
            }
        }

        lookupDirty = false;
    }

    private void OnValidate()
    {
        if (entries == null)
        {
            entries = new List<SoundEntry>();
        }

        for (int i = 0; i < entries.Count; i++)
        {
            entries[i]?.Validate();
        }

        lookupDirty = true;
    }
}
