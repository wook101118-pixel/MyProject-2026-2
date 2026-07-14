using _02_Scripts._03_Manager;
using UnityEngine;

// Final-stage-only flow: when the stage is cleared (WaveManager reaches Victory),
// transition straight to the Ending scene instead of showing a victory result panel.
[DisallowMultipleComponent]
public sealed class FinalStageEndingTransition : MonoBehaviour
{
    [Header("Existing Stage Services")]
    [SerializeField] private WaveManager waveManager;
    [SerializeField] private SceneTransitionService sceneTransitionService;

    [Header("Scene Names")]
    [SerializeField] private string endingSceneName = "Ending";

    private bool requested;

    private void OnEnable()
    {
        if (waveManager == null)
        {
            return;
        }

        waveManager.StateChanged += HandleWaveStateChanged;
        if (waveManager.CurrentState == WaveState.Victory)
        {
            RequestEnding();
        }
    }

    private void OnDisable()
    {
        if (waveManager != null)
        {
            waveManager.StateChanged -= HandleWaveStateChanged;
        }
    }

    private void HandleWaveStateChanged(WaveState state)
    {
        if (state == WaveState.Victory)
        {
            RequestEnding();
        }
    }

    private void RequestEnding()
    {
        if (requested)
        {
            return;
        }

        if (sceneTransitionService == null)
        {
            Debug.LogWarning($"{nameof(FinalStageEndingTransition)} on {name} is missing a SceneTransitionService reference.", this);
            return;
        }

        if (string.IsNullOrWhiteSpace(endingSceneName))
        {
            Debug.LogWarning($"{nameof(FinalStageEndingTransition)} on {name} needs an Ending scene name.", this);
            return;
        }

        requested = sceneTransitionService.TryLoadScene(endingSceneName);
    }
}
