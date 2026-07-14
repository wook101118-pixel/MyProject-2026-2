using UnityEngine;
using UnityEngine.InputSystem;

public interface ICameraDragInput
{
    bool DragStarted { get; }
    bool Dragging { get; }
    bool DragCanceled { get; }
    Vector2 PointerPosition { get; }
}

[DisallowMultipleComponent]
public class CameraDragInputReader : MonoBehaviour, ICameraDragInput
{
    [Header("Input Actions")]
    [Tooltip("Use UI/PanButton or an equivalent Button action.")]
    [SerializeField] private InputActionReference panButtonAction;

    [Tooltip("Optional. Use UI/Point or an equivalent Vector2 pointer position action.")]
    [SerializeField] private InputActionReference pointerPositionAction;

    [Header("Mouse Fallback")]
    [Tooltip("If the pointer position action is not assigned, read Mouse.current.position directly.")]
    [SerializeField] private bool useMouseFallback = true;

    [Tooltip("Button values above this threshold count as pressed.")]
    [Range(0f, 1f)]
    [SerializeField] private float buttonPressThreshold = 0.5f;

    private InputAction panButtonInputAction;
    private InputAction pointerPositionInputAction;
    private bool enabledPanActionHere;
    private bool enabledPointerActionHere;
    private bool wasPressed;
    private bool actionButtonPressed;
    private bool dragStartedThisFrame;
    private bool dragCanceledThisFrame;
    private bool callbacksRegistered;
    private bool warnedMissingPanAction;

    public bool DragStarted { get; private set; }
    public bool Dragging { get; private set; }
    public bool DragCanceled { get; private set; }
    public Vector2 PointerPosition { get; private set; }
    public bool IsPanButtonPressed => ReadPanButtonPressed();

    private void OnEnable()
    {
        panButtonInputAction = panButtonAction != null ? panButtonAction.action : null;
        pointerPositionInputAction = pointerPositionAction != null ? pointerPositionAction.action : null;

        RegisterPanButtonCallbacks();
        enabledPanActionHere = EnableInputActionIfNeeded(panButtonInputAction);
        enabledPointerActionHere = EnableInputActionIfNeeded(pointerPositionInputAction);

        ResetState();
    }

    private void OnDisable()
    {
        UnregisterPanButtonCallbacks();

        if (enabledPanActionHere && panButtonInputAction != null)
        {
            panButtonInputAction.Disable();
        }

        if (enabledPointerActionHere && pointerPositionInputAction != null)
        {
            pointerPositionInputAction.Disable();
        }

        enabledPanActionHere = false;
        enabledPointerActionHere = false;
        panButtonInputAction = null;
        pointerPositionInputAction = null;
        ResetState();
    }

    public void RefreshInputState()
    {
        PointerPosition = ReadPointerPosition();

        bool pressed = ReadPanButtonPressed();
        if (actionButtonPressed && pressed == false)
        {
            MarkButtonCanceled();
        }

        DragStarted = dragStartedThisFrame || pressed && wasPressed == false;
        Dragging = pressed;
        DragCanceled = dragCanceledThisFrame || pressed == false && wasPressed;
        wasPressed = pressed;
        dragStartedThisFrame = false;
        dragCanceledThisFrame = false;
    }

    public void ResetState()
    {
        wasPressed = false;
        actionButtonPressed = false;
        dragStartedThisFrame = false;
        dragCanceledThisFrame = false;
        DragStarted = false;
        Dragging = false;
        DragCanceled = false;
        PointerPosition = Vector2.zero;
    }

    private bool ReadPanButtonPressed()
    {
        if (panButtonInputAction != null)
        {
            return panButtonInputAction.IsPressed();
        }

        WarnMissingPanAction();
        return false;
    }

    private Vector2 ReadPointerPosition()
    {
        if (pointerPositionInputAction != null)
        {
            return pointerPositionInputAction.ReadValue<Vector2>();
        }

        if (useMouseFallback && Mouse.current != null)
        {
            return Mouse.current.position.ReadValue();
        }

        return Vector2.zero;
    }

    private bool EnableInputActionIfNeeded(InputAction inputAction)
    {
        if (inputAction == null || inputAction.enabled)
        {
            return false;
        }

        inputAction.Enable();
        return true;
    }

    private void RegisterPanButtonCallbacks()
    {
        if (panButtonInputAction == null)
        {
            WarnMissingPanAction();
            return;
        }

        panButtonInputAction.performed -= HandlePanButtonPerformed;
        panButtonInputAction.canceled -= HandlePanButtonCanceled;
        panButtonInputAction.performed += HandlePanButtonPerformed;
        panButtonInputAction.canceled += HandlePanButtonCanceled;
        callbacksRegistered = true;
    }

    private void UnregisterPanButtonCallbacks()
    {
        if (callbacksRegistered == false || panButtonInputAction == null)
        {
            return;
        }

        panButtonInputAction.performed -= HandlePanButtonPerformed;
        panButtonInputAction.canceled -= HandlePanButtonCanceled;
        callbacksRegistered = false;
    }

    private void HandlePanButtonPerformed(InputAction.CallbackContext context)
    {
        float value = context.ReadValue<float>();

        if (value > buttonPressThreshold)
        {
            MarkButtonStarted();
        }
        else
        {
            MarkButtonCanceled();
        }
    }

    private void HandlePanButtonCanceled(InputAction.CallbackContext context)
    {
        MarkButtonCanceled();
    }

    private void MarkButtonStarted()
    {
        if (actionButtonPressed == false)
        {
            dragStartedThisFrame = true;
        }

        actionButtonPressed = true;
    }

    private void MarkButtonCanceled()
    {
        if (actionButtonPressed)
        {
            dragCanceledThisFrame = true;
        }

        actionButtonPressed = false;
    }

    private void WarnMissingPanAction()
    {
        if (warnedMissingPanAction) return;

        Debug.LogWarning($"{nameof(CameraDragInputReader)} on {name} needs a Pan Button InputActionReference.", this);
        warnedMissingPanAction = true;
    }

    private void OnValidate()
    {
        buttonPressThreshold = Mathf.Clamp01(buttonPressThreshold);
    }
}
