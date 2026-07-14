using System;
using System.Collections.Generic;
using _02_Scripts._05_Enemy;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
public sealed class SkillController : MonoBehaviour
{
    [Header("Data")]
    [SerializeField] private SkillData[] skillSlots = new SkillData[4];

    [Header("References")]
    [SerializeField] private GameTimeController gameTimeController;
    [SerializeField] private EnemySpawner enemySpawner;
    [SerializeField] private Transform targetOrigin;
    [SerializeField] private Camera targetCamera;
    [SerializeField] private SkillTargetPreview targetPreview;
    [SerializeField] private GameAudioService audioService;
    [Tooltip("Optional stage-specific rule. Leave null for the normal stage behavior.")]
    [SerializeField] private MonoBehaviour skillUseRuleSource;

    [Header("Input")]
    [SerializeField] private InputActionReference[] selectSlotActions = new InputActionReference[4];
    [SerializeField] private InputActionReference confirmAction;
    [SerializeField] private InputActionReference cancelAction;
    [SerializeField] private InputActionReference pointerPositionAction;

    private readonly Dictionary<SkillData, float> cooldownEndTimes = new Dictionary<SkillData, float>();
    private readonly List<InputAction> enabledHere = new List<InputAction>();
    private SkillData targetingSkill;
    private int targetingSlotIndex = -1;
    private bool clearTargetingInLateUpdate;

    public event Action<int, SkillData> TargetingChanged;
    public event Action<int, SkillData> SkillUsed;
    public event Action<SkillExecutionResult> SkillExecuted;

    public bool IsTargeting => targetingSkill != null;
    public int TargetingSlotIndex => targetingSlotIndex;
    public int SlotCount => skillSlots != null ? skillSlots.Length : 0;
    public ISkillUseRule SkillUseRule => skillUseRuleSource as ISkillUseRule;

    private void Awake()
    {
        if (targetCamera == null)
        {
            targetCamera = Camera.main;
        }
    }

    private void OnEnable()
    {
        SubscribeInputs();
    }

    private void OnDisable()
    {
        UnsubscribeInputs();
        CancelTargeting(false);
        cooldownEndTimes.Clear();
    }

    private void Update()
    {
        if (targetingSkill == null)
        {
            return;
        }

        if (gameTimeController != null && gameTimeController.IsPaused)
        {
            CancelTargeting(false);
            return;
        }

        TryGetPointerTarget(out Vector3 worldPosition, out bool isValid);
        targetPreview?.SetTarget(worldPosition, isValid);
    }

    private void LateUpdate()
    {
        if (clearTargetingInLateUpdate)
        {
            ClearTargetingState(false);
        }
    }

    public SkillData GetSkillAt(int slotIndex)
    {
        if (skillSlots == null || slotIndex < 0 || slotIndex >= skillSlots.Length)
        {
            return null;
        }

        return skillSlots[slotIndex];
    }

    /// <summary>
    /// Hotkey text for a slot, read live from the bound input action so it stays in sync
    /// with any rebinding done in the settings screen. Returns null when no action is wired
    /// (callers may fall back to a static label).
    /// </summary>
    public string GetSlotHotkeyDisplay(int slotIndex)
    {
        if (selectSlotActions == null || slotIndex < 0 || slotIndex >= selectSlotActions.Length)
        {
            return null;
        }

        InputAction action = selectSlotActions[slotIndex] != null ? selectSlotActions[slotIndex].action : null;
        if (action == null || action.bindings.Count == 0)
        {
            return null;
        }

        return action.GetBindingDisplayString(InputBinding.DisplayStringOptions.DontIncludeInteractions);
    }

    public float GetRemainingCooldown(int slotIndex)
    {
        SkillData skill = GetSkillAt(slotIndex);
        if (skill == null || cooldownEndTimes.TryGetValue(skill, out float endTime) == false)
        {
            return 0f;
        }

        return Mathf.Max(0f, endTime - Time.time);
    }

    public float GetNormalizedCooldown(int slotIndex)
    {
        SkillData skill = GetSkillAt(slotIndex);
        if (skill == null || skill.Cooldown <= 0f)
        {
            return 0f;
        }

        return Mathf.Clamp01(GetRemainingCooldown(slotIndex) / skill.Cooldown);
    }

    public bool CanSelectSlot(int slotIndex)
    {
        SkillData skill = GetSkillAt(slotIndex);
        return skill != null &&
               (gameTimeController == null || gameTimeController.IsPaused == false) &&
               GetRemainingCooldown(slotIndex) <= 0f &&
               (SkillUseRule == null || SkillUseRule.CanSelectSlot(slotIndex, skill));
    }

    public void SetSkillUseRuleSource(MonoBehaviour source)
    {
        if (source != null && source is ISkillUseRule == false)
        {
            Debug.LogWarning($"{source.name} does not implement {nameof(ISkillUseRule)}.", source);
            return;
        }

        skillUseRuleSource = source;
        if (targetingSkill != null && SkillUseRule != null &&
            SkillUseRule.CanSelectSlot(targetingSlotIndex, targetingSkill) == false)
        {
            CancelTargeting(false);
        }
    }

    public void SelectSlot(int slotIndex)
    {
        SkillData skill = GetSkillAt(slotIndex);
        if (skill == null)
        {
            return;
        }

        if (targetingSlotIndex == slotIndex)
        {
            CancelTargeting();
            return;
        }

        if (CanSelectSlot(slotIndex) == false)
        {
            audioService?.PlayUI(SoundId.SkillUnavailable);
            return;
        }

        if (skill.TargetMode == SkillTargetMode.Immediate || skill.TargetMode == SkillTargetMode.Global)
        {
            Vector3 targetPosition = targetOrigin != null ? targetOrigin.position : Vector3.zero;
            TryUseSkill(slotIndex, skill, targetPosition);
            return;
        }

        targetingSkill = skill;
        targetingSlotIndex = slotIndex;
        targetPreview?.Show(skill.EffectRadius);
        audioService?.PlayUI(SoundId.SkillSelect);
        TargetingChanged?.Invoke(targetingSlotIndex, targetingSkill);
    }

    public void CancelTargeting(bool playSound = true)
    {
        if (targetingSkill == null)
        {
            return;
        }

        ClearTargetingState(playSound);
    }

    private void ConfirmTargeting()
    {
        if (targetingSkill == null || EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
        {
            return;
        }

        if (TryGetPointerTarget(out Vector3 targetPosition, out bool isValid) == false || isValid == false)
        {
            audioService?.PlayUI(SoundId.SkillUnavailable);
            return;
        }

        TryUseSkill(targetingSlotIndex, targetingSkill, targetPosition);
    }

    private bool TryUseSkill(int slotIndex, SkillData skill, Vector3 targetPosition)
    {
        if (skill == null || GetRemainingCooldown(slotIndex) > 0f || skill.EffectPrefab == null)
        {
            audioService?.PlayUI(SoundId.SkillUnavailable);
            return false;
        }

        if (SkillUseRule != null && SkillUseRule.CanExecute(slotIndex, skill, targetPosition) == false)
        {
            audioService?.PlayUI(SoundId.SkillUnavailable);
            return false;
        }

        Vector3 origin = targetOrigin != null ? targetOrigin.position : targetPosition;
        GameObject effectObject = Instantiate(skill.EffectPrefab, targetPosition, Quaternion.identity);
        if (effectObject == null)
        {
            audioService?.PlayUI(SoundId.SkillUnavailable);
            return false;
        }

        bool executed = false;
        MonoBehaviour[] behaviours = effectObject.GetComponentsInChildren<MonoBehaviour>(true);
        SkillExecutionContext context = new SkillExecutionContext(skill, origin, targetPosition, enemySpawner);
        for (int i = 0; i < behaviours.Length; i++)
        {
            if (behaviours[i] is ISkillEffect effect)
            {
                executed |= effect.Execute(context);
            }
        }

        if (executed == false)
        {
            Destroy(effectObject);
            audioService?.PlayUI(SoundId.SkillUnavailable);
            SkillExecuted?.Invoke(new SkillExecutionResult(slotIndex, skill, targetPosition, null, false));
            return false;
        }

        cooldownEndTimes[skill] = Time.time + skill.Cooldown;
        audioService?.PlayWorld(skill.UseSoundId, targetPosition);
        if (targetingSkill != null)
        {
            clearTargetingInLateUpdate = true;
            targetPreview?.Hide();
        }
        SkillUsed?.Invoke(slotIndex, skill);
        SkillExecuted?.Invoke(new SkillExecutionResult(slotIndex, skill, targetPosition, effectObject, true));
        return true;
    }

    public bool TryUseSkillAt(int slotIndex, Vector3 targetPosition)
    {
        SkillData skill = GetSkillAt(slotIndex);
        if (skill == null || CanSelectSlot(slotIndex) == false)
        {
            return false;
        }

        return TryUseSkill(slotIndex, skill, targetPosition);
    }

    private void ClearTargetingState(bool playSound)
    {
        targetingSkill = null;
        targetingSlotIndex = -1;
        clearTargetingInLateUpdate = false;
        targetPreview?.Hide();
        if (playSound)
        {
            audioService?.PlayUI(SoundId.UICancel);
        }

        TargetingChanged?.Invoke(-1, null);
    }

    private bool TryGetPointerTarget(out Vector3 worldPosition, out bool isValid)
    {
        worldPosition = Vector3.zero;
        isValid = false;
        if (targetingSkill == null || targetCamera == null)
        {
            return false;
        }

        Vector2 screenPosition = pointerPositionAction != null && pointerPositionAction.action != null
            ? pointerPositionAction.action.ReadValue<Vector2>()
            : Pointer.current != null ? Pointer.current.position.ReadValue() : Vector2.zero;

        float distanceToWorldPlane = 0f - targetCamera.transform.position.z;
        worldPosition = targetCamera.ScreenToWorldPoint(
            new Vector3(screenPosition.x, screenPosition.y, distanceToWorldPlane));
        worldPosition.z = 0f;

        isValid = IsTargetPositionValid(worldPosition);
        return true;
    }

    private bool IsTargetPositionValid(Vector3 worldPosition)
    {
        if (targetingSkill == null)
        {
            return false;
        }

        if (targetOrigin != null && targetingSkill.Range > 0f &&
            (worldPosition - targetOrigin.position).sqrMagnitude > targetingSkill.Range * targetingSkill.Range)
        {
            return false;
        }

        if (targetingSkill.RequireTargetCollider == false)
        {
            return SkillUseRule == null || SkillUseRule.CanExecute(targetingSlotIndex, targetingSkill, worldPosition);
        }

        return Physics2D.OverlapPoint(worldPosition, targetingSkill.ValidTargetLayers) != null &&
               (SkillUseRule == null || SkillUseRule.CanExecute(targetingSlotIndex, targetingSkill, worldPosition));
    }

    private void SubscribeInputs()
    {
        if (selectSlotActions != null)
        {
            for (int i = 0; i < selectSlotActions.Length; i++)
            {
                Subscribe(selectSlotActions[i], HandleSlotAction);
            }
        }

        Subscribe(confirmAction, HandleConfirmAction);
        Subscribe(cancelAction, HandleCancelAction);
        EnableIfNeeded(pointerPositionAction != null ? pointerPositionAction.action : null);
    }

    private void UnsubscribeInputs()
    {
        if (selectSlotActions != null)
        {
            for (int i = 0; i < selectSlotActions.Length; i++)
            {
                Unsubscribe(selectSlotActions[i], HandleSlotAction);
            }
        }

        Unsubscribe(confirmAction, HandleConfirmAction);
        Unsubscribe(cancelAction, HandleCancelAction);

        for (int i = 0; i < enabledHere.Count; i++)
        {
            enabledHere[i]?.Disable();
        }

        enabledHere.Clear();
    }

    private void Subscribe(InputActionReference reference, Action<InputAction.CallbackContext> callback)
    {
        InputAction action = reference != null ? reference.action : null;
        if (action == null)
        {
            return;
        }

        action.performed -= callback;
        action.performed += callback;
        EnableIfNeeded(action);
    }

    private static void Unsubscribe(InputActionReference reference, Action<InputAction.CallbackContext> callback)
    {
        InputAction action = reference != null ? reference.action : null;
        if (action != null)
        {
            action.performed -= callback;
        }
    }

    private void EnableIfNeeded(InputAction action)
    {
        if (action != null && action.enabled == false)
        {
            action.Enable();
            enabledHere.Add(action);
        }
    }

    private void HandleSlotAction(InputAction.CallbackContext context)
    {
        if (selectSlotActions == null)
        {
            return;
        }

        for (int i = 0; i < selectSlotActions.Length; i++)
        {
            if (selectSlotActions[i] != null && selectSlotActions[i].action == context.action)
            {
                SelectSlot(i);
                return;
            }
        }
    }

    private void HandleConfirmAction(InputAction.CallbackContext context)
    {
        ConfirmTargeting();
    }

    private void HandleCancelAction(InputAction.CallbackContext context)
    {
        CancelTargeting();
    }
}
