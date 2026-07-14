using System;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class SaveSlotController : MonoBehaviour
{
    private SaveSlotView view;
    private ISceneTransitionService sceneTransitionService;
    private StageProgressSlotRepository repository;
    private int pendingDeleteSlot;
    private bool initialized;
    private bool subscribed;

    public event Action PanelOpened;
    public event Action PanelClosed;

    public void Initialize(
        SaveSlotView slotView,
        ISceneTransitionService sceneTransition,
        StageProgressSlotRepository progressRepository)
    {
        Unsubscribe();
        view = slotView;
        sceneTransitionService = sceneTransition;
        repository = progressRepository;
        initialized = true;
        Subscribe();
    }

    private void OnEnable()
    {
        Subscribe();
    }

    private void OnDisable()
    {
        Unsubscribe();
    }

    public bool Open()
    {
        if (view == null || repository == null)
        {
            Debug.LogWarning($"{nameof(SaveSlotController)} on {name} has missing dependencies.", this);
            return false;
        }

        RefreshView();
        view.Open();
        PanelOpened?.Invoke();
        return true;
    }

    private void HandleSlotSelected(int slotNumber)
    {
        if (repository == null || sceneTransitionService == null || view == null)
        {
            Debug.LogWarning($"{nameof(SaveSlotController)} cannot select a slot because a dependency is missing.", this);
            return;
        }

        view.SetInteractable(false);
        if (repository.TryOpenOrCreate(slotNumber, out IStageProgressStore store) == false)
        {
            view.SetInteractable(true);
            RefreshView();
            return;
        }

        StageProgressSession.ActivateSlot(slotNumber, store);
        if (sceneTransitionService.TryLoadConfiguredScene() == false)
        {
            view.SetInteractable(true);
        }
    }

    private void HandleDeleteRequested(int slotNumber)
    {
        pendingDeleteSlot = slotNumber;
        view?.ShowDeleteConfirmation(slotNumber);
    }

    private void HandleDeleteConfirmed()
    {
        if (pendingDeleteSlot == 0 || repository == null)
        {
            return;
        }

        int slotNumber = pendingDeleteSlot;
        pendingDeleteSlot = 0;
        if (repository.Delete(slotNumber))
        {
            StageProgressSession.ClearIfActive(slotNumber);
        }

        view?.HideDeleteConfirmation();
        RefreshView();
    }

    private void HandleDeleteCancelled()
    {
        pendingDeleteSlot = 0;
        view?.HideDeleteConfirmation();
    }

    private void HandleCloseRequested()
    {
        pendingDeleteSlot = 0;
        view?.Close();
        PanelClosed?.Invoke();
    }

    private void RefreshView()
    {
        if (view == null || repository == null)
        {
            return;
        }

        StageProgressSlotSummary[] summaries = new StageProgressSlotSummary[StageProgressSlotRepository.SlotCount];
        for (int i = 0; i < summaries.Length; i++)
        {
            summaries[i] = repository.GetSummary(i + 1);
        }

        view.Display(summaries);
    }

    private void Subscribe()
    {
        if (initialized == false || subscribed || view == null)
        {
            return;
        }

        view.SlotSelected += HandleSlotSelected;
        view.DeleteRequested += HandleDeleteRequested;
        view.DeleteConfirmed += HandleDeleteConfirmed;
        view.DeleteCancelled += HandleDeleteCancelled;
        view.CloseRequested += HandleCloseRequested;
        subscribed = true;
    }

    private void Unsubscribe()
    {
        if (subscribed == false || view == null)
        {
            return;
        }

        view.SlotSelected -= HandleSlotSelected;
        view.DeleteRequested -= HandleDeleteRequested;
        view.DeleteConfirmed -= HandleDeleteConfirmed;
        view.DeleteCancelled -= HandleDeleteCancelled;
        view.CloseRequested -= HandleCloseRequested;
        subscribed = false;
    }
}
