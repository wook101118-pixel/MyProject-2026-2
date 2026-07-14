using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class SaveSlotView : MonoBehaviour
{
    [Header("Slot Panel")]
    [SerializeField] private CanvasGroup panelRoot;
    [SerializeField] private Button closeButton;

    [Header("Exactly Three Slots")]
    [SerializeField] private Button[] slotSelectButtons = new Button[StageProgressSlotRepository.SlotCount];
    [SerializeField] private Button[] slotDeleteButtons = new Button[StageProgressSlotRepository.SlotCount];
    [SerializeField] private TMP_Text[] slotNameTexts = new TMP_Text[StageProgressSlotRepository.SlotCount];
    [SerializeField] private TMP_Text[] slotStatusTexts = new TMP_Text[StageProgressSlotRepository.SlotCount];
    [SerializeField] private TMP_Text[] slotProgressTexts = new TMP_Text[StageProgressSlotRepository.SlotCount];

    [Header("Delete Confirmation")]
    [SerializeField] private CanvasGroup deleteConfirmationRoot;
    [SerializeField] private TMP_Text deleteConfirmationMessage;
    [SerializeField] private Button deleteConfirmButton;
    [SerializeField] private Button deleteCancelButton;

    private UnityAction[] selectActions;
    private UnityAction[] deleteActions;
    private bool subscribed;

    public event Action<int> SlotSelected;
    public event Action<int> DeleteRequested;
    public event Action DeleteConfirmed;
    public event Action DeleteCancelled;
    public event Action CloseRequested;

    public bool IsOpen { get; private set; }
    public bool IsDeleteConfirmationOpen { get; private set; }

    private void Awake()
    {
        EnsureActions();
        SetDeleteConfirmationVisible(false);
        IsOpen = panelRoot != null && panelRoot.gameObject.activeSelf;
    }

    private void OnEnable()
    {
        Subscribe();
    }

    private void OnDisable()
    {
        Unsubscribe();
    }

    public void Open()
    {
        SetPanelVisible(true);
        SelectFirstSlot();
    }

    public void Close()
    {
        SetDeleteConfirmationVisible(false);
        SetPanelVisible(false);
    }

    public void Display(StageProgressSlotSummary[] summaries)
    {
        if (summaries == null || summaries.Length != StageProgressSlotRepository.SlotCount)
        {
            Debug.LogWarning($"{nameof(SaveSlotView)} requires exactly three slot summaries.", this);
            return;
        }

        for (int i = 0; i < summaries.Length; i++)
        {
            StageProgressSlotSummary summary = summaries[i];
            SetText(slotNameTexts, i, $"파일 {summary.SlotNumber}");
            SetText(slotStatusTexts, i, summary.HasData ? "저장 데이터 있음" : "저장 데이터 없음");
            SetText(slotProgressTexts, i, $"진행도 {summary.ProgressText}");

            if (slotSelectButtons != null && i < slotSelectButtons.Length && slotSelectButtons[i] != null)
            {
                slotSelectButtons[i].interactable = true;
            }

            if (slotDeleteButtons != null && i < slotDeleteButtons.Length && slotDeleteButtons[i] != null)
            {
                slotDeleteButtons[i].interactable = summary.HasData;
            }
        }
    }

    public void ShowDeleteConfirmation(int slotNumber)
    {
        if (deleteConfirmationMessage != null)
        {
            deleteConfirmationMessage.text = $"파일 {slotNumber}의 저장 데이터를 삭제하시겠습니까?";
        }

        SetDeleteConfirmationVisible(true);
        deleteConfirmButton?.Select();
    }

    public void HideDeleteConfirmation()
    {
        SetDeleteConfirmationVisible(false);
        SelectFirstSlot();
    }

    public void SetInteractable(bool interactable)
    {
        if (panelRoot != null)
        {
            panelRoot.interactable = interactable;
        }
    }

    private void Subscribe()
    {
        if (subscribed)
        {
            return;
        }

        EnsureActions();
        for (int i = 0; i < StageProgressSlotRepository.SlotCount; i++)
        {
            GetButton(slotSelectButtons, i)?.onClick.AddListener(selectActions[i]);
            GetButton(slotDeleteButtons, i)?.onClick.AddListener(deleteActions[i]);
        }

        closeButton?.onClick.AddListener(InvokeClose);
        deleteConfirmButton?.onClick.AddListener(InvokeDeleteConfirmed);
        deleteCancelButton?.onClick.AddListener(InvokeDeleteCancelled);
        subscribed = true;
    }

    private void Unsubscribe()
    {
        if (subscribed == false)
        {
            return;
        }

        for (int i = 0; i < StageProgressSlotRepository.SlotCount; i++)
        {
            GetButton(slotSelectButtons, i)?.onClick.RemoveListener(selectActions[i]);
            GetButton(slotDeleteButtons, i)?.onClick.RemoveListener(deleteActions[i]);
        }

        closeButton?.onClick.RemoveListener(InvokeClose);
        deleteConfirmButton?.onClick.RemoveListener(InvokeDeleteConfirmed);
        deleteCancelButton?.onClick.RemoveListener(InvokeDeleteCancelled);
        subscribed = false;
    }

    private void EnsureActions()
    {
        if (selectActions != null && deleteActions != null)
        {
            return;
        }

        selectActions = new UnityAction[StageProgressSlotRepository.SlotCount];
        deleteActions = new UnityAction[StageProgressSlotRepository.SlotCount];
        for (int i = 0; i < StageProgressSlotRepository.SlotCount; i++)
        {
            int slotNumber = i + 1;
            selectActions[i] = () => SlotSelected?.Invoke(slotNumber);
            deleteActions[i] = () => DeleteRequested?.Invoke(slotNumber);
        }
    }

    private void InvokeClose()
    {
        if (IsDeleteConfirmationOpen)
        {
            InvokeDeleteCancelled();
            return;
        }

        CloseRequested?.Invoke();
    }

    private void InvokeDeleteConfirmed()
    {
        if (IsDeleteConfirmationOpen)
        {
            DeleteConfirmed?.Invoke();
        }
    }

    private void InvokeDeleteCancelled()
    {
        if (IsDeleteConfirmationOpen)
        {
            DeleteCancelled?.Invoke();
        }
    }

    private void SetPanelVisible(bool visible)
    {
        IsOpen = visible;
        if (panelRoot == null)
        {
            return;
        }

        panelRoot.alpha = visible ? 1f : 0f;
        panelRoot.interactable = visible;
        panelRoot.blocksRaycasts = visible;
        panelRoot.gameObject.SetActive(visible);
    }

    private void SetDeleteConfirmationVisible(bool visible)
    {
        IsDeleteConfirmationOpen = visible;
        if (deleteConfirmationRoot == null)
        {
            return;
        }

        deleteConfirmationRoot.alpha = visible ? 1f : 0f;
        deleteConfirmationRoot.interactable = visible;
        deleteConfirmationRoot.blocksRaycasts = visible;
        deleteConfirmationRoot.gameObject.SetActive(visible);
    }

    private void SelectFirstSlot()
    {
        Button firstButton = GetButton(slotSelectButtons, 0);
        if (firstButton == null || firstButton.interactable == false)
        {
            return;
        }

        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(firstButton.gameObject);
        }

        firstButton.Select();
    }

    private static Button GetButton(Button[] buttons, int index)
    {
        return buttons != null && index >= 0 && index < buttons.Length ? buttons[index] : null;
    }

    private static void SetText(TMP_Text[] texts, int index, string value)
    {
        if (texts != null && index >= 0 && index < texts.Length && texts[index] != null)
        {
            texts[index].text = value;
        }
    }
}
