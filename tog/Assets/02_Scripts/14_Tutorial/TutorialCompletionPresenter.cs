using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class TutorialCompletionPresenter : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private Button startGameButton;
    [SerializeField] private Button stageSelectButton;
    [SerializeField] private SceneTransitionService sceneTransitionService;
    [SerializeField] private string firstStageSceneName = "FirstStage";
    [SerializeField] private string stageSelectSceneName = "StageSelectScene";

    private bool loadRequested;

    private void Awake()
    {
        if (startGameButton != null) startGameButton.onClick.AddListener(LoadFirstStage);
        if (stageSelectButton != null) stageSelectButton.onClick.AddListener(LoadStageSelect);
    }

    private void OnDestroy()
    {
        if (startGameButton != null) startGameButton.onClick.RemoveListener(LoadFirstStage);
        if (stageSelectButton != null) stageSelectButton.onClick.RemoveListener(LoadStageSelect);
    }

    public void Show()
    {
        loadRequested = false;
        if (panel != null) panel.SetActive(true);
    }

    private void LoadFirstStage() => TryLoad(firstStageSceneName);
    private void LoadStageSelect() => TryLoad(stageSelectSceneName);

    private void TryLoad(string sceneName)
    {
        if (loadRequested || sceneTransitionService == null)
        {
            return;
        }

        loadRequested = sceneTransitionService.TryLoadScene(sceneName);
    }
}
