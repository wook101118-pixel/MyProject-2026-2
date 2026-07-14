using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class KeyInfoWindow : MonoBehaviour
{
    [Serializable]
    private sealed class KeyInfoRow
    {
        [SerializeField] private InputActionReference action;
        [SerializeField] private string bindingId;
        [SerializeField] private TMP_Text bindingText;

        public InputAction Action => action != null ? action.action : null;
        public string BindingId => bindingId;
        public TMP_Text BindingText => bindingText;
    }

    [Header("Window")]
    [SerializeField] private CanvasGroup window;
    [SerializeField] private Button openButton;
    [SerializeField] private Button closeButton;
    [SerializeField] private Button backdropButton;
    [SerializeField] private InputActionReference cancelAction;
    [SerializeField] private bool handleCancelAction;
    [Min(0f)] [SerializeField] private float fadeDuration = 0.16f;

    [Header("Rows")]
    [SerializeField] private KeyInfoRow[] rows;

    private Coroutine fadeCoroutine;

    public bool IsOpen { get; private set; }

    private void Awake()
    {
        SetImmediate(false);
    }

    private void OnEnable()
    {
        openButton?.onClick.AddListener(Open);
        closeButton?.onClick.AddListener(Close);
        backdropButton?.onClick.AddListener(Close);
        if (handleCancelAction && cancelAction != null && cancelAction.action != null)
        {
            cancelAction.action.performed += HandleCancel;
            cancelAction.action.Enable();
        }
    }

    private void OnDisable()
    {
        openButton?.onClick.RemoveListener(Open);
        closeButton?.onClick.RemoveListener(Close);
        backdropButton?.onClick.RemoveListener(Close);
        if (cancelAction != null && cancelAction.action != null)
        {
            cancelAction.action.performed -= HandleCancel;
        }

        StopFade();
        SetImmediate(false);
    }

    public void Open()
    {
        if (IsOpen) return;

        IsOpen = true;
        RefreshBindings();
        StartFade(true);
    }

    public void Close()
    {
        if (IsOpen == false) return;

        IsOpen = false;
        StartFade(false);
    }

    public void Toggle()
    {
        if (IsOpen) Close();
        else Open();
    }

    public void RefreshBindings()
    {
        if (rows == null) return;

        for (int i = 0; i < rows.Length; i++)
        {
            KeyInfoRow row = rows[i];
            if (row == null || row.BindingText == null) continue;
            row.BindingText.text = ResolveBindingDisplay(row);
        }
    }

    private static string ResolveBindingDisplay(KeyInfoRow row)
    {
        InputAction action = row.Action;
        if (action == null) return "미지정";

        int index = ResolveBindingIndex(action, row.BindingId);
        return index >= 0 ? action.GetBindingDisplayString(index) : "미지정";
    }

    private static int ResolveBindingIndex(InputAction action, string bindingId)
    {
        if (Guid.TryParse(bindingId, out Guid id))
        {
            for (int i = 0; i < action.bindings.Count; i++)
            {
                if (action.bindings[i].id == id) return i;
            }
        }

        return action.bindings.Count > 0 ? 0 : -1;
    }

    private void HandleCancel(InputAction.CallbackContext context)
    {
        if (IsOpen) Close();
    }

    private void StartFade(bool show)
    {
        StopFade();
        if (isActiveAndEnabled == false)
        {
            SetImmediate(show);
            return;
        }

        fadeCoroutine = StartCoroutine(Fade(show));
    }

    private IEnumerator Fade(bool show)
    {
        if (window == null) yield break;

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

    private void StopFade()
    {
        if (fadeCoroutine == null) return;
        StopCoroutine(fadeCoroutine);
        fadeCoroutine = null;
    }
}
