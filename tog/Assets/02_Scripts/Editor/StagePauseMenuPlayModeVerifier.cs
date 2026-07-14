#if UNITY_EDITOR
using System;
using System.Collections;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

[InitializeOnLoad]
public static class StagePauseMenuPlayModeVerifier
{
    private const string PendingKey = "StagePauseMenuPlayModeVerifier.Pending";
    private const string ResultKey = "StagePauseMenuPlayModeVerifier.Result";
    private const string FirstStagePath = "Assets/01_Scenes/FirstStage.unity";

    static StagePauseMenuPlayModeVerifier()
    {
        EditorApplication.playModeStateChanged -= HandleState;
        EditorApplication.playModeStateChanged += HandleState;
        if (SessionState.GetBool(PendingKey, false) && EditorApplication.isPlaying)
        {
            EditorApplication.delayCall += Begin;
        }
    }

    public static void RunBatch()
    {
        SessionState.SetBool(PendingKey, true);
        SessionState.SetInt(ResultKey, -1);
        EditorSceneManager.OpenScene(FirstStagePath, OpenSceneMode.Single);
        EditorApplication.EnterPlaymode();
    }

    private static void HandleState(PlayModeStateChange state)
    {
        if (SessionState.GetBool(PendingKey, false) == false) return;
        if (state == PlayModeStateChange.EnteredPlayMode) EditorApplication.delayCall += Begin;
        if (state == PlayModeStateChange.EnteredEditMode)
        {
            int result = SessionState.GetInt(ResultKey, 1);
            SessionState.SetBool(PendingKey, false);
            EditorApplication.delayCall += () => EditorApplication.Exit(result);
        }
    }

    private static void Begin()
    {
        if (Object.FindFirstObjectByType<StagePauseMenuVerificationRunner>() != null) return;
        GameObject runnerObject = new GameObject("Stage Pause Menu Verification Runner");
        Object.DontDestroyOnLoad(runnerObject);
        runnerObject.AddComponent<StagePauseMenuVerificationRunner>().Begin(Complete);
    }

    private static void Complete(int result)
    {
        SessionState.SetInt(ResultKey, result);
        EditorApplication.ExitPlaymode();
    }
}

public sealed class StagePauseMenuVerificationRunner : MonoBehaviour
{
    private static readonly string[] ProgressKeys =
    {
        "StageProgress.Completed.tutorial",
        "StageProgress.Completed.stage-1",
        "StageProgress.Completed.stage-2",
        "StageProgress.Completed.stage-3"
    };

    private Action<int> complete;
    private int runtimeErrors;

    public void Begin(Action<int> completion)
    {
        complete = completion;
        Application.logMessageReceived += CaptureLog;
        StartCoroutine(RunSafely());
    }

    private IEnumerator RunSafely()
    {
        IEnumerator checks = RunChecks();
        while (true)
        {
            object current;
            try
            {
                if (checks.MoveNext() == false) break;
                current = checks.Current;
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                Finish(1);
                yield break;
            }
            yield return current;
        }

        if (runtimeErrors != 0)
        {
            Debug.LogError($"Stage pause verification observed {runtimeErrors} error/exception/assert log(s).");
            Finish(1);
            yield break;
        }

        Debug.Log("STAGE_PAUSE_MENU_PLAYMODE_VERIFICATION_PASSED");
        Finish(0);
    }

    private IEnumerator RunChecks()
    {
        bool[] progressBefore = CaptureProgress();
        yield return VerifyScene("FirstStage", true);
        Require(SceneManager.GetActiveScene().name == "StageSelectScene", "FirstStage exit did not reach StageSelectScene.");
        RequireProgressUnchanged(progressBefore, "FirstStage exit");

        yield return SceneManager.LoadSceneAsync("TutorialStage", LoadSceneMode.Single);
        yield return null;
        yield return VerifyScene("TutorialStage", false);
        Require(SceneManager.GetActiveScene().name == "StageSelectScene", "TutorialStage exit did not reach StageSelectScene.");
        RequireProgressUnchanged(progressBefore, "TutorialStage exit");
    }

    private IEnumerator VerifyScene(string sceneName, bool verifySkillPriority)
    {
        Require(SceneManager.GetActiveScene().name == sceneName, $"Expected {sceneName} to be active.");
        yield return null;

        StagePauseMenuController pauseMenu = Object.FindFirstObjectByType<StagePauseMenuController>(FindObjectsInactive.Include);
        CommonSettingsWindow settings = Object.FindFirstObjectByType<CommonSettingsWindow>(FindObjectsInactive.Include);
        StageEscapeCoordinator coordinator = Object.FindFirstObjectByType<StageEscapeCoordinator>(FindObjectsInactive.Include);
        GameTimeController time = Object.FindFirstObjectByType<GameTimeController>(FindObjectsInactive.Include);
        StageGameplayInputGate gate = Object.FindFirstObjectByType<StageGameplayInputGate>(FindObjectsInactive.Include);
        SceneTransitionService transition = Object.FindFirstObjectByType<SceneTransitionService>(FindObjectsInactive.Include);
        Require(pauseMenu != null && settings != null && coordinator != null && time != null && gate != null && transition != null,
            $"{sceneName} pause/settings/time/input/transition references are incomplete.");
        Require(typeof(StageEscapeCoordinator).GetField("towerSelectionManager", BindingFlags.Instance | BindingFlags.NonPublic) == null,
            "Tower selection still consumes Escape in StageEscapeCoordinator.");

        TutorialSequenceController tutorial = Object.FindFirstObjectByType<TutorialSequenceController>(FindObjectsInactive.Include);
        if (tutorial != null)
        {
            time.ReleasePause(tutorial);
        }

        time.SetUserSpeedIndex(2);
        InvokeCancel(coordinator);
        Require(pauseMenu.IsMainPanelOpen && time.IsPaused && Mathf.Approximately(Time.timeScale, 0f) && gate.BlocksWorldInput,
            $"{sceneName} Escape did not open the pause menu and block gameplay input.");

        pauseMenu.OpenSettings();
        Require(settings.IsOpen && pauseMenu.IsReturningFromSettings && time.IsPaused,
            $"{sceneName} pause Settings did not open the shared settings window.");
        InvokeCancel(coordinator);
        yield return new WaitForSecondsRealtime(0.3f);
        Require(settings.IsOpen == false && pauseMenu.IsMainPanelOpen && time.IsPaused,
            $"{sceneName} Settings Escape did not return to the pause main panel.");

        pauseMenu.OpenExitConfirmation();
        Require(pauseMenu.IsExitConfirmationOpen, $"{sceneName} exit confirmation did not open.");
        InvokeCancel(coordinator);
        Require(pauseMenu.IsMainPanelOpen, $"{sceneName} exit confirmation Escape did not return to the pause main panel.");

        time.RequestPause(this);
        InvokeCancel(coordinator);
        Require(pauseMenu.IsOpen == false && time.IsPaused && Mathf.Approximately(Time.timeScale, 0f),
            $"{sceneName} pause menu released another pause owner.");
        time.ReleasePause(this);
        Require(time.IsPaused == false && Mathf.Approximately(Time.timeScale, 3f),
            $"{sceneName} did not restore the selected 3x speed after all pause owners released.");

        if (verifySkillPriority)
        {
            SkillController skills = Object.FindFirstObjectByType<SkillController>(FindObjectsInactive.Include);
            if (skills != null && skills.GetSkillAt(0) != null)
            {
                skills.SelectSlot(0);
                Require(skills.IsTargeting, "Skill targeting could not be started for Escape priority verification.");
                InvokeCancel(coordinator);
                Require(skills.IsTargeting == false && pauseMenu.IsOpen == false,
                    "Escape opened pause while skill targeting should have consumed it.");
            }
        }

        InvokeCancel(coordinator);
        pauseMenu.OpenExitConfirmation();
        string originalMainMenuName = GetField<string>(pauseMenu, "mainMenuSceneName");
        SetField(pauseMenu, "mainMenuSceneName", "__MissingVerificationScene__");
        pauseMenu.ExitToMainMenu();
        yield return null;
        Require(pauseMenu.IsExitConfirmationOpen && time.IsPaused,
            $"{sceneName} did not retain its exit panel and pause after a rejected scene request.");
        Require(transition.IsLoading == false,
            $"{sceneName} started a transition (and would fade) for an invalid target scene instead of rejecting it.");
        SetField(pauseMenu, "mainMenuSceneName", originalMainMenuName);

        // Pause exit happens while Time.timeScale is 0; the screen and BGM must fade out together
        // (unscaled) before the scene loads, never instantly.
        CanvasGroup exitOverlay = FindOverlayInActiveScene();
        AudioSource exitBgm = FindActiveBgmSource();
        bool exitHadBgm = exitBgm != null && exitBgm.isPlaying;
        float exitStartVolume = exitBgm != null ? exitBgm.volume : 0f;

        pauseMenu.ExitToStageSelect();
        yield return null;
        Require(SceneManager.GetActiveScene().name == sceneName && transition.IsLoading,
            $"{sceneName} pause exit loaded instantly instead of starting a fade.");

        yield return new WaitForSecondsRealtime(1f);
        if (SceneManager.GetActiveScene().name == sceneName && exitOverlay != null)
        {
            Require(exitOverlay.alpha > 0.25f,
                $"{sceneName} pause-exit overlay alpha {exitOverlay.alpha:F2} did not darken toward black mid-fade.");
            Require(exitOverlay.blocksRaycasts, $"{sceneName} pause-exit overlay did not block input while fading.");
            if (exitHadBgm && exitStartVolume > 0.1f)
            {
                Require(exitBgm.volume < exitStartVolume - 0.02f,
                    $"{sceneName} BGM did not fade down during the pause exit (start {exitStartVolume:F3}, now {exitBgm.volume:F3}).");
            }
        }

        float deadline = Time.realtimeSinceStartup + 6f;
        while (SceneManager.GetActiveScene().name != "StageSelectScene" && Time.realtimeSinceStartup < deadline)
        {
            yield return null;
        }
    }

    private static CanvasGroup FindOverlayInActiveScene()
    {
        Scene active = SceneManager.GetActiveScene();
        foreach (CanvasGroup group in Object.FindObjectsByType<CanvasGroup>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (group.name == "SceneFadeOverlay" && group.gameObject.scene == active)
            {
                return group;
            }
        }

        return null;
    }

    private static AudioSource FindActiveBgmSource()
    {
        Scene active = SceneManager.GetActiveScene();
        foreach (BgmAudioPlayer player in Object.FindObjectsByType<BgmAudioPlayer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (player.gameObject.scene == active)
            {
                return player.GetComponent<AudioSource>();
            }
        }

        return null;
    }

    private static void InvokeCancel(StageEscapeCoordinator coordinator)
    {
        MethodInfo method = typeof(StageEscapeCoordinator).GetMethod("HandleCancel", BindingFlags.Instance | BindingFlags.NonPublic);
        if (method == null) throw new MissingMethodException(nameof(StageEscapeCoordinator), "HandleCancel");
        method.Invoke(coordinator, new object[] { default(InputAction.CallbackContext) });
    }

    private static T GetField<T>(object target, string name)
    {
        return (T)target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(target);
    }

    private static void SetField(object target, string name, object value)
    {
        target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
    }

    private static bool[] CaptureProgress()
    {
        bool[] result = new bool[ProgressKeys.Length];
        for (int i = 0; i < ProgressKeys.Length; i++) result[i] = PlayerPrefs.GetInt(ProgressKeys[i], 0) != 0;
        return result;
    }

    private static void RequireProgressUnchanged(bool[] expected, string context)
    {
        bool[] actual = CaptureProgress();
        for (int i = 0; i < expected.Length; i++)
        {
            Require(actual[i] == expected[i], $"{context} changed progress key {ProgressKeys[i]}.");
        }
    }

    private void CaptureLog(string condition, string stackTrace, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) runtimeErrors++;
    }

    private void Finish(int result)
    {
        Application.logMessageReceived -= CaptureLog;
        complete?.Invoke(result);
    }

    private static void Require(bool condition, string message)
    {
        if (condition == false) throw new InvalidOperationException(message);
    }
}
#endif
