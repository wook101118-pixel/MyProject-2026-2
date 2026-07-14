using _02_Scripts._05_Enemy;
using UnityEngine;

[DisallowMultipleComponent]
public class SoldierAnimationController : MonoBehaviour
{
    private static readonly int IsMovingHash = Animator.StringToHash("IsMoving");
    private static readonly int AttackHash = Animator.StringToHash("Attack");
    private static readonly int IdleStateHash = Animator.StringToHash("Idle");

    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Animator animator;
    [Tooltip("Attack clips are selected with Random.Range. Controller state names must match the clip names.")]
    [SerializeField] private AnimationClip[] attackAnimations;

    private Color defaultColor = Color.white;
    private bool hasDefaultColor;
    private bool hasIsMovingParameter;
    private bool hasAttackParameter;
    private RuntimeAnimatorController cachedController;
    private bool currentMoving;

    public SpriteRenderer SpriteRenderer => spriteRenderer;
    public int AttackAnimationCount => attackAnimations != null ? attackAnimations.Length : 0;
    public AnimationClip LastAttackAnimation { get; private set; }

    private void Awake()
    {
        ResolveReferences();
        CacheDefaultColor();
        RefreshParameterCache();
    }

    public void ApplyVisuals(RuntimeAnimatorController controller, Sprite idleSprite)
    {
        ResolveReferences();
        if (animator != null)
        {
            animator.runtimeAnimatorController = controller;
            cachedController = null;
            RefreshParameterCache();
            animator.Rebind();
            animator.Update(0f);
        }

        if (spriteRenderer != null && idleSprite != null)
        {
            spriteRenderer.sprite = idleSprite;
        }

        ResetVisualState();
    }

    public void SetMoving(bool isMoving)
    {
        if (currentMoving == isMoving)
        {
            return;
        }

        currentMoving = isMoving;
        if (animator != null && hasIsMovingParameter)
        {
            animator.SetBool(IsMovingHash, isMoving);
        }
    }

    public void PlayAttack()
    {
        if (animator == null)
        {
            return;
        }

        int validCount = 0;
        for (int i = 0; i < AttackAnimationCount; i++)
        {
            AnimationClip candidate = attackAnimations[i];
            if (candidate != null && animator.HasState(0, Animator.StringToHash(candidate.name)))
            {
                validCount++;
            }
        }

        if (validCount > 0)
        {
            int selectedOrdinal = Random.Range(0, validCount);
            for (int i = 0; i < AttackAnimationCount; i++)
            {
                AnimationClip candidate = attackAnimations[i];
                if (candidate == null || animator.HasState(0, Animator.StringToHash(candidate.name)) == false)
                {
                    continue;
                }

                if (selectedOrdinal == 0)
                {
                    LastAttackAnimation = candidate;
                    animator.Play(Animator.StringToHash(candidate.name), 0, 0f);
                    animator.Update(0f);
                    return;
                }

                selectedOrdinal--;
            }
        }

        if (hasAttackParameter == false)
        {
            return;
        }

        LastAttackAnimation = null;
        animator.ResetTrigger(AttackHash);
        animator.SetTrigger(AttackHash);
    }

    public void SetDirection(Vector2 direction)
    {
        if (spriteRenderer == null || Mathf.Abs(direction.x) <= 0.001f)
        {
            return;
        }

        spriteRenderer.flipX = direction.x < 0f;
    }

    public void ResetVisualState()
    {
        ResolveReferences();
        currentMoving = false;
        LastAttackAnimation = null;

        if (spriteRenderer != null)
        {
            CacheDefaultColor();
            spriteRenderer.enabled = true;
            spriteRenderer.color = new Color(defaultColor.r, defaultColor.g, defaultColor.b, 1f);
            spriteRenderer.flipX = false;
        }

        if (animator != null)
        {
            animator.speed = 1f;
            if (hasAttackParameter)
            {
                animator.ResetTrigger(AttackHash);
            }

            if (hasIsMovingParameter)
            {
                animator.SetBool(IsMovingHash, false);
            }

            if (animator.HasState(0, IdleStateHash))
            {
                animator.Play(IdleStateHash, 0, 0f);
                animator.Update(0f);
            }
        }
    }

    public void SetDeathFade(float normalized)
    {
        if (spriteRenderer == null)
        {
            return;
        }

        CacheDefaultColor();
        float t = Mathf.Clamp01(normalized);
        Color color = Color.Lerp(defaultColor, Color.red, 0.35f);
        color.a = Mathf.Lerp(1f, 0f, t);
        spriteRenderer.color = color;
    }

    private void ResolveReferences()
    {
        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponentInChildren<SpriteRenderer>(true);
        }

        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>(true);
        }
    }

    private void CacheDefaultColor()
    {
        if (hasDefaultColor || spriteRenderer == null)
        {
            return;
        }

        defaultColor = spriteRenderer.color;
        defaultColor.a = 1f;
        hasDefaultColor = true;
    }

    private void RefreshParameterCache()
    {
        hasIsMovingParameter = false;
        hasAttackParameter = false;
        if (animator == null || animator.runtimeAnimatorController == cachedController)
        {
            return;
        }

        cachedController = animator.runtimeAnimatorController;
        if (cachedController == null)
        {
            return;
        }

        AnimatorControllerParameter[] parameters = animator.parameters;
        for (int i = 0; i < parameters.Length; i++)
        {
            AnimatorControllerParameter parameter = parameters[i];
            if (parameter.nameHash == IsMovingHash && parameter.type == AnimatorControllerParameterType.Bool)
            {
                hasIsMovingParameter = true;
            }
            else if (parameter.nameHash == AttackHash && parameter.type == AnimatorControllerParameterType.Trigger)
            {
                hasAttackParameter = true;
            }
        }
    }
}
