#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using _02_Scripts._03_Manager;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class StageDefeatResultPrefabBuilder
{
    public const string PrefabPath = "Assets/05_Prefabs/UI/StageDefeatResult.prefab";
    private const string KoreanFontPath = "Assets/09_font/MyKoreanFont.asset";

    private static readonly string[] StageScenePaths =
    {
        "Assets/01_Scenes/FirstStage.unity",
        "Assets/01_Scenes/SecondStage.unity",
        "Assets/01_Scenes/ThirdStage.unity"
    };

    [MenuItem("Tools/Stage Systems/Add Defeat Result To All Stages")]
    public static void AddDefeatResultToAllStages()
    {
        CreateOrUpdatePrefab();

        foreach (string scenePath in StageScenePaths)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath) == null)
            {
                Debug.LogWarning($"Stage scene not found, skipped: {scenePath}");
                continue;
            }

            ConfigureSceneDefeatResult(scenePath);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("STAGE_DEFEAT_RESULT_SETUP_COMPLETE");
    }

    public static void RunBatch() => AddDefeatResultToAllStages();

    private static void ConfigureSceneDefeatResult(string scenePath)
    {
        Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

        WaveManager waveManager = FindInScene<WaveManager>(scene);
        GameTimeController timeController = FindInScene<GameTimeController>(scene);
        SceneTransitionService transitionService = FindInScene<SceneTransitionService>(scene);
        GameCursorController cursorController = FindInScene<GameCursorController>(scene);
        StageEscapeCoordinator coordinator = FindInScene<StageEscapeCoordinator>(scene);

        // Parent the defeat panel on the same HUD canvas the victory panel already uses, so it
        // shares the exact rendering/sibling context. Fall back to the first overlay Canvas.
        StageVictoryResultPresenter victory = FindInScene<StageVictoryResultPresenter>(scene);
        Transform canvas = victory != null
            ? victory.transform.parent
            : FindInScene<Canvas>(scene)?.transform;

        if (canvas == null || waveManager == null || timeController == null || transitionService == null)
        {
            Debug.LogWarning(
                $"{scenePath} is missing a HUD canvas / WaveManager / GameTimeController / SceneTransitionService; defeat result skipped.");
            return;
        }

        DestroyChildIfPresent(canvas, "StageDefeatResult");
        StageDefeatResultPresenter presenter = Instantiate(
            canvas, waveManager, timeController, transitionService, cursorController);

        if (coordinator != null)
        {
            SetObject(coordinator, "defeatResultPresenter", presenter);
        }

        // Keep the scene fade overlay on top of every result panel while it fades.
        CanvasGroup fadeOverlay = canvas.GetComponentsInChildren<CanvasGroup>(true)
            .FirstOrDefault(candidate => candidate.name == "SceneFadeOverlay");
        if (fadeOverlay != null)
        {
            fadeOverlay.transform.SetAsLastSibling();
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, scenePath);
    }

    public static void CreateOrUpdatePrefab()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(PrefabPath));
        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(KoreanFontPath);
        if (font == null)
        {
            throw new InvalidOperationException($"Missing Korean TMP font: {KoreanFontPath}");
        }

        GameObject root = CreateUiObject("StageDefeatResult", null);
        Stretch(root.GetComponent<RectTransform>(), 0f);
        Image blocker = root.AddComponent<Image>();
        blocker.color = new Color(0f, 0f, 0f, 0.78f);
        blocker.raycastTarget = true;
        CanvasGroup rootGroup = root.AddComponent<CanvasGroup>();
        StageDefeatResultPresenter presenter = root.AddComponent<StageDefeatResultPresenter>();

        GameObject panel = CreateUiObject("ResultPanel", root.transform);
        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = panelRect.anchorMax = panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.anchoredPosition = Vector2.zero;
        panelRect.sizeDelta = new Vector2(660f, 510f);
        Image panelImage = panel.AddComponent<Image>();
        panelImage.color = new Color(0.09f, 0.035f, 0.045f, 0.98f);

        TMP_Text title = CreateText("Title", panel.transform, "스테이지 실패", font, 46f,
            new Vector2(0f, 160f), new Vector2(580f, 90f));
        title.color = new Color(0.95f, 0.36f, 0.34f, 1f);

        Button retryButton = CreateButton("RetryButton", panel.transform, "재시도", font,
            new Vector2(0f, 45f), new Vector2(400f, 70f));
        Button stageSelectButton = CreateButton("StageSelectButton", panel.transform, "스테이지 선택", font,
            new Vector2(0f, -40f), new Vector2(400f, 70f));
        Button mainMenuButton = CreateButton("MainMenuButton", panel.transform, "메인 메뉴", font,
            new Vector2(0f, -125f), new Vector2(400f, 70f));

        SerializedObject serialized = new SerializedObject(presenter);
        serialized.FindProperty("root").objectReferenceValue = rootGroup;
        serialized.FindProperty("retryButton").objectReferenceValue = retryButton;
        serialized.FindProperty("stageSelectButton").objectReferenceValue = stageSelectButton;
        serialized.FindProperty("mainMenuButton").objectReferenceValue = mainMenuButton;
        serialized.ApplyModifiedPropertiesWithoutUndo();

        rootGroup.alpha = 0f;
        rootGroup.interactable = false;
        rootGroup.blocksRaycasts = false;

        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        UnityEngine.Object.DestroyImmediate(root);
        AssetDatabase.ImportAsset(PrefabPath, ImportAssetOptions.ForceUpdate);
    }

    public static StageDefeatResultPresenter Instantiate(
        Transform parent,
        WaveManager waveManager,
        GameTimeController timeController,
        SceneTransitionService transitionService,
        GameCursorController cursorController)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (prefab == null)
        {
            CreateOrUpdatePrefab();
            prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        }

        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        StageDefeatResultPresenter presenter = instance.GetComponent<StageDefeatResultPresenter>();
        SerializedObject serialized = new SerializedObject(presenter);
        serialized.FindProperty("waveManager").objectReferenceValue = waveManager;
        serialized.FindProperty("gameTimeController").objectReferenceValue = timeController;
        serialized.FindProperty("sceneTransitionService").objectReferenceValue = transitionService;
        serialized.ApplyModifiedPropertiesWithoutUndo();

        foreach (UIButtonCursorHover hover in instance.GetComponentsInChildren<UIButtonCursorHover>(true))
        {
            SerializedObject hoverSerialized = new SerializedObject(hover);
            hoverSerialized.FindProperty("cursorController").objectReferenceValue = cursorController;
            hoverSerialized.ApplyModifiedPropertiesWithoutUndo();
        }

        return presenter;
    }

    private static Button CreateButton(
        string name,
        Transform parent,
        string label,
        TMP_FontAsset font,
        Vector2 position,
        Vector2 size)
    {
        GameObject buttonObject = CreateUiObject(name, parent);
        RectTransform rect = buttonObject.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        Image image = buttonObject.AddComponent<Image>();
        image.color = new Color(0.22f, 0.13f, 0.16f, 1f);
        Button button = buttonObject.AddComponent<Button>();
        button.targetGraphic = image;
        ColorBlock colors = button.colors;
        colors.highlightedColor = new Color(0.4f, 0.22f, 0.26f, 1f);
        colors.pressedColor = new Color(0.15f, 0.08f, 0.1f, 1f);
        button.colors = colors;
        buttonObject.AddComponent<UIButtonCursorHover>();
        TMP_Text text = CreateText("Label", buttonObject.transform, label, font, 26f, Vector2.zero,
            size - new Vector2(20f, 12f));
        text.raycastTarget = false;
        return button;
    }

    private static TMP_Text CreateText(
        string name,
        Transform parent,
        string value,
        TMP_FontAsset font,
        float fontSize,
        Vector2 position,
        Vector2 size)
    {
        GameObject textObject = CreateUiObject(name, parent);
        RectTransform rect = textObject.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        TextMeshProUGUI text = textObject.AddComponent<TextMeshProUGUI>();
        text.text = value;
        text.font = font;
        text.fontSize = fontSize;
        text.color = Color.white;
        text.alignment = TextAlignmentOptions.Center;
        return text;
    }

    private static GameObject CreateUiObject(string name, Transform parent)
    {
        GameObject gameObject = new GameObject(name, typeof(RectTransform));
        gameObject.layer = LayerMask.NameToLayer("UI");
        if (parent != null)
        {
            gameObject.transform.SetParent(parent, false);
        }
        return gameObject;
    }

    private static void Stretch(RectTransform rect, float inset)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = new Vector2(inset, inset);
        rect.offsetMax = new Vector2(-inset, -inset);
    }

    private static T FindInScene<T>(Scene scene) where T : Component
    {
        return scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<T>(true))
            .FirstOrDefault();
    }

    private static void DestroyChildIfPresent(Transform parent, string childName)
    {
        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            Transform child = parent.GetChild(i);
            if (child.name == childName)
            {
                UnityEngine.Object.DestroyImmediate(child.gameObject);
            }
        }
    }

    private static void SetObject(UnityEngine.Object target, string property, UnityEngine.Object value)
    {
        SerializedObject serialized = new SerializedObject(target);
        SerializedProperty serializedProperty = serialized.FindProperty(property);
        if (serializedProperty == null)
        {
            Debug.LogWarning($"{target.GetType().Name} has no serialized property '{property}'.", target);
            return;
        }

        serializedProperty.objectReferenceValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }
}
#endif
