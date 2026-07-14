#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using _02_Scripts._03_Manager;

public static class StageSequentialSelectionSceneConfigurator
{
    private const string StageSelectScenePath = "Assets/01_Scenes/StageSelectScene.unity";
    private const string FirstStageScenePath = "Assets/01_Scenes/FirstStage.unity";
    private const string SecondStageScenePath = "Assets/01_Scenes/SecondStage.unity";
    private const string ThirdStageScenePath = "Assets/01_Scenes/ThirdStage.unity";
    private const string InputActionsPath = "Assets/InputSystem_Actions.inputactions";
    private const string KoreanFontPath = "Assets/09_font/MyKoreanFont.asset";

    private static readonly LandDefinition[] LandDefinitions =
    {
        new LandDefinition("stage-1", "Stage1Land", new[] { 0 }),
        new LandDefinition("stage-2", "Stage2Land", new[] { 24 }),
        new LandDefinition("stage-3", "Stage3Land", new[] { 16 })
    };

    [MenuItem("Tools/Tower of Guardians/Configure Sequential Stage Selection")]
    public static void Configure()
    {
        ConfigureStageSelectScene();
        ConfigureFirstStageCompletion();
        ConfigureSecondStageCompletion();
        ConfigureThirdStageCompletion();
        AssetDatabase.SaveAssets();
        Debug.Log("STAGE_SEQUENTIAL_SELECTION_CONFIGURATION_COMPLETE");
    }

    public static void RunBatch()
    {
        Configure();
    }

    private static void ConfigureStageSelectScene()
    {
        Scene scene = EditorSceneManager.OpenScene(StageSelectScenePath, OpenSceneMode.Single);
        Tilemap tilemap = FindInScene<Tilemap>(scene);
        Camera camera = FindInScene<Camera>(scene);
        StageSelectView view = FindInScene<StageSelectView>(scene, true);
        StageSelectController controller = FindInScene<StageSelectController>(scene, true);
        SceneTransitionService transition = FindInScene<SceneTransitionService>(scene, true);
        GameCursorController cursor = camera != null ? camera.GetComponent<GameCursorController>() : null;

        Require(tilemap, "Grid/Tilemap");
        Require(camera, "MainCamera");
        Require(view, nameof(StageSelectView));
        Require(controller, nameof(StageSelectController));
        Require(transition, nameof(SceneTransitionService));
        Require(cursor, nameof(GameCursorController));

        Canvas canvas = view.GetComponent<Canvas>();
        Require(canvas, "StageSelectRoot Canvas");
        RectTransform canvasRect = canvas.transform as RectTransform;
        canvas.gameObject.SetActive(true);
        canvasRect.localScale = Vector3.one;

        SetNamedChildActive(canvas.transform, "Background", false);
        SetNamedChildActive(canvas.transform, "FirstStageButton", false);
        SetNamedChildActive(canvas.transform, "SecondStageButton", false);

        Button backButton = FindNamedComponentInChildren<Button>(canvas.transform, "BackButton");
        CanvasGroup fadeOverlay = FindNamedComponentInChildren<CanvasGroup>(canvas.transform, "SceneFadeOverlay");
        Require(backButton, "BackButton");
        Require(fadeOverlay, "SceneFadeOverlay");

        StageLandTarget[] targets = CreateLandTargets(tilemap);
        StageLandInputReader inputReader = GetOrAddComponent<StageLandInputReader>(controller.gameObject);
        InputActionAsset actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);
        Require(actions, InputActionsPath);
        InputActionReference point = FindReference(actions, "UI/Point");
        InputActionReference click = FindReference(actions, "UI/Click");
        InputActionReference cancel = FindReference(actions, "UI/Cancel");

        SetObject(inputReader, "targetCamera", camera);
        SetObjectArray(inputReader, "landTargets", targets);
        SetObject(inputReader, "pointerPositionAction", point);
        SetObject(inputReader, "clickAction", click);

        ConfigureEventSystem(scene, actions, point, click, backButton.gameObject);
        CreateTooltip(canvas.transform, out RectTransform tooltipRoot, out TMP_Text tooltipText);
        CreateEntryConfirmation(
            canvas.transform,
            out CanvasGroup confirmationRoot,
            out TMP_Text confirmationMessage,
            out Button confirmButton,
            out Button cancelButton);
        fadeOverlay.transform.SetAsLastSibling();

        SetObject(view, "landInputReader", inputReader);
        SetObject(view, "canvas", canvas);
        SetObject(view, "tooltipRoot", tooltipRoot);
        SetObject(view, "tooltipText", tooltipText);
        SetObject(view, "cursorController", cursor);
        SetObject(view, "backButton", backButton);
        SetObject(view, "cancelAction", cancel);
        SetObject(view, "confirmationRoot", confirmationRoot);
        SetObject(view, "confirmationMessage", confirmationMessage);
        SetObject(view, "confirmButton", confirmButton);
        SetObject(view, "cancelButton", cancelButton);

        EditorUtility.SetDirty(view);
        EditorUtility.SetDirty(inputReader);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static StageLandTarget[] CreateLandTargets(Tilemap tilemap)
    {
        Transform grid = tilemap.transform.parent;
        Require(grid, "Grid");
        Transform areaRoot = grid.Find("StageLandClickAreas");
        if (areaRoot == null)
        {
            areaRoot = new GameObject("StageLandClickAreas").transform;
            areaRoot.SetParent(grid, false);
        }

        Transform tutorialLand = areaRoot.Find("TutorialLand");
        if (tutorialLand != null)
        {
            tutorialLand.gameObject.SetActive(false);
        }

        Dictionary<int, TileBase> tilesBySpriteNumber = BuildTileLookup();
        StageLandTarget[] targets = new StageLandTarget[LandDefinitions.Length];
        for (int i = 0; i < LandDefinitions.Length; i++)
        {
            LandDefinition definition = LandDefinitions[i];
            HashSet<TileBase> stageTiles = new HashSet<TileBase>();
            for (int j = 0; j < definition.spriteNumbers.Length; j++)
            {
                if (tilesBySpriteNumber.TryGetValue(definition.spriteNumbers[j], out TileBase tile))
                {
                    stageTiles.Add(tile);
                }
            }

            List<Vector2> points = CollectCellCenters(tilemap, areaRoot, stageTiles, definition.stageId);
            Vector2[] hull = BuildExpandedHull(points, 0.58f);
            Transform existing = areaRoot.Find(definition.objectName);
            GameObject targetObject = existing != null ? existing.gameObject : new GameObject(definition.objectName);
            targetObject.transform.SetParent(areaRoot, false);
            PolygonCollider2D collider = GetOrAddComponent<PolygonCollider2D>(targetObject);
            collider.isTrigger = true;
            collider.pathCount = 1;
            collider.SetPath(0, hull);
            StageLandTarget target = GetOrAddComponent<StageLandTarget>(targetObject);
            SetString(target, "stageId", definition.stageId);
            SetObject(target, "hitArea", collider);
            targets[i] = target;
        }

        return targets;
    }

    private static Dictionary<int, TileBase> BuildTileLookup()
    {
        Dictionary<int, TileBase> result = new Dictionary<int, TileBase>();
        for (int number = 0; number <= 40; number++)
        {
            string[] paths =
            {
                $"Assets/03_Assets/Map/HexagonMapTIles/fantasyhextiles_v3_borderless_{number}.asset",
                $"Assets/03_Assets/Map/HexagonMapTIles/fantasyhextiles_v3_{number}.asset",
                $"Assets/04_TileMaps/HexagonMap/fantasyhextiles_v3_{number}.asset",
                $"Assets/03_Assets/Map/fantasyhextiles_v3_{number}.asset"
            };

            for (int i = 0; i < paths.Length; i++)
            {
                TileBase tile = AssetDatabase.LoadAssetAtPath<TileBase>(paths[i]);
                if (tile != null && result.ContainsKey(number) == false)
                {
                    result[number] = tile;
                }
            }
        }

        return result;
    }

    private static List<Vector2> CollectCellCenters(
        Tilemap tilemap,
        Transform areaRoot,
        HashSet<TileBase> stageTiles,
        string stageId)
    {
        List<Vector2> points = new List<Vector2>();
        foreach (Vector3Int position in tilemap.cellBounds.allPositionsWithin)
        {
            TileBase tile = tilemap.GetTile(position);
            if (tile != null && stageTiles.Contains(tile))
            {
                Vector3 local = areaRoot.InverseTransformPoint(tilemap.GetCellCenterWorld(position));
                points.Add(local);
            }
        }

        if (points.Count < 3)
        {
            throw new InvalidOperationException($"Could not derive a collider for Stage ID '{stageId}'. Found {points.Count} matching cells.");
        }

        return points;
    }

    private static Vector2[] BuildExpandedHull(List<Vector2> points, float expansion)
    {
        List<Vector2> sorted = points.Distinct().OrderBy(point => point.x).ThenBy(point => point.y).ToList();
        List<Vector2> hull = new List<Vector2>();
        for (int i = 0; i < sorted.Count; i++)
        {
            while (hull.Count >= 2 && Cross(hull[hull.Count - 2], hull[hull.Count - 1], sorted[i]) <= 0f)
            {
                hull.RemoveAt(hull.Count - 1);
            }
            hull.Add(sorted[i]);
        }

        int lowerCount = hull.Count;
        for (int i = sorted.Count - 2; i >= 0; i--)
        {
            while (hull.Count > lowerCount && Cross(hull[hull.Count - 2], hull[hull.Count - 1], sorted[i]) <= 0f)
            {
                hull.RemoveAt(hull.Count - 1);
            }
            hull.Add(sorted[i]);
        }

        hull.RemoveAt(hull.Count - 1);
        Vector2 center = Vector2.zero;
        for (int i = 0; i < hull.Count; i++) center += hull[i];
        center /= hull.Count;
        for (int i = 0; i < hull.Count; i++)
        {
            Vector2 direction = (hull[i] - center).normalized;
            hull[i] += direction * expansion;
        }

        return hull.ToArray();
    }

    private static float Cross(Vector2 origin, Vector2 a, Vector2 b)
    {
        return (a.x - origin.x) * (b.y - origin.y) - (a.y - origin.y) * (b.x - origin.x);
    }

    private static void CreateTooltip(Transform parent, out RectTransform tooltipRoot, out TMP_Text tooltipText)
    {
        Transform existing = parent.Find("StageTooltip");
        if (existing != null)
        {
            UnityEngine.Object.DestroyImmediate(existing.gameObject);
        }

        GameObject root = new GameObject("StageTooltip", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        root.transform.SetParent(parent, false);
        tooltipRoot = root.GetComponent<RectTransform>();
        tooltipRoot.anchorMin = new Vector2(0.5f, 0.5f);
        tooltipRoot.anchorMax = new Vector2(0.5f, 0.5f);
        tooltipRoot.pivot = new Vector2(0f, 1f);
        tooltipRoot.sizeDelta = new Vector2(430f, 108f);
        Image background = root.GetComponent<Image>();
        background.color = new Color(0.035f, 0.055f, 0.08f, 0.94f);
        background.raycastTarget = false;

        GameObject textObject = new GameObject("TooltipText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(root.transform, false);
        tooltipText = textObject.GetComponent<TMP_Text>();
        tooltipText.text = string.Empty;
        tooltipText.fontSize = 25f;
        tooltipText.color = Color.white;
        tooltipText.alignment = TextAlignmentOptions.Center;
        tooltipText.raycastTarget = false;
        TMP_FontAsset koreanFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(KoreanFontPath);
        if (koreanFont != null) tooltipText.font = koreanFont;
        RectTransform textRect = tooltipText.rectTransform;
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(12f, 10f);
        textRect.offsetMax = new Vector2(-12f, -10f);
        root.SetActive(false);
    }

    private static void CreateEntryConfirmation(
        Transform parent,
        out CanvasGroup confirmationRoot,
        out TMP_Text confirmationMessage,
        out Button confirmButton,
        out Button cancelButton)
    {
        Transform existing = parent.Find("StageEntryConfirmation");
        if (existing != null)
        {
            UnityEngine.Object.DestroyImmediate(existing.gameObject);
        }

        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(KoreanFontPath);
        Require(font, KoreanFontPath);

        GameObject root = new GameObject("StageEntryConfirmation", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup));
        root.layer = LayerMask.NameToLayer("UI");
        root.transform.SetParent(parent, false);
        RectTransform rootRect = root.GetComponent<RectTransform>();
        rootRect.anchorMin = Vector2.zero;
        rootRect.anchorMax = Vector2.one;
        rootRect.offsetMin = Vector2.zero;
        rootRect.offsetMax = Vector2.zero;
        root.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.72f);
        confirmationRoot = root.GetComponent<CanvasGroup>();

        GameObject panel = new GameObject("Panel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        panel.layer = root.layer;
        panel.transform.SetParent(root.transform, false);
        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = panelRect.anchorMax = panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(780f, 360f);
        panel.GetComponent<Image>().color = new Color(0.035f, 0.055f, 0.09f, 0.98f);

        GameObject messageObject = new GameObject("Message", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        messageObject.layer = root.layer;
        messageObject.transform.SetParent(panel.transform, false);
        confirmationMessage = messageObject.GetComponent<TextMeshProUGUI>();
        confirmationMessage.font = font;
        confirmationMessage.fontSize = 32f;
        confirmationMessage.color = Color.white;
        confirmationMessage.alignment = TextAlignmentOptions.Center;
        confirmationMessage.raycastTarget = false;
        RectTransform messageRect = confirmationMessage.rectTransform;
        messageRect.anchorMin = messageRect.anchorMax = messageRect.pivot = new Vector2(0.5f, 0.5f);
        messageRect.anchoredPosition = new Vector2(0f, 72f);
        messageRect.sizeDelta = new Vector2(700f, 120f);

        confirmButton = CreateModalButton("ConfirmButton", panel.transform, "예", font, new Vector2(-135f, -82f));
        cancelButton = CreateModalButton("CancelButton", panel.transform, "아니오", font, new Vector2(135f, -82f));

        confirmationRoot.alpha = 0f;
        confirmationRoot.interactable = false;
        confirmationRoot.blocksRaycasts = false;
        root.SetActive(false);
    }

    private static Button CreateModalButton(
        string name,
        Transform parent,
        string label,
        TMP_FontAsset font,
        Vector2 position)
    {
        GameObject buttonObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        buttonObject.layer = LayerMask.NameToLayer("UI");
        buttonObject.transform.SetParent(parent, false);
        RectTransform rect = buttonObject.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(220f, 68f);
        Image image = buttonObject.GetComponent<Image>();
        image.color = new Color(0.13f, 0.19f, 0.3f, 1f);
        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = image;

        GameObject labelObject = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        labelObject.layer = buttonObject.layer;
        labelObject.transform.SetParent(buttonObject.transform, false);
        TextMeshProUGUI text = labelObject.GetComponent<TextMeshProUGUI>();
        text.font = font;
        text.fontSize = 28f;
        text.color = Color.white;
        text.alignment = TextAlignmentOptions.Center;
        text.text = label;
        text.raycastTarget = false;
        RectTransform labelRect = text.rectTransform;
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = Vector2.zero;
        labelRect.offsetMax = Vector2.zero;
        return button;
    }

    private static void ConfigureEventSystem(
        Scene scene,
        InputActionAsset actions,
        InputActionReference point,
        InputActionReference click,
        GameObject firstSelected)
    {
        EventSystem eventSystem = FindInScene<EventSystem>(scene, true);
        InputSystemUIInputModule module = FindInScene<InputSystemUIInputModule>(scene, true);
        Require(eventSystem, nameof(EventSystem));
        Require(module, nameof(InputSystemUIInputModule));
        module.actionsAsset = actions;
        module.point = point;
        module.leftClick = click;
        eventSystem.firstSelectedGameObject = firstSelected;
        EditorUtility.SetDirty(module);
        EditorUtility.SetDirty(eventSystem);
    }

    private static void ConfigureFirstStageCompletion()
    {
        ConfigureStageCompletion(FirstStageScenePath, "stage-1");
    }

    private static void ConfigureSecondStageCompletion()
    {
        ConfigureStageCompletion(SecondStageScenePath, "stage-2");
    }

    private static void ConfigureThirdStageCompletion()
    {
        ConfigureStageCompletion(ThirdStageScenePath, "stage-3");
    }

    private static void ConfigureStageCompletion(string scenePath, string stageId)
    {
        Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        WaveManager waveManager = FindInScene<WaveManager>(scene, true);
        Require(waveManager, nameof(WaveManager));
        StageCompletionRecorder recorder = GetOrAddComponent<StageCompletionRecorder>(waveManager.gameObject);
        SetString(recorder, "stageId", stageId);
        SetObject(recorder, "waveManager", waveManager);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static InputActionReference FindReference(InputActionAsset asset, string actionPath)
    {
        InputAction action = asset.FindAction(actionPath, true);
        InputActionReference reference = AssetDatabase.LoadAllAssetsAtPath(InputActionsPath)
            .OfType<InputActionReference>()
            .FirstOrDefault(value => value.action != null && value.action.id == action.id);
        if (reference == null)
        {
            throw new InvalidOperationException($"Missing InputActionReference for {actionPath}");
        }
        return reference;
    }

    private static T FindInScene<T>(Scene scene, bool includeInactive = false) where T : Component
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            T result = root.GetComponentInChildren<T>(includeInactive);
            if (result != null) return result;
        }
        return null;
    }

    private static T FindNamedComponentInChildren<T>(Transform parent, string objectName) where T : Component
    {
        return parent.GetComponentsInChildren<T>(true).FirstOrDefault(value => value.name == objectName);
    }

    private static void SetNamedChildActive(Transform parent, string objectName, bool active)
    {
        Transform child = parent.GetComponentsInChildren<Transform>(true).FirstOrDefault(value => value.name == objectName);
        if (child != null) child.gameObject.SetActive(active);
    }

    private static T GetOrAddComponent<T>(GameObject gameObject) where T : Component
    {
        T component = gameObject.GetComponent<T>();
        return component != null ? component : gameObject.AddComponent<T>();
    }

    private static void SetObject(UnityEngine.Object target, string propertyName, UnityEngine.Object value)
    {
        SerializedObject serialized = new SerializedObject(target);
        serialized.FindProperty(propertyName).objectReferenceValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetObjectArray<T>(UnityEngine.Object target, string propertyName, T[] values) where T : UnityEngine.Object
    {
        SerializedObject serialized = new SerializedObject(target);
        SerializedProperty property = serialized.FindProperty(propertyName);
        property.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetString(UnityEngine.Object target, string propertyName, string value)
    {
        SerializedObject serialized = new SerializedObject(target);
        serialized.FindProperty(propertyName).stringValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void Require(UnityEngine.Object value, string description)
    {
        if (value == null) throw new MissingReferenceException($"Missing required stage-selection reference: {description}");
    }

    private sealed class LandDefinition
    {
        public readonly string stageId;
        public readonly string objectName;
        public readonly int[] spriteNumbers;

        public LandDefinition(string stageId, string objectName, int[] spriteNumbers)
        {
            this.stageId = stageId;
            this.objectName = objectName;
            this.spriteNumbers = spriteNumbers;
        }
    }
}
#endif
