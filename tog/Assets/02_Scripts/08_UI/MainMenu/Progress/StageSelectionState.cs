public readonly struct StageSelectionState
{
    public StageSelectionState(string stageId, string displayName, bool isUnlocked, bool hasScene, bool isCompleted)
    {
        StageId = stageId;
        DisplayName = displayName;
        IsUnlocked = isUnlocked;
        HasScene = hasScene;
        IsCompleted = isCompleted;
    }

    public string StageId { get; }
    public string DisplayName { get; }
    public bool IsUnlocked { get; }
    public bool HasScene { get; }
    public bool IsCompleted { get; }
    public bool CanEnter => IsUnlocked && HasScene;
}
