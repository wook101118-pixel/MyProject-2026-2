using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class TutorialOverlayView : MonoBehaviour
{
    [SerializeField] private GameObject messagePanel;
    [SerializeField] private TMP_Text messageText;
    [SerializeField] private Button continueButton;
    [SerializeField] private RectTransform focusFrame;
    [SerializeField] private RectTransform secondaryFocusFrame;
    [SerializeField] private Canvas rootCanvas;
    [SerializeField] private Camera uiCamera;
    [SerializeField] private float focusPadding = 12f;
    [SerializeField] private float pulseSpeed = 3f;

    private RectTransform primaryTarget;
    private RectTransform secondaryTarget;
    private readonly Vector3[] corners = new Vector3[4];

    public event Action ContinueRequested;

    private void Awake()
    {
        if (continueButton != null)
        {
            continueButton.onClick.RemoveListener(HandleContinue);
            continueButton.onClick.AddListener(HandleContinue);
        }
    }

    private void OnDestroy()
    {
        if (continueButton != null)
        {
            continueButton.onClick.RemoveListener(HandleContinue);
        }
    }

    private void Update()
    {
        PositionFrame(focusFrame, primaryTarget);
        PositionFrame(secondaryFocusFrame, secondaryTarget);
        float scale = 1f + Mathf.Sin(Time.unscaledTime * pulseSpeed) * 0.035f;
        if (focusFrame != null) focusFrame.localScale = Vector3.one * scale;
        if (secondaryFocusFrame != null) secondaryFocusFrame.localScale = Vector3.one * scale;
    }

    public void Show(string message, RectTransform primary, RectTransform secondary, bool showContinue)
    {
        if (messagePanel != null) messagePanel.SetActive(true);
        if (messageText != null) messageText.text = message ?? string.Empty;
        if (continueButton != null) continueButton.gameObject.SetActive(showContinue);
        primaryTarget = primary;
        secondaryTarget = secondary;
        SetFrameVisible(focusFrame, primaryTarget != null);
        SetFrameVisible(secondaryFocusFrame, secondaryTarget != null);
    }

    public void Hide()
    {
        if (messagePanel != null) messagePanel.SetActive(false);
        primaryTarget = null;
        secondaryTarget = null;
        SetFrameVisible(focusFrame, false);
        SetFrameVisible(secondaryFocusFrame, false);
    }

    private void HandleContinue() => ContinueRequested?.Invoke();

    private void PositionFrame(RectTransform frame, RectTransform target)
    {
        if (frame == null || target == null || rootCanvas == null)
        {
            return;
        }

        target.GetWorldCorners(corners);
        RectTransform canvasRect = rootCanvas.transform as RectTransform;
        Camera camera = rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : uiCamera;
        Vector2 min = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
        Vector2 max = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
        for (int i = 0; i < corners.Length; i++)
        {
            Vector2 screen = RectTransformUtility.WorldToScreenPoint(camera, corners[i]);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, camera, out Vector2 local);
            min = Vector2.Min(min, local);
            max = Vector2.Max(max, local);
        }

        frame.anchoredPosition = (min + max) * 0.5f;
        frame.sizeDelta = max - min + Vector2.one * focusPadding * 2f;
    }

    private static void SetFrameVisible(RectTransform frame, bool visible)
    {
        if (frame != null) frame.gameObject.SetActive(visible);
    }
}
