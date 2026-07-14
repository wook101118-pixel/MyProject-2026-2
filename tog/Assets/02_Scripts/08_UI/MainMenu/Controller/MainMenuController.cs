using UnityEngine;

[DisallowMultipleComponent]
public sealed class MainMenuController : MonoBehaviour
{
    [Header("Scenes")]
    [SerializeField] private string endingSceneName = "Ending";

    private MainMenuView view;
    private ISceneTransitionService sceneTransitionService;
    private IMenuPanelService menuPanelService;
    private SaveSlotController saveSlotController;
    private IApplicationQuitService applicationQuitService;
    private bool initialized;
    private bool subscribed;
    private bool warnedMissingDependency;

    public void Initialize(
        MainMenuView menuView,
        ISceneTransitionService sceneTransition,
        IMenuPanelService panelService,
        SaveSlotController slotController,
        IApplicationQuitService quitService)
    {
        Unsubscribe();

        view = menuView;
        sceneTransitionService = sceneTransition;
        menuPanelService = panelService;
        saveSlotController = slotController;
        applicationQuitService = quitService;
        initialized = true;

        Subscribe();
        ValidateDependencies();
    }

    private void OnEnable()
    {
        Subscribe();
    }

    private void OnDisable()
    {
        Unsubscribe();
    }

    private void HandleStartRequested()
    {
        if (view == null || saveSlotController == null)
        {
            WarnMissingDependency();
            return;
        }

        view.SetMenuButtonsInteractable(false);

        if (saveSlotController.Open() == false)
        {
            view.SetMenuButtonsInteractable(true);
            view.SelectStartButton();
        }
    }

    private void HandleSettingsRequested()
    {
        if (view == null || menuPanelService == null)
        {
            WarnMissingDependency();
            return;
        }

        view.SetMenuButtonsInteractable(false);
        menuPanelService.OpenSettings();
    }

    private void HandleCreditsRequested()
    {
        if (view == null || sceneTransitionService == null)
        {
            WarnMissingDependency();
            return;
        }

        view.SetMenuButtonsInteractable(false);

        if (sceneTransitionService.TryLoadScene(endingSceneName) == false)
        {
            view.SetMenuButtonsInteractable(true);
            view.SelectStartButton();
        }
    }

    private void HandleQuitRequested()
    {
        if (view == null || applicationQuitService == null)
        {
            WarnMissingDependency();
            return;
        }

        // Ask for confirmation before quitting; the actual quit happens on HandleQuitConfirmed.
        view.ShowQuitConfirmation();
    }

    private void HandleQuitConfirmed()
    {
        if (applicationQuitService == null)
        {
            WarnMissingDependency();
            return;
        }

        // Lock the menu so the quit can't be double-triggered while the app shuts down.
        view?.SetMenuButtonsInteractable(false);
        applicationQuitService.Quit();
    }

    private void HandleQuitCancelled()
    {
        view?.HideQuitConfirmation();
    }

    private void HandlePanelOpened()
    {
        if (view != null)
        {
            view.SetMenuButtonsInteractable(false);
        }
    }

    private void HandlePanelClosed()
    {
        if (view == null)
        {
            return;
        }

        view.SetMenuButtonsInteractable(true);
        view.SelectStartButton();
    }

    private void Subscribe()
    {
        if (initialized == false || subscribed || view == null)
        {
            return;
        }

        view.StartRequested += HandleStartRequested;
        view.SettingsRequested += HandleSettingsRequested;
        view.CreditsRequested += HandleCreditsRequested;
        view.QuitRequested += HandleQuitRequested;
        view.QuitConfirmed += HandleQuitConfirmed;
        view.QuitCancelled += HandleQuitCancelled;

        if (menuPanelService != null)
        {
            menuPanelService.PanelOpened += HandlePanelOpened;
            menuPanelService.PanelClosed += HandlePanelClosed;
        }

        if (saveSlotController != null)
        {
            saveSlotController.PanelOpened += HandlePanelOpened;
            saveSlotController.PanelClosed += HandlePanelClosed;
        }

        subscribed = true;
    }

    private void Unsubscribe()
    {
        if (subscribed == false)
        {
            return;
        }

        if (view != null)
        {
            view.StartRequested -= HandleStartRequested;
            view.SettingsRequested -= HandleSettingsRequested;
            view.CreditsRequested -= HandleCreditsRequested;
            view.QuitRequested -= HandleQuitRequested;
            view.QuitConfirmed -= HandleQuitConfirmed;
            view.QuitCancelled -= HandleQuitCancelled;
        }

        if (menuPanelService != null)
        {
            menuPanelService.PanelOpened -= HandlePanelOpened;
            menuPanelService.PanelClosed -= HandlePanelClosed;
        }

        if (saveSlotController != null)
        {
            saveSlotController.PanelOpened -= HandlePanelOpened;
            saveSlotController.PanelClosed -= HandlePanelClosed;
        }

        subscribed = false;
    }

    private void ValidateDependencies()
    {
        if (view == null ||
            sceneTransitionService == null ||
            menuPanelService == null ||
            saveSlotController == null ||
            applicationQuitService == null)
        {
            WarnMissingDependency();
        }
    }

    private void WarnMissingDependency()
    {
        if (warnedMissingDependency)
        {
            return;
        }

        Debug.LogWarning($"{nameof(MainMenuController)} on {name} has missing dependencies. Check MainMenuBootstrapper references.", this);
        warnedMissingDependency = true;
    }
}
