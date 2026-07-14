#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using _02_Scripts._03_Manager;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using Object = UnityEngine.Object;

[InitializeOnLoad]
public static class StageSequentialSelectionPlayModeVerifier
{
    private const string PendingKey = "StageSequentialSelectionVerifier.Pending";
    private const string ResultKey = "StageSequentialSelectionVerifier.Result";
    private const string ScenePath = "Assets/01_Scenes/StageSelectScene.unity";

    static StageSequentialSelectionPlayModeVerifier()
    {
        EditorApplication.playModeStateChanged -= HandlePlayModeStateChanged;
        EditorApplication.playModeStateChanged += HandlePlayModeStateChanged;
        if (SessionState.GetBool(PendingKey, false) && EditorApplication.isPlaying)
        {
            EditorApplication.delayCall += BeginVerification;
        }
    }

    public static void RunBatch()
    {
        SessionState.SetBool(PendingKey, true);
        SessionState.SetInt(ResultKey, -1);
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        EditorApplication.EnterPlaymode();
    }

    private static void HandlePlayModeStateChanged(PlayModeStateChange state)
    {
        if (SessionState.GetBool(PendingKey, false) == false) return;
        if (state == PlayModeStateChange.EnteredPlayMode)
        {
            EditorApplication.delayCall += BeginVerification;
        }
        else if (state == PlayModeStateChange.EnteredEditMode)
        {
            int result = SessionState.GetInt(ResultKey, 1);
            SessionState.SetBool(PendingKey, false);
            EditorApplication.delayCall += () => EditorApplication.Exit(result);
        }
    }

    private static void BeginVerification()
    {
        if (EditorApplication.isPlaying == false || Object.FindFirstObjectByType<StageSequentialSelectionVerificationRunner>() != null)
        {
            return;
        }

        GameObject runnerObject = new GameObject("Stage Sequential Selection Verification Runner");
        Object.DontDestroyOnLoad(runnerObject);
        runnerObject.AddComponent<StageSequentialSelectionVerificationRunner>().Begin(Complete);
    }

    private static void Complete(int result)
    {
        SessionState.SetInt(ResultKey, result);
        EditorApplication.ExitPlaymode();
    }
}

public sealed class StageSequentialSelectionVerificationRunner : MonoBehaviour
{
    private Action<int> complete;
    private int runtimeErrors;
    private string verificationDirectory;
    private string verificationSavePath;
    private IStageProgressStore verificationStore;

    public void Begin(Action<int> completion)
    {
        complete = completion;
        SetupVerificationProgress();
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
            Debug.LogError($"Runtime emitted {runtimeErrors} error/exception/assert log(s).");
            Finish(1);
            yield break;
        }
        Debug.Log("STAGE_SEQUENTIAL_SELECTION_PLAYMODE_VERIFICATION_PASSED");
        Finish(0);
    }

    private IEnumerator RunChecks()
    {
        yield return null;
        ValidateNoMissingScripts(SceneManager.GetActiveScene());
        StageSelectionData data = ResolveStageSelectData();
        ValidateData(data);
        ValidateStageSelectStructure();
        StageSelectController controller = FindOneInActiveScene<StageSelectController>();
        InvokePrivate(controller, "RefreshView");

        StageUnlockService initialUnlocks = new StageUnlockService(verificationStore);
        Require(initialUnlocks.IsUnlocked(data.GetById("stage-1")), "Stage 1 was not initially unlocked.");
        Require(initialUnlocks.IsUnlocked(data.GetById("stage-2")) == false, "Stage 2 was initially unlocked.");
        Require(initialUnlocks.IsUnlocked(data.GetById("stage-3")) == false, "Stage 3 was initially unlocked.");

        ValidateInitialHoverAndCursor();
        StageSelectView view = FindOneInActiveScene<StageSelectView>();
        InvokePrivate(controller, "HandleStageRequested", "stage-1");
        yield return new WaitForSecondsRealtime(0.15f);
        Require(SceneManager.GetActiveScene().name == "StageSelectScene" && view.IsConfirmationOpen,
            "Unlocked Stage 1 did not wait in StageSelectScene for confirmation.");
        InvokePrivate(view, "InvokeCancelConfirmation");
        Require(view.IsConfirmationOpen == false, "No did not close only the stage-entry confirmation.");

        InvokePrivate(controller, "HandleStageRequested", "stage-1");
        InvokePrivate(view, "HandleCancel", default(UnityEngine.InputSystem.InputAction.CallbackContext));
        Require(view.IsConfirmationOpen == false && SceneManager.GetActiveScene().name == "StageSelectScene",
            "Escape did not cancel only the stage-entry confirmation.");

        InvokePrivate(controller, "HandleStageRequested", "stage-1");
        InvokePrivate(view, "InvokeConfirm");
        float firstStageLoadDeadline = Time.realtimeSinceStartup + 6f;
        while (SceneManager.GetActiveScene().name != "FirstStage" && Time.realtimeSinceStartup < firstStageLoadDeadline)
        {
            yield return null;
        }
        Require(SceneManager.GetActiveScene().name == "FirstStage", "Yes did not load the selected Stage 1 scene.");
        VerifyArrivedBlack("FirstStage");
        ValidateNoMissingScripts(SceneManager.GetActiveScene());
        WaveManager waveManager = FindOneInActiveScene<WaveManager>();
        StageCompletionRecorder stage1Recorder = FindRecorder("stage-1");
        Require(GetPrivate<WaveManager>(stage1Recorder, "waveManager") == waveManager,
            "Stage 1 completion recorder is not wired to WaveManager.");
        string jsonBeforeNonVictoryChanges = File.ReadAllText(verificationSavePath);
        PlayerGold playerGold = FindOneInActiveScene<PlayerGold>();
        playerGold.CurrentGold += 17;
        InvokePrivate(stage1Recorder, "HandleWaveStateChanged", WaveState.WaveRunning);
        InvokePrivate(stage1Recorder, "HandleWaveStateChanged", WaveState.Defeat);
        yield return null;
        Require(verificationStore.CompletedStageCount == 0 &&
                File.ReadAllText(verificationSavePath) == jsonBeforeNonVictoryChanges,
            "Gold or a non-Victory wave state changed the slot file.");
        InvokePrivate(waveManager, "SetState", WaveState.Victory);
        yield return null;
        Require(verificationStore.IsCompleted("stage-1") && verificationStore.CompletedStageCount == 1,
            "WaveState.Victory did not persist Stage 1 completion.");
        InvokePrivate(stage1Recorder, "RecordCompletion");
        Require(verificationStore.CompletedStageCount == 1,
            "Re-recording Stage 1 created duplicate progress.");
        StageVictoryResultPresenter stage1Result = ValidateVictoryResult(waveManager);
        ValidateEscapeCannotCloseResult(stage1Result);

        yield return VerifyCoordinatedExitFromVictory(
            "FirstStage", GetPrivate<Button>(stage1Result, "stageSelectButton"), "StageSelectScene");
        data = ResolveStageSelectData();
        IStageProgressStore reloadedStore = new JsonSlotStageProgressStore(verificationSavePath, false);
        StageUnlockService persistedUnlocks = new StageUnlockService(reloadedStore);
        Require(persistedUnlocks.IsUnlocked(data.GetById("stage-1")), "Stage 1 was not retained as the initial unlocked stage.");
        Require(persistedUnlocks.IsUnlocked(data.GetById("stage-2")), "Stage 2 did not unlock after Stage 1 victory.");
        Require(persistedUnlocks.IsUnlocked(data.GetById("stage-3")) == false, "Stage 3 unlocked before Stage 2 completion.");

        ValidateConnectedStageHoverAndCursor();
        controller = FindOneInActiveScene<StageSelectController>();
        view = FindOneInActiveScene<StageSelectView>();
        InvokePrivate(controller, "HandleStageRequested", "stage-2");
        yield return new WaitForSecondsRealtime(0.15f);
        Require(SceneManager.GetActiveScene().name == "StageSelectScene" && view.IsConfirmationOpen,
            "Unlocked Stage 2 did not wait in StageSelectScene for confirmation.");
        InvokePrivate(view, "InvokeConfirm");
        float secondStageLoadDeadline = Time.realtimeSinceStartup + 6f;
        while (SceneManager.GetActiveScene().name != "SecondStage" && Time.realtimeSinceStartup < secondStageLoadDeadline)
        {
            yield return null;
        }
        Require(SceneManager.GetActiveScene().name == "SecondStage", "Yes did not load the selected Stage 2 scene.");
        VerifyArrivedBlack("SecondStage");
        ValidateNoMissingScripts(SceneManager.GetActiveScene());
        WaveManager secondWaveManager = FindOneInActiveScene<WaveManager>();
        StageCompletionRecorder stage2Recorder = FindRecorder("stage-2");
        Require(GetPrivate<WaveManager>(stage2Recorder, "waveManager") == secondWaveManager,
            "Stage 2 completion recorder is not wired to WaveManager.");
        InvokePrivate(secondWaveManager, "SetState", WaveState.Victory);
        yield return null;
        Require(verificationStore.IsCompleted("stage-2") && verificationStore.CompletedStageCount == 2,
            "WaveState.Victory did not persist Stage 2 completion.");
        StageVictoryResultPresenter stage2Result = ValidateVictoryResult(secondWaveManager);

        Require(new JsonSlotStageProgressStore(verificationSavePath, false).IsCompleted("stage-1"),
            "Saved progress was not readable from a fresh JSON store instance.");
        yield return VerifyCoordinatedExitFromVictory(
            "SecondStage", GetPrivate<Button>(stage2Result, "stageSelectButton"), "StageSelectScene");

        data = ResolveStageSelectData();
        persistedUnlocks = new StageUnlockService(new JsonSlotStageProgressStore(verificationSavePath, false));
        Require(persistedUnlocks.IsUnlocked(data.GetById("stage-3")), "Stage 3 did not unlock after Stage 2 victory.");
        controller = FindOneInActiveScene<StageSelectController>();
        view = FindOneInActiveScene<StageSelectView>();
        InvokePrivate(controller, "HandleStageRequested", "stage-3");
        yield return new WaitForSecondsRealtime(0.15f);
        Require(view.IsConfirmationOpen, "Unlocked Stage 3 did not open its entry confirmation.");
        InvokePrivate(view, "InvokeConfirm");
        float thirdStageLoadDeadline = Time.realtimeSinceStartup + 6f;
        while (SceneManager.GetActiveScene().name != "ThirdStage" && Time.realtimeSinceStartup < thirdStageLoadDeadline)
        {
            yield return null;
        }

        Require(SceneManager.GetActiveScene().name == "ThirdStage", "Yes did not load the selected Stage 3 scene.");
        ValidateNoMissingScripts(SceneManager.GetActiveScene());
        WaveManager thirdWaveManager = FindOneInActiveScene<WaveManager>();
        StageCompletionRecorder stage3Recorder = FindRecorder("stage-3");
        Require(GetPrivate<WaveManager>(stage3Recorder, "waveManager") == thirdWaveManager,
            "Stage 3 completion recorder is not wired to WaveManager.");
        InvokePrivate(thirdWaveManager, "SetState", WaveState.Victory);
        yield return null;
        Require(verificationStore.CompletedStageCount == 3 &&
                StageProgressIds.GetProgressText(verificationStore.CompletedStageCount) == "100%",
            "Stage 3 victory did not produce 100% progress.");
    }

    private static void ValidateData(StageSelectionData data)
    {
        Require(data != null && data.Count == 3, "Stage Selection Data does not contain three stages.");
        ValidateEntry(data, 0, "stage-1", string.Empty, "FirstStage", "스테이지 1");
        ValidateEntry(data, 1, "stage-2", "stage-1", "SecondStage", "스테이지 2");
        ValidateEntry(data, 2, "stage-3", "stage-2", "ThirdStage", "스테이지 3");
    }

    private static void ValidateEntry(StageSelectionData data, int index, string id, string prerequisite, string scene, string label)
    {
        StageSelectionEntry entry = data.Get(index);
        Require(entry != null && entry.StageId == id && entry.PrerequisiteStageId == prerequisite &&
                entry.SceneName == scene && entry.DisplayName == label,
            $"Stage data entry {index} is not configured as expected.");
    }

    private static void ValidateStageSelectStructure()
    {
        Scene scene = SceneManager.GetActiveScene();
        Require(scene.name == "StageSelectScene", "StageSelectScene is not active.");
        Require(FindOneInActiveScene<Tilemap>().transform.parent.name == "Grid", "Grid/Tilemap was replaced or disconnected.");
        Camera camera = FindOneInActiveScene<Camera>();
        Require(camera.GetComponent<GameCursorController>() != null &&
                camera.GetComponent<CameraPanController>() != null &&
                camera.GetComponent<OrthographicZoomController>() != null,
            "MainCamera cursor, movement, or zoom component is missing.");

        StageLandTarget[] targets = FindAllInActiveScene<StageLandTarget>()
            .Where(value => value.gameObject.activeInHierarchy)
            .OrderBy(value => value.StageId)
            .ToArray();
        string[] expectedIds = { "stage-1", "stage-2", "stage-3" };
        Require(targets.Length == 3 && targets.Select(value => value.StageId).SequenceEqual(expectedIds),
            "The three active land Stage IDs are missing or duplicated.");
        Require(targets.All(value => value.HitArea is PolygonCollider2D && value.HitArea.gameObject == value.gameObject),
            "Each land must have its own directly wired PolygonCollider2D.");
        for (int i = 0; i < targets.Length; i++)
        {
            for (int j = i + 1; j < targets.Length; j++)
            {
                Require(targets[i].HitArea.Distance(targets[j].HitArea).isOverlapped == false,
                    $"Land colliders overlap: {targets[i].StageId}, {targets[j].StageId}.");
            }
        }

        StageLandInputReader input = FindOneInActiveScene<StageLandInputReader>();
        Require(GetPrivate<UnityEngine.InputSystem.InputActionReference>(input, "pointerPositionAction").action.name == "Point" &&
                GetPrivate<UnityEngine.InputSystem.InputActionReference>(input, "clickAction").action.name == "Click",
            "Stage land input is not wired to UI/Point and UI/Click.");

        GameObject firstCard = FindNamed(scene, "FirstStageButton");
        GameObject secondCard = FindNamed(scene, "SecondStageButton");
        Require(firstCard != null && secondCard != null && firstCard.activeSelf == false && secondCard.activeSelf == false,
            "Legacy stage cards were not disabled.");
        Require(FindNamed(scene, "BackButton")?.activeInHierarchy == true, "BackButton is not active.");
        Require(FindNamed(scene, "SceneFadeOverlay")?.activeInHierarchy == true, "SceneFadeOverlay is not active.");
        GameObject confirmation = FindNamed(scene, "StageEntryConfirmation");
        Require(confirmation != null && confirmation.activeSelf == false,
            "StageEntryConfirmation is missing or initially visible.");
    }

    private static void ValidateInitialHoverAndCursor()
    {
        StageSelectView view = FindOneInActiveScene<StageSelectView>();
        Dictionary<string, StageLandTarget> targets = FindAllInActiveScene<StageLandTarget>()
            .Where(value => value.gameObject.activeInHierarchy)
            .ToDictionary(value => value.StageId);
        TMP_Text tooltip = GetPrivate<TMP_Text>(view, "tooltipText");
        GameCursorController cursor = FindOneInActiveScene<GameCursorController>();

        InvokePrivate(view, "HandleHoverChanged", targets["stage-1"], new Vector2(500f, 500f));
        Require(tooltip.text == "스테이지 1" && GetPrivate<GameCursorType>(cursor, "appliedCursorType") == GameCursorType.Interaction,
            "Stage 1 hover label or interaction cursor is incorrect.");

        foreach (string id in new[] { "stage-2", "stage-3" })
        {
            InvokePrivate(view, "HandleHoverChanged", targets[id], new Vector2(500f, 500f));
            Require(tooltip.text.Contains("이전 스테이지를 먼저 클리어하세요") &&
                    GetPrivate<GameCursorType>(cursor, "appliedCursorType") == GameCursorType.InteractionBlocked,
                $"Locked hover state is incorrect for {id}.");
        }

        InvokePrivate(view, "HandleHoverChanged", null, Vector2.zero);
        Require(GetCursorRequestCount(cursor) == 0, "Pointer exit did not release the cursor request.");
        InvokePrivate(view, "OnApplicationFocus", false);
        Require(GetCursorRequestCount(cursor) == 0, "Focus loss did not release the cursor request.");
    }

    private static void ValidateConnectedStageHoverAndCursor()
    {
        StageSelectView view = FindOneInActiveScene<StageSelectView>();
        StageLandTarget stage1 = FindAllInActiveScene<StageLandTarget>().Single(value => value.StageId == "stage-1");
        StageLandTarget stage2 = FindAllInActiveScene<StageLandTarget>().Single(value => value.StageId == "stage-2");
        TMP_Text tooltip = GetPrivate<TMP_Text>(view, "tooltipText");
        GameCursorController cursor = FindOneInActiveScene<GameCursorController>();
        InvokePrivate(view, "HandleHoverChanged", stage1, new Vector2(500f, 500f));
        Require(tooltip.text == "스테이지 1 (클리어됨)" &&
                GetPrivate<GameCursorType>(cursor, "appliedCursorType") == GameCursorType.Interaction,
            "Completed Stage 1 tooltip or re-entry cursor is incorrect.");
        InvokePrivate(view, "HandleHoverChanged", stage2, new Vector2(500f, 500f));
        Require(tooltip.text == "스테이지 2" &&
                GetPrivate<GameCursorType>(cursor, "appliedCursorType") == GameCursorType.Interaction,
            "Unlocked Stage 2 did not show the connected interaction state.");
        view.enabled = false;
        Require(GetCursorRequestCount(cursor) == 0, "Disabling StageSelectView did not release the cursor request.");
        view.enabled = true;
    }

    private static IEnumerator WaitForScene(string sceneName)
    {
        float deadline = Time.realtimeSinceStartup + 6f;
        while (SceneManager.GetActiveScene().name != sceneName && Time.realtimeSinceStartup < deadline)
        {
            yield return null;
        }

        Require(SceneManager.GetActiveScene().name == sceneName,
            $"Result button did not load {sceneName}.");
        yield return null;
    }

    // Clicks a Victory-result move button (Time.timeScale is 0 here) and confirms the screen
    // and BGM fade out together before the scene loads, then that the arrival scene starts black.
    private static IEnumerator VerifyCoordinatedExitFromVictory(string fromScene, Button moveButton, string toScene)
    {
        Require(moveButton != null, $"{fromScene} victory move button is missing.");
        Require(SceneManager.GetActiveScene().name == fromScene, $"Expected {fromScene} active before its victory transition.");

        CanvasGroup overlay = FindOverlay();
        Require(overlay != null, $"{fromScene} has no SceneFadeOverlay CanvasGroup.");
        AudioSource bgmSource = FindActiveBgmSource();
        bool hadBgm = bgmSource != null && bgmSource.isPlaying;
        float startBgmVolume = bgmSource != null ? bgmSource.volume : 0f;

        moveButton.onClick.Invoke();
        yield return null;

        // The button must NOT swap scenes instantly; the fade has to run first.
        Require(SceneManager.GetActiveScene().name == fromScene,
            $"{fromScene} loaded {toScene} instantly instead of fading (Time.timeScale={Time.timeScale}).");

        // Sample ~1s into the 2.5s exit fade: screen alpha and BGM volume must be mid-transition.
        yield return new WaitForSecondsRealtime(1f);
        if (SceneManager.GetActiveScene().name == fromScene)
        {
            Require(overlay.alpha > 0.25f,
                $"{fromScene} exit overlay alpha {overlay.alpha:F2} did not darken toward black mid-fade.");
            Require(overlay.blocksRaycasts, $"{fromScene} exit overlay did not block raycasts while fading.");
            if (hadBgm && startBgmVolume > 0.1f)
            {
                Require(bgmSource.volume < startBgmVolume - 0.02f && bgmSource.volume >= 0f,
                    $"{fromScene} BGM volume {bgmSource.volume:F3} did not fall toward 0 while fading (start {startBgmVolume:F3}).");
            }
        }

        float deadline = Time.realtimeSinceStartup + 6f;
        while (SceneManager.GetActiveScene().name != toScene && Time.realtimeSinceStartup < deadline)
        {
            yield return null;
        }
        Require(SceneManager.GetActiveScene().name == toScene, $"{fromScene} victory exit did not reach {toScene}.");
        yield return null;
        VerifyArrivedBlack(toScene);
    }

    // On the first frames of a freshly loaded scene the overlay must be opaque (black), block
    // input, and any BGM must be ramping up from near silence.
    private static void VerifyArrivedBlack(string sceneName)
    {
        Require(SceneManager.GetActiveScene().name == sceneName, $"Expected {sceneName} active for its arrival check.");
        CanvasGroup overlay = FindOverlay();
        Require(overlay != null && overlay.alpha > 0.5f,
            $"{sceneName} first frame was not covered by the black overlay (alpha {(overlay == null ? -1f : overlay.alpha):F2}).");
        Require(overlay.blocksRaycasts, $"{sceneName} arrival overlay did not block input during the enter fade.");
        AudioSource bgmSource = FindActiveBgmSource();
        if (bgmSource != null && bgmSource.isPlaying)
        {
            Require(bgmSource.volume < 0.3f, $"{sceneName} BGM did not start near volume 0 (was {bgmSource.volume:F3}).");
        }
    }

    // Waits for the enter fade to finish: overlay clear, raycasts released, BGM at its target.
    private static IEnumerator VerifyEnterFadeCompleted(string sceneName)
    {
        CanvasGroup overlay = FindOverlay();
        Require(overlay != null, $"{sceneName} has no SceneFadeOverlay for the enter-fade completion check.");
        float deadline = Time.realtimeSinceStartup + 4f;
        while (overlay.alpha > 0.05f && Time.realtimeSinceStartup < deadline)
        {
            yield return null;
        }

        Require(overlay.alpha <= 0.05f, $"{sceneName} enter fade did not clear the overlay (alpha {overlay.alpha:F2}).");
        Require(overlay.blocksRaycasts == false, $"{sceneName} enter fade did not release raycast blocking.");
        AudioSource bgmSource = FindActiveBgmSource();
        if (bgmSource != null && bgmSource.isPlaying)
        {
            Require(bgmSource.volume > 0.3f,
                $"{sceneName} BGM did not ramp up to its target after the enter fade (was {bgmSource.volume:F3}).");
        }

        yield return null;
    }

    private static CanvasGroup FindOverlay()
    {
        GameObject overlayObject = FindNamed(SceneManager.GetActiveScene(), "SceneFadeOverlay");
        return overlayObject != null ? overlayObject.GetComponent<CanvasGroup>() : null;
    }

    private static AudioSource FindActiveBgmSource()
    {
        Scene active = SceneManager.GetActiveScene();
        BgmAudioPlayer player = Object.FindObjectsByType<BgmAudioPlayer>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .FirstOrDefault(value => value.gameObject.scene == active);
        return player != null ? player.GetComponent<AudioSource>() : null;
    }

    private static StageVictoryResultPresenter ValidateVictoryResult(WaveManager expectedWaveManager)
    {
        StageVictoryResultPresenter presenter = FindOneInActiveScene<StageVictoryResultPresenter>();
        GameTimeController timeController = FindOneInActiveScene<GameTimeController>();
        SceneTransitionService transitionService = FindOneInActiveScene<SceneTransitionService>();
        Require(GetPrivate<WaveManager>(presenter, "waveManager") == expectedWaveManager &&
                GetPrivate<GameTimeController>(presenter, "gameTimeController") == timeController &&
                GetPrivate<SceneTransitionService>(presenter, "sceneTransitionService") == transitionService,
            "Victory result presenter is missing a serialized stage service reference.");
        Require(presenter.IsOpen && presenter.OpenCount == 1 && timeController.IsPaused,
            "Victory result did not open and pause exactly once.");

        TMP_Text title = FindNamed(SceneManager.GetActiveScene(), "StageVictoryResult")
            .GetComponentsInChildren<TMP_Text>(true)
            .Single(text => text.name == "Title");
        Require(title.text == "스테이지 클리어" && title.font != null &&
                title.font.name == "MyKoreanFont",
            "Victory result title text or Korean font is incorrect.");
        CanvasGroup root = GetPrivate<CanvasGroup>(presenter, "root");
        Require(root.alpha > 0.99f && root.interactable && root.blocksRaycasts,
            "Victory result does not block gameplay input.");

        Transform fade = FindNamed(SceneManager.GetActiveScene(), "SceneFadeOverlay").transform;
        Require(fade.GetSiblingIndex() == fade.parent.childCount - 1,
            "SceneFadeOverlay is not the last HUD Canvas sibling.");
        return presenter;
    }

    private static void ValidateEscapeCannotCloseResult(StageVictoryResultPresenter presenter)
    {
        StageEscapeCoordinator coordinator = FindOneInActiveScene<StageEscapeCoordinator>();
        StagePauseMenuController pauseMenu = GetPrivate<StagePauseMenuController>(coordinator, "pauseMenu");
        InvokePrivate(coordinator, "HandleCancel", default(UnityEngine.InputSystem.InputAction.CallbackContext));
        Require(presenter.IsOpen && pauseMenu != null && pauseMenu.IsOpen == false,
            "Escape closed the Victory result or opened the pause menu behind it.");
    }

    private static StageSelectionData ResolveStageSelectData()
    {
        StageSelectController controller = FindOneInActiveScene<StageSelectController>();
        return GetPrivate<StageSelectionData>(controller, "stageSelectionData");
    }

    private static StageCompletionRecorder FindRecorder(string stageId)
    {
        StageCompletionRecorder[] recorders = FindAllInActiveScene<StageCompletionRecorder>();
        StageCompletionRecorder recorder = recorders.SingleOrDefault(value => value.StageId == stageId);
        Require(recorder != null, $"Missing StageCompletionRecorder for {stageId}.");
        return recorder;
    }

    private static int GetCursorRequestCount(GameCursorController controller)
    {
        object requests = GetField(controller.GetType(), "requests").GetValue(controller);
        return ((System.Collections.ICollection)requests).Count;
    }

    private static void ValidateNoMissingScripts(Scene scene)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Transform transform in root.GetComponentsInChildren<Transform>(true))
            {
                Require(transform.GetComponents<MonoBehaviour>().All(component => component != null),
                    $"Missing Script found on {transform.name} in {scene.name}.");
            }
        }
    }

    private static GameObject FindNamed(Scene scene, string objectName)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            Transform found = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(value => value.name == objectName);
            if (found != null) return found.gameObject;
        }
        return null;
    }

    private static T FindOneInActiveScene<T>() where T : Object
    {
        T[] values = FindAllInActiveScene<T>();
        Require(values.Length == 1, $"Expected one active-scene {typeof(T).Name}, found {values.Length}.");
        return values[0];
    }

    private static T[] FindAllInActiveScene<T>() where T : Object
    {
        Scene active = SceneManager.GetActiveScene();
        return Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Where(value => value is Component component && component.gameObject.scene == active)
            .ToArray();
    }

    private static T GetPrivate<T>(object target, string fieldName)
    {
        return (T)GetField(target.GetType(), fieldName).GetValue(target);
    }

    private static FieldInfo GetField(Type type, string fieldName)
    {
        FieldInfo field = type.GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        if (field == null) throw new MissingFieldException(type.Name, fieldName);
        return field;
    }

    private static void InvokePrivate(object target, string methodName, params object[] arguments)
    {
        MethodInfo method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
        if (method == null) throw new MissingMethodException(target.GetType().Name, methodName);
        method.Invoke(target, arguments);
    }

    private void CaptureLog(string condition, string stackTrace, LogType type)
    {
        if (condition.StartsWith("SendMessage cannot be called during Awake, CheckConsistency, or OnValidate", StringComparison.Ordinal) ||
            condition.StartsWith("Setting the parent of a transform which resides in a Prefab Asset", StringComparison.Ordinal))
        {
            return;
        }

        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) runtimeErrors++;
    }

    private void Finish(int result)
    {
        Application.logMessageReceived -= CaptureLog;
        CleanupVerificationProgress();
        complete?.Invoke(result);
    }

    private void SetupVerificationProgress()
    {
        verificationDirectory = Path.Combine(Application.temporaryCachePath, "stage-slot-verification");
        if (Directory.Exists(verificationDirectory))
        {
            Directory.Delete(verificationDirectory, true);
        }

        Directory.CreateDirectory(verificationDirectory);
        StageProgressSlotRepository repository = new StageProgressSlotRepository(verificationDirectory);
        Require(repository.TryOpenOrCreate(1, out verificationStore), "Could not create the verification save slot.");
        verificationSavePath = repository.GetSlotPath(1);
        StageProgressSession.ActivateSlot(1, verificationStore);
    }

    private void CleanupVerificationProgress()
    {
        StageProgressSession.ClearActiveSlot();
        if (string.IsNullOrWhiteSpace(verificationDirectory) == false && Directory.Exists(verificationDirectory))
        {
            Directory.Delete(verificationDirectory, true);
        }
    }

    private static void Require(bool condition, string message)
    {
        if (condition == false) throw new InvalidOperationException(message);
    }
}
#endif
