using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class CommonSettingsWindow : MonoBehaviour, IMenuPanelService
{
    [Header("Window")]
    [SerializeField] private CanvasGroup window;
    [SerializeField] private Button openButton;
    [SerializeField] private InputActionReference cancelAction;
    [SerializeField] private bool handleCancelAction = true;
    [Min(0f)] [SerializeField] private float fadeDuration = 0.16f;

    [Header("In-game pause (optional)")]
    [SerializeField] private GameTimeController gameTimeController;
    [SerializeField] private GameAudioService audioService;

    private Coroutine fadeCoroutine;
    private bool ownsPause;

    public bool IsOpen { get; private set; }
    public bool IsAnyPanelOpen => IsOpen;
    public event Action PanelOpened;
    public event Action PanelClosing;
    public event Action PanelClosed;

    private void Awake()
    {
        SetImmediate(false);
    }

    private void OnEnable()
    {
        openButton?.onClick.AddListener(OpenSettings);
        if (handleCancelAction && cancelAction != null && cancelAction.action != null)
        {
            cancelAction.action.performed += HandleCancel;
            cancelAction.action.Enable();
        }
    }

    private void OnDisable()
    {
        openButton?.onClick.RemoveListener(OpenSettings);
        if (cancelAction != null && cancelAction.action != null)
        {
            cancelAction.action.performed -= HandleCancel;
        }

        StopFade();
        ReleaseOwnedPause();
        SetImmediate(false);
    }

    public void OpenSettings()
    {
        if (IsOpen) return;

        IsOpen = true;
        if (gameTimeController != null)
        {
            ownsPause = gameTimeController.RequestPause(this);
            if (ownsPause)
            {
                audioService?.PlayUI(SoundId.Pause);
            }
        }

        StartFade(true);
        PanelOpened?.Invoke();
    }

    public void OpenCredits()
    {
        // Credits are deliberately not implemented.
    }

    public void CloseCurrentPanel()
    {
        if (IsOpen == false) return;

        IsOpen = false;
        PanelClosing?.Invoke();
        bool resumedGameplay = ReleaseOwnedPause();
        if (resumedGameplay)
        {
            audioService?.PlayUI(SoundId.Resume);
        }
        StartFade(false);
    }

    private void HandleCancel(InputAction.CallbackContext context)
    {
        if (IsOpen == false) return;

        if (gameTimeController == null)
        {
            audioService?.PlayUI(SoundId.UICancel);
        }

        CloseCurrentPanel();
    }

    private void StartFade(bool show)
    {
        StopFade();
        fadeCoroutine = StartCoroutine(Fade(show));
    }

    private IEnumerator Fade(bool show)
    {
        if (window == null)
        {
            if (show == false) PanelClosed?.Invoke();
            yield break;
        }

        window.gameObject.SetActive(true);
        window.interactable = show;
        window.blocksRaycasts = show;
        float from = window.alpha;
        float to = show ? 1f : 0f;
        float duration = Mathf.Max(0f, fadeDuration);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            window.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(elapsed / duration));
            yield return null;
        }

        window.alpha = to;
        if (show == false)
        {
            window.interactable = false;
            window.blocksRaycasts = false;
            window.gameObject.SetActive(false);
            PanelClosed?.Invoke();
        }

        fadeCoroutine = null;
    }

    private void SetImmediate(bool show)
    {
        IsOpen = show;
        if (window == null) return;
        window.alpha = show ? 1f : 0f;
        window.interactable = show;
        window.blocksRaycasts = show;
        window.gameObject.SetActive(show);
    }

    private bool ReleaseOwnedPause()
    {
        bool released = false;
        if (ownsPause && gameTimeController != null)
        {
            released = gameTimeController.ReleasePause(this);
        }
        ownsPause = false;
        return released && gameTimeController != null && gameTimeController.IsPaused == false;
    }

    private void StopFade()
    {
        if (fadeCoroutine == null) return;
        StopCoroutine(fadeCoroutine);
        fadeCoroutine = null;
    }
}
