public sealed class StageUnlockService
{
    private readonly IStageProgressStore progressStore;

    public StageUnlockService(IStageProgressStore progressStore)
    {
        this.progressStore = progressStore;
    }

    public bool IsUnlocked(StageSelectionEntry entry)
    {
        if (entry == null || string.IsNullOrWhiteSpace(entry.StageId))
        {
            return false;
        }

        return string.IsNullOrWhiteSpace(entry.PrerequisiteStageId) ||
               progressStore != null && progressStore.IsCompleted(entry.PrerequisiteStageId);
    }
}
