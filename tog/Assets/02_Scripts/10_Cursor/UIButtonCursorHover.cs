using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(Button))]
public sealed class UIButtonCursorHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private GameCursorController cursorController;

    private bool isRequestingCursor;

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (cursorController == null || isRequestingCursor)
        {
            return;
        }

        cursorController.RequestCursor(GameCursorType.Interaction, this);
        isRequestingCursor = true;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        ClearCursorRequest();
    }

    private void OnDisable()
    {
        ClearCursorRequest();
    }

    private void OnDestroy()
    {
        ClearCursorRequest();
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (hasFocus == false)
        {
            ClearCursorRequest();
        }
    }

    private void ClearCursorRequest()
    {
        if (isRequestingCursor == false)
        {
            return;
        }

        if (cursorController != null)
        {
            cursorController.ClearCursorRequest(this);
        }

        isRequestingCursor = false;
    }
}
