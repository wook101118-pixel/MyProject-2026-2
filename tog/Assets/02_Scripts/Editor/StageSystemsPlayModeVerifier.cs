#if UNITY_EDITOR
using System;
using _02_Scripts._01_Datas;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

[InitializeOnLoad]
public static class StageSystemsPlayModeVerifier
{
    private const string PendingKey = "StageSystemsPlayModeVerifier.Pending";
    private const string ResultKey = "StageSystemsPlayModeVerifier.Result";
    private const string ScenePath = "Assets/01_Scenes/FirstStage.unity";
    private const string BossDataPath = "Assets/08_SO/BossIntro/wizart Boss Intro Data.asset";

    private static BossIntroSpawnCoordinator bossCoordinator;
    private static BossIntroDirector bossDirector;
    private static StageBossIntroTracker bossTracker;
    private static GameTimeController timeController;
    private static StageSystemsVerifierControllable controllable;
    private static double deadline;
    private static int runtimeErrors;
    private static bool running;

    static StageSystemsPlayModeVerifier()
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

    public static void RunBatch()
    {
        SessionState.SetBool(PendingKey, true);
        SessionState.SetInt(ResultKey, -1);
        EditorSceneManager.OpenScene(ScenePath);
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
        if (running || EditorApplication.isPlaying == false)
        {
            return;
        }

        running = true;
        runtimeErrors = 0;
        Application.logMessageReceived += CaptureRuntimeLog;

        try
        {
            timeController = FindAny<GameTimeController>();
            bossCoordinator = FindAny<BossIntroSpawnCoordinator>();
            bossDirector = FindAny<BossIntroDirector>();
            bossTracker = FindAny<StageBossIntroTracker>();
            SkillController skillController = FindAny<SkillController>();
            TowerPurchaseSelectionController purchaseController = FindAny<TowerPurchaseSelectionController>();
            TowerSpawner towerSpawner = FindAny<TowerSpawner>();
            PlayerGold playerGold = FindAny<PlayerGold>();
            BossIntroData bossData = AssetDatabase.LoadAssetAtPath<BossIntroData>(BossDataPath);

            Require(timeController != null && bossCoordinator != null && bossDirector != null &&
                    bossTracker != null && skillController != null && purchaseController != null &&
                    towerSpawner != null && playerGold != null && bossData != null,
                "Stage system runtime references are incomplete.");

            Require(skillController.SlotCount == 3 && skillController.GetSkillAt(0) == null &&
                    skillController.GetSkillAt(1) == null && skillController.GetSkillAt(2) == null,
                "Skill slots must remain empty until project skill data is assigned.");

            playerGold.CurrentGold = 500;
            int goldBeforeSelection = playerGold.CurrentGold;
            Require(purchaseController.TrySelectTower(0), "Shared tower purchase selection could not select slot 1.");
            Require(towerSpawner.SelectedTowerData == towerSpawner.GetAvailableTowerData(0),
                "Tower purchase selection did not route through TowerSpawner data.");
            Require(playerGold.CurrentGold == goldBeforeSelection,
                "Selecting a tower incorrectly deducted gold before placement.");
            towerSpawner.ClearSelectedTowerData();

            timeController.SetUserSpeedIndex(1);
            Require(Approximately(timeController.UserSpeed, 2f) && Approximately(Time.timeScale, 2f),
                "2x user speed was not applied.");

            GameObject pauseSource = new GameObject("Verifier Pause Source");
            Require(timeController.RequestPause(pauseSource) && Approximately(Time.timeScale, 0f),
                "Source pause did not stop game time.");
            timeController.SetUserSpeedIndex(2);
            Require(Approximately(timeController.UserSpeed, 3f) && Approximately(Time.timeScale, 0f),
                "Changing user speed while paused changed effective time.");
            Require(timeController.ReleasePause(pauseSource) && Approximately(Time.timeScale, 3f),
                "Releasing the pause source did not restore the remembered speed.");
            Object.Destroy(pauseSource);

            timeController.SetUserSpeedIndex(1);
            bossTracker.ResetStageHistory();
            GameObject dummy = new GameObject("Verifier Boss Controllable");
            controllable = dummy.AddComponent<StageSystemsVerifierControllable>();
            Require(bossCoordinator.HandleSpawnedBoss(new BossIntroRequest(bossData, dummy), controllable),
                "Boss intro did not start.");
            Require(bossDirector.IsPlaying && controllable.IsPaused && Approximately(Time.timeScale, 0f),
                "Boss intro start did not pause gameplay immediately.");

            deadline = Time.realtimeSinceStartupAsDouble + 15d;
            EditorApplication.update += WaitForNaturalIntroCompletion;
        }
        catch (Exception exception)
        {
            Fail(exception);
        }
    }

    private static void WaitForNaturalIntroCompletion()
    {
        try
        {
            if (bossDirector != null && bossDirector.IsPlaying)
            {
                Require(Time.realtimeSinceStartupAsDouble < deadline, "Boss intro timed out while game time was paused.");
                return;
            }

            EditorApplication.update -= WaitForNaturalIntroCompletion;
            Require(controllable != null && controllable.IsPaused == false && Approximately(Time.timeScale, 2f),
                "Natural boss intro completion did not restore 2x speed.");

            BossIntroData bossData = AssetDatabase.LoadAssetAtPath<BossIntroData>(BossDataPath);
            bossTracker.ResetStageHistory();
            Require(bossCoordinator.HandleSpawnedBoss(new BossIntroRequest(bossData, controllable.gameObject), controllable),
                "Boss intro could not restart for skip verification.");
            bossDirector.CancelActiveIntro(true);
            Require(controllable.IsPaused == false && Approximately(Time.timeScale, 2f),
                "Boss intro skip did not release the pause request.");

            bossTracker.ResetStageHistory();
            Require(bossCoordinator.HandleSpawnedBoss(new BossIntroRequest(bossData, controllable.gameObject), controllable),
                "Boss intro could not restart for disable cleanup verification.");
            bossCoordinator.gameObject.SetActive(false);
            Require(controllable.IsPaused == false && Approximately(Time.timeScale, 2f),
                "Disabling the boss coordinator left game time paused.");

            Require(runtimeErrors == 0, $"Runtime emitted {runtimeErrors} error or exception logs.");
            Debug.Log("STAGE_SYSTEMS_PLAYMODE_VERIFICATION_PASSED");
            Complete(0);
        }
        catch (Exception exception)
        {
            Fail(exception);
        }
    }

    private static void Complete(int result)
    {
        EditorApplication.update -= WaitForNaturalIntroCompletion;
        Application.logMessageReceived -= CaptureRuntimeLog;
        SessionState.SetInt(ResultKey, result);
        running = false;
        EditorApplication.ExitPlaymode();
    }

    private static void Fail(Exception exception)
    {
        Debug.LogException(exception);
        Complete(1);
    }

    private static void CaptureRuntimeLog(string condition, string stackTrace, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
        {
            runtimeErrors++;
        }
    }

    private static bool Approximately(float left, float right)
    {
        return Mathf.Abs(left - right) <= 0.001f;
    }

    private static T FindAny<T>() where T : Object
    {
        return Object.FindFirstObjectByType<T>(FindObjectsInactive.Include);
    }

    private static void Require(bool condition, string message)
    {
        if (condition == false)
        {
            throw new InvalidOperationException(message);
        }
    }
}

public sealed class StageSystemsVerifierControllable : MonoBehaviour, IBossIntroControllable
{
    public bool IsPaused { get; private set; }

    public void PauseForIntro()
    {
        IsPaused = true;
    }

    public void ResumeAfterIntro()
    {
        IsPaused = false;
    }
}

[InitializeOnLoad]
public static class SecondStageSystemsSmokeVerifier
{
    private const string PendingKey = "SecondStageSystemsSmokeVerifier.Pending";
    private const string ResultKey = "SecondStageSystemsSmokeVerifier.Result";
    private const string ScenePath = "Assets/01_Scenes/SecondStage.unity";

    private static double finishAt;
    private static int runtimeErrors;
    private static bool running;

    static SecondStageSystemsSmokeVerifier()
    {
        EditorApplication.playModeStateChanged -= HandleStateChanged;
        EditorApplication.playModeStateChanged += HandleStateChanged;

        if (SessionState.GetBool(PendingKey, false) == false)
        {
            return;
        }

        int result = SessionState.GetInt(ResultKey, -1);
        if (EditorApplication.isPlaying)
        {
            EditorApplication.delayCall += Begin;
        }
        else if (result >= 0)
        {
            EditorApplication.delayCall += () => EditorApplication.Exit(result);
        }
    }

    public static void RunBatch()
    {
        SessionState.SetBool(PendingKey, true);
        SessionState.SetInt(ResultKey, -1);
        EditorSceneManager.OpenScene(ScenePath);
        EditorApplication.EnterPlaymode();
    }

    private static void HandleStateChanged(PlayModeStateChange state)
    {
        if (SessionState.GetBool(PendingKey, false) == false)
        {
            return;
        }

        if (state == PlayModeStateChange.EnteredPlayMode)
        {
            EditorApplication.delayCall += Begin;
        }
        else if (state == PlayModeStateChange.EnteredEditMode)
        {
            int result = SessionState.GetInt(ResultKey, 1);
            SessionState.SetBool(PendingKey, false);
            EditorApplication.delayCall += () => EditorApplication.Exit(result);
        }
    }

    private static void Begin()
    {
        if (running || EditorApplication.isPlaying == false)
        {
            return;
        }

        running = true;
        runtimeErrors = 0;
        Application.logMessageReceived += CaptureLog;

        try
        {
            GameTimeController time = Object.FindFirstObjectByType<GameTimeController>(FindObjectsInactive.Include);
            SkillController skills = Object.FindFirstObjectByType<SkillController>(FindObjectsInactive.Include);
            TowerPurchaseSelectionController purchase = Object.FindFirstObjectByType<TowerPurchaseSelectionController>(FindObjectsInactive.Include);
            TowerSelectionManager selection = Object.FindFirstObjectByType<TowerSelectionManager>(FindObjectsInactive.Include);
            GameAudioService audio = Object.FindFirstObjectByType<GameAudioService>(FindObjectsInactive.Include);
            TowerSpawner spawner = Object.FindFirstObjectByType<TowerSpawner>(FindObjectsInactive.Include);
            PlayerGold gold = Object.FindFirstObjectByType<PlayerGold>(FindObjectsInactive.Include);
            TowerBuildButton[] buttons = Object.FindObjectsByType<TowerBuildButton>(FindObjectsInactive.Include, FindObjectsSortMode.None);

            Require(time != null && skills != null && purchase != null && selection != null &&
                    audio != null && spawner != null && gold != null && buttons.Length == 3,
                "SecondStage runtime wiring is incomplete.");

            gold.CurrentGold = 500;
            int beforeSelection = gold.CurrentGold;
            Require(purchase.TrySelectTower(2), "SecondStage could not select Wizard slot through the shared flow.");
            Require(spawner.SelectedTowerData == spawner.GetAvailableTowerData(2) && gold.CurrentGold == beforeSelection,
                "SecondStage purchase selection changed gold or selected the wrong data.");
            spawner.ClearSelectedTowerData();

            time.SetUserSpeedIndex(2);
            Require(Mathf.Abs(Time.timeScale - 3f) <= 0.001f, "SecondStage 3x speed did not apply.");
            time.SetUserSpeedIndex(0);

            finishAt = Time.realtimeSinceStartupAsDouble + 1d;
            EditorApplication.update += Tick;
        }
        catch (Exception exception)
        {
            Fail(exception);
        }
    }

    private static void Tick()
    {
        if (Time.realtimeSinceStartupAsDouble < finishAt)
        {
            return;
        }

        try
        {
            Require(runtimeErrors == 0, $"SecondStage emitted {runtimeErrors} error or exception logs.");
            Debug.Log("SECOND_STAGE_SYSTEMS_SMOKE_VERIFICATION_PASSED");
            Complete(0);
        }
        catch (Exception exception)
        {
            Fail(exception);
        }
    }

    private static void CaptureLog(string condition, string stackTrace, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
        {
            runtimeErrors++;
        }
    }

    private static void Complete(int result)
    {
        EditorApplication.update -= Tick;
        Application.logMessageReceived -= CaptureLog;
        SessionState.SetInt(ResultKey, result);
        running = false;
        EditorApplication.ExitPlaymode();
    }

    private static void Fail(Exception exception)
    {
        Debug.LogException(exception);
        Complete(1);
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
