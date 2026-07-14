using System;
using System.Collections.Generic;

[Serializable]
public sealed class StageProgressSaveData
{
    public const int CurrentSchemaVersion = 1;

    public int schemaVersion = CurrentSchemaVersion;
    public List<string> completedStageIds = new List<string>();
}

public readonly struct StageProgressSlotSummary
{
    public StageProgressSlotSummary(int slotNumber, bool hasData, int completedStageCount)
    {
        SlotNumber = slotNumber;
        HasData = hasData;
        CompletedStageCount = completedStageCount;
    }

    public int SlotNumber { get; }
    public bool HasData { get; }
    public int CompletedStageCount { get; }
    public string ProgressText => StageProgressIds.GetProgressText(CompletedStageCount);
}
