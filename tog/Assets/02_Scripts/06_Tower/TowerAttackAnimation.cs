using System;
using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Animator))]
public class TowerAttackAnimation : MonoBehaviour
{
    public const string AttackTriggerName = "Attack";
    public const string AttackSpeedMultiplierName = "AttackSpeedMultiplier";
    public static readonly int AttackHash = Animator.StringToHash(AttackTriggerName);
    public static readonly int AttackSpeedMultiplierHash = Animator.StringToHash(AttackSpeedMultiplierName);

    [SerializeField] private Animator animator;
    [SerializeField] private string attackTriggerName = AttackTriggerName;
    [SerializeField] private string attackSpeedMultiplierName = AttackSpeedMultiplierName;
    [SerializeField] private string attackStateName = "Bow Animation";
    [SerializeField] private string idleStateName = "Idle";
    [SerializeField] private AnimationClip attackClip;
    [Tooltip("0 uses the clip length and level 1 attack period so level 1 plays at normal speed.")]
    [SerializeField] private float attackAnimationDurationRatio;
    [SerializeField] private float minSpeedMultiplier = 0.1f;
    [SerializeField] private float maxSpeedMultiplier = 4f;
    [SerializeField] private float fallbackFireNormalizedTime = 0.75f;
    [SerializeField] private float defaultClipLength = 0.33333334f;

    private int attackHash;
    private int attackSpeedMultiplierHash;
    private int attackStateHash;
    private int idleStateHash;
    private bool hasAttackTriggerParameter;
    private bool hasAttackSpeedMultiplierParameter;
    private RuntimeAnimatorController cachedController;
    private Coroutine fallbackCoroutine;
    private Action fireCallback;
    private Action completeCallback;
    private bool fireInvoked;
    private bool completeInvoked;
    private int activeRequestId;
    private float baseAttackPeriod = 1f;
    private float currentAttackPeriod = 1f;
    private float currentAttackDuration = 0.33333334f;
    private float currentSpeedMultiplier = 1f;

    public bool CanPlay => animator != null || GetComponent<Animator>() != null;
    public float CurrentAttackDuration => currentAttackDuration;
    public float CurrentSpeedMultiplier => currentSpeedMultiplier;
    public AnimationClip AttackClip => attackClip;
    public int PlayCount { get; private set; }

    private void Awake()
    {
        EnsureInitialized();
    }

    public void Initialize(Animator sourceAnimator)
    {
        animator = sourceAnimator;
        EnsureInitialized();
    }

    public void ConfigureAttackTiming(float attackPeriod, float baselineAttackPeriod)
    {
        EnsureInitialized();

        currentAttackPeriod = Mathf.Max(0.01f, attackPeriod);
        baseAttackPeriod = Mathf.Max(0.01f, baselineAttackPeriod);
        RecalculateAttackTiming();
    }

    public void Play(float attackPeriod, Action onFire, Action onComplete)
    {
        EnsureInitialized();
        ConfigureAttackTiming(attackPeriod, baseAttackPeriod);
        Cancel();

        activeRequestId++;
        PlayCount++;
        int requestId = activeRequestId;
        fireCallback = onFire;
        completeCallback = onComplete;
        fireInvoked = false;
        completeInvoked = false;

        float safeDuration = Mathf.Max(0.01f, currentAttackDuration);
        SetAttackSpeedMultiplier(currentSpeedMultiplier);
        ResetAttackTrigger();
        SetAttackTrigger();
        PlayAttackStateFromStart();

        fallbackCoroutine = StartCoroutine(FallbackFireAndComplete(safeDuration, requestId));
    }

    public void Cancel()
    {
        if (fallbackCoroutine != null)
        {
            StopCoroutine(fallbackCoroutine);
            fallbackCoroutine = null;
        }

        if (animator != null)
        {
            animator.speed = 1f;
            SetAttackSpeedMultiplier(1f);
            ResetAttackTrigger();
            PlayIdleStateFromStart();
        }

        activeRequestId++;
        fireCallback = null;
        completeCallback = null;
        fireInvoked = false;
        completeInvoked = false;
    }

    public void OnAttackAnimationFire()
    {
        InvokeFire();
    }

    public void OnAttackAnimationComplete()
    {
        InvokeComplete();
    }

    private void EnsureInitialized()
    {
        if (animator == null)
        {
            animator = GetComponent<Animator>();
        }

        attackHash = Animator.StringToHash(attackTriggerName);
        attackSpeedMultiplierHash = Animator.StringToHash(attackSpeedMultiplierName);
        attackStateHash = Animator.StringToHash(attackStateName);
        idleStateHash = Animator.StringToHash(idleStateName);

        RuntimeAnimatorController controller = animator != null ? animator.runtimeAnimatorController : null;
        if (controller != cachedController)
        {
            RefreshAnimatorParameterCache(controller);
        }
    }

    private void RefreshAnimatorParameterCache(RuntimeAnimatorController controller)
    {
        cachedController = controller;
        hasAttackTriggerParameter = false;
        hasAttackSpeedMultiplierParameter = false;

        if (animator == null || controller == null)
        {
            return;
        }

        AnimatorControllerParameter[] parameters = animator.parameters;
        for (int i = 0; i < parameters.Length; i++)
        {
            AnimatorControllerParameter parameter = parameters[i];
            if (parameter.nameHash == attackHash && parameter.type == AnimatorControllerParameterType.Trigger)
            {
                hasAttackTriggerParameter = true;
            }
            else if (parameter.nameHash == attackSpeedMultiplierHash && parameter.type == AnimatorControllerParameterType.Float)
            {
                hasAttackSpeedMultiplierParameter = true;
            }
        }
    }

    private IEnumerator FallbackFireAndComplete(float duration, int requestId)
    {
        float fireTime = duration * Mathf.Clamp01(fallbackFireNormalizedTime);
        yield return new WaitForSeconds(fireTime);
        if (requestId != activeRequestId)
        {
            yield break;
        }

        InvokeFire();

        float remainingTime = Mathf.Max(0f, duration - fireTime);
        yield return new WaitForSeconds(remainingTime);
        if (requestId != activeRequestId)
        {
            yield break;
        }

        InvokeComplete();
    }

    private void InvokeFire()
    {
        if (fireInvoked)
        {
            return;
        }

        fireInvoked = true;
        fireCallback?.Invoke();
    }

    private void InvokeComplete()
    {
        if (completeInvoked)
        {
            return;
        }

        completeInvoked = true;

        if (fallbackCoroutine != null)
        {
            StopCoroutine(fallbackCoroutine);
            fallbackCoroutine = null;
        }

        if (animator != null)
        {
            animator.speed = 1f;
            SetAttackSpeedMultiplier(1f);
            ResetAttackTrigger();
            PlayIdleStateFromStart();
        }

        activeRequestId++;
        Action callback = completeCallback;
        fireCallback = null;
        completeCallback = null;
        callback?.Invoke();
    }

    private void PlayAttackStateFromStart()
    {
        if (animator == null ||
            string.IsNullOrWhiteSpace(attackStateName) ||
            animator.HasState(0, attackStateHash) == false)
        {
            return;
        }

        animator.Play(attackStateHash, 0, 0f);
        animator.Update(0f);
    }

    private void PlayIdleStateFromStart()
    {
        if (animator == null ||
            string.IsNullOrWhiteSpace(idleStateName) ||
            animator.HasState(0, idleStateHash) == false)
        {
            return;
        }

        animator.Play(idleStateHash, 0, 0f);
        animator.Update(0f);
    }

    private void SetAttackSpeedMultiplier(float speedMultiplier)
    {
        if (animator == null || hasAttackSpeedMultiplierParameter == false)
        {
            return;
        }

        animator.SetFloat(attackSpeedMultiplierHash, Mathf.Max(0.01f, speedMultiplier));
    }

    private void ResetAttackTrigger()
    {
        if (animator == null || hasAttackTriggerParameter == false)
        {
            return;
        }

        animator.ResetTrigger(attackHash);
    }

    private void SetAttackTrigger()
    {
        if (animator == null || hasAttackTriggerParameter == false)
        {
            return;
        }

        animator.SetTrigger(attackHash);
    }

    private void RecalculateAttackTiming()
    {
        float clipLength = GetAttackClipLength();
        float durationRatio = attackAnimationDurationRatio;
        if (durationRatio <= 0f)
        {
            durationRatio = clipLength / Mathf.Max(baseAttackPeriod, 0.01f);
        }

        durationRatio = Mathf.Clamp(durationRatio, 0.01f, 1f);
        float targetDuration = Mathf.Clamp(currentAttackPeriod * durationRatio, 0.01f, currentAttackPeriod);
        float minMultiplier = Mathf.Max(0.01f, minSpeedMultiplier);
        float maxMultiplier = Mathf.Max(minMultiplier, maxSpeedMultiplier);

        currentSpeedMultiplier = Mathf.Clamp(clipLength / targetDuration, minMultiplier, maxMultiplier);
        currentAttackDuration = Mathf.Max(0.01f, clipLength / currentSpeedMultiplier);
    }

    private float GetAttackClipLength()
    {
        if (attackClip != null)
        {
            return Mathf.Max(attackClip.length, 0.01f);
        }

        if (animator == null || animator.runtimeAnimatorController == null)
        {
            return defaultClipLength;
        }

        AnimationClip[] clips = animator.runtimeAnimatorController.animationClips;
        for (int i = 0; i < clips.Length; i++)
        {
            AnimationClip clip = clips[i];
            if (clip == null)
            {
                continue;
            }

            if (clip.name.IndexOf("Attack", StringComparison.OrdinalIgnoreCase) >= 0 ||
                clip.name.IndexOf("Bow", StringComparison.OrdinalIgnoreCase) >= 0 ||
                clip.name.IndexOf("Shoot", StringComparison.OrdinalIgnoreCase) >= 0 ||
                clip.name.IndexOf("Heal", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return Mathf.Max(clip.length, 0.01f);
            }
        }

        return defaultClipLength;
    }

    private void OnDisable()
    {
        Cancel();
    }
}
