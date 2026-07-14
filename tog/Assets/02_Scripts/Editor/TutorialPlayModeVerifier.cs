#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using _02_Scripts._01_Datas;
using _02_Scripts._03_Manager;
using _02_Scripts._05_Enemy;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class TutorialPlayModeVerifier
{
    private const string PendingKey = "TutorialPlayModeVerifier.Pending";
    private const string ResultKey = "TutorialPlayModeVerifier.Result";
    private const string ScenePath = "Assets/01_Scenes/TutorialStage.unity";
    private static int runtimeErrors;

    static TutorialPlayModeVerifier()
    {
        EditorApplication.playModeStateChanged -= HandlePlayModeStateChanged;
        EditorApplication.playModeStateChanged += HandlePlayModeStateChanged;
        if (SessionState.GetBool(PendingKey, false) && EditorApplication.isPlaying)
            EditorApplication.delayCall += BeginVerification;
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
        if (EditorApplication.isPlaying == false || UnityEngine.Object.FindFirstObjectByType<TutorialVerifierProbe>() != null)
            return;
        runtimeErrors = 0;
        Application.logMessageReceived += CaptureLog;
        GameObject probeObject = new GameObject("TutorialPlayModeVerifier");
        TutorialVerifierProbe probe = probeObject.AddComponent<TutorialVerifierProbe>();
        probe.Begin(Complete, () => runtimeErrors);
    }

    private static void Complete(int result)
    {
        Application.logMessageReceived -= CaptureLog;
        SessionState.SetInt(ResultKey, result);
        EditorApplication.ExitPlaymode();
    }

    private static void CaptureLog(string condition, string stackTrace, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) runtimeErrors++;
    }
}

public sealed class TutorialVerifierProbe : MonoBehaviour
{
    private Action<int> complete;
    private Func<int> getRuntimeErrors;
    private readonly HashSet<int> firstMouseInstanceIds = new HashSet<int>();
    private readonly List<Enemy> wave2Enemies = new List<Enemy>();
    private readonly List<Enemy> wave3Enemies = new List<Enemy>();
    private Enemy bossEnemy;
    private bool wave2ReleaseAll;
    private int spawnedInWave;
    private string waitFailure;
    private string eventFailure;

    public void Begin(Action<int> completion, Func<int> runtimeErrorCount)
    {
        complete = completion;
        getRuntimeErrors = runtimeErrorCount;
        StartCoroutine(RunSafe());
    }

    private IEnumerator RunSafe()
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
                complete?.Invoke(1);
                yield break;
            }
            yield return current;
        }
        complete?.Invoke(0);
    }

    private IEnumerator RunChecks()
    {
        TutorialSequenceController sequence = FindOne<TutorialSequenceController>();
        EnemySpawner enemySpawner = FindOne<EnemySpawner>();
        WaveManager waveManager = FindOne<WaveManager>();
        WaveIntermissionController intermission = FindOne<WaveIntermissionController>();
        PoolManager poolManager = FindOne<PoolManager>();
        TowerSpawner towerSpawner = FindOne<TowerSpawner>();
        SkillController skillController = FindOne<SkillController>();
        TutorialSkillUseRule skillRule = FindOne<TutorialSkillUseRule>();
        TutorialTowerPlacementRule placementRule = FindOne<TutorialTowerPlacementRule>();
        StageGameplayInputGate inputGate = FindOne<StageGameplayInputGate>();
        GameTimeController timeController = FindOne<GameTimeController>();
        PlayerGold playerGold = FindOne<PlayerGold>();
        TutorialCompletionPresenter completionPresenter = FindOne<TutorialCompletionPresenter>();

        Require(FindAll<EnemySpawner>().Length == 1 && FindAll<WaveManager>().Length == 1 &&
                FindAll<PoolManager>().Length == 1, "TutorialStage duplicated EnemySpawner, WaveManager, or PoolManager.");
        sequence.enabled = false;
        timeController.ResetRuntimeState();
        intermission.SetAutomaticStartEnabled(false);
        yield return null;

        StageData stageData = new SerializedObject(waveManager).FindProperty("stageData").objectReferenceValue as StageData;
        Require(stageData != null && stageData.WaveCount == 1, "Tutorial Stage Data must contain exactly one fast wave.");
        ValidatePaths(enemySpawner, sequence);
        ValidateWaves(stageData);
        ValidateSkillData(skillController);
        Require(playerGold.CurrentGold == 300, "Tutorial starting gold is not 300.");
        Require(poolManager != null, "PoolManager reference is missing.");
        Require(sequence.BarracksPlacementTile == null && sequence.WizardPlacementTile == null &&
                sequence.MeteorPracticeArea == null && sequence.SoldierPracticeArea == null,
            "Removed tower/skill practice references remain serialized on TutorialSequenceController.");
        Require(towerSpawner.GetAvailableTowerData(0) != null &&
                towerSpawner.GetAvailableTowerData(1) == null && towerSpawner.GetAvailableTowerData(2) == null &&
                towerSpawner.TrySelectTowerData(1) == false,
            "Tutorial TowerSpawner exposes a tower other than Archer.");

        playerGold.CurrentGold = 5000;
        placementRule.LockAll();
        Require(towerSpawner.TrySelectTowerData(0), "Archer data could not be selected for placement-rule verification.");
        Require(towerSpawner.CanSpawnTower(sequence.ArcherPlacementTile.transform) == false,
            "A tower could be placed before its tutorial placement step.");
        placementRule.Allow(towerSpawner.GetAvailableTowerData(0), sequence.ArcherPlacementTile);
        Require(towerSpawner.CanSpawnTower(sequence.ArcherPlacementTile.transform),
            "The allowed tutorial tower/tile pair was rejected.");
        towerSpawner.ClearSelectedTowerData();
        TowerSpawnResult archerResult = SpawnTower(towerSpawner, 0, sequence.ArcherPlacementTile);
        ISelectableTower archer = ResolveSelectable(archerResult.TowerObject);
        Require(archer != null, "Archer spawn did not expose ISelectableTower.");

        skillRule.LockAll();
        Require(skillController.TryUseSkillAt(0, sequence.LightningPracticeArea.bounds.center) == false,
            "Lightning executed before its forced tutorial step.");
        Require(skillController.TryUseSkillAt(1, sequence.LightningPracticeArea.bounds.center) == false &&
                skillController.TryUseSkillAt(2, sequence.LightningPracticeArea.bounds.center) == false,
            "A removed tutorial skill could still execute.");
        skillRule.Allow(0, sequence.LightningPracticeArea);
        Vector3 outsidePracticeArea = sequence.LightningPracticeArea.bounds.max + Vector3.one * 10f;
        Require(skillController.TryUseSkillAt(0, outsidePracticeArea) == false,
            "Lightning executed outside its mandatory practice area.");
        skillController.SelectSlot(0);
        Require(skillController.IsTargeting && inputGate.BlocksWorldInput,
            "Skill targeting did not block tower placement/selection world input.");
        skillController.CancelTargeting(false);
        Require(skillController.IsTargeting == false && inputGate.BlocksWorldInput == false,
            "Skill cancel did not restore targeting/input state.");

        SkillExecutionResult lastResult = default;
        skillController.SkillExecuted += result => { if (result.Succeeded) lastResult = result; };
        Require(skillController.TryUseSkillAt(0, sequence.LightningPracticeArea.bounds.center), "Lightning execution failed.");
        Require(lastResult.SlotIndex == 0 && lastResult.EffectObject != null && skillController.GetRemainingCooldown(0) > 0f,
            "Lightning result/effect/cooldown was not recorded.");

        sequence.enabled = true;
        InvokePrivate(sequence, "SetStep", TutorialStep.Speed);
        Require(sequence.CurrentStep == TutorialStep.Speed, "Forced tutorial could not reach the speed step.");
        InvokePrivate(sequence, "HandleSpeedChanged", 2f);
        Require(sequence.CurrentStep == TutorialStep.Complete && completionPresenter.gameObject.activeSelf,
            "Changing speed did not immediately complete the tutorial.");
        Require(timeController.IsPaused, "Completed tutorial did not pause behind its completion panel.");
        Require(getRuntimeErrors() == 0, $"Runtime emitted {getRuntimeErrors()} error/exception/assert log(s).");
        Debug.Log("TUTORIAL_FORCED_SHORT_FLOW_PLAYMODE_VERIFICATION_PASSED");
        yield return null;
    }

    private void HandleWaveEnemySpawned(Enemy enemy)
    {
        int waveNumber = FindOne<WaveManager>().CurrentWaveIndex + 1;
        spawnedInWave++;
        EnemySpawner spawner = FindOne<EnemySpawner>();
        StagePathId expected = waveNumber <= 2 ? StagePathId.Ground : waveNumber == 3 ? StagePathId.Air : StagePathId.Boss;
        if (enemy.PathId != expected && string.IsNullOrEmpty(eventFailure))
            eventFailure = $"Wave {waveNumber} spawned on {enemy.PathId}, expected {expected}.";
        IReadOnlyList<Transform> path = GetPath(spawner, expected);
        if (DistanceToPath(enemy.transform.position, path) > 0.15f && string.IsNullOrEmpty(eventFailure))
            eventFailure = $"Wave {waveNumber} enemy was not moving on the selected path.";

        if (waveNumber == 1)
        {
            firstMouseInstanceIds.Add(enemy.gameObject.GetInstanceID());
            spawner.DestroyEnemy(EnemyDestroyType.Kill, enemy, 0, 0);
        }
        else if (waveNumber == 2)
        {
            wave2Enemies.Add(enemy);
            if (wave2ReleaseAll) spawner.DestroyEnemy(EnemyDestroyType.Kill, enemy, 0, 0);
        }
        else if (waveNumber == 3)
        {
            wave3Enemies.Add(enemy);
        }
        else
        {
            bossEnemy = enemy;
        }
    }

    private static void ValidatePaths(EnemySpawner spawner, TutorialSequenceController sequence)
    {
        Require(spawner.PathCount == 3, "EnemySpawner does not expose exactly three typed paths.");
        IReadOnlyList<Transform> tutorialPath = sequence.TutorialPath;
        Require(tutorialPath != null && tutorialPath.Count >= 2 && tutorialPath.All(point => point != null),
            "TutorialSequenceController does not expose one valid tutorialPath.");
        foreach (StagePathId id in new[] { StagePathId.Ground, StagePathId.Air, StagePathId.Boss })
        {
            IReadOnlyList<Transform> path = GetPath(spawner, id);
            Require(path.Count >= 2 && path.All(point => point != null), $"{id} path has null or insufficient WayPoints.");
            Require(path.Count == tutorialPath.Count && path.Select((point, index) => point == tutorialPath[index]).All(value => value),
                $"{id} does not reference the shared tutorialPath Transform array contents.");
        }

        Require(FindAll<Transform>().All(transform => transform.name != "SecondWayPoint" &&
                                                    transform.name != "SecondWayPoint " &&
                                                    transform.name != "ThirdWayPoint"),
            "Unused SecondWayPoint/ThirdWayPoint objects remain in TutorialStage.");

        TutorialMessageData messageData = new SerializedObject(sequence)
            .FindProperty("messageData").objectReferenceValue as TutorialMessageData;
        Require(messageData != null && messageData.StartMessage.Contains("필수") &&
                messageData.ArcherMessage.Contains("궁수타워만") &&
                messageData.LightningMessage.Contains("번개만") &&
                messageData.SpeedMessage.Contains("끝"),
            "Tutorial Message Data does not describe the forced short flow.");
    }

    private static void ValidateWaves(StageData data)
    {
        EnemyData mouse = AssetDatabase.LoadAssetAtPath<EnemyData>("Assets/08_SO/Enemy/Mouse Enemy Data.asset");
        WaveInfo wave = data.GetWave(0);
        Require(wave != null && wave.PathId == StagePathId.Ground && wave.MaxEnemyCount == 1 &&
                Mathf.Approximately(wave.SpawnTime, 0.2f) && wave.GetRandomEnemy() == mouse,
            "The tutorial must contain one fast Ground Mouse wave.");
    }

    private static void ValidateSkillData(SkillController controller)
    {
        SkillData lightning = controller.GetSkillAt(0);
        Require(lightning != null && lightning.Damage == 20 && Approximately(lightning.EffectRadius, 2.25f) && Approximately(lightning.Cooldown, 45f),
            "Lightning data changed from 20/2.25/45.");
        Require(controller.SlotCount == 1 && controller.GetSkillAt(1) == null && controller.GetSkillAt(2) == null,
            "Tutorial SkillController exposes a skill other than Lightning.");
    }

    private static TowerSpawnResult SpawnTower(TowerSpawner spawner, int dataIndex, Tile tile)
    {
        TowerSpawnResult result = default;
        bool received = false;
        void Capture(TowerSpawnResult value) { result = value; received = true; }
        spawner.TowerSpawned += Capture;
        Require(spawner.TrySelectTowerData(dataIndex), $"Tower data index {dataIndex} could not be selected.");
        Require(spawner.TrySpawnTower(tile.transform), $"Tower data index {dataIndex} could not spawn on its tutorial Tile.");
        spawner.TowerSpawned -= Capture;
        Require(received && result.TowerObject != null && result.Tile == tile,
            "TowerSpawned did not return data/object/tile.");
        spawner.ClearSelectedTowerData();
        return result;
    }

    private static ISelectableTower ResolveSelectable(GameObject tower)
    {
        return tower.GetComponents<MonoBehaviour>().OfType<ISelectableTower>().FirstOrDefault();
    }

    private static void ReleaseEnemies(EnemySpawner spawner, List<Enemy> enemies)
    {
        foreach (Enemy enemy in enemies.ToArray())
            if (enemy != null && enemy.gameObject.activeInHierarchy) spawner.DestroyEnemy(EnemyDestroyType.Kill, enemy, 0, 0);
    }

    private IEnumerator WaitUntil(Func<bool> condition, float timeout, string message)
    {
        waitFailure = null;
        double deadline = Time.realtimeSinceStartupAsDouble + timeout;
        while (condition() == false)
        {
            if (Time.realtimeSinceStartupAsDouble >= deadline)
            {
                waitFailure = message;
                yield break;
            }
            yield return null;
        }
    }

    private void RequireWaitSucceeded()
    {
        Require(string.IsNullOrEmpty(waitFailure), waitFailure);
    }

    private static IReadOnlyList<Transform> GetPath(EnemySpawner spawner, StagePathId id)
    {
        Require(spawner.TryGetPath(id, out IReadOnlyList<Transform> path), $"{id} path could not be resolved.");
        return path;
    }

    private static float DistanceToPath(Vector2 point, IReadOnlyList<Transform> path)
    {
        float best = float.PositiveInfinity;
        for (int i = 0; i < path.Count - 1; i++)
        {
            Vector2 start = path[i].position;
            Vector2 end = path[i + 1].position;
            Vector2 segment = end - start;
            float length = segment.sqrMagnitude;
            float t = length <= Mathf.Epsilon ? 0f : Mathf.Clamp01(Vector2.Dot(point - start, segment) / length);
            best = Mathf.Min(best, Vector2.Distance(point, start + segment * t));
        }
        return best;
    }

    private static T FindOne<T>() where T : UnityEngine.Object
    {
        T[] values = FindAll<T>();
        Require(values.Length == 1, $"Expected one {typeof(T).Name}, found {values.Length}.");
        return values[0];
    }

    private static T[] FindAll<T>() where T : UnityEngine.Object
    {
        return UnityEngine.Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Where(value => value != null && (!(value is Component component) || component.gameObject.scene.IsValid()))
            .ToArray();
    }

    private static void InvokePrivate(object target, string methodName, params object[] arguments)
    {
        MethodInfo method = target?.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
        Require(method != null, $"Could not find private method {methodName}.");
        method.Invoke(target, arguments);
    }

    private static bool Approximately(float left, float right) => Mathf.Abs(left - right) <= 0.001f;

    private static void Require(bool condition, string message)
    {
        if (condition == false) throw new InvalidOperationException(message);
    }
}
#endif
