using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
public sealed class StageLandInputReader : MonoBehaviour
{
    [SerializeField] private Camera targetCamera;
    [SerializeField] private StageLandTarget[] landTargets;
    [SerializeField] private InputActionReference pointerPositionAction;
    [SerializeField] private InputActionReference clickAction;
    [SerializeField] private bool blockWhenPointerOverUI = true;

    private InputAction pointerInputAction;
    private InputAction clickInputAction;
    private StageLandTarget hoveredTarget;
    private bool enabledPointerActionHere;
    private bool enabledClickActionHere;

    public event Action<StageLandTarget, Vector2> HoverChanged;
    public event Action<Vector2> PointerMoved;
    public event Action<StageLandTarget> LandClicked;

    private void OnEnable()
    {
        pointerInputAction = pointerPositionAction != null ? pointerPositionAction.action : null;
        clickInputAction = clickAction != null ? clickAction.action : null;
        enabledPointerActionHere = EnableIfNeeded(pointerInputAction);
        enabledClickActionHere = EnableIfNeeded(clickInputAction);

        if (clickInputAction != null)
        {
            clickInputAction.performed -= HandleClickPerformed;
            clickInputAction.performed += HandleClickPerformed;
        }
        else
        {
            Debug.LogWarning($"{nameof(StageLandInputReader)} on {name} needs the UI/Click InputActionReference.", this);
        }
    }

    private void OnDisable()
    {
        if (clickInputAction != null)
        {
            clickInputAction.performed -= HandleClickPerformed;
        }

        if (enabledPointerActionHere && pointerInputAction != null) pointerInputAction.Disable();
        if (enabledClickActionHere && clickInputAction != null) clickInputAction.Disable();

        pointerInputAction = null;
        clickInputAction = null;
        enabledPointerActionHere = false;
        enabledClickActionHere = false;
        ClearHover();
    }

    private void Update()
    {
        Vector2 pointerPosition = ReadPointerPosition();
        PointerMoved?.Invoke(pointerPosition);
        RefreshHover(pointerPosition);
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (hasFocus == false)
        {
            ClearHover();
        }
    }

    private void HandleClickPerformed(InputAction.CallbackContext context)
    {
        Vector2 pointerPosition = ReadPointerPosition();
        RefreshHover(pointerPosition);
        if (hoveredTarget != null)
        {
            LandClicked?.Invoke(hoveredTarget);
        }
    }

    private void RefreshHover(Vector2 pointerPosition)
    {
        StageLandTarget nextTarget = FindTarget(pointerPosition);
        if (nextTarget == hoveredTarget)
        {
            return;
        }

        hoveredTarget = nextTarget;
        HoverChanged?.Invoke(hoveredTarget, pointerPosition);
    }

    private StageLandTarget FindTarget(Vector2 pointerPosition)
    {
        if (targetCamera == null || landTargets == null || ShouldBlockForUI())
        {
            return null;
        }

        Vector3 world = targetCamera.ScreenToWorldPoint(new Vector3(pointerPosition.x, pointerPosition.y, -targetCamera.transform.position.z));
        Vector2 worldPoint = world;
        for (int i = 0; i < landTargets.Length; i++)
        {
            StageLandTarget target = landTargets[i];
            if (target != null && target.ContainsWorldPoint(worldPoint))
            {
                return target;
            }
        }

        return null;
    }

    private bool ShouldBlockForUI()
    {
        return blockWhenPointerOverUI && EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
    }

    private Vector2 ReadPointerPosition()
    {
        if (pointerInputAction != null)
        {
            return pointerInputAction.ReadValue<Vector2>();
        }

        return Pointer.current != null ? Pointer.current.position.ReadValue() : Vector2.zero;
    }

    private void ClearHover()
    {
        if (hoveredTarget == null)
        {
            return;
        }

        hoveredTarget = null;
        HoverChanged?.Invoke(null, Vector2.zero);
    }

    private static bool EnableIfNeeded(InputAction inputAction)
    {
        if (inputAction == null || inputAction.enabled)
        {
            return false;
        }

        inputAction.Enable();
        return true;
    }
}
