public interface IStageProgressStore
{
    int CompletedStageCount { get; }
    bool IsCompleted(string stageId);
    bool TryMarkCompleted(string stageId);
    void MarkCompleted(string stageId);
}
