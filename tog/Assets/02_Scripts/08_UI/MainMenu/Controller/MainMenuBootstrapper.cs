using UnityEngine;

[DisallowMultipleComponent]
public sealed class MainMenuBootstrapper : MonoBehaviour
{
    [Header("Composition Root")]
    [SerializeField] private MainMenuView view;
    [SerializeField] private MainMenuController controller;
    [SerializeField] private CommonSettingsWindow panelController;
    [SerializeField] private SceneTransitionService sceneTransitionService;
    [SerializeField] private SaveSlotView saveSlotView;
    [SerializeField] private SaveSlotController saveSlotController;
    [SerializeField] private BackgroundSlideshow backgroundSlideshow;
    [SerializeField] private ApplicationQuitService applicationQuitService;

    private bool warnedMissingReferences;

    private void Awake()
    {
        InitializeController();
    }

    private void Start()
    {
        view?.SelectStartButton();
    }

    private void InitializeController()
    {
        if (controller == null)
        {
            WarnMissingReferences();
            return;
        }

        saveSlotController?.Initialize(
            saveSlotView,
            sceneTransitionService,
            new StageProgressSlotRepository(Application.persistentDataPath));

        controller.Initialize(
            view,
            sceneTransitionService,
            panelController,
            saveSlotController,
            applicationQuitService);

        if (backgroundSlideshow != null)
        {
            backgroundSlideshow.StartSlideshow();
        }

        ValidateReferences();
    }

    private void ValidateReferences()
    {
        if (view == null ||
            panelController == null ||
            sceneTransitionService == null ||
            saveSlotView == null ||
            saveSlotController == null ||
            applicationQuitService == null)
        {
            WarnMissingReferences();
        }
    }

    private void WarnMissingReferences()
    {
        if (warnedMissingReferences)
        {
            return;
        }

        Debug.LogWarning($"{nameof(MainMenuBootstrapper)} on {name} has missing scene references.", this);
        warnedMissingReferences = true;
    }
}
