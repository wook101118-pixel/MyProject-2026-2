using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class StagePauseMenuController : MonoBehaviour
{
    [Header("Panels")]
    [SerializeField] private CanvasGroup root;
    [SerializeField] private GameObject mainPanel;
    [SerializeField] private GameObject exitConfirmationPanel;

    [Header("Buttons")]
    [SerializeField] private Button continueButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button exitButton;
    [SerializeField] private Button mainMenuButton;
    [SerializeField] private Button stageSelectButton;

    [Header("Existing Services")]
    [SerializeField] private CommonSettingsWindow settingsWindow;
    [SerializeField] private GameTimeController gameTimeController;
    [SerializeField] private SceneTransitionService sceneTransitionService;
    [SerializeField] private GameAudioService audioService;

    [Header("Scene Names")]
    [SerializeField] private string mainMenuSceneName = "MainMenu";
    [SerializeField] private string stageSelectSceneName = "StageSelectScene";

    private bool ownsPause;
    private bool returningFromSettings;

    public bool IsOpen => ownsPause;
    public bool IsMainPanelOpen => ownsPause && returningFromSettings == false &&
                                   exitConfirmationPanel != null && exitConfirmationPanel.activeSelf == false;
    public bool IsExitConfirmationOpen => ownsPause && exitConfirmationPanel != null && exitConfirmationPanel.activeSelf;
    public bool IsReturningFromSettings => ownsPause && returningFromSettings;

    private void Awake()
    {
        SetRootVisible(false);
        ShowMainPanel(false);
        ShowExitConfirmation(false);
    }

    private void OnEnable()
    {
        continueButton?.onClick.AddListener(CloseMenu);
        settingsButton?.onClick.AddListener(OpenSettings);
        exitButton?.onClick.AddListener(OpenExitConfirmation);
        mainMenuButton?.onClick.AddListener(ExitToMainMenu);
        stageSelectButton?.onClick.AddListener(ExitToStageSelect);
        if (settingsWindow != null)
        {
            settingsWindow.PanelClosed += HandleSettingsClosed;
        }
    }

    private void OnDisable()
    {
        continueButton?.onClick.RemoveListener(CloseMenu);
        settingsButton?.onClick.RemoveListener(OpenSettings);
        exitButton?.onClick.RemoveListener(OpenExitConfirmation);
        mainMenuButton?.onClick.RemoveListener(ExitToMainMenu);
        stageSelectButton?.onClick.RemoveListener(ExitToStageSelect);
        if (settingsWindow != null)
        {
            settingsWindow.PanelClosed -= HandleSettingsClosed;
        }

        returningFromSettings = false;
        ReleaseOwnedPause();
        SetRootVisible(false);
    }

    public void OpenMenu()
    {
        if (ownsPause || gameTimeController == null)
        {
            return;
        }

        ownsPause = gameTimeController.RequestPause(this);
        if (ownsPause == false)
        {
            return;
        }

        returningFromSettings = false;
        SetRootVisible(true);
        ShowExitConfirmation(false);
        ShowMainPanel(true);
        audioService?.PlayUI(SoundId.Pause);
    }

    public void CloseMenu()
    {
        if (ownsPause == false || returningFromSettings || IsExitConfirmationOpen)
        {
            return;
        }

        ShowMainPanel(false);
        SetRootVisible(false);
        bool resumed = ReleaseOwnedPause() && gameTimeController != null && gameTimeController.IsPaused == false;
        if (resumed)
        {
            audioService?.PlayUI(SoundId.Resume);
        }
    }

    public void OpenSettings()
    {
        if (ownsPause == false || settingsWindow == null || settingsWindow.IsOpen)
        {
            return;
        }

        settingsWindow.OpenSettings();
        if (settingsWindow.IsOpen == false)
        {
            return;
        }

        returningFromSettings = true;
        ShowMainPanel(false);
        ShowExitConfirmation(false);
        SetRootVisible(false);
    }

    public void OpenExitConfirmation()
    {
        if (ownsPause == false || returningFromSettings)
        {
            return;
        }

        ShowMainPanel(false);
        ShowExitConfirmation(true);
        SetRootVisible(true);
    }

    public void ReturnToMainPanel()
    {
        if (ownsPause == false || returningFromSettings)
        {
            return;
        }

        ShowExitConfirmation(false);
        ShowMainPanel(true);
        SetRootVisible(true);
    }

    public void ExitToMainMenu()
    {
        TryExit(mainMenuSceneName);
    }

    public void ExitToStageSelect()
    {
        TryExit(stageSelectSceneName);
    }

    private void TryExit(string sceneName)
    {
        if (ownsPause == false || IsExitConfirmationOpen == false || sceneTransitionService == null)
        {
            return;
        }

        // Keep this menu's pause request and both panels intact if the load request is rejected.
        sceneTransitionService.TryLoadScene(sceneName);
    }

    private void HandleSettingsClosed()
    {
        if (returningFromSettings == false || ownsPause == false)
        {
            return;
        }

        returningFromSettings = false;
        ShowExitConfirmation(false);
        ShowMainPanel(true);
        SetRootVisible(true);
    }

    private bool ReleaseOwnedPause()
    {
        if (ownsPause == false)
        {
            return false;
        }

        bool released = gameTimeController != null && gameTimeController.ReleasePause(this);
        ownsPause = false;
        return released;
    }

    private void SetRootVisible(bool visible)
    {
        if (root == null)
        {
            return;
        }

        root.alpha = visible ? 1f : 0f;
        root.interactable = visible;
        root.blocksRaycasts = visible;
    }

    private void ShowMainPanel(bool visible)
    {
        if (mainPanel != null)
        {
            mainPanel.SetActive(visible);
        }
    }

    private void ShowExitConfirmation(bool visible)
    {
        if (exitConfirmationPanel != null)
        {
            exitConfirmationPanel.SetActive(visible);
        }
    }
}
