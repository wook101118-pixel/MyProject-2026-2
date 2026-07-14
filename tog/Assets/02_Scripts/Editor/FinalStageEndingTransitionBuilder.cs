#if UNITY_EDITOR
using System.Linq;
using _02_Scripts._03_Manager;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Adds a FinalStageEndingTransition to the final stage (ThirdStage) so clearing it
// jumps straight to the Ending scene, wiring it to that scene's WaveManager and
// SceneTransitionService. Idempotent.
public static class FinalStageEndingTransitionBuilder
{
    private const string FinalStageScenePath = "Assets/01_Scenes/ThirdStage.unity";
    private const string EndingSceneName = "Ending";
    private const string HostObjectName = "FinalStageEndingTransition";

    [MenuItem("Tools/Tower of Guardians/UI/Wire Final Stage Ending Transition")]
    public static void WireFinalStageEndingTransition()
    {
        Scene scene = EditorSceneManager.OpenScene(FinalStageScenePath, OpenSceneMode.Single);

        WaveManager waveManager = FindSingleInScene<WaveManager>(scene, FinalStageScenePath);
        SceneTransitionService sceneTransitionService = FindSingleInScene<SceneTransitionService>(scene, FinalStageScenePath);

        FinalStageEndingTransition transition = FindFirstInScene<FinalStageEndingTransition>(scene);
        if (transition == null)
        {
            GameObject host = new GameObject(HostObjectName);
            SceneManager.MoveGameObjectToScene(host, scene);
            transition = host.AddComponent<FinalStageEndingTransition>();
        }

        SerializedObject serialized = new SerializedObject(transition);
        serialized.FindProperty("waveManager").objectReferenceValue = waveManager;
        serialized.FindProperty("sceneTransitionService").objectReferenceValue = sceneTransitionService;
        serialized.FindProperty("endingSceneName").stringValue = EndingSceneName;
        serialized.ApplyModifiedPropertiesWithoutUndo();

        EditorUtility.SetDirty(transition);
        EditorSceneManager.MarkSceneDirty(scene);
        Require(EditorSceneManager.SaveScene(scene, FinalStageScenePath), $"Failed to save scene: {FinalStageScenePath}");

        Debug.Log("FINAL_STAGE_ENDING_TRANSITION_SETUP_COMPLETE");
    }

    public static void RunBatch()
    {
        WireFinalStageEndingTransition();
        WireFinalStageEndingTransition();

        Scene scene = EditorSceneManager.OpenScene(FinalStageScenePath, OpenSceneMode.Single);
        FinalStageEndingTransition[] all = FindAllInScene<FinalStageEndingTransition>(scene);
        Require(all.Length == 1, $"{FinalStageScenePath} must contain exactly one FinalStageEndingTransition; found {all.Length}.");

        SerializedObject serialized = new SerializedObject(all[0]);
        Require(serialized.FindProperty("waveManager").objectReferenceValue != null,
            "FinalStageEndingTransition.waveManager reference is missing.");
        Require(serialized.FindProperty("sceneTransitionService").objectReferenceValue != null,
            "FinalStageEndingTransition.sceneTransitionService reference is missing.");
        Require(serialized.FindProperty("endingSceneName").stringValue == EndingSceneName,
            $"FinalStageEndingTransition.endingSceneName must be '{EndingSceneName}'.");

        Debug.Log("FINAL_STAGE_ENDING_TRANSITION_IDEMPOTENCE_PASSED");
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
