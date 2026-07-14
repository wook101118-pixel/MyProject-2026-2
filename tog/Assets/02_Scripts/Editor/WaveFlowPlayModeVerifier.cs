#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using _02_Scripts._01_Datas;
using _02_Scripts._03_Manager;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

[InitializeOnLoad]
public static class WaveFlowPlayModeVerifier
{
    private const string PendingKey = "WaveFlowPlayModeVerifier.Pending";
    private const string ResultKey = "WaveFlowPlayModeVerifier.Result";
    private const string ModeKey = "WaveFlowPlayModeVerifier.Mode";
    private const string ScenePathKey = "WaveFlowPlayModeVerifier.ScenePath";
    private const string FirstStageScenePath = "Assets/01_Scenes/FirstStage.unity";
    private const string SecondStageScenePath = "Assets/01_Scenes/SecondStage.unity";

    static WaveFlowPlayModeVerifier()
    {
        EditorApplication.playModeStateChanged -= HandlePlayModeStateChanged;
        EditorApplication.playModeStateChanged += HandlePlayModeStateChanged;

        if (SessionState.GetBool(PendingKey, false) == false)
        {
            return;
        }

        int result = SessionState.GetInt(ResultKey, -1);
        if (EditorApplication.isPlaying)
        {
            EditorApplication.delayCall += BeginVerification;
        }
        else if (result >= 0)
        {
            EditorApplication.delayCall += () => EditorApplication.Exit(result);
        }
    }

    public static void RunFullBatch()
    {
        RunBatch(WaveVerificationMode.FullFlow, FirstStageScenePath);
    }

    public static void RunSecondStageBatch()
    {
        RunBatch(WaveVerificationMode.FullFlow, SecondStageScenePath);
    }

    public static void RunDefeatBatch()
    {
        RunBatch(WaveVerificationMode.Defeat, FirstStageScenePath);
    }

    private static void RunBatch(WaveVerificationMode mode, string scenePath)
    {
        SessionState.SetBool(PendingKey, true);
        SessionState.SetInt(ResultKey, -1);
        SessionState.SetInt(ModeKey, (int)mode);
        SessionState.SetString(ScenePathKey, scenePath);
        EditorSceneManager.OpenScene(scenePath);
        EditorApplication.EnterPlaymode();
    }

    private static void HandlePlayModeStateChanged(PlayModeStateChange state)
    {
        if (SessionState.GetBool(PendingKey, false) == false)
        {
            return;
        }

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
        if (EditorApplication.isPlaying == false || Object.FindFirstObjectByType<WaveFlowVerificationRunner>() != null)
        {
            return;
        }

        GameObject runnerObject = new GameObject("Wave Flow Verification Runner");
        WaveFlowVerificationRunner runner = runnerObject.AddComponent<WaveFlowVerificationRunner>();
        WaveVerificationMode mode = (WaveVerificationMode)SessionState.GetInt(ModeKey, 0);
        runner.Begin(mode, Complete);
    }

    private static void Complete(int result)
    {
        SessionState.SetInt(ResultKey, result);
        EditorApplication.ExitPlaymode();
    }
}

public enum WaveVerificationMode
{
    FullFlow,
    Defeat
}

public sealed class WaveFlowVerificationRunner : MonoBehaviour
{
    private Action<int> completion;
    private int runtimeErrors;

    private WaveManager waveManager;
    private WaveIntermissionController intermission;
    private WaveSkipButtonPresenter buttonPresenter;
    private WaveAnnouncementView announcement;
    private EnemySpawner enemySpawner;
    private PlayerGold playerGold;
    private PlayerHP playerHp;
    private BossIntroDirector bossIntroDirector;
    private Button waveButton;
    private StageData stageData;
    private GameTimeController gameTimeController;
    private StageVictoryResultPresenter victoryPresenter;
    private StageCompletionRecorder completionRecorder;

    public void Begin(WaveVerificationMode mode, Action<int> onComplete)
    {
        completion = onComplete;
        Application.logMessageReceived += CaptureRuntimeLog;
        IEnumerator verification = mode == WaveVerificationMode.FullFlow ? RunFullFlow() : RunDefeatFlow();
        StartCoroutine(RunSafely(verification, mode));
    }

    private IEnumerator RunFullFlow()
    {
        yield return null;
        ResolveReferences();
        VerifyInitialState();
        SetPrivateField(playerHp, "currentHp", 100000f);

        Time.timeScale = 0f;
        int startingGold = playerGold.CurrentGold;
        waveButton.onClick.Invoke();
        waveButton.onClick.Invoke();
        Require(waveManager.CurrentState == WaveState.WaveRunning && waveManager.CurrentWaveIndex == 0,
            "First click did not start exactly wave 1 once.");
        Require(playerGold.CurrentGold == startingGold, "Manual first-wave start granted gold.");
        Require(intermission.IsCountingDown == false,
            "Wave 1 start incorrectly began the countdown before all scheduled enemies spawned.");
        Require(waveButton.interactable == false, "Skip button was interactable before wave 1 spawn completion.");
        Require(announcement.CurrentText == "1웨이브", "Wave 1 announcement text was not shown.");

        Image startButtonImage = GetPrivateField<Image>(buttonPresenter, "startButtonImage");
        Image skipIcon = GetPrivateField<Image>(buttonPresenter, "skipIcon");
        Require(skipIcon != null && skipIcon.gameObject.activeSelf, "Skip icon did not activate after wave 1 started.");
        Require(startButtonImage != null && startButtonImage.color.a <= 0.001f,
            "Original wave-start appearance remained visible after wave 1 started.");
        Require(skipIcon.rectTransform.localScale.x < 0f && waveButton.transform.localScale.x > 0f,
            "Only the skip icon must be flipped on the X axis.");
        Require(enemySpawner.ActiveSpawnRoutineCount == 1 && enemySpawner.EnemyList.Count > 0,
            "Wave 1 spawn work did not remain active for the overlap check.");

        float pausedRemaining = intermission.RemainingTime;
        yield return new WaitForSecondsRealtime(0.2f);
        Require(Mathf.Abs(intermission.RemainingTime - pausedRemaining) <= 0.01f,
            "Wave timer changed while Time.timeScale was zero.");
        Require(announcement.CurrentAlpha > 0f,
            "Wave announcement fade did not advance while scaled game time was paused.");
        TMP_Text announcementText = GetPrivateField<TMP_Text>(announcement, "announcementText");
        Require(announcementText != null && announcementText.font != null &&
                announcementText.font.HasCharacters("0123456789웨이브"),
            "Wave announcement font is missing required Korean or number glyphs.");
        yield return new WaitForSecondsRealtime(1.8f);
        Require(announcement.CurrentAlpha <= 0.001f, "Wave announcement did not fade back to alpha 0.");

        Time.timeScale = 20f;
        yield return WaitForCurrentWaveSpawnCompleted(15f);
        Require(intermission.IsCountingDown && intermission.RemainingTime > 0f,
            "Last scheduled spawn did not begin the next-wave countdown.");
        Require(waveButton.interactable,
            "Skip button did not become interactable after wave 1 spawn completion.");
        Require(enemySpawner.ActiveSpawnRoutineCount == 0,
            "Wave 1 spawn-complete event fired while a spawn routine was still active.");
        yield return null;
        TMP_Text currentWaveText = GetPrivateField<TMP_Text>(Object.FindFirstObjectByType<TextTMPViewer>(), "textCurrentWave");
        Require(currentWaveText != null && currentWaveText.text == $"Wave : 1/{stageData.WaveCount}",
            "CurrentWaveText current/total HUD changed unexpectedly.");

        Time.timeScale = 0f;
        List<Enemy> firstWaveEnemies = new List<Enemy>(enemySpawner.EnemyList);
        int expectedHighReward = intermission.CalculateReward(intermission.RemainingTime);
        int goldBeforeHighReward = playerGold.CurrentGold;
        waveButton.onClick.Invoke();
        waveButton.onClick.Invoke();
        int highReward = playerGold.CurrentGold - goldBeforeHighReward;
        Require(waveManager.CurrentWaveIndex == 1 && waveManager.CurrentState == WaveState.WaveRunning,
            "Running-wave skip did not start exactly wave 2 once.");
        Require(highReward == expectedHighReward, "Running-wave skip reward was not granted exactly once.");
        Require(enemySpawner.ActiveSpawnRoutineCount <= 1,
            "Wave 2 created duplicate spawn routines after the early start.");
        List<Enemy> enemiesAfterSkip = new List<Enemy>(enemySpawner.EnemyList);
        Require(firstWaveEnemies.TrueForAll(enemy => enemy != null && enemiesAfterSkip.Contains(enemy)),
            "Starting wave 2 removed an existing wave 1 enemy.");
        Require(intermission.IsCountingDown == waveManager.CurrentWaveSpawnCompleted,
            "Wave 2 countdown state did not match its spawn-complete state.");

        Time.timeScale = 20f;
        yield return WaitForCurrentWaveSpawnCompleted(15f);
        Require(intermission.IsCountingDown,
            "Wave 2 spawn completion did not begin its countdown.");
        int goldBeforeAutomaticStart = playerGold.CurrentGold;
        yield return WaitForWaveIndex(2, 15f);
        Require(waveManager.CurrentState == WaveState.WaveRunning,
            "Automatic wave 3 start left the running state.");
        Require(playerGold.CurrentGold == goldBeforeAutomaticStart, "Automatic wave start granted gold.");

        yield return WaitForCurrentWaveSpawnCompleted(15f);
        float lowRewardThreshold = intermission.TotalCooldown * 0.25f;
        yield return WaitForRemainingTimeAtMost(lowRewardThreshold, 15f);
        int expectedLowReward = intermission.CalculateReward(intermission.RemainingTime);
        int goldBeforeLowReward = playerGold.CurrentGold;
        waveButton.onClick.Invoke();
        waveButton.onClick.Invoke();
        int lowReward = playerGold.CurrentGold - goldBeforeLowReward;
        Require(waveManager.CurrentWaveIndex == 3 && waveManager.CurrentState == WaveState.WaveRunning,
            "Second early start did not start exactly wave 4 once.");
        Require(lowReward == expectedLowReward && highReward > lowReward,
            "More remaining cooldown did not produce a larger reward.");

        while (waveManager.HasNextWave)
        {
            yield return WaitForCurrentWaveSpawnCompleted(15f);
            yield return null;
            int previousWaveIndex = waveManager.CurrentWaveIndex;
            bool started = intermission.TryStartEarly();
            Require(started && waveManager.CurrentWaveIndex == previousWaveIndex + 1,
                $"Early-start sequence did not advance exactly one wave. previous={previousWaveIndex}, " +
                $"current={waveManager.CurrentWaveIndex}, spawned={waveManager.CurrentWaveSpawnCompleted}, " +
                $"counting={intermission.IsCountingDown}, canStart={intermission.CanStartEarly}, remaining={intermission.RemainingTime:0.###}, " +
                $"buttonActive={waveButton.gameObject.activeSelf}, buttonInteractable={waveButton.interactable}.");
        }

        Require(waveManager.CurrentWaveIndex == stageData.WaveCount - 1,
            "The final wave was not started.");
        Require(intermission.IsCountingDown == false,
            "Starting the final wave left a next-wave countdown running.");
        Require(waveButton.gameObject.activeSelf == false || waveButton.interactable == false,
            "Starting the final wave did not hide or disable the wave button.");
        Require(enemySpawner.HasActiveWaveWork,
            "All active wave work disappeared before final global-clear verification.");

        yield return VerifyVictoryConfirmation();
        Require(waveManager.CurrentState == WaveState.Victory, "Final wave did not enter Victory.");
        Require(intermission.IsCountingDown == false, "Victory left the intermission timer running.");
        Require(enemySpawner.ActiveSpawnRoutineCount == 0 && enemySpawner.EnemyList.Count == 0,
            "Victory occurred before all spawn routines and active enemies were finished.");
        Require(waveButton.gameObject.activeSelf == false || waveButton.interactable == false,
            "Victory left the wave button visible and interactable.");
        Require(victoryPresenter.IsOpen && victoryPresenter.OpenCount == 1,
            "Victory result panel did not open exactly once.");
        Require(gameTimeController.IsPaused && Mathf.Approximately(Time.timeScale, 0f),
            "Victory result panel did not pause through GameTimeController.");
        Require(GetPrivateValue<bool>(completionRecorder, "recordedThisSession"),
            "Stage completion was not recorded after confirmed Victory.");
        int finalWaveIndex = waveManager.CurrentWaveIndex;
        yield return new WaitForSecondsRealtime(0.75f);
        Require(waveManager.CurrentState == WaveState.Victory && waveManager.CurrentWaveIndex == finalWaveIndex,
            "Victory automatically started another wave.");
        Require(runtimeErrors == 0, $"Runtime emitted {runtimeErrors} error or exception logs.");
    }

    private IEnumerator RunDefeatFlow()
    {
        yield return null;
        ResolveReferences();
        VerifyInitialState();

        waveButton.onClick.Invoke();
        Time.timeScale = 20f;
        yield return WaitForCurrentWaveSpawnCompleted(15f);
        Require(waveManager.CurrentState == WaveState.WaveRunning && intermission.IsCountingDown,
            "Defeat verification could not enter a post-spawn running-wave countdown.");

        SetPrivateField(waveManager, "currentWaveIndex", stageData.WaveCount - 1);
        SetPrivateField(waveManager, "hasAnyWaveStarted", true);
        SetPrivateField(waveManager, "currentWaveSpawnCompleted", true);
        InvokePrivate(waveManager, "HandleWaveCleared");
        int waveIndexBeforeDefeat = waveManager.CurrentWaveIndex;
        Require(waveManager.IsVictoryConfirmationPending,
            "Defeat verification could not start the Victory confirmation timer.");
        enemySpawner.ApplyBaseAttackDamage(null, int.MaxValue);
        Require(waveManager.CurrentState == WaveState.Defeat, "Base defeat did not set WaveState.Defeat.");
        Require(waveManager.IsVictoryConfirmationPending == false,
            "Defeat did not cancel the Victory confirmation timer immediately.");
        Require(intermission.IsCountingDown == false, "Defeat left the intermission timer running.");
        Require(waveButton.gameObject.activeSelf == false || waveButton.interactable == false,
            "Defeat left the wave button visible and interactable.");

        Time.timeScale = 20f;
        yield return new WaitForSecondsRealtime(2.25f);
        Require(waveManager.CurrentState == WaveState.Defeat && waveManager.CurrentWaveIndex == waveIndexBeforeDefeat,
            "Defeat automatically started another wave.");
        Require(victoryPresenter.IsOpen == false && victoryPresenter.OpenCount == 0,
            "Victory result panel opened after Defeat.");
        Require(runtimeErrors == 0, $"Defeat flow emitted {runtimeErrors} error or exception logs.");
    }

    private void ResolveReferences()
    {
        waveManager = Object.FindFirstObjectByType<WaveManager>(FindObjectsInactive.Include);
        intermission = Object.FindFirstObjectByType<WaveIntermissionController>(FindObjectsInactive.Include);
        buttonPresenter = Object.FindFirstObjectByType<WaveSkipButtonPresenter>(FindObjectsInactive.Include);
        announcement = Object.FindFirstObjectByType<WaveAnnouncementView>(FindObjectsInactive.Include);
        enemySpawner = Object.FindFirstObjectByType<EnemySpawner>(FindObjectsInactive.Include);
        playerGold = Object.FindFirstObjectByType<PlayerGold>(FindObjectsInactive.Include);
        playerHp = Object.FindFirstObjectByType<PlayerHP>(FindObjectsInactive.Include);
        bossIntroDirector = Object.FindFirstObjectByType<BossIntroDirector>(FindObjectsInactive.Include);
        waveButton = buttonPresenter != null ? buttonPresenter.GetComponent<Button>() : null;
        stageData = waveManager != null ? GetPrivateField<StageData>(waveManager, "stageData") : null;
        gameTimeController = Object.FindFirstObjectByType<GameTimeController>(FindObjectsInactive.Include);
        victoryPresenter = Object.FindFirstObjectByType<StageVictoryResultPresenter>(FindObjectsInactive.Include);
        completionRecorder = Object.FindFirstObjectByType<StageCompletionRecorder>(FindObjectsInactive.Include);

        Require(waveManager != null && intermission != null && buttonPresenter != null && announcement != null &&
                enemySpawner != null && playerGold != null && playerHp != null &&
                waveButton != null && stageData != null && gameTimeController != null &&
                victoryPresenter != null && completionRecorder != null,
            $"{gameObject.scene.name} wave runtime references are incomplete.");
    }

    private void VerifyInitialState()
    {
        Require(waveManager.CurrentState == WaveState.Preparation && waveManager.CurrentWaveIndex == -1,
            "A wave started automatically when FirstStage entered Play Mode.");
        Require(intermission.IsCountingDown == false, "Initial preparation incorrectly started the countdown.");
        Require(waveButton.gameObject.activeSelf && waveButton.interactable,
            "Initial wave-start button was not available.");
        Image startButtonImage = GetPrivateField<Image>(buttonPresenter, "startButtonImage");
        Image skipIcon = GetPrivateField<Image>(buttonPresenter, "skipIcon");
        Require(startButtonImage != null && startButtonImage.color.a > 0.99f,
            "Initial wave-start appearance was not visible.");
        Require(skipIcon != null && skipIcon.gameObject.activeSelf == false,
            "Skip icon was visible before wave 1 started.");
        Require(enemySpawner.ActiveSpawnRoutineCount == 0 && enemySpawner.EnemyList.Count == 0,
            "Enemy spawn work existed before the first wave started.");
        Require(victoryPresenter.IsOpen == false && victoryPresenter.OpenCount == 0,
            "Victory result panel was initially open.");
        Require(waveButton.onClick.GetPersistentEventCount() == 0,
            "Wave button still contains a direct persistent StartNextWave call.");
        Require(announcement.CurrentAlpha <= 0.001f, "Wave announcement did not start at alpha 0.");
        Require(intermission.CalculateReward(intermission.TotalCooldown) >
                intermission.CalculateReward(intermission.TotalCooldown * 0.25f),
            "Reward policy does not increase with remaining cooldown.");
    }

    private IEnumerator ClearRunningWave(WaveState expectedState)
    {
        double deadline = Time.realtimeSinceStartupAsDouble + 8d;
        while (waveManager.CurrentState == WaveState.WaveRunning)
        {
            Require(Time.realtimeSinceStartupAsDouble < deadline,
                $"Wave {waveManager.CurrentWaveIndex + 1} did not clear before timeout.");

            if (bossIntroDirector != null && bossIntroDirector.IsPlaying)
            {
                bossIntroDirector.CancelActiveIntro(true);
            }

            if (enemySpawner.EnemyList != null && enemySpawner.EnemyList.Count > 0)
            {
                List<Enemy> snapshot = new List<Enemy>(enemySpawner.EnemyList);
                foreach (Enemy enemy in snapshot)
                {
                    if (enemy != null)
                    {
                        enemySpawner.CompleteEnemyBaseInteraction(enemy);
                    }
                }
            }

            yield return null;
        }

        Require(waveManager.CurrentState == expectedState,
            $"Wave clear entered {waveManager.CurrentState} instead of {expectedState}.");
    }

    private IEnumerator VerifyVictoryConfirmation()
    {
        double clearDeadline = Time.realtimeSinceStartupAsDouble + 8d;
        while (enemySpawner.HasActiveWaveWork)
        {
            Require(Time.realtimeSinceStartupAsDouble < clearDeadline,
                "Final wave work did not reach zero before the Victory confirmation check.");
            if (bossIntroDirector != null && bossIntroDirector.IsPlaying)
            {
                bossIntroDirector.CancelActiveIntro(true);
            }

            if (enemySpawner.EnemyList != null && enemySpawner.EnemyList.Count > 0)
            {
                List<Enemy> snapshot = new List<Enemy>(enemySpawner.EnemyList);
                foreach (Enemy enemy in snapshot)
                {
                    if (enemy != null)
                    {
                        enemySpawner.CompleteEnemyBaseInteraction(enemy);
                    }
                }
            }

            yield return null;
        }

        Require(waveManager.CurrentState != WaveState.Victory && waveManager.IsVictoryConfirmationPending,
            "Victory occurred immediately instead of starting the 2-second confirmation.");
        Require(GetPrivateValue<bool>(completionRecorder, "recordedThisSession") == false &&
                victoryPresenter.IsOpen == false,
            "Completion or result UI occurred before the 2-second confirmation.");

        yield return new WaitForSecondsRealtime(0.9f);
        Require(waveManager.CurrentState != WaveState.Victory,
            "Victory occurred before two real-time seconds elapsed.");

        SetPrivateField(enemySpawner, "activeSpawnRoutineCount", 1);
        yield return new WaitForSecondsRealtime(0.15f);
        SetPrivateField(enemySpawner, "activeSpawnRoutineCount", 0);
        yield return null;
        Require(waveManager.VictoryConfirmationElapsed < 0.2f,
            "Active spawn work did not reset the Victory confirmation timer.");

        yield return new WaitForSecondsRealtime(1.1f);
        Require(waveManager.CurrentState != WaveState.Victory &&
                GetPrivateValue<bool>(completionRecorder, "recordedThisSession") == false &&
                victoryPresenter.IsOpen == false,
            "Victory, completion, or result UI occurred before two seconds after timer reset.");

        double victoryDeadline = Time.realtimeSinceStartupAsDouble + 1.5d;
        while (waveManager.CurrentState != WaveState.Victory)
        {
            Require(Time.realtimeSinceStartupAsDouble < victoryDeadline,
                "Stable final-wave clear did not enter Victory after two real-time seconds.");
            yield return null;
        }

        yield return null;
    }

    private IEnumerator WaitForWaveIndex(int expectedWaveIndex, float timeoutSeconds)
    {
        double deadline = Time.realtimeSinceStartupAsDouble + timeoutSeconds;
        while (waveManager.CurrentWaveIndex < expectedWaveIndex)
        {
            Require(Time.realtimeSinceStartupAsDouble < deadline,
                $"Timed out waiting for wave index {expectedWaveIndex}.");
            Require(waveManager.CurrentState != WaveState.Defeat && waveManager.CurrentState != WaveState.Victory,
                "Wave flow reached a terminal state before the expected automatic start.");
            yield return null;
        }

        Require(waveManager.CurrentWaveIndex == expectedWaveIndex,
            "Automatic start advanced more than one wave.");
    }

    private IEnumerator WaitForCurrentWaveSpawnCompleted(float timeoutSeconds)
    {
        int expectedWaveIndex = waveManager.CurrentWaveIndex;
        double deadline = Time.realtimeSinceStartupAsDouble + timeoutSeconds;
        while (waveManager.CurrentWaveSpawnCompleted == false)
        {
            Require(waveManager.CurrentWaveIndex == expectedWaveIndex,
                "A new wave started before the current wave spawn-complete event.");
            Require(Time.realtimeSinceStartupAsDouble < deadline,
                "Timed out waiting for the current wave spawn-complete event.");
            yield return null;
        }
    }

    private IEnumerator WaitForRemainingTimeAtMost(float target, float timeoutSeconds)
    {
        double deadline = Time.realtimeSinceStartupAsDouble + timeoutSeconds;
        while (intermission.RemainingTime > target)
        {
            Require(waveManager.CurrentState == WaveState.WaveRunning ||
                    waveManager.CurrentState == WaveState.BetweenWaves,
                "Wave left the countdown-capable state before the low-reward checkpoint.");
            Require(intermission.IsCountingDown,
                "Countdown stopped before the low-reward checkpoint.");
            Require(Time.realtimeSinceStartupAsDouble < deadline,
                "Timed out waiting for the low-reward checkpoint.");
            yield return null;
        }
    }

    private IEnumerator RunSafely(IEnumerator verification, WaveVerificationMode mode)
    {
        Stack<IEnumerator> stack = new Stack<IEnumerator>();
        stack.Push(verification);

        while (stack.Count > 0)
        {
            IEnumerator currentRoutine = stack.Peek();
            object yielded;
            bool movedNext;

            try
            {
                movedNext = currentRoutine.MoveNext();
                yielded = movedNext ? currentRoutine.Current : null;
            }
            catch (Exception exception)
            {
                FinishWithFailure(exception);
                yield break;
            }

            if (movedNext == false)
            {
                stack.Pop();
                continue;
            }

            if (yielded is IEnumerator nested)
            {
                stack.Push(nested);
                continue;
            }

            yield return yielded;
        }

        string marker = mode == WaveVerificationMode.FullFlow
            ? "WAVE_FLOW_PLAYMODE_VERIFICATION_PASSED"
            : "WAVE_DEFEAT_PLAYMODE_VERIFICATION_PASSED";
        Debug.Log($"{marker} {gameObject.scene.name}");
        Finish(0);
    }

    private void FinishWithFailure(Exception exception)
    {
        Debug.LogException(exception);
        Finish(1);
    }

    private void Finish(int result)
    {
        Time.timeScale = 1f;
        Application.logMessageReceived -= CaptureRuntimeLog;
        completion?.Invoke(result);
    }

    private void CaptureRuntimeLog(string condition, string stackTrace, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
        {
            runtimeErrors++;
        }
    }

    private static T GetPrivateField<T>(object target, string fieldName) where T : class
    {
        if (target == null)
        {
            return null;
        }

        FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        return field?.GetValue(target) as T;
    }

    private static void SetPrivateField(object target, string fieldName, object value)
    {
        FieldInfo field = target?.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        if (field == null)
        {
            throw new InvalidOperationException($"Missing private field {fieldName}.");
        }

        field.SetValue(target, value);
    }

    private static T GetPrivateValue<T>(object target, string fieldName)
    {
        FieldInfo field = target?.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        if (field == null)
        {
            throw new InvalidOperationException($"Missing private field {fieldName}.");
        }

        return (T)field.GetValue(target);
    }

    private static void InvokePrivate(object target, string methodName)
    {
        MethodInfo method = target?.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
        if (method == null)
        {
            throw new InvalidOperationException($"Missing private method {methodName}.");
        }

        method.Invoke(target, null);
    }

    private static void Require(bool condition, string message)
    {
        if (condition == false)
        {
            throw new InvalidOperationException(message);
        }
    }
}
#endif
