#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class SaveSlotProgressEditorVerifier
{
    private const string MainMenuPath = "Assets/01_Scenes/MainMenu.unity";
    private const string FirstStagePath = "Assets/01_Scenes/FirstStage.unity";
    private const string SecondStagePath = "Assets/01_Scenes/SecondStage.unity";
    private const string ThirdStagePath = "Assets/01_Scenes/ThirdStage.unity";
    private const string TutorialStagePath = "Assets/01_Scenes/TutorialStage.unity";
    private const string DataPath = "Assets/08_SO/Menu/Stage Selection Data.asset";

    [MenuItem("Tools/Tower of Guardians/Verify Save Slot Progress")]
    public static void VerifyFromMenu()
    {
        Verify();
        Debug.Log("SAVE_SLOT_PROGRESS_EDITOR_VERIFICATION_PASSED");
    }

    public static void RunBatch()
    {
        try
        {
            Verify();
            Debug.Log("SAVE_SLOT_PROGRESS_EDITOR_VERIFICATION_PASSED");
            EditorApplication.Exit(0);
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            EditorApplication.Exit(1);
        }
    }

    private static void Verify()
    {
        VerifyRepository();
        VerifyMainMenuScene();
        VerifyStageConnections();
        VerifyBuildSettings();
    }

    private static void VerifyRepository()
    {
        string root = Path.Combine(Path.GetTempPath(), "tower-of-guardians-save-slot-verification");
        if (Directory.Exists(root)) Directory.Delete(root, true);
        Directory.CreateDirectory(root);

        try
        {
            StageProgressSlotRepository repository = new StageProgressSlotRepository(root);
            for (int slot = 1; slot <= StageProgressSlotRepository.SlotCount; slot++)
            {
                StageProgressSlotSummary empty = repository.GetSummary(slot);
                Require(empty.HasData == false && empty.CompletedStageCount == 0 && empty.ProgressText == "0%",
                    $"Slot {slot} was not initially empty at 0%.");
            }

            Require(repository.TryOpenOrCreate(1, out IStageProgressStore slot1), "Slot 1 could not be created.");
            Require(repository.TryOpenOrCreate(2, out IStageProgressStore slot2), "Slot 2 could not be created.");
            slot1.MarkCompleted("stage-1");
            Require(slot1.CompletedStageCount == 1 && StageProgressIds.GetProgressText(slot1.CompletedStageCount) == "33.3%",
                "One completion did not calculate as 33.3%.");
            slot1.MarkCompleted("stage-1");
            slot1.MarkCompleted("unknown-stage");
            Require(slot1.CompletedStageCount == 1, "Duplicate or unknown Stage IDs changed progress.");

            slot2.MarkCompleted("stage-2");
            Require(slot2.CompletedStageCount == 1 && slot1.CompletedStageCount == 1,
                "Slots 1 and 2 are not independent.");
            slot1.MarkCompleted("stage-2");
            Require(StageProgressIds.GetProgressText(slot1.CompletedStageCount) == "66.6%",
                "Two completions did not calculate as 66.6%.");
            slot1.MarkCompleted("stage-3");
            Require(StageProgressIds.GetProgressText(slot1.CompletedStageCount) == "100%",
                "Three completions did not calculate as 100%.");

            File.WriteAllText(repository.GetSlotPath(3), "{ damaged json", System.Text.Encoding.UTF8);
            StageProgressSlotSummary damaged = repository.GetSummary(3);
            Require(damaged.HasData && damaged.CompletedStageCount == 0 && damaged.ProgressText == "0%",
                "Damaged JSON was not handled as safe empty progress.");

            string json = File.ReadAllText(repository.GetSlotPath(1));
            Require(json.Contains("\"schemaVersion\"") && json.Contains("\"completedStageIds\"") &&
                    json.Contains("stage-1") && json.Contains("stage-2") && json.Contains("stage-3") &&
                    json.IndexOf("gold", StringComparison.OrdinalIgnoreCase) < 0 &&
                    json.IndexOf("wave", StringComparison.OrdinalIgnoreCase) < 0 &&
                    json.IndexOf("playTime", StringComparison.OrdinalIgnoreCase) < 0,
                "Slot JSON contains the wrong data scope.");

            string[] files = Directory.GetFiles(root, "save_slot_*.json");
            Require(files.Length == 3, "The repository did not use exactly three slot JSON files.");
            Require(Directory.GetFiles(root, "*.tmp").Length == 0, "A temporary save file was left behind.");

            StageProgressSession.ActivateSlot(1, slot1);
            Require(StageProgressSession.ActiveSlotNumber == 1, "The active slot was not retained in the runtime session.");
            Require(repository.Delete(1) && File.Exists(repository.GetSlotPath(1)) == false,
                "Deleting Slot 1 did not remove its JSON file.");
            StageProgressSession.ClearIfActive(1);
            Require(StageProgressSession.HasActiveSlot == false && repository.GetSummary(1).ProgressText == "0%",
                "Deleting the active slot did not clear it and reset progress to 0%.");
        }
        finally
        {
            StageProgressSession.ClearActiveSlot();
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    private static void VerifyMainMenuScene()
    {
        Scene scene = EditorSceneManager.OpenScene(MainMenuPath, OpenSceneMode.Single);
        Require(FindAllInScene<Canvas>(scene).Length == 1, "MainMenu contains a duplicate Canvas.");
        Require(FindAllInScene<EventSystem>(scene).Length == 1, "MainMenu contains a duplicate EventSystem.");
        Require(FindNamed(scene, "MainMenuRoot") != null && FindNamed(scene, "StartButton") != null,
            "MainMenuRoot or StartButton is missing.");

        SaveSlotView saveSlotView = FindOneInScene<SaveSlotView>(scene);
        MainMenuBootstrapper bootstrapper = FindOneInScene<MainMenuBootstrapper>(scene);
        Require(saveSlotView != null && bootstrapper != null, "SaveSlotView or MainMenuBootstrapper is missing.");
        SerializedObject view = new SerializedObject(saveSlotView);
        RequireArray(view, "slotSelectButtons");
        RequireArray(view, "slotDeleteButtons");
        RequireArray(view, "slotNameTexts");
        RequireArray(view, "slotStatusTexts");
        RequireArray(view, "slotProgressTexts");
        RequireReference(view, "panelRoot");
        RequireReference(view, "deleteConfirmationRoot");
        RequireReference(view, "deleteConfirmationMessage");
        RequireReference(view, "deleteConfirmButton");
        RequireReference(view, "deleteCancelButton");

        SerializedObject compositionRoot = new SerializedObject(bootstrapper);
        RequireReference(compositionRoot, "view");
        RequireReference(compositionRoot, "controller");
        RequireReference(compositionRoot, "panelController");
        RequireReference(compositionRoot, "sceneTransitionService");
        RequireReference(compositionRoot, "saveSlotView");
        RequireReference(compositionRoot, "saveSlotController");
    }

    private static void VerifyStageConnections()
    {
        StageSelectionData data = AssetDatabase.LoadAssetAtPath<StageSelectionData>(DataPath);
        Require(data != null && data.Count == 3, "Stage Selection Data must contain exactly three stages.");
        Require(data.GetById("stage-1")?.SceneName == "FirstStage", "stage-1 is not connected to FirstStage.");
        Require(data.GetById("stage-2")?.SceneName == "SecondStage", "stage-2 is not connected to SecondStage.");
        Require(data.GetById("stage-3")?.SceneName == "ThirdStage", "stage-3 is not connected to ThirdStage.");

        VerifyRecorder(FirstStagePath, "stage-1");
        VerifyRecorder(SecondStagePath, "stage-2");
        VerifyRecorder(ThirdStagePath, "stage-3");

        Scene tutorial = EditorSceneManager.OpenScene(TutorialStagePath, OpenSceneMode.Single);
        Require(FindAllInScene<StageCompletionRecorder>(tutorial).Length == 0,
            "TutorialStage must not contain a StageCompletionRecorder.");
    }

    private static void VerifyRecorder(string scenePath, string expectedStageId)
    {
        Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        StageCompletionRecorder[] recorders = FindAllInScene<StageCompletionRecorder>(scene);
        Require(recorders.Length == 1 && recorders[0].StageId == expectedStageId,
            $"{scene.name} must contain exactly one recorder for {expectedStageId}.");
        SerializedObject recorder = new SerializedObject(recorders[0]);
        RequireReference(recorder, "waveManager");
    }

    private static void VerifyBuildSettings()
    {
        string[] expected =
        {
            MainMenuPath,
            "Assets/01_Scenes/StageSelectScene.unity",
            FirstStagePath,
            SecondStagePath,
            ThirdStagePath
        };
        EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
        Require(scenes.Length >= expected.Length, "Build Settings does not contain all required scenes.");
        for (int i = 0; i < expected.Length; i++)
        {
            Require(scenes[i].enabled && string.Equals(scenes[i].path, expected[i], StringComparison.Ordinal),
                $"Build Settings index {i} should be {expected[i]}.");
        }
    }

    private static void RequireArray(SerializedObject target, string propertyName)
    {
        SerializedProperty property = target.FindProperty(propertyName);
        Require(property != null && property.isArray && property.arraySize == StageProgressSlotRepository.SlotCount,
            $"{target.targetObject.name}.{propertyName} must contain exactly three references.");
        for (int i = 0; i < property.arraySize; i++)
        {
            Require(property.GetArrayElementAtIndex(i).objectReferenceValue != null,
                $"{target.targetObject.name}.{propertyName}[{i}] is missing.");
        }
    }

    private static void RequireReference(SerializedObject target, string propertyName)
    {
        SerializedProperty property = target.FindProperty(propertyName);
        Require(property != null && property.objectReferenceValue != null,
            $"{target.targetObject.name}.{propertyName} is missing.");
    }

    private static T FindOneInScene<T>(Scene scene) where T : Component
    {
        T[] values = FindAllInScene<T>(scene);
        Require(values.Length == 1, $"Expected one {typeof(T).Name} in {scene.name}, found {values.Length}.");
        return values[0];
    }

    private static T[] FindAllInScene<T>(Scene scene) where T : Component
    {
        return scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).ToArray();
    }

    private static GameObject FindNamed(Scene scene, string objectName)
    {
        return scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
            .FirstOrDefault(value => value.name == objectName)?.gameObject;
    }

    private static void Require(bool condition, string message)
    {
        if (condition == false) throw new InvalidOperationException(message);
    }
}
#endif
