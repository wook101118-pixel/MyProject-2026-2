using _02_Scripts._03_Manager;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class StageCompletionRecorder : MonoBehaviour
{
    [SerializeField] private string stageId;
    [SerializeField] private WaveManager waveManager;

    private bool recordedThisSession;

    public string StageId => stageId != null ? stageId.Trim() : string.Empty;

    private void OnEnable()
    {
        if (waveManager != null)
        {
            waveManager.StateChanged += HandleWaveStateChanged;
            if (waveManager.CurrentState == WaveState.Victory)
            {
                RecordCompletion();
            }
        }
    }

    private void OnDisable()
    {
        if (waveManager != null)
        {
            waveManager.StateChanged -= HandleWaveStateChanged;
        }
    }

    private void HandleWaveStateChanged(WaveState state)
    {
        if (state == WaveState.Victory)
        {
            RecordCompletion();
        }
    }

    private void RecordCompletion()
    {
        if (recordedThisSession)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(stageId))
        {
            Debug.LogWarning($"{nameof(StageCompletionRecorder)} on {name} needs a Stage ID.", this);
            return;
        }

        if (StageProgressIds.IsKnown(stageId) == false)
        {
            Debug.LogWarning($"{nameof(StageCompletionRecorder)} on {name} ignored unsupported Stage ID '{StageId}'.", this);
            return;
        }

        if (StageProgressSession.TryGetActiveStore(out IStageProgressStore progressStore) == false)
        {
            Debug.LogWarning($"{nameof(StageCompletionRecorder)} on {name} did not save '{StageId}' because no save slot is active.", this);
            return;
        }

        recordedThisSession = progressStore.TryMarkCompleted(StageId);
    }
}
