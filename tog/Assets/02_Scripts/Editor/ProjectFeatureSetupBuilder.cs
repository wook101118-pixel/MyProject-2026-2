#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public static class ProjectFeatureSetupBuilder
{
    [MenuItem("Tools/Tower of Guardians/Setup Requested Feature Set")]
    public static void RunBatch()
    {
        MainMenuSceneBuilder.CreateMainMenuSceneAsset();
        StageSelectSceneBuilder.CreateStageSelectSceneAsset();
        GameplayExpansionSetupBuilder.Setup();
        WaveIntermissionSetupBuilder.SetupFirstStage();
        StageSelectSceneBuilder.ConfigureBuildSettings();
        AssetDatabase.SaveAssets();
        Debug.Log("PROJECT_FEATURE_SET_SETUP_COMPLETE");
    }
}
#endif
