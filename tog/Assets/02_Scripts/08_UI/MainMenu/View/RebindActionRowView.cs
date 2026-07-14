using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class RebindActionRowView : MonoBehaviour
{
    [SerializeField] private string displayName;
    [SerializeField] private InputActionReference actionReference;
    [SerializeField] private string bindingId;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text bindingText;
    [SerializeField] private Button rebindButton;
    [SerializeField] private Button resetButton;

    public event Action<RebindActionRowView> RebindRequested;
    public event Action<RebindActionRowView> ResetRequested;

    public InputAction Action => actionReference != null ? actionReference.action : null;
    public string BindingId => bindingId;

    private void OnEnable()
    {
        if (nameText != null) nameText.text = displayName;
        rebindButton?.onClick.AddListener(RequestRebind);
        resetButton?.onClick.AddListener(RequestReset);
        RefreshBindingText();
    }

    private void OnDisable()
    {
        rebindButton?.onClick.RemoveListener(RequestRebind);
        resetButton?.onClick.RemoveListener(RequestReset);
    }

    public int ResolveBindingIndex()
    {
        InputAction action = Action;
        if (action == null || Guid.TryParse(bindingId, out Guid id) == false) return -1;
        for (int i = 0; i < action.bindings.Count; i++)
        {
            if (action.bindings[i].id == id) return i;
        }
        return -1;
    }

    public void RefreshBindingText()
    {
        int index = ResolveBindingIndex();
        if (bindingText != null)
        {
            bindingText.text = index >= 0 ? Action.GetBindingDisplayString(index) : "미지정";
        }
    }

    public void SetWaiting(bool waiting)
    {
        if (bindingText != null && waiting) bindingText.text = "키를 누르세요 (ESC 취소)";
        if (rebindButton != null) rebindButton.interactable = waiting == false;
        if (resetButton != null) resetButton.interactable = waiting == false;
    }

    private void RequestRebind() => RebindRequested?.Invoke(this);
    private void RequestReset() => ResetRequested?.Invoke(this);
}
