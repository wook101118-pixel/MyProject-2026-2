using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class StageSelectView : MonoBehaviour
{
    [Header("Input")]
    [SerializeField] private StageLandInputReader landInputReader;

    [Header("Tooltip")]
    [SerializeField] private Canvas canvas;
    [SerializeField] private RectTransform tooltipRoot;
    [SerializeField] private TMP_Text tooltipText;
    [SerializeField] private Vector2 tooltipOffset = new Vector2(28f, -24f);

    [Header("Cursor and Navigation")]
    [SerializeField] private GameCursorController cursorController;
    [SerializeField] private Button backButton;
    [SerializeField] private InputActionReference cancelAction;

    [Header("Entry Confirmation")]
    [SerializeField] private CanvasGroup confirmationRoot;
    [SerializeField] private TMP_Text confirmationMessage;
    [SerializeField] private Button confirmButton;
    [SerializeField] private Button cancelButton;

    private readonly Dictionary<string, StageSelectionState> states = new Dictionary<string, StageSelectionState>(StringComparer.Ordinal);
    private StageLandTarget hoveredTarget;
    private bool requestingCursor;

    public event Action<string> StageRequested;
    public event Action BackRequested;
    public event Action EntryConfirmed;
    public event Action EntryCancelled;

    public bool IsConfirmationOpen { get; private set; }

    private void Awake()
    {
        HideHover();
        SetConfirmationVisible(false);
    }

    private void OnEnable()
    {
        if (landInputReader != null)
        {
            landInputReader.HoverChanged += HandleHoverChanged;
            landInputReader.PointerMoved += HandlePointerMoved;
            landInputReader.LandClicked += HandleLandClicked;
        }

        backButton?.onClick.AddListener(InvokeBack);
        confirmButton?.onClick.AddListener(InvokeConfirm);
        cancelButton?.onClick.AddListener(InvokeCancelConfirmation);
        if (cancelAction != null && cancelAction.action != null)
        {
            cancelAction.action.performed += HandleCancel;
            cancelAction.action.Enable();
        }
    }

    private void OnDisable()
    {
        if (landInputReader != null)
        {
            landInputReader.HoverChanged -= HandleHoverChanged;
            landInputReader.PointerMoved -= HandlePointerMoved;
            landInputReader.LandClicked -= HandleLandClicked;
        }

        backButton?.onClick.RemoveListener(InvokeBack);
        confirmButton?.onClick.RemoveListener(InvokeConfirm);
        cancelButton?.onClick.RemoveListener(InvokeCancelConfirmation);
        if (cancelAction?.action != null)
        {
            cancelAction.action.performed -= HandleCancel;
        }
        HideHover();
        SetConfirmationVisible(false);
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (hasFocus == false)
        {
            HideHover();
        }
    }

    public void Display(StageSelectionState[] stageStates)
    {
        states.Clear();
        if (stageStates == null)
        {
            HideHover();
            return;
        }

        for (int i = 0; i < stageStates.Length; i++)
        {
            StageSelectionState state = stageStates[i];
            if (string.IsNullOrWhiteSpace(state.StageId) == false)
            {
                states[state.StageId] = state;
            }
        }
    }

    public void ShowEntryConfirmation(string displayName)
    {
        if (IsConfirmationOpen)
        {
            return;
        }

        HideHover();
        if (confirmationMessage != null)
        {
            confirmationMessage.text = $"\"{displayName}\"에 입장하시겠습니까?";
        }

        SetConfirmationVisible(true);
    }

    public void CloseEntryConfirmation()
    {
        SetConfirmationVisible(false);
    }

    private void HandleHoverChanged(StageLandTarget target, Vector2 pointerPosition)
    {
        if (IsConfirmationOpen)
        {
            HideHover();
            return;
        }

        hoveredTarget = target;
        if (target == null || states.TryGetValue(target.StageId, out StageSelectionState state) == false)
        {
            HideHover();
            return;
        }

        if (tooltipText != null)
        {
            tooltipText.text = BuildTooltip(state);
        }

        if (tooltipRoot != null)
        {
            tooltipRoot.gameObject.SetActive(true);
            PositionTooltip(pointerPosition);
        }

        RequestCursor(state.CanEnter ? GameCursorType.Interaction : GameCursorType.InteractionBlocked);
    }

    private void HandlePointerMoved(Vector2 pointerPosition)
    {
        if (IsConfirmationOpen)
        {
            return;
        }

        if (hoveredTarget != null && tooltipRoot != null && tooltipRoot.gameObject.activeSelf)
        {
            PositionTooltip(pointerPosition);
        }
    }

    private void HandleLandClicked(StageLandTarget target)
    {
        if (IsConfirmationOpen == false && target != null)
        {
            StageRequested?.Invoke(target.StageId);
        }
    }

    private static string BuildTooltip(StageSelectionState state)
    {
        if (state.IsUnlocked == false)
        {
            return $"{state.DisplayName}\n이전 스테이지를 먼저 클리어하세요";
        }

        if (state.HasScene == false)
        {
            return $"{state.DisplayName}\n씬이 연결되지 않았습니다";
        }

        if (state.IsCompleted)
        {
            return $"{state.DisplayName} (클리어됨)";
        }

        return state.DisplayName;
    }

    private void PositionTooltip(Vector2 screenPosition)
    {
        if (canvas == null || tooltipRoot == null)
        {
            return;
        }

        RectTransform canvasRect = canvas.transform as RectTransform;
        Camera eventCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        if (canvasRect == null || RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPosition, eventCamera, out Vector2 localPoint) == false)
        {
            return;
        }

        Vector2 position = localPoint + tooltipOffset;
        Rect bounds = canvasRect.rect;
        Vector2 size = tooltipRoot.rect.size;
        position.x = Mathf.Clamp(position.x, bounds.xMin, bounds.xMax - size.x);
        position.y = Mathf.Clamp(position.y, bounds.yMin + size.y, bounds.yMax);
        tooltipRoot.anchoredPosition = position;
    }

    private void RequestCursor(GameCursorType cursorType)
    {
        if (cursorController == null)
        {
            return;
        }

        cursorController.RequestCursor(cursorType, this);
        requestingCursor = true;
    }

    private void HideHover()
    {
        hoveredTarget = null;
        if (tooltipRoot != null)
        {
            tooltipRoot.gameObject.SetActive(false);
        }

        if (requestingCursor && cursorController != null)
        {
            cursorController.ClearCursorRequest(this);
        }

        requestingCursor = false;
    }

    private void HandleCancel(InputAction.CallbackContext context)
    {
        if (IsConfirmationOpen)
        {
            InvokeCancelConfirmation();
            return;
        }

        BackRequested?.Invoke();
    }

    private void InvokeBack()
    {
        if (IsConfirmationOpen)
        {
            InvokeCancelConfirmation();
            return;
        }

        BackRequested?.Invoke();
    }

    private void InvokeConfirm()
    {
        if (IsConfirmationOpen)
        {
            EntryConfirmed?.Invoke();
        }
    }

    private void InvokeCancelConfirmation()
    {
        if (IsConfirmationOpen == false)
        {
            return;
        }

        SetConfirmationVisible(false);
        EntryCancelled?.Invoke();
    }

    private void SetConfirmationVisible(bool visible)
    {
        IsConfirmationOpen = visible;
        if (confirmationRoot != null)
        {
            confirmationRoot.alpha = visible ? 1f : 0f;
            confirmationRoot.interactable = visible;
            confirmationRoot.blocksRaycasts = visible;
            confirmationRoot.gameObject.SetActive(visible);
        }

        if (backButton != null)
        {
            backButton.interactable = visible == false;
        }
    }
}
