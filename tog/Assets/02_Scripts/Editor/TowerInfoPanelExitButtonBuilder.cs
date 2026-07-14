#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Clones the FirstStage "ExitButton" (which closes the Tower Info panel) into the
// other stage scenes that do not have it yet. The button only closes the panel at
// runtime through TowerDataPanelViewer, which auto-resolves any child button named
// "Exit"/"Close"; this builder just makes sure the visual button exists per stage.
public static class TowerInfoPanelExitButtonBuilder
{
    private const string TemplateScenePath = "Assets/01_Scenes/FirstStage.unity";

    private static readonly string[] TargetScenePaths =
    {
        "Assets/01_Scenes/SecondStage.unity",
        "Assets/01_Scenes/ThirdStage.unity"
    };

    [MenuItem("Tools/Tower of Guardians/UI/Add Tower Info Exit Button To Stages")]
    public static void AddExitButtonToStages()
    {
        foreach (string targetScenePath in TargetScenePaths)
        {
            AddExitButtonToScene(targetScenePath);
        }

        Debug.Log("TOWER_INFO_EXIT_BUTTON_SETUP_COMPLETE");
    }

    public static void RunBatch()
    {
        AddExitButtonToStages();

        // Second consecutive run must add nothing and leave exactly one exit button.
        AddExitButtonToStages();
        foreach (string targetScenePath in TargetScenePaths)
        {
            Scene scene = EditorSceneManager.OpenScene(targetScenePath, OpenSceneMode.Single);
            TowerDataPanelViewer panel = FindSingleInScene<TowerDataPanelViewer>(scene, targetScenePath);
            int exitButtons = FindExitButtons(panel).Length;
            Require(exitButtons == 1, $"{targetScenePath} must have exactly one Tower Info exit button; found {exitButtons}.");
        }

        Debug.Log("TOWER_INFO_EXIT_BUTTON_BUILDER_IDEMPOTENCE_PASSED");
    }

    private static void AddExitButtonToScene(string targetScenePath)
    {
        Scene targetScene = EditorSceneManager.OpenScene(targetScenePath, OpenSceneMode.Single);
        TowerDataPanelViewer panel = FindSingleInScene<TowerDataPanelViewer>(targetScene, targetScenePath);

        if (FindExitButtons(panel).Length > 0)
        {
            // Already present: keep the current state untouched.
            return;
        }

        Scene templateScene = EditorSceneManager.OpenScene(TemplateScenePath, OpenSceneMode.Additive);
        try
        {
            GameObject template = FindExitButtonTemplate(templateScene);
            Require(template != null, $"No ExitButton template found under the Tower Info panel in {TemplateScenePath}.");

            GameObject clone = Object.Instantiate(template);
            clone.name = template.name;
            clone.transform.SetParent(panel.transform, false);
            RebindCursorController(clone, targetScene);

            EditorUtility.SetDirty(clone);
        }
        finally
        {
            EditorSceneManager.CloseScene(templateScene, true);
        }

        EditorSceneManager.MarkSceneDirty(targetScene);
        Require(EditorSceneManager.SaveScene(targetScene, targetScenePath), $"Failed to save scene: {targetScenePath}");
    }

    private static void RebindCursorController(GameObject clone, Scene targetScene)
    {
        UIButtonCursorHover hover = clone.GetComponent<UIButtonCursorHover>();
        if (hover == null)
        {
            return;
        }

        GameCursorController cursor = FindFirstInScene<GameCursorController>(targetScene);
        SerializedObject serialized = new SerializedObject(hover);
        SerializedProperty property = serialized.FindProperty("cursorController");
        if (property != null)
        {
            property.objectReferenceValue = cursor;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    private static GameObject FindExitButtonTemplate(Scene scene)
    {
        TowerDataPanelViewer panel = FindSingleInScene<TowerDataPanelViewer>(scene, scene.path);
        Button exitButton = FindExitButtons(panel).FirstOrDefault();
        return exitButton != null ? exitButton.gameObject : null;
    }

    private static Button[] FindExitButtons(TowerDataPanelViewer panel)
    {
        return panel.GetComponentsInChildren<Button>(true)
            .Where(button => button != null &&
                             (button.name.Contains("Exit") || button.name.Contains("Close")))
            .ToArray();
    }

    private static T FindSingleInScene<T>(Scene scene, string scenePath) where T : Component
    {
        T[] matches = FindAllInScene<T>(scene);
        Require(matches.Length == 1, $"{scenePath} must contain exactly one {typeof(T).Name}; found {matches.Length}.");
        return matches[0];
    }

    private static T FindFirstInScene<T>(Scene scene) where T : Component
    {
        return FindAllInScene<T>(scene).FirstOrDefault();
    }

    private static T[] FindAllInScene<T>(Scene scene) where T : Component
    {
        return scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<T>(true))
            .ToArray();
    }

    private static void Require(bool condition, string message)
    {
        if (condition == false)
        {
            throw new System.InvalidOperationException(message);
        }
    }
}
#endif
