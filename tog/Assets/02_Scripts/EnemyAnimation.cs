using System;
using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Animator))]
public class EnemyAnimation : MonoBehaviour, IEnemyAnimation
{
    public const string AttackTriggerName = "IsAttack";
    public const string AttackVariantParameterName = "AttackVariant";
    public const string DeathBoolName = "IsDeath";
    public const string DeathStateName = "Death";
    public const string DefaultStateName = "Run";

    [SerializeField] private Animator animator;
    [SerializeField] private string attackTriggerName = AttackTriggerName;
    [SerializeField] private string deathBoolName = DeathBoolName;
    [SerializeField] private string deathStateName = DeathStateName;
    [SerializeField] private string defaultStateName = DefaultStateName;
    [Tooltip("Attack clips in the same zero-based order used by the Animator AttackVariant parameter.")]
    [SerializeField] private AnimationClip[] attackClips = Array.Empty<AnimationClip>();
    [SerializeField] private float attackHitFallbackNormalizedTime = 0.5f;
    [SerializeField] private float defaultAttackDuration = 0.5f;
    [SerializeField] private float defaultDeathDuration = 0.5f;

    private int attackHash;
    private int attackVariantHash;
    private int deathHash;
    private int deathStateHash;
    private int defaultStateHash;
    private bool hasAttackTriggerParameter;
    private bool hasAttackVariantParameter;
    private bool hasDeathBoolParameter;
    private RuntimeAnimatorController cachedController;
    private Coroutine attackFallbackCoroutine;
    private Coroutine deathFallbackCoroutine;
    private Action attackHitCallback;
    private Action attackCompleteCallback;
    private Action deathCompleteCallback;
    private bool attackHitInvoked;
    private bool attackCompleteInvoked;
    private bool deathCompleteInvoked;
    private int currentAttackVariant;

    public int AttackVariantCount => attackClips != null ? attackClips.Length : 0;
    public int CurrentAttackVariant => currentAttackVariant;
    public event Action<int> AttackVariantSelected;

    private void Awake()
    {
        EnsureInitialized();
    }

    public void EnsureInitialized()
    {
        if (animator == null)
        {
            animator = GetComponent<Animator>();
        }

        attackHash = Animator.StringToHash(attackTriggerName);
        attackVariantHash = Animator.StringToHash(AttackVariantParameterName);
        deathHash = Animator.StringToHash(deathBoolName);
        deathStateHash = Animator.StringToHash(deathStateName);
        defaultStateHash = Animator.StringToHash(defaultStateName);

        RuntimeAnimatorController controller = animator != null ? animator.runtimeAnimatorController : null;
        if (controller != cachedController)
        {
            RefreshAnimatorParameterCache(controller);
        }
    }

    public void PlayAttack()
    {
        EnsureInitialized();
        SelectAttackVariant();
        SetAttackTrigger();
    }

    public void PlayDeath()
    {
        EnsureInitialized();
        PlayDeath(GetDeathDuration(), null);
    }

    public void PlayAttack(float fallbackDuration, Action onHit, Action onComplete)
    {
        EnsureInitialized();
        CancelAttack();

        attackHitCallback = onHit;
        attackCompleteCallback = onComplete;
        attackHitInvoked = false;
        attackCompleteInvoked = false;

        ResetAttackTrigger();
        SelectAttackVariant();
        SetAttackTrigger();

        float duration = GetSelectedAttackDuration(fallbackDuration);
        attackFallbackCoroutine = StartCoroutine(AttackFallback(duration));
    }

    public void PlayDeath(float fallbackDuration, Action onComplete)
    {
        EnsureInitialized();
        CancelAttack();
        CancelDeath();

        deathCompleteCallback = onComplete;
        deathCompleteInvoked = false;

        animator.speed = 1f;
        ResetAttackTrigger();
        SetDeathBool(true);
        PlayStateFromStart(deathStateHash, deathStateName);

        float duration = Mathf.Max(0.01f, fallbackDuration);
        deathFallbackCoroutine = StartCoroutine(DeathFallback(duration));
    }

    public void CancelAttack()
    {
        if (attackFallbackCoroutine != null)
        {
            StopCoroutine(attackFallbackCoroutine);
            attackFallbackCoroutine = null;
        }

        attackHitCallback = null;
        attackCompleteCallback = null;
        attackHitInvoked = false;
        attackCompleteInvoked = false;
    }

    public void CancelDeath()
    {
        if (deathFallbackCoroutine != null)
        {
            StopCoroutine(deathFallbackCoroutine);
            deathFallbackCoroutine = null;
        }

        deathCompleteCallback = null;
        deathCompleteInvoked = false;
    }

    public void ResetForSpawn()
    {
        EnsureInitialized();
        CancelAttack();
        CancelDeath();

        animator.speed = 1f;
        ResetAttackTrigger();
        SetAttackVariant(0);
        SetDeathBool(false);
        animator.Rebind();
        animator.Update(0f);
        ResetAttackTrigger();
        SetAttackVariant(0);
        SetDeathBool(false);
        PlayStateFromStart(defaultStateHash, defaultStateName);
    }

    public float GetAttackDuration()
    {
        return GetClipLength("Attack", defaultAttackDuration);
    }

    public float GetDeathDuration()
    {
        return GetClipLength("Death", defaultDeathDuration);
    }

    public void OnEnemyAttackHit()
    {
        InvokeAttackHit();
    }

    public void OnEnemyAttackComplete()
    {
        InvokeAttackComplete();
    }

    public void OnEnemyDeathComplete()
    {
        InvokeDeathComplete();
    }

    private IEnumerator AttackFallback(float duration)
    {
        float hitTime = duration * Mathf.Clamp01(attackHitFallbackNormalizedTime);
        yield return new WaitForSeconds(hitTime);
        InvokeAttackHit();

        float remainingTime = Mathf.Max(0f, duration - hitTime);
        yield return new WaitForSeconds(remainingTime);
        InvokeAttackComplete();
    }

    private IEnumerator DeathFallback(float duration)
    {
        yield return new WaitForSeconds(duration);
        InvokeDeathComplete();
    }

    private void RefreshAnimatorParameterCache(RuntimeAnimatorController controller)
    {
        cachedController = controller;
        hasAttackTriggerParameter = false;
        hasAttackVariantParameter = false;
        hasDeathBoolParameter = false;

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
            else if (parameter.nameHash == attackVariantHash && parameter.type == AnimatorControllerParameterType.Int)
            {
                hasAttackVariantParameter = true;
            }
            else if (parameter.nameHash == deathHash && parameter.type == AnimatorControllerParameterType.Bool)
            {
                hasDeathBoolParameter = true;
            }
        }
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

    private void SelectAttackVariant()
    {
        int count = AttackVariantCount;
        currentAttackVariant = count > 1 ? UnityEngine.Random.Range(0, count) : 0;
        SetAttackVariant(currentAttackVariant);
        AttackVariantSelected?.Invoke(currentAttackVariant);
    }

    private void SetAttackVariant(int variant)
    {
        currentAttackVariant = Mathf.Max(0, variant);
        if (animator != null && hasAttackVariantParameter)
        {
            animator.SetInteger(attackVariantHash, currentAttackVariant);
        }
    }

    private void SetDeathBool(bool value)
    {
        if (animator == null || hasDeathBoolParameter == false)
        {
            return;
        }

        animator.SetBool(deathHash, value);
    }

    private void PlayStateFromStart(int stateHash, string stateName)
    {
        if (animator == null ||
            string.IsNullOrWhiteSpace(stateName) ||
            animator.HasState(0, stateHash) == false)
        {
            return;
        }

        animator.Play(stateHash, 0, 0f);
        animator.Update(0f);
    }

    private void InvokeAttackHit()
    {
        if (attackHitInvoked)
        {
            return;
        }

        attackHitInvoked = true;
        attackHitCallback?.Invoke();
    }

    private void InvokeAttackComplete()
    {
        if (attackCompleteInvoked)
        {
            return;
        }

        attackCompleteInvoked = true;

        if (attackFallbackCoroutine != null)
        {
            StopCoroutine(attackFallbackCoroutine);
            attackFallbackCoroutine = null;
        }

        Action callback = attackCompleteCallback;
        attackHitCallback = null;
        attackCompleteCallback = null;
        callback?.Invoke();
    }

    private void InvokeDeathComplete()
    {
        if (deathCompleteInvoked)
        {
            return;
        }

        deathCompleteInvoked = true;

        if (deathFallbackCoroutine != null)
        {
            StopCoroutine(deathFallbackCoroutine);
            deathFallbackCoroutine = null;
        }

        Action callback = deathCompleteCallback;
        deathCompleteCallback = null;
        callback?.Invoke();
    }

    private float GetClipLength(string keyword, float fallback)
    {
        if (animator == null || animator.runtimeAnimatorController == null)
        {
            return fallback;
        }

        AnimationClip[] clips = animator.runtimeAnimatorController.animationClips;
        for (int i = 0; i < clips.Length; i++)
        {
            AnimationClip clip = clips[i];
            if (clip != null &&
                clip.name.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return Mathf.Max(clip.length, 0.01f);
            }
        }

        return fallback;
    }

    private float GetSelectedAttackDuration(float fallback)
    {
        if (attackClips != null &&
            currentAttackVariant >= 0 &&
            currentAttackVariant < attackClips.Length &&
            attackClips[currentAttackVariant] != null)
        {
            return Mathf.Max(attackClips[currentAttackVariant].length, 0.01f);
        }

        return Mathf.Max(0.01f, fallback);
    }

    private void OnDisable()
    {
        CancelAttack();
        CancelDeath();
    }
}
