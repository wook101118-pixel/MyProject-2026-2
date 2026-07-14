using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class UIButtonSound : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler,
    IPointerClickHandler, ISubmitHandler, ICancelHandler
{
    [Header("References")]
    [SerializeField] private GameAudioService audioService;
    [SerializeField] private Button button;

    [Header("Sounds")]
    [SerializeField] private SoundId hoverSound = SoundId.UIHover;
    [SerializeField] private SoundId clickSound = SoundId.UIClick;
    [SerializeField] private SoundId cancelSound = SoundId.UICancel;
    [SerializeField] private SoundId errorSound = SoundId.UIError;

    [Header("Settings")]
    [Tooltip("Play hover even when Button.interactable is false.")]
    [SerializeField] private bool playHoverWhenNotInteractable;

    [Tooltip("Play click even when Button.interactable is false. If disabled, UIError is played instead.")]
    [SerializeField] private bool playClickWhenNotInteractable;

    private bool pointerInside;
    private bool pointerPressStateCaptured;
    private bool pointerPressWasInteractable;
    private bool wasInteractableAtEndOfPreviousFrame;

    private void Reset()
    {
        button = GetComponent<Button>();
    }

    private void Awake()
    {
        if (button == null)
        {
            button = GetComponent<Button>();
        }

        wasInteractableAtEndOfPreviousFrame = CanPlayInteractionSound();
    }

    private void LateUpdate()
    {
        wasInteractableAtEndOfPreviousFrame = CanPlayInteractionSound();
    }

    private void OnEnable()
    {
        pointerPressStateCaptured = false;
        wasInteractableAtEndOfPreviousFrame = CanPlayInteractionSound();
    }

    private void OnDisable()
    {
        pointerInside = false;
        pointerPressStateCaptured = false;
        wasInteractableAtEndOfPreviousFrame = CanPlayInteractionSound();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (pointerInside)
        {
            return;
        }

        pointerInside = true;

        if (CanPlayInteractionSound() || playHoverWhenNotInteractable)
        {
            Play(hoverSound);
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        pointerInside = false;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left)
        {
            return;
        }

        pointerPressWasInteractable = CanPlayInteractionSound();
        pointerPressStateCaptured = true;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left)
        {
            return;
        }

        bool wasInteractableWhenPressed = pointerPressStateCaptured
            ? pointerPressWasInteractable
            : wasInteractableAtEndOfPreviousFrame;
        pointerPressStateCaptured = false;
        PlayClickOrError(wasInteractableWhenPressed);
    }

    public void OnSubmit(BaseEventData eventData)
    {
        PlayClickOrError(wasInteractableAtEndOfPreviousFrame);
    }

    public void OnCancel(BaseEventData eventData)
    {
        Play(cancelSound);
    }

    private void PlayClickOrError(bool wasInteractableBeforeClick)
    {
        if (wasInteractableBeforeClick || playClickWhenNotInteractable)
        {
            Play(clickSound);
            return;
        }

        Play(errorSound);
    }

    private bool CanPlayInteractionSound()
    {
        return button == null || button.IsInteractable();
    }

    private void Play(SoundId soundId)
    {
        if (audioService == null)
        {
            return;
        }

        audioService.PlayUI(soundId);
    }
}
