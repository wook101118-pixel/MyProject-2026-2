#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class MainMenuTowerImageRainSetup
{
    private const string MainMenuScenePath = "Assets/01_Scenes/MainMenu.unity";
    private static readonly string[] TowerImagePrefabPaths =
    {
        "Assets/05_Prefabs/UI/TowerImage/Archery.prefab",
        "Assets/05_Prefabs/UI/TowerImage/Barracks.prefab",
        "Assets/05_Prefabs/UI/TowerImage/Castle.prefab",
        "Assets/05_Prefabs/UI/TowerImage/House2.prefab",
        "Assets/05_Prefabs/UI/TowerImage/House3.prefab",
        "Assets/05_Prefabs/UI/TowerImage/Monastery.prefab",
        "Assets/05_Prefabs/UI/TowerImage/Tower.prefab"
    };

    static MainMenuTowerImageRainSetup()
    {
        EditorApplication.delayCall += TryConfigureOpenMainMenu;
    }

    [MenuItem("Tools/Tower of Guardians/Configure Main Menu Tower Image Rain")]
    public static void ConfigureFromMenu()
    {
        Configure(EditorSceneManager.GetActiveScene(), true);
    }

    private static void TryConfigureOpenMainMenu()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            return;
        }

        Scene scene = EditorSceneManager.GetActiveScene();
        if (scene.path != MainMenuScenePath)
        {
            return;
        }

        TowerImageSpawner existingSpawner = FindInScene<TowerImageSpawner>(scene);
        if (existingSpawner == null)
        {
            Configure(scene, true);
        }
    }

    private static void Configure(Scene scene, bool saveScene)
    {
        if (scene.IsValid() == false || scene.path != MainMenuScenePath)
        {
            Debug.LogWarning($"Open {MainMenuScenePath} before configuring tower image rain.");
            return;
        }

        GameObject spawnerObject = FindGameObject(scene, "TowerImageSpawner");
        GameObject deadZoneObject = FindGameObject(scene, "DeadZone");
        GameObject mainMenuRoot = FindGameObject(scene, "MainMenuRoot");
        Camera worldCamera = FindInScene<Camera>(scene);
        if (spawnerObject == null || deadZoneObject == null || mainMenuRoot == null || worldCamera == null)
        {
            throw new InvalidOperationException("MainMenu needs TowerImageSpawner, DeadZone, MainMenuRoot, and MainCamera before tower image rain can be configured.");
        }

        Transform[] spawnPoints = spawnerObject.transform
            .Cast<Transform>()
            .Where(value => value.name.StartsWith("Point", StringComparison.Ordinal))
            .OrderBy(value => value.position.x)
            .ToArray();
        if (spawnPoints.Length != 11)
        {
            throw new InvalidOperationException($"TowerImageSpawner needs exactly 11 Point children, but found {spawnPoints.Length}.");
        }

        GameObject[] towerPrefabs = TowerImagePrefabPaths
            .Select(AssetDatabase.LoadAssetAtPath<GameObject>)
            .ToArray();
        if (towerPrefabs.Any(value => value == null))
        {
            throw new InvalidOperationException("One or more tower image prefabs are missing.");
        }

        RectTransform visualLayer = GetOrCreateVisualLayer(mainMenuRoot.transform);
        BoxCollider2D deadZone = deadZoneObject.GetComponent<BoxCollider2D>() ?? deadZoneObject.AddComponent<BoxCollider2D>();
        deadZone.isTrigger = true;

        TowerImageSpawner spawner = spawnerObject.GetComponent<TowerImageSpawner>() ?? spawnerObject.AddComponent<TowerImageSpawner>();
        SerializedObject serializedSpawner = new SerializedObject(spawner);
        SetArray(serializedSpawner.FindProperty("spawnPoints"), spawnPoints);
        SetArray(serializedSpawner.FindProperty("towerPrefabs"), towerPrefabs);
        serializedSpawner.FindProperty("deadZone").objectReferenceValue = deadZone;
        serializedSpawner.FindProperty("worldCamera").objectReferenceValue = worldCamera;
        serializedSpawner.FindProperty("visualLayer").objectReferenceValue = visualLayer;
        serializedSpawner.ApplyModifiedPropertiesWithoutUndo();

        mainMenuRoot.SetActive(true);
        EditorUtility.SetDirty(spawnerObject);
        EditorUtility.SetDirty(deadZoneObject);
        EditorUtility.SetDirty(mainMenuRoot);
        EditorSceneManager.MarkSceneDirty(scene);
        if (saveScene)
        {
            EditorSceneManager.SaveScene(scene);
        }

        Debug.Log("MAIN_MENU_TOWER_IMAGE_RAIN_SETUP_PASSED");
    }

    private static RectTransform GetOrCreateVisualLayer(Transform mainMenuRoot)
    {
        Transform existing = mainMenuRoot.Find("TowerImageVisualLayer");
        RectTransform layer;
        if (existing != null)
        {
            layer = existing as RectTransform;
            if (layer == null)
            {
                throw new InvalidOperationException("TowerImageVisualLayer must use a RectTransform.");
            }
        }
        else
        {
            GameObject layerObject = new GameObject("TowerImageVisualLayer", typeof(RectTransform));
            layer = layerObject.GetComponent<RectTransform>();
            layer.SetParent(mainMenuRoot, false);
        }

        layer.anchorMin = Vector2.zero;
        layer.anchorMax = Vector2.one;
        layer.offsetMin = Vector2.zero;
        layer.offsetMax = Vector2.zero;
        layer.localScale = Vector3.one;

        Transform centerGlow = mainMenuRoot.Find("CenterGlow");
        layer.SetSiblingIndex(centerGlow != null ? centerGlow.GetSiblingIndex() + 1 : 1);
        return layer;
    }

    private static GameObject FindGameObject(Scene scene, string objectName)
    {
        return scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
            .FirstOrDefault(value => value.name == objectName)
            ?.gameObject;
    }

    private static T FindInScene<T>(Scene scene) where T : Component
    {
        return scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<T>(true))
            .FirstOrDefault();
    }

    private static void SetArray<T>(SerializedProperty property, T[] values) where T : UnityEngine.Object
    {
        property.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++)
        {
            property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }
    }
}
#endif
