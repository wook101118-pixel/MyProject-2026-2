using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
public sealed class StageEscapeCoordinator : MonoBehaviour
{
    [SerializeField] private InputActionReference cancelAction;
    [SerializeField] private CommonSettingsWindow settingsWindow;
    [SerializeField] private KeyInfoWindow keyInfoWindow;
    [SerializeField] private StagePauseMenuController pauseMenu;
    [SerializeField] private SkillController skillController;
    [SerializeField] private StageVictoryResultPresenter victoryResultPresenter;
    [SerializeField] private StageDefeatResultPresenter defeatResultPresenter;

    private void OnEnable()
    {
        if (cancelAction == null || cancelAction.action == null) return;
        cancelAction.action.performed += HandleCancel;
        cancelAction.action.Enable();
    }

    private void OnDisable()
    {
        if (cancelAction?.action != null) cancelAction.action.performed -= HandleCancel;
    }

    private void HandleCancel(InputAction.CallbackContext context)
    {
        if (victoryResultPresenter != null && victoryResultPresenter.IsOpen)
        {
            return;
        }

        if (defeatResultPresenter != null && defeatResultPresenter.IsOpen)
        {
            return;
        }

        if (settingsWindow != null && settingsWindow.IsOpen)
        {
            settingsWindow.CloseCurrentPanel();
            return;
        }

        if (keyInfoWindow != null && keyInfoWindow.IsOpen)
        {
            keyInfoWindow.Close();
            return;
        }

        if (pauseMenu != null && pauseMenu.IsExitConfirmationOpen)
        {
            pauseMenu.ReturnToMainPanel();
            return;
        }

        if (pauseMenu != null && pauseMenu.IsOpen)
        {
            pauseMenu.CloseMenu();
            return;
        }

        if (skillController != null && skillController.IsTargeting)
        {
            skillController.CancelTargeting();
            return;
        }

        pauseMenu?.OpenMenu();
    }
}
