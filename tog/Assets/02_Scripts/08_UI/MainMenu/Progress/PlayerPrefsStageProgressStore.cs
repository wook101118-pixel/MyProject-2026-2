using System;
using UnityEngine;

[Obsolete("Stage progress is slot-backed. Use StageProgressSession.TryGetActiveStore instead.")]
public sealed class PlayerPrefsStageProgressStore : IStageProgressStore
{
    public int CompletedStageCount
    {
        get
        {
            return StageProgressSession.TryGetActiveStore(out IStageProgressStore store)
                ? store.CompletedStageCount
                : 0;
        }
    }

    public bool IsCompleted(string stageId)
    {
        return StageProgressSession.TryGetActiveStore(out IStageProgressStore store) &&
               store.IsCompleted(stageId);
    }

    public void MarkCompleted(string stageId)
    {
        TryMarkCompleted(stageId);
    }

    public bool TryMarkCompleted(string stageId)
    {
        if (StageProgressSession.TryGetActiveStore(out IStageProgressStore store))
        {
            return store.TryMarkCompleted(stageId);
        }

        Debug.LogWarning("Stage progress was not saved because no save slot is active.");
        return false;
    }
}
