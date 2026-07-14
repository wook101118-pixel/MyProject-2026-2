using _02_Scripts._03_Manager;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class WaveSkipButtonPresenter : MonoBehaviour
{
    [SerializeField] private Button button;
    [SerializeField] private Image startButtonImage;
    [SerializeField] private Image skipIcon;
    [SerializeField] private TMP_Text countdownText;
    [SerializeField] private WaveManager waveManager;
    [SerializeField] private WaveIntermissionController intermissionController;

    private Color startButtonColor;
    private bool startButtonColorCaptured;

    private void OnEnable()
    {
        if (button != null)
        {
            button.onClick.RemoveListener(HandleClick);
            button.onClick.AddListener(HandleClick);
        }

        if (waveManager != null)
        {
            waveManager.StateChanged -= HandleWaveStateChanged;
            waveManager.StateChanged += HandleWaveStateChanged;
        }

        if (intermissionController != null)
        {
            intermissionController.RemainingTimeChanged -= HandleRemainingTimeChanged;
            intermissionController.RemainingTimeChanged += HandleRemainingTimeChanged;
        }

        ConfigureSkipIcon();
        CaptureStartButtonColor();
        Refresh();
    }

    private void OnDisable()
    {
        if (button != null)
        {
            button.onClick.RemoveListener(HandleClick);
        }

        if (waveManager != null)
        {
            waveManager.StateChanged -= HandleWaveStateChanged;
        }

        if (intermissionController != null)
        {
            intermissionController.RemainingTimeChanged -= HandleRemainingTimeChanged;
        }
    }

    private void HandleClick()
    {
        if (waveManager == null)
        {
            return;
        }

        if (waveManager.CurrentState == WaveState.Preparation && waveManager.HasAnyWaveStarted == false)
        {
            waveManager.TryStartNextWave();
            return;
        }

        if (waveManager.CurrentState == WaveState.WaveRunning ||
            waveManager.CurrentState == WaveState.BetweenWaves)
        {
            intermissionController?.TryStartEarly();
        }
    }

    private void HandleWaveStateChanged(WaveState state)
    {
        Refresh();
    }

    private void HandleRemainingTimeChanged(float timeRemaining)
    {
        Refresh();
    }

    private void Refresh()
    {
        if (button == null || waveManager == null)
        {
            return;
        }

        WaveState state = waveManager.CurrentState;
        if (state == WaveState.Victory || state == WaveState.Defeat ||
            (waveManager.HasAnyWaveStarted && waveManager.HasNextWave == false))
        {
            button.interactable = false;
            gameObject.SetActive(false);
            return;
        }

        bool isStartMode = state == WaveState.Preparation && waveManager.HasAnyWaveStarted == false;
        if (isStartMode)
        {
            ShowStartMode();
            button.interactable = true;
            SetCountdownText(string.Empty, false);
            return;
        }

        ShowSkipMode();
        bool canSkip = (state == WaveState.WaveRunning || state == WaveState.BetweenWaves) &&
                       intermissionController != null &&
                       intermissionController.CanStartEarly;
        button.interactable = canSkip;
        RefreshCountdown(intermissionController != null ? intermissionController.RemainingTime : 0f);
    }

    private void RefreshCountdown(float timeRemaining)
    {
        bool show = waveManager != null && waveManager.HasNextWave &&
                    intermissionController != null && intermissionController.IsCountingDown &&
                    (waveManager.CurrentState == WaveState.WaveRunning ||
                     waveManager.CurrentState == WaveState.BetweenWaves);
        SetCountdownText(show ? $"{Mathf.CeilToInt(timeRemaining)}s" : string.Empty, show);
    }

    private void SetCountdownText(string value, bool visible)
    {
        if (countdownText == null)
        {
            return;
        }

        countdownText.text = value;
        countdownText.gameObject.SetActive(visible);
    }

    private void ConfigureSkipIcon()
    {
        if (skipIcon == null)
        {
            return;
        }

        skipIcon.raycastTarget = false;
        Vector3 localScale = skipIcon.rectTransform.localScale;
        float xMagnitude = Mathf.Approximately(localScale.x, 0f) ? 1f : Mathf.Abs(localScale.x);
        localScale.x = -xMagnitude;
        skipIcon.rectTransform.localScale = localScale;
    }

    private void CaptureStartButtonColor()
    {
        if (startButtonImage == null || startButtonColorCaptured)
        {
            return;
        }

        startButtonColor = startButtonImage.color;
        startButtonColorCaptured = true;
    }

    private void ShowStartMode()
    {
        if (startButtonImage != null)
        {
            CaptureStartButtonColor();
            startButtonImage.color = startButtonColor;
            button.targetGraphic = startButtonImage;
        }

        if (skipIcon != null)
        {
            skipIcon.gameObject.SetActive(false);
        }
    }

    private void ShowSkipMode()
    {
        if (startButtonImage != null)
        {
            CaptureStartButtonColor();
            Color hiddenColor = startButtonColor;
            hiddenColor.a = 0f;
            startButtonImage.color = hiddenColor;
        }

        if (skipIcon != null)
        {
            skipIcon.gameObject.SetActive(true);
            button.targetGraphic = skipIcon;
        }
    }
}
