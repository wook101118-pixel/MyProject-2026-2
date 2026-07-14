using UnityEngine;
using UnityEngine.InputSystem;

public interface IZoomInputProvider
{
    float ReadZoomInput();
}

public interface IZoomPointerProvider
{
    bool TryReadPointerPosition(out Vector2 pointerPosition);
}

[DisallowMultipleComponent]
public class ZoomInputReader : MonoBehaviour, IZoomInputProvider, IZoomPointerProvider
{
    private enum InputActionValueType
    {
        None,
        Axis,
        Vector2
    }

    [Header("Input Action")]
    [Tooltip("Optional. Supports an Axis action or a Vector2 scroll action such as UI/ScrollWheel.")]
    [SerializeField] private InputActionReference zoomAction;

    [Tooltip("Optional. Use UI/Point or an equivalent Vector2 pointer position action.")]
    [SerializeField] private InputActionReference pointerPositionAction;

    [Header("Mouse Fallback")]
    [Tooltip("If no Input Action is assigned, read Mouse.current.scroll.y directly.")]
    [SerializeField] private bool useMouseFallback = true;

    [Tooltip("Mouse scroll usually returns large values such as 120, so this normalizes one wheel notch.")]
    [Min(0f)]
    [SerializeField] private float scrollInputScale = 0.01f;

    [Tooltip("Small input values under this threshold are ignored.")]
    [Min(0f)]
    [SerializeField] private float deadZone = 0.001f;

    private InputAction zoomInputAction;
    private InputAction pointerPositionInputAction;
    private InputActionValueType inputActionValueType;
    private bool enabledActionHere;
    private bool enabledPointerActionHere;
    private bool warnedUnsupportedAction;

    private void OnEnable()
    {
        zoomInputAction = zoomAction != null ? zoomAction.action : null;
        pointerPositionInputAction = pointerPositionAction != null ? pointerPositionAction.action : null;
        CacheInputActionValueType();

        if (zoomInputAction != null && zoomInputAction.enabled == false)
        {
            zoomInputAction.Enable();
            enabledActionHere = true;
        }

        if (pointerPositionInputAction != null && pointerPositionInputAction.enabled == false)
        {
            pointerPositionInputAction.Enable();
            enabledPointerActionHere = true;
        }
    }

    private void OnDisable()
    {
        if (enabledActionHere && zoomInputAction != null)
        {
            zoomInputAction.Disable();
        }

        if (enabledPointerActionHere && pointerPositionInputAction != null)
        {
            pointerPositionInputAction.Disable();
        }

        enabledActionHere = false;
        enabledPointerActionHere = false;
        zoomInputAction = null;
        pointerPositionInputAction = null;
        inputActionValueType = InputActionValueType.None;
    }

    public float ReadZoomInput()
    {
        float input = 0f;

        if (zoomInputAction != null)
        {
            input = ReadInputActionValue();
        }
        else if (useMouseFallback && Mouse.current != null)
        {
            input = Mouse.current.scroll.ReadValue().y;
        }

        input *= scrollInputScale;
        return Mathf.Abs(input) <= deadZone ? 0f : input;
    }

    public bool TryReadPointerPosition(out Vector2 pointerPosition)
    {
        if (pointerPositionInputAction != null)
        {
            pointerPosition = pointerPositionInputAction.ReadValue<Vector2>();
            return true;
        }

        if (useMouseFallback && Mouse.current != null)
        {
            pointerPosition = Mouse.current.position.ReadValue();
            return true;
        }

        pointerPosition = Vector2.zero;
        return false;
    }

    private float ReadInputActionValue()
    {
        if (inputActionValueType == InputActionValueType.Axis)
        {
            return zoomInputAction.ReadValue<float>();
        }

        if (inputActionValueType == InputActionValueType.Vector2)
        {
            return zoomInputAction.ReadValue<Vector2>().y;
        }

        if (warnedUnsupportedAction == false)
        {
            Debug.LogWarning($"{nameof(ZoomInputReader)} on {name} needs an Axis or Vector2 zoom action.", this);
            warnedUnsupportedAction = true;
        }

        return 0f;
    }

    private void CacheInputActionValueType()
    {
        inputActionValueType = InputActionValueType.None;
        warnedUnsupportedAction = false;

        if (zoomInputAction == null)
        {
            return;
        }

        string expectedControlType = zoomInputAction.expectedControlType;

        if (expectedControlType == "Vector2")
        {
            inputActionValueType = InputActionValueType.Vector2;
            return;
        }

        if (expectedControlType == "Axis")
        {
            inputActionValueType = InputActionValueType.Axis;
            return;
        }

        for (int i = 0; i < zoomInputAction.bindings.Count; i++)
        {
            string path = zoomInputAction.bindings[i].effectivePath;
            if (string.IsNullOrEmpty(path)) continue;

            if (path.EndsWith("/scroll/y"))
            {
                inputActionValueType = InputActionValueType.Axis;
                return;
            }

            if (path.EndsWith("/scroll"))
            {
                inputActionValueType = InputActionValueType.Vector2;
                return;
            }
        }
    }

    private void OnValidate()
    {
        scrollInputScale = Mathf.Max(0f, scrollInputScale);
        deadZone = Mathf.Max(0f, deadZone);
    }
}
