using _02_Scripts._03_Manager;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class StageVictoryResultPresenter : MonoBehaviour
{
    [Header("View")]
    [SerializeField] private CanvasGroup root;
    [SerializeField] private Button stageSelectButton;
    [SerializeField] private Button mainMenuButton;

    [Header("Existing Stage Services")]
    [SerializeField] private WaveManager waveManager;
    [SerializeField] private GameTimeController gameTimeController;
    [SerializeField] private SceneTransitionService sceneTransitionService;

    [Header("Scene Names")]
    [SerializeField] private string stageSelectSceneName = "StageSelectScene";
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    private bool ownsPause;

    public bool IsOpen { get; private set; }
    public int OpenCount { get; private set; }

    private void Awake()
    {
        SetVisible(false);
    }

    private void OnEnable()
    {
        stageSelectButton?.onClick.AddListener(LoadStageSelect);
        mainMenuButton?.onClick.AddListener(LoadMainMenu);

        if (waveManager != null)
        {
            waveManager.StateChanged += HandleWaveStateChanged;
            if (waveManager.CurrentState == WaveState.Victory)
            {
                Open();
            }
        }
    }

    private void OnDisable()
    {
        stageSelectButton?.onClick.RemoveListener(LoadStageSelect);
        mainMenuButton?.onClick.RemoveListener(LoadMainMenu);
        if (waveManager != null)
        {
            waveManager.StateChanged -= HandleWaveStateChanged;
        }

        if (ownsPause && gameTimeController != null)
        {
            gameTimeController.ReleasePause(this);
        }

        ownsPause = false;
        IsOpen = false;
    }

    private void HandleWaveStateChanged(WaveState state)
    {
        if (state == WaveState.Victory)
        {
            Open();
        }
    }

    private void Open()
    {
        if (IsOpen)
        {
            return;
        }

        if (gameTimeController == null || gameTimeController.RequestPause(this) == false)
        {
            Debug.LogWarning($"{nameof(StageVictoryResultPresenter)} on {name} could not pause the stage.", this);
            return;
        }

        ownsPause = true;
        IsOpen = true;
        OpenCount++;
        SetVisible(true);
    }

    private void LoadStageSelect()
    {
        sceneTransitionService?.TryLoadScene(stageSelectSceneName);
    }

    private void LoadMainMenu()
    {
        sceneTransitionService?.TryLoadScene(mainMenuSceneName);
    }

    private void SetVisible(bool visible)
    {
        if (root == null)
        {
            return;
        }

        root.alpha = visible ? 1f : 0f;
        root.interactable = visible;
        root.blocksRaycasts = visible;
    }
}
