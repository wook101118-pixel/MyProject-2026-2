using System;
using UnityEngine;
using UnityEngine.InputSystem;

[Serializable]
public class PlacementInputReader
{
    public event Action<Vector2> PressStarted;
    public event Action<Vector2> PressReleased;

    [Tooltip("Use UI/Click or a dedicated PlaceTower Button action.")]
    [SerializeField] private InputActionReference placeTowerAction;

    [Tooltip("Use UI/Point or an equivalent Vector2 pointer position action.")]
    [SerializeField] private InputActionReference pointerPositionAction;

    [Tooltip("Fallback for pointer position only. Button input still comes from the Input Action.")]
    [SerializeField] private bool usePointerFallback = true;

    [Tooltip("Button values above this threshold count as pressed.")]
    [Range(0f, 1f)]
    [SerializeField] private float buttonPressThreshold = 0.5f;

    private InputAction placeTowerInputAction;
    private InputAction pointerPositionInputAction;
    private MonoBehaviour owner;
    private bool enabledPlaceTowerActionHere;
    private bool enabledPointerActionHere;
    private bool callbacksRegistered;
    private bool isPressed;
    private bool warnedMissingPlaceTowerAction;

    public Vector2 PointerPosition { get; private set; }

    public void Enable(MonoBehaviour ownerContext)
    {
        owner = ownerContext;
        placeTowerInputAction = placeTowerAction != null ? placeTowerAction.action : null;
        pointerPositionInputAction = pointerPositionAction != null ? pointerPositionAction.action : null;

        RegisterCallbacks();
        enabledPlaceTowerActionHere = EnableInputActionIfNeeded(placeTowerInputAction);
        enabledPointerActionHere = EnableInputActionIfNeeded(pointerPositionInputAction);
        ResetState();
    }

    public void Disable()
    {
        UnregisterCallbacks();

        if (enabledPlaceTowerActionHere && placeTowerInputAction != null)
        {
            placeTowerInputAction.Disable();
        }

        if (enabledPointerActionHere && pointerPositionInputAction != null)
        {
            pointerPositionInputAction.Disable();
        }

        enabledPlaceTowerActionHere = false;
        enabledPointerActionHere = false;
        placeTowerInputAction = null;
        pointerPositionInputAction = null;
        owner = null;
        ResetState();
    }

    public void Tick()
    {
        PointerPosition = ReadPointerPosition();

        if (isPressed && IsActionPressed() == false)
        {
            MarkReleased(PointerPosition);
        }
    }

    public void ResetState()
    {
        isPressed = false;
        PointerPosition = Vector2.zero;
    }

    public void OnValidate()
    {
        buttonPressThreshold = Mathf.Clamp01(buttonPressThreshold);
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

    private void RegisterCallbacks()
    {
        if (placeTowerInputAction == null)
        {
            WarnMissingPlaceTowerAction();
            return;
        }

        placeTowerInputAction.started -= HandlePlaceTowerActionChanged;
        placeTowerInputAction.performed -= HandlePlaceTowerActionChanged;
        placeTowerInputAction.canceled -= HandlePlaceTowerActionCanceled;
        placeTowerInputAction.started += HandlePlaceTowerActionChanged;
        placeTowerInputAction.performed += HandlePlaceTowerActionChanged;
        placeTowerInputAction.canceled += HandlePlaceTowerActionCanceled;
        callbacksRegistered = true;
    }

    private void UnregisterCallbacks()
    {
        if (callbacksRegistered == false || placeTowerInputAction == null)
        {
            return;
        }

        placeTowerInputAction.started -= HandlePlaceTowerActionChanged;
        placeTowerInputAction.performed -= HandlePlaceTowerActionChanged;
        placeTowerInputAction.canceled -= HandlePlaceTowerActionCanceled;
        callbacksRegistered = false;
    }

    private void HandlePlaceTowerActionChanged(InputAction.CallbackContext context)
    {
        if (context.ReadValue<float>() > buttonPressThreshold || IsActionPressed())
        {
            MarkStarted(ReadPointerPosition());
            return;
        }

        MarkReleased(ReadPointerPosition());
    }

    private void HandlePlaceTowerActionCanceled(InputAction.CallbackContext context)
    {
        MarkReleased(ReadPointerPosition());
    }

    private bool IsActionPressed()
    {
        return placeTowerInputAction != null && placeTowerInputAction.IsPressed();
    }

    private void MarkStarted(Vector2 pointerPosition)
    {
        if (isPressed)
        {
            return;
        }

        isPressed = true;
        PointerPosition = pointerPosition;
        PressStarted?.Invoke(pointerPosition);
    }

    private void MarkReleased(Vector2 pointerPosition)
    {
        if (isPressed == false)
        {
            return;
        }

        isPressed = false;
        PointerPosition = pointerPosition;
        PressReleased?.Invoke(pointerPosition);
    }

    private Vector2 ReadPointerPosition()
    {
        if (pointerPositionInputAction != null)
        {
            return pointerPositionInputAction.ReadValue<Vector2>();
        }

        if (usePointerFallback && Pointer.current != null)
        {
            return Pointer.current.position.ReadValue();
        }

        return Vector2.zero;
    }

    private void WarnMissingPlaceTowerAction()
    {
        if (warnedMissingPlaceTowerAction)
        {
            return;
        }

        Debug.LogWarning($"{nameof(PlacementInputReader)} needs a Place Tower InputActionReference.", owner);
        warnedMissingPlaceTowerAction = true;
    }
}
