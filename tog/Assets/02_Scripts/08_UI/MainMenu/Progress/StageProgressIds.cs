using System;
using System.Collections.Generic;

public static class StageProgressIds
{
    public const int StageCount = 3;

    private static readonly HashSet<string> KnownIds = new HashSet<string>(StringComparer.Ordinal)
    {
        "stage-1",
        "stage-2",
        "stage-3"
    };

    public static bool IsKnown(string stageId)
    {
        return stageId != null && KnownIds.Contains(stageId.Trim());
    }

    public static string GetProgressText(int completedStageCount)
    {
        switch (Math.Max(0, Math.Min(StageCount, completedStageCount)))
        {
            case 1: return "33.3%";
            case 2: return "66.6%";
            case 3: return "100%";
            default: return "0%";
        }
    }
}
