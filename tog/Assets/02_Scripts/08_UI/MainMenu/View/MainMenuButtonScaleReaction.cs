using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Self-contained hover / select / press scale feedback for a single UI button.
/// Operates only on its own RectTransform (no external references), captures its
/// authored scale once, kills its previous reaction tween before starting a new one,
/// runs unscaled so it works while Time.timeScale is 0, and restores the exact scale
/// on disable. It does not touch Button, sound, cursor or click behaviour.
/// </summary>
[DisallowMultipleComponent]
public sealed class MainMenuButtonScaleReaction : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler,
    IPointerDownHandler, IPointerUpHandler,
    ISelectHandler, IDeselectHandler
{
    [Min(1f)] [SerializeField] private float hoverScale = 1.04f;
    [Min(0f)] [SerializeField] private float pressScale = 0.96f;
    [Min(0f)] [SerializeField] private float duration = 0.12f;

    private RectTransform rectTransform;
    private Selectable selectable;
    private Vector3 originalScale;
    private bool captured;
    private bool pointerInside;
    private bool selected;
    private bool wasInteractable;
    private Tween scaleTween;

    private void Awake()
    {
        Capture();
    }

    private void OnEnable()
    {
        Capture();
    }

    private void OnDisable()
    {
        KillTween();
        pointerInside = false;
        selected = false;
        if (captured)
        {
            rectTransform.localScale = originalScale;
        }
    }

    private void OnDestroy()
    {
        KillTween();
    }

    // Fired when an ancestor CanvasGroup changes. Once the intro re-enables interaction, an
    // already-selected/hovered button (e.g. the auto-selected Start button) snaps to its hover scale.
    private void OnCanvasGroupChanged()
    {
        if (!captured)
        {
            return;
        }

        bool interactableNow = CanReact();
        if (interactableNow && !wasInteractable)
        {
            // The intro temporarily shrinks the buttons while interaction is blocked, then restores
            // them to their authored scale just before handing control back here. Re-sync the base
            // scale at that moment so the very first capture (which may have happened while the
            // button was still shrunk) can't leave hover/exit permanently scaled down.
            if (scaleTween == null || !scaleTween.IsActive())
            {
                originalScale = rectTransform.localScale;
            }

            if (selected || pointerInside)
            {
                AnimateTo(hoverScale);
            }
        }

        wasInteractable = interactableNow;
    }

    private void Capture()
    {
        if (captured)
        {
            return;
        }

        rectTransform = (RectTransform)transform;
        selectable = GetComponent<Selectable>();
        originalScale = rectTransform.localScale;
        wasInteractable = CanReact();
        captured = true;
    }

    // Grow reactions are ignored while the button is non-interactable (e.g. blocked by the
    // intro's CanvasGroup), so a code-driven selection during the intro cannot fight the tween.
    private bool CanReact()
    {
        return selectable == null || selectable.IsInteractable();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        pointerInside = true;
        if (CanReact())
        {
            AnimateTo(hoverScale);
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        pointerInside = false;
        AnimateTo(selected ? hoverScale : 1f);
    }

    public void OnSelect(BaseEventData eventData)
    {
        selected = true;
        if (CanReact())
        {
            AnimateTo(hoverScale);
        }
    }

    public void OnDeselect(BaseEventData eventData)
    {
        selected = false;
        AnimateTo(pointerInside ? hoverScale : 1f);
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (CanReact())
        {
            AnimateTo(pressScale);
        }
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        AnimateTo(pointerInside || selected ? hoverScale : 1f);
    }

    private void AnimateTo(float multiplier)
    {
        if (!captured)
        {
            Capture();
        }

        KillTween();
        scaleTween = rectTransform.DOScale(originalScale * multiplier, duration)
            .SetEase(Ease.OutQuad)
            .SetUpdate(true);
    }

    private void KillTween()
    {
        if (scaleTween != null && scaleTween.IsActive())
        {
            scaleTween.Kill();
        }

        scaleTween = null;
    }
}
