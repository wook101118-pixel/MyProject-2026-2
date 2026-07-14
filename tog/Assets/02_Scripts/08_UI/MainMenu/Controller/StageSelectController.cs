using UnityEngine;

[DisallowMultipleComponent]
public sealed class StageSelectController : MonoBehaviour
{
    [SerializeField] private StageSelectionData stageSelectionData;
    [SerializeField] private StageSelectView view;
    [SerializeField] private SceneTransitionService sceneTransitionService;
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    private IStageProgressStore progressStore;
    private StageUnlockService unlockService;
    private StageSelectionEntry pendingEntry;
    private bool warnedMissingActiveSlot;

    private void Awake()
    {
        ResolveProgressStore();
        unlockService = new StageUnlockService(progressStore);
        RefreshView();
    }

    private void OnEnable()
    {
        if (view == null) return;
        view.StageRequested += HandleStageRequested;
        view.BackRequested += HandleBackRequested;
        view.EntryConfirmed += HandleEntryConfirmed;
        view.EntryCancelled += HandleEntryCancelled;
        RefreshView();
    }

    private void OnDisable()
    {
        if (view == null) return;
        view.StageRequested -= HandleStageRequested;
        view.BackRequested -= HandleBackRequested;
        view.EntryConfirmed -= HandleEntryConfirmed;
        view.EntryCancelled -= HandleEntryCancelled;
        pendingEntry = null;
    }

    private void HandleStageRequested(string stageId)
    {
        StageSelectionEntry entry = stageSelectionData != null ? stageSelectionData.GetById(stageId) : null;
        if (entry == null)
        {
            Debug.LogWarning($"{nameof(StageSelectController)} has no stage data for Stage ID '{stageId}'.", this);
            return;
        }

        if (unlockService == null || unlockService.IsUnlocked(entry) == false)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(entry.SceneName))
        {
            Debug.LogWarning($"Stage '{entry.DisplayName}' has no Scene Name. Assign it in Stage Selection Data.asset.", this);
            return;
        }

        pendingEntry = entry;
        view?.ShowEntryConfirmation(entry.DisplayName);
    }

    private void HandleBackRequested()
    {
        if (view != null && view.IsConfirmationOpen)
        {
            return;
        }

        sceneTransitionService?.TryLoadScene(mainMenuSceneName);
    }

    private void HandleEntryConfirmed()
    {
        if (pendingEntry == null || sceneTransitionService == null)
        {
            return;
        }

        sceneTransitionService.TryLoadScene(pendingEntry.SceneName);
    }

    private void HandleEntryCancelled()
    {
        pendingEntry = null;
    }

    private void RefreshView()
    {
        if (view == null)
        {
            return;
        }

        if (stageSelectionData == null)
        {
            view.Display(null);
            return;
        }

        ResolveProgressStore();
        unlockService = new StageUnlockService(progressStore);
        StageSelectionState[] states = new StageSelectionState[stageSelectionData.Count];
        for (int i = 0; i < states.Length; i++)
        {
            StageSelectionEntry entry = stageSelectionData.Get(i);
            states[i] = entry == null
                ? default
                : new StageSelectionState(
                    entry.StageId,
                    entry.DisplayName,
                    unlockService.IsUnlocked(entry),
                    string.IsNullOrWhiteSpace(entry.SceneName) == false,
                    progressStore != null && progressStore.IsCompleted(entry.StageId));
        }

        view.Display(states);
    }

    private void ResolveProgressStore()
    {
        if (StageProgressSession.TryGetActiveStore(out IStageProgressStore activeStore))
        {
            progressStore = activeStore;
            warnedMissingActiveSlot = false;
            return;
        }

        progressStore = null;
        if (warnedMissingActiveSlot == false)
        {
            Debug.LogWarning($"{nameof(StageSelectController)} has no active save slot. Select a file from MainMenu before entering StageSelectScene.", this);
            warnedMissingActiveSlot = true;
        }
    }
}
