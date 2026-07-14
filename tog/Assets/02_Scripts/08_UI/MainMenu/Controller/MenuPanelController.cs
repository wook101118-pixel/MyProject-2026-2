using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Legacy settings-only panel adapter. New scenes use CommonSettingsWindow.
[DisallowMultipleComponent]
public sealed class MenuPanelController : MonoBehaviour, IMenuPanelService
{
    [SerializeField] private CanvasGroup settingsPanel;
    [SerializeField] private Button settingsCloseButton;
    [Min(0f)] [SerializeField] private float fadeDuration = 0.16f;

    private Coroutine fadeCoroutine;
    public bool IsAnyPanelOpen { get; private set; }
    public event Action PanelOpened;
    public event Action PanelClosed;

    private void Awake() => SetImmediate(false);

    private void OnEnable() => settingsCloseButton?.onClick.AddListener(CloseCurrentPanel);

    private void OnDisable()
    {
        settingsCloseButton?.onClick.RemoveListener(CloseCurrentPanel);
        if (fadeCoroutine != null) StopCoroutine(fadeCoroutine);
        fadeCoroutine = null;
        SetImmediate(false);
    }

    public void OpenSettings()
    {
        if (IsAnyPanelOpen) return;
        IsAnyPanelOpen = true;
        StartFade(true);
        PanelOpened?.Invoke();
    }

    public void CloseCurrentPanel()
    {
        if (IsAnyPanelOpen == false) return;
        IsAnyPanelOpen = false;
        StartFade(false);
    }

    private void StartFade(bool show)
    {
        if (fadeCoroutine != null) StopCoroutine(fadeCoroutine);
        fadeCoroutine = StartCoroutine(Fade(show));
    }

    private IEnumerator Fade(bool show)
    {
        if (settingsPanel == null)
        {
            if (show == false) PanelClosed?.Invoke();
            yield break;
        }

        settingsPanel.gameObject.SetActive(true);
        settingsPanel.interactable = show;
        settingsPanel.blocksRaycasts = show;
        float start = settingsPanel.alpha;
        float target = show ? 1f : 0f;
        float duration = Mathf.Max(0f, fadeDuration);
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            settingsPanel.alpha = Mathf.Lerp(start, target, Mathf.Clamp01(elapsed / duration));
            yield return null;
        }
        settingsPanel.alpha = target;

        if (show == false)
        {
            settingsPanel.interactable = false;
            settingsPanel.blocksRaycasts = false;
            settingsPanel.gameObject.SetActive(false);
            PanelClosed?.Invoke();
        }
        fadeCoroutine = null;
    }

    private void SetImmediate(bool show)
    {
        IsAnyPanelOpen = show;
        if (settingsPanel == null) return;
        settingsPanel.alpha = show ? 1f : 0f;
        settingsPanel.interactable = show;
        settingsPanel.blocksRaycasts = show;
        settingsPanel.gameObject.SetActive(show);
    }
}
