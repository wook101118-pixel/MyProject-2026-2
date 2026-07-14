using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class StageGameplayInputGate : MonoBehaviour
{
    [SerializeField] private GameTimeController gameTimeController;
    [SerializeField] private SkillController skillController;

    public bool IsGameplayPaused => gameTimeController != null && gameTimeController.IsPaused;
    public bool IsSkillTargeting => skillController != null && skillController.IsTargeting;
    public bool BlocksWorldInput => IsGameplayPaused || IsSkillTargeting;
    public bool BlocksTowerHotkeys => BlocksWorldInput || IsTextEntryFocused();

    public bool IsPointerOverUI()
    {
        return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
    }

    public bool IsTextEntryFocused()
    {
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem == null || eventSystem.currentSelectedGameObject == null)
        {
            return false;
        }

        GameObject selectedObject = eventSystem.currentSelectedGameObject;
        return selectedObject.GetComponent<TMP_InputField>() != null ||
               selectedObject.GetComponent<InputField>() != null;
    }
}
