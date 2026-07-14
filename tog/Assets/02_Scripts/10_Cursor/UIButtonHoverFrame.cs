using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class UIButtonHoverFrame : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Header("References")]
    [Tooltip("Root object that contains the four corner hover images.")]
    [SerializeField] private GameObject hoverFrameRoot;

    [Tooltip("Button used to check the interactable state.")]
    [SerializeField] private Button button;

    [Header("Settings")]
    [Tooltip("Show the hover frame even when Button.interactable is false.")]
    [SerializeField] private bool showWhenNotInteractable;

    private bool pointerInside;
    private bool warnedMissingFrame;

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

        HideFrame();
    }

    private void Update()
    {
        if (pointerInside && CanShowFrame() == false)
        {
            HideFrame();
        }
    }

    private void OnDisable()
    {
        pointerInside = false;
        HideFrame();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        pointerInside = true;

        if (CanShowFrame())
        {
            ShowFrame();
        }
        else
        {
            HideFrame();
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        pointerInside = false;
        HideFrame();
    }

    private bool CanShowFrame()
    {
        return showWhenNotInteractable || button == null || button.interactable;
    }

    private void ShowFrame()
    {
        if (hoverFrameRoot == null)
        {
            WarnMissingFrame();
            return;
        }

        if (hoverFrameRoot.activeSelf == false)
        {
            hoverFrameRoot.SetActive(true);
        }
    }

    private void HideFrame()
    {
        if (hoverFrameRoot != null && hoverFrameRoot.activeSelf)
        {
            hoverFrameRoot.SetActive(false);
        }
    }

    private void WarnMissingFrame()
    {
        if (warnedMissingFrame)
        {
            return;
        }

        Debug.LogWarning($"{nameof(UIButtonHoverFrame)} on {name} needs a Hover Frame Root reference.", this);
        warnedMissingFrame = true;
    }
}
