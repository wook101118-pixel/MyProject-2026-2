using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
public sealed class TowerBuildHotkeyController : MonoBehaviour
{
    [Serializable]
    private sealed class HotkeyBinding
    {
        [SerializeField] private InputActionReference action;
        [SerializeField] private int towerDataIndex;

        public InputActionReference Action => action;
        public int TowerDataIndex => towerDataIndex;
    }

    [SerializeField] private TowerPurchaseSelectionController purchaseSelectionController;
    [SerializeField] private StageGameplayInputGate inputGate;
    [SerializeField] private HotkeyBinding[] hotkeys = new HotkeyBinding[3];

    private readonly List<InputAction> enabledHere = new List<InputAction>();

    private void OnEnable()
    {
        SubscribeHotkeys();
    }

    private void OnDisable()
    {
        UnsubscribeHotkeys();
    }

    private void SubscribeHotkeys()
    {
        if (hotkeys == null)
        {
            return;
        }

        for (int i = 0; i < hotkeys.Length; i++)
        {
            InputAction action = hotkeys[i]?.Action != null ? hotkeys[i].Action.action : null;
            if (action == null)
            {
                continue;
            }

            action.performed -= HandleHotkeyPerformed;
            action.performed += HandleHotkeyPerformed;
            if (action.enabled == false)
            {
                action.Enable();
                enabledHere.Add(action);
            }
        }
    }

    private void UnsubscribeHotkeys()
    {
        if (hotkeys != null)
        {
            for (int i = 0; i < hotkeys.Length; i++)
            {
                InputAction action = hotkeys[i]?.Action != null ? hotkeys[i].Action.action : null;
                if (action != null)
                {
                    action.performed -= HandleHotkeyPerformed;
                }
            }
        }

        for (int i = 0; i < enabledHere.Count; i++)
        {
            enabledHere[i]?.Disable();
        }

        enabledHere.Clear();
    }

    private void HandleHotkeyPerformed(InputAction.CallbackContext context)
    {
        if (purchaseSelectionController == null || inputGate != null && inputGate.BlocksTowerHotkeys)
        {
            return;
        }

        for (int i = 0; i < hotkeys.Length; i++)
        {
            InputAction action = hotkeys[i]?.Action != null ? hotkeys[i].Action.action : null;
            if (action == context.action)
            {
                if (purchaseSelectionController.IsTowerSelected(hotkeys[i].TowerDataIndex))
                {
                    purchaseSelectionController.ClearPurchaseSelection(true);
                    return;
                }

                purchaseSelectionController.TrySelectTower(hotkeys[i].TowerDataIndex);
                return;
            }
        }
    }
}
