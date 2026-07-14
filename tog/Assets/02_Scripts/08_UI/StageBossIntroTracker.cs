using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class StageBossIntroTracker : MonoBehaviour
{
    private readonly HashSet<string> shownBossIds = new HashSet<string>();

    public int ShownCount => shownBossIds.Count;

    public bool HasShown(string bossId)
    {
        return TryNormalizeBossId(bossId, out string normalizedBossId, false) &&
               shownBossIds.Contains(normalizedBossId);
    }

    public bool TryMarkAsShown(string bossId)
    {
        if (TryNormalizeBossId(bossId, out string normalizedBossId, true) == false)
        {
            return false;
        }

        if (shownBossIds.Contains(normalizedBossId))
        {
            return false;
        }

        shownBossIds.Add(normalizedBossId);
        return true;
    }

    public void ResetStageHistory()
    {
        shownBossIds.Clear();
    }

    private bool TryNormalizeBossId(string bossId, out string normalizedBossId, bool warnIfInvalid)
    {
        normalizedBossId = string.IsNullOrWhiteSpace(bossId) ? string.Empty : bossId.Trim();
        if (string.IsNullOrEmpty(normalizedBossId) == false)
        {
            return true;
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (warnIfInvalid)
        {
            Debug.LogWarning($"{nameof(StageBossIntroTracker)} on {name} ignored an empty Boss Id.", this);
        }
#endif

        return false;
    }
}
