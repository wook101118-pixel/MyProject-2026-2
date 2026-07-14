#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class StageSelectSceneBuilder
{
    private const string ScenePath = "Assets/01_Scenes/StageSelectScene.unity";
    private const string DataPath = "Assets/08_SO/Menu/Stage Selection Data.asset";
    private const string MainMenuPath = "Assets/01_Scenes/MainMenu.unity";
    private const string LegacyTutorialStagePath = "Assets/01_Scenes/TutorialStage.unity";
    private const string FirstStagePath = "Assets/01_Scenes/FirstStage.unity";
    private const string SecondStagePath = "Assets/01_Scenes/SecondStage.unity";
    private const string ThirdStagePath = "Assets/01_Scenes/ThirdStage.unity";

    [MenuItem("Tools/Tower of Guardians/Update Stage Select Data and Build Settings")]
    public static void UpdateStageSelectAssets()
    {
        if (File.Exists(ScenePath) == false)
        {
            throw new FileNotFoundException($"The existing stage-select scene is missing: {ScenePath}");
        }

        CreateOrUpdateData();
        ConfigureBuildSettings();
        AssetDatabase.SaveAssets();
        Debug.Log("STAGE_SELECT_DATA_UPDATE_COMPLETE");
    }

    // Kept for existing editor orchestration. This is intentionally non-destructive.
    public static void CreateStageSelectSceneAsset()
    {
        UpdateStageSelectAssets();
    }

    public static void RunBatch()
    {
        UpdateStageSelectAssets();
    }

    public static void ConfigureBuildSettings()
    {
        string[] orderedPaths =
        {
            MainMenuPath,
            ScenePath,
            FirstStagePath,
            SecondStagePath,
            ThirdStagePath
        };

        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>();
        for (int i = 0; i < orderedPaths.Length; i++)
        {
            AppendIfMissing(scenes, orderedPaths[i]);
        }

        foreach (EditorBuildSettingsScene existing in EditorBuildSettings.scenes)
        {
            if (string.Equals(existing.path, LegacyTutorialStagePath, System.StringComparison.OrdinalIgnoreCase) ||
                System.Array.Exists(orderedPaths, path => string.Equals(path, existing.path, System.StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            scenes.Add(existing);
        }

        EditorBuildSettings.scenes = scenes.ToArray();
    }

    private static StageSelectionData CreateOrUpdateData()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(DataPath));
        StageSelectionData data = AssetDatabase.LoadAssetAtPath<StageSelectionData>(DataPath);
        if (data == null)
        {
            data = ScriptableObject.CreateInstance<StageSelectionData>();
            AssetDatabase.CreateAsset(data, DataPath);
        }

        SerializedObject serialized = new SerializedObject(data);
        SerializedProperty stages = serialized.FindProperty("stages");
        stages.arraySize = 3;
        ConfigureEntry(stages.GetArrayElementAtIndex(0), "stage-1", string.Empty, "FirstStage", "스테이지 1", true);
        ConfigureEntry(stages.GetArrayElementAtIndex(1), "stage-2", "stage-1", "SecondStage", "스테이지 2", true);
        ConfigureEntry(stages.GetArrayElementAtIndex(2), "stage-3", "stage-2", "ThirdStage", "스테이지 3", true);
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(data);
        return data;
    }

    private static void ConfigureEntry(
        SerializedProperty entry,
        string stageId,
        string prerequisiteStageId,
        string sceneName,
        string displayName,
        bool overwriteSceneName)
    {
        entry.FindPropertyRelative("stageId").stringValue = stageId;
        entry.FindPropertyRelative("prerequisiteStageId").stringValue = prerequisiteStageId;
        if (overwriteSceneName)
        {
            entry.FindPropertyRelative("sceneName").stringValue = sceneName;
        }
        entry.FindPropertyRelative("displayName").stringValue = displayName;
    }

    private static void AppendIfMissing(List<EditorBuildSettingsScene> scenes, string path)
    {
        if (File.Exists(path) == false)
        {
            throw new FileNotFoundException($"Build Settings scene is missing: {path}");
        }

        for (int i = 0; i < scenes.Count; i++)
        {
            if (string.Equals(scenes[i].path, path, System.StringComparison.OrdinalIgnoreCase))
            {
                return;
            }
        }

        scenes.Add(new EditorBuildSettingsScene(path, true));
    }
}
#endif
