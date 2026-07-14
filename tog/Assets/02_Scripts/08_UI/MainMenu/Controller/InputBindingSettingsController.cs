using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
public sealed class InputBindingSettingsController : MonoBehaviour
{
    public const string PlayerPrefsKey = "TowerOfGuardians.Settings.InputBindings";

    [SerializeField] private InputActionAsset inputActions;
    [SerializeField] private RebindActionRowView[] rows;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private string[] disallowedControlPaths = { "<Keyboard>/escape" };

    private InputActionRebindingExtensions.RebindingOperation operation;
    private RebindActionRowView activeRow;
    private string sessionSnapshot;

    private void OnEnable()
    {
        for (int i = 0; rows != null && i < rows.Length; i++)
        {
            if (rows[i] == null) continue;
            rows[i].RebindRequested += BeginRebind;
            rows[i].ResetRequested += ResetRow;
        }
        RefreshAll();
    }

    private void OnDisable()
    {
        CancelOperation();
        for (int i = 0; rows != null && i < rows.Length; i++)
        {
            if (rows[i] == null) continue;
            rows[i].RebindRequested -= BeginRebind;
            rows[i].ResetRequested -= ResetRow;
        }
    }

    public void BeginSession()
    {
        sessionSnapshot = inputActions != null ? inputActions.SaveBindingOverridesAsJson() : string.Empty;
        SetStatus(string.Empty);
        RefreshAll();
    }

    public void Save()
    {
        if (inputActions == null) return;
        PlayerPrefs.SetString(PlayerPrefsKey, inputActions.SaveBindingOverridesAsJson());
        PlayerPrefs.Save();
        sessionSnapshot = inputActions.SaveBindingOverridesAsJson();
    }

    public void CancelSession()
    {
        CancelOperation();
        if (inputActions != null)
        {
            inputActions.RemoveAllBindingOverrides();
            if (string.IsNullOrEmpty(sessionSnapshot) == false)
            {
                inputActions.LoadBindingOverridesFromJson(sessionSnapshot);
            }
        }
        RefreshAll();
    }

    public void RestoreDefaults()
    {
        CancelOperation();
        inputActions?.RemoveAllBindingOverrides();
        SetStatus("키 설정이 기본값으로 복원되었습니다. 적용을 눌러 저장하세요.");
        RefreshAll();
    }

    public void RefreshAll()
    {
        for (int i = 0; rows != null && i < rows.Length; i++) rows[i]?.RefreshBindingText();
    }

    private void BeginRebind(RebindActionRowView row)
    {
        CancelOperation();
        InputAction action = row != null ? row.Action : null;
        int bindingIndex = row != null ? row.ResolveBindingIndex() : -1;
        if (action == null || bindingIndex < 0)
        {
            SetStatus("이 항목의 InputAction 또는 바인딩 GUID 연결을 확인하세요.");
            return;
        }

        activeRow = row;
        activeRow.SetWaiting(true);
        action.Disable();
        operation = action.PerformInteractiveRebinding(bindingIndex)
            .WithControlsHavingToMatchPath("<Keyboard>")
            .WithCancelingThrough("<Keyboard>/escape")
            .OnPotentialMatch(ValidatePotentialMatch)
            .OnCancel(_ => FinishRebind(false))
            .OnComplete(_ => FinishRebind(true));
        operation.Start();
    }

    private void ValidatePotentialMatch(InputActionRebindingExtensions.RebindingOperation candidate)
    {
        InputControl control = candidate.selectedControl;
        if (control == null) return;
        if (IsDisallowed(control))
        {
            SetStatus("이 키는 사용할 수 없습니다.");
            candidate.Cancel();
            return;
        }

        if (IsDuplicate(control, activeRow))
        {
            SetStatus("이미 다른 키 설정에서 사용 중인 키입니다.");
            candidate.Cancel();
        }
    }

    private bool IsDisallowed(InputControl control)
    {
        for (int i = 0; disallowedControlPaths != null && i < disallowedControlPaths.Length; i++)
        {
            if (InputControlPath.Matches(disallowedControlPaths[i], control)) return true;
        }
        return false;
    }

    private bool IsDuplicate(InputControl control, RebindActionRowView except)
    {
        for (int i = 0; rows != null && i < rows.Length; i++)
        {
            RebindActionRowView row = rows[i];
            if (row == null || row == except || row.Action == null) continue;
            int index = row.ResolveBindingIndex();
            if (index >= 0 && InputControlPath.Matches(row.Action.bindings[index].effectivePath, control)) return true;
        }
        return false;
    }

    private void ResetRow(RebindActionRowView row)
    {
        int index = row != null ? row.ResolveBindingIndex() : -1;
        if (row?.Action == null || index < 0) return;
        row.Action.RemoveBindingOverride(index);
        row.RefreshBindingText();
        SetStatus("해당 키를 기본값으로 복원했습니다. 적용을 눌러 저장하세요.");
    }

    private void FinishRebind(bool completed)
    {
        InputAction action = activeRow != null ? activeRow.Action : null;
        operation?.Dispose();
        operation = null;
        activeRow?.SetWaiting(false);
        activeRow?.RefreshBindingText();
        activeRow = null;
        action?.Enable();
        if (completed) SetStatus("키가 변경되었습니다. 적용을 눌러 저장하세요.");
    }

    private void CancelOperation()
    {
        if (operation == null) return;
        operation.Cancel();
    }

    private void SetStatus(string message)
    {
        if (statusText != null) statusText.text = message;
    }
}
