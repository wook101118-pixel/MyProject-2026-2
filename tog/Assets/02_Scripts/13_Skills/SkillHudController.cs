using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class SkillHudController : MonoBehaviour
{
    [Serializable]
    private sealed class SlotView
    {
        [SerializeField] private Button button;
        [SerializeField] private Image icon;
        [SerializeField] private Image cooldownFill;
        [SerializeField] private TMP_Text hotkeyLabel;
        [SerializeField] private TMP_Text nameLabel;
        [SerializeField] private TMP_Text cooldownLabel;

        public Button Button => button;

        public void Refresh(SkillController controller, int slotIndex, string hotkey)
        {
            SkillData skill = controller != null ? controller.GetSkillAt(slotIndex) : null;
            float remaining = controller != null ? controller.GetRemainingCooldown(slotIndex) : 0f;

            if (button != null)
            {
                button.interactable = skill != null && remaining <= 0f && controller.CanSelectSlot(slotIndex);
            }

            if (icon != null)
            {
                icon.sprite = skill != null ? skill.Icon : null;
                icon.enabled = skill != null && skill.Icon != null;
            }

            if (cooldownFill != null)
            {
                cooldownFill.fillAmount = controller != null ? controller.GetNormalizedCooldown(slotIndex) : 0f;
            }

            if (hotkeyLabel != null)
            {
                hotkeyLabel.text = hotkey;
            }

            if (nameLabel != null)
            {
                nameLabel.text = skill != null && string.IsNullOrWhiteSpace(skill.DisplayName) == false
                    ? skill.DisplayName
                    : "Empty";
            }

            if (cooldownLabel != null)
            {
                cooldownLabel.text = remaining > 0f ? remaining.ToString("0.0") : string.Empty;
            }
        }
    }

    [SerializeField] private SkillController skillController;
    [SerializeField] private SlotView[] slots = new SlotView[4];
    [Tooltip("Fallback hotkey labels used only when a slot has no bound input action. " +
             "When the action is wired, the live (rebindable) binding is shown instead.")]
    [SerializeField] private string[] hotkeyLabels = { "Q", "W", "E", "R" };

    private void Awake()
    {
        SubscribeButtons();
    }

    private void Update()
    {
        Refresh();
    }

    private void OnDestroy()
    {
        UnsubscribeButtons();
    }

    private void SubscribeButtons()
    {
        if (slots == null)
        {
            return;
        }

        for (int i = 0; i < slots.Length; i++)
        {
            int capturedIndex = i;
            Button button = slots[i]?.Button;
            if (button == null)
            {
                continue;
            }

            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => skillController?.SelectSlot(capturedIndex));
        }
    }

    private void UnsubscribeButtons()
    {
        if (slots == null)
        {
            return;
        }

        for (int i = 0; i < slots.Length; i++)
        {
            slots[i]?.Button?.onClick.RemoveAllListeners();
        }
    }

    private void Refresh()
    {
        if (slots == null)
        {
            return;
        }

        for (int i = 0; i < slots.Length; i++)
        {
            slots[i]?.Refresh(skillController, i, ResolveHotkeyLabel(i));
        }
    }

    private string ResolveHotkeyLabel(int slotIndex)
    {
        string boundHotkey = skillController != null ? skillController.GetSlotHotkeyDisplay(slotIndex) : null;
        if (string.IsNullOrEmpty(boundHotkey) == false)
        {
            return boundHotkey;
        }

        return hotkeyLabels != null && slotIndex < hotkeyLabels.Length ? hotkeyLabels[slotIndex] : string.Empty;
    }
}
