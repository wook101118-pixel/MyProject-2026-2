using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public sealed class SceneTransitionService : MonoBehaviour, ISceneTransitionService
{
    [Header("Scene")]
    [SerializeField] private string targetSceneName = "StageSelectScene";
    [SerializeField] private bool validateSceneBeforeLoad = true;

    [Header("Fade Overlay")]
    [SerializeField] private CanvasGroup sceneFadeOverlay;

    [Header("Audio")]
    [Tooltip("Scene-local audio service whose BGM is faded out before the scene unloads. Optional.")]
    [SerializeField] private GameAudioService audioService;

    [Header("Exit Fade (current scene → black)")]
    [Tooltip("Seconds for SceneFadeOverlay alpha 0 → 1 when leaving the scene.")]
    [Min(0f)]
    [SerializeField] private float screenFadeOutDuration = 2.5f;

    [Tooltip("Seconds for the current BGM volume → 0 (then Stop) when leaving the scene.")]
    [Min(0f)]
    [SerializeField] private float bgmFadeOutDuration = 2.5f;

    [Header("Enter Fade (black → new scene)")]
    [Tooltip("Start every freshly loaded scene fully black and fade the overlay back out.")]
    [SerializeField] private bool fadeInOnEnter = true;

    [Tooltip("Seconds for SceneFadeOverlay alpha 1 → 0 when the scene starts.")]
    [Min(0f)]
    [SerializeField] private float screenFadeInDuration = 2.5f;

    private Coroutine loadCoroutine;
    private Coroutine enterCoroutine;
    private bool warnedMissingFadeOverlay;

    public bool IsLoading => loadCoroutine != null;
    public string TargetSceneName => targetSceneName;

    private void Awake()
    {
        // Guarantee a black first frame: force the overlay opaque, input-blocking and
        // top-most before anything renders, regardless of its serialized scene state.
        if (fadeInOnEnter && sceneFadeOverlay != null)
        {
            sceneFadeOverlay.gameObject.SetActive(true);
            sceneFadeOverlay.transform.SetAsLastSibling();
            sceneFadeOverlay.alpha = 1f;
            sceneFadeOverlay.interactable = false;
            sceneFadeOverlay.blocksRaycasts = true;
        }
    }

    private void Start()
    {
        if (fadeInOnEnter)
        {
            enterCoroutine = StartCoroutine(FadeInRoutine());
        }
    }

    public bool TryLoadConfiguredScene()
    {
        return TryLoadScene(targetSceneName);
    }

    public bool TryLoadScene(string sceneName)
    {
        if (IsLoading)
        {
            Debug.LogWarning($"{nameof(SceneTransitionService)} on {name} is already loading a scene.", this);
            return false;
        }

        if (string.IsNullOrWhiteSpace(sceneName))
        {
            Debug.LogWarning($"{nameof(SceneTransitionService)} on {name} needs a target scene name.", this);
            return false;
        }

        string trimmedSceneName = sceneName.Trim();
        if (validateSceneBeforeLoad && Application.CanStreamedLevelBeLoaded(trimmedSceneName) == false)
        {
            // Validation failed: do not start any screen or BGM fade.
            Debug.LogWarning(
                $"{nameof(SceneTransitionService)} cannot load '{trimmedSceneName}'. Add the scene to Build Settings or change the Target Scene Name.",
                this);
            return false;
        }

        loadCoroutine = StartCoroutine(LoadSceneRoutine(trimmedSceneName));
        return true;
    }

    private IEnumerator LoadSceneRoutine(string sceneName)
    {
        // Screen and BGM fade out together; the scene only loads once the screen is
        // fully black and the BGM has fully faded to silence and stopped.
        yield return ExitFade();

        AsyncOperation loadOperation = SceneManager.LoadSceneAsync(sceneName);
        if (loadOperation == null)
        {
            Debug.LogWarning($"{nameof(SceneTransitionService)} failed to start loading scene '{sceneName}'.", this);
            loadCoroutine = null;
            yield break;
        }

        while (loadOperation.isDone == false)
        {
            yield return null;
        }

        loadCoroutine = null;
    }

    private IEnumerator FadeInRoutine()
    {
        if (sceneFadeOverlay == null)
        {
            WarnMissingFadeOverlay();
            yield break;
        }

        sceneFadeOverlay.gameObject.SetActive(true);
        sceneFadeOverlay.transform.SetAsLastSibling();
        sceneFadeOverlay.blocksRaycasts = true;
        sceneFadeOverlay.interactable = false;

        float duration = Mathf.Max(0f, screenFadeInDuration);
        float startAlpha = sceneFadeOverlay.alpha;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            sceneFadeOverlay.alpha = Mathf.Lerp(startAlpha, 0f, t);
            yield return null;
        }

        sceneFadeOverlay.alpha = 0f;
        sceneFadeOverlay.blocksRaycasts = false;
        sceneFadeOverlay.interactable = false;
        enterCoroutine = null;
    }

    private IEnumerator ExitFade()
    {
        // A click could land mid enter-fade; stop it and take over from the current alpha.
        if (enterCoroutine != null)
        {
            StopCoroutine(enterCoroutine);
            enterCoroutine = null;
        }

        // Start the BGM fade-out at the same moment as the screen fade-out.
        float bgmDuration = Mathf.Max(0f, bgmFadeOutDuration);
        if (audioService != null)
        {
            audioService.StopBGM(bgmDuration);
        }

        if (sceneFadeOverlay == null)
        {
            WarnMissingFadeOverlay();
            yield return WaitForBgmSilence(bgmDuration);
            yield break;
        }

        sceneFadeOverlay.gameObject.SetActive(true);
        sceneFadeOverlay.transform.SetAsLastSibling();
        sceneFadeOverlay.interactable = true;
        sceneFadeOverlay.blocksRaycasts = true;

        float screenDuration = Mathf.Max(0f, screenFadeOutDuration);
        float startAlpha = sceneFadeOverlay.alpha;
        float elapsed = 0f;
        while (elapsed < screenDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = screenDuration <= 0f ? 1f : Mathf.Clamp01(elapsed / screenDuration);
            sceneFadeOverlay.alpha = Mathf.Lerp(startAlpha, 1f, t);
            yield return null;
        }

        sceneFadeOverlay.alpha = 1f;

        // Hold the load until the BGM has finished fading to silence and stopped.
        yield return WaitForBgmSilence(bgmDuration);
    }

    private IEnumerator WaitForBgmSilence(float bgmDuration)
    {
        if (audioService == null)
        {
            yield break;
        }

        float timeout = Time.unscaledTime + bgmDuration + 0.5f;
        while (audioService.IsBgmPlaying && Time.unscaledTime < timeout)
        {
            yield return null;
        }
    }

    private void WarnMissingFadeOverlay()
    {
        if (warnedMissingFadeOverlay)
        {
            return;
        }

        Debug.LogWarning($"{nameof(SceneTransitionService)} on {name} has no Scene Fade Overlay reference.", this);
        warnedMissingFadeOverlay = true;
    }

    private void OnDisable()
    {
        if (loadCoroutine != null)
        {
            StopCoroutine(loadCoroutine);
            loadCoroutine = null;
        }

        if (enterCoroutine != null)
        {
            StopCoroutine(enterCoroutine);
            enterCoroutine = null;
        }
    }

    private void OnValidate()
    {
        screenFadeOutDuration = Mathf.Max(0f, screenFadeOutDuration);
        bgmFadeOutDuration = Mathf.Max(0f, bgmFadeOutDuration);
        screenFadeInDuration = Mathf.Max(0f, screenFadeInDuration);
    }
}
