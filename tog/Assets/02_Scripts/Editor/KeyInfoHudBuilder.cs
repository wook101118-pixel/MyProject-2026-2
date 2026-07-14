#if UNITY_EDITOR
using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class KeyInfoHudBuilder
{
    private const string InputActionsPath = "Assets/InputSystem_Actions.inputactions";
    private const string KoreanFontPath = "Assets/09_font/MyKoreanFont.asset";
    private const string KeyHudObjectName = "KeyHUD";
    private const string WindowObjectName = "KeyInfoWindow";

    // Same colors/font as CommonSettingsPrefabBuilder so the look matches the settings window.
    private static readonly Color PanelColor = new Color(0.025f, 0.035f, 0.055f, 0.96f);
    private static readonly Color BackdropColor = new Color(0f, 0f, 0f, 0.55f);
    private static readonly Color ButtonColor = new Color(0.12f, 0.24f, 0.36f, 0.95f);
    private static readonly Color KeyValueColor = new Color(1f, 0.85f, 0.4f, 1f);
    // Matches the manually-placed KeyHUD button in FirstStage.
    private static readonly Color KeyHudColor = new Color(0.08f, 0.1f, 0.16f, 0.9f);

    private static readonly (string action, string label)[] InfoRows =
    {
        ("TowerSlot1", "타워 슬롯 1"),
        ("TowerSlot2", "타워 슬롯 2"),
        ("TowerSlot3", "타워 슬롯 3"),
        ("CycleSpeed", "게임 속도 변경"),
        ("SkillSlot1", "스킬 슬롯 1"),
        ("SkillSlot2", "스킬 슬롯 2"),
        ("SkillSlot3", "스킬 슬롯 3"),
        ("SkillSlot4", "스킬 슬롯 4")
    };

    private static readonly string[] StageScenePaths =
    {
        "Assets/01_Scenes/FirstStage.unity",
        "Assets/01_Scenes/SecondStage.unity",
        "Assets/01_Scenes/ThirdStage.unity"
    };

    [MenuItem("Tools/Stage Systems/Setup Key Info HUD")]
    public static void SetupKeyInfoHud()
    {
        for (int i = 0; i < StageScenePaths.Length; i++)
        {
            SetupForScene(StageScenePaths[i]);
        }

        AssetDatabase.SaveAssets();
        Debug.Log("KEY_INFO_HUD_SETUP_COMPLETE");
    }

    private static void SetupForScene(string scenePath)
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath) == null)
        {
            Debug.LogWarning($"Scene not found, skipped: {scenePath}");
            return;
        }

        Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        Canvas canvas = FindHudCanvas(scene);
        if (canvas == null)
        {
            Debug.LogWarning($"{scenePath} has no HUD Canvas; KeyInfo HUD skipped.");
            return;
        }

        GameCursorController cursorController = FindInScene<GameCursorController>(scene);
        StageEscapeCoordinator coordinator = FindInScene<StageEscapeCoordinator>(scene);
        KeyInfoWindow window = Build(canvas.transform, cursorController);
        if (window != null && coordinator != null)
        {
            SetObject(coordinator, "keyInfoWindow", window);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, scenePath);
    }

    /// <summary>
    /// Builds (or rebuilds) the read-only key-info window styled like the settings window and wires
    /// the existing "KeyHUD" button to open it. Returns null when the canvas has no KeyHUD button.
    /// </summary>
    public static KeyInfoWindow Build(Transform canvas, GameCursorController cursorController)
    {
        Button openButton = FindKeyHudButton(canvas) ?? CreateKeyHudButton(canvas, cursorController);

        InputActionAsset actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);
        if (actions == null) throw new InvalidOperationException($"Missing InputActionAsset: {InputActionsPath}");

        DestroyChildIfPresent(canvas, WindowObjectName);

        // Root stays active and hosts the controller; the CanvasGroup lives on a child
        // ("Window") that gets toggled, mirroring CommonSettingsWindow's structure.
        GameObject root = CreateUiObject(WindowObjectName, canvas);
        Stretch(root.GetComponent<RectTransform>());
        KeyInfoWindow window = root.AddComponent<KeyInfoWindow>();

        GameObject windowObject = CreateUiObject("Window", root.transform);
        Stretch(windowObject.GetComponent<RectTransform>());
        CanvasGroup canvasGroup = windowObject.AddComponent<CanvasGroup>();

        Image backdrop = CreateImage("Backdrop", windowObject.transform, BackdropColor);
        Stretch(backdrop.rectTransform);
        Button backdropButton = backdrop.gameObject.AddComponent<Button>();
        backdropButton.targetGraphic = backdrop;
        backdrop.raycastTarget = true;

        Image panel = CreateImage("Panel", windowObject.transform, PanelColor);
        SetRect(panel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(620f, 660f));
        panel.raycastTarget = true;

        TMP_Text title = CreateText("Title", panel.transform, "단축키 안내", 40f, TextAlignmentOptions.Center);
        SetRect(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -20f), new Vector2(560f, 60f));

        KeyInfoRowRefs[] rowRefs = new KeyInfoRowRefs[InfoRows.Length];
        for (int i = 0; i < InfoRows.Length; i++)
        {
            InputActionReference reference = FindReference(actions, InfoRows[i].action);
            rowRefs[i] = CreateRow(panel.transform, InfoRows[i].label, reference, -110f - i * 54f);
        }

        Button close = CreateButton(panel.transform, "CloseButton", "닫기", new Vector2(0f, 42f), new Vector2(200f, 56f));
        ConfigureButtonCursor(close.gameObject, cursorController);

        SetObject(window, "window", canvasGroup);
        SetObject(window, "openButton", openButton);
        SetObject(window, "closeButton", close);
        SetObject(window, "backdropButton", backdropButton);
        SetObject(window, "cancelAction", null);
        SetBool(window, "handleCancelAction", false);
        WriteRows(window, rowRefs);

        return window;
    }

    private sealed class KeyInfoRowRefs
    {
        public InputActionReference Action;
        public string BindingId;
        public TMP_Text BindingText;
    }

    private static KeyInfoRowRefs CreateRow(Transform parent, string label, InputActionReference reference, float y)
    {
        GameObject row = CreateUiObject(reference.action.name + "Row", parent);
        SetRect(row.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, y), new Vector2(-72f, 46f));

        TMP_Text name = CreateText("Name", row.transform, label, 24f, TextAlignmentOptions.Left);
        SetRect(name.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
            Vector2.zero, new Vector2(320f, 44f));

        TMP_Text binding = CreateText("Binding", row.transform, string.Empty, 24f, TextAlignmentOptions.Right);
        binding.color = KeyValueColor;
        SetRect(binding.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
            Vector2.zero, new Vector2(260f, 44f));

        return new KeyInfoRowRefs
        {
            Action = reference,
            BindingId = reference.action.bindings[0].id.ToString(),
            BindingText = binding
        };
    }

    private static void WriteRows(KeyInfoWindow window, KeyInfoRowRefs[] rowRefs)
    {
        SerializedObject serialized = new SerializedObject(window);
        SerializedProperty rows = serialized.FindProperty("rows");
        rows.arraySize = rowRefs.Length;
        for (int i = 0; i < rowRefs.Length; i++)
        {
            SerializedProperty element = rows.GetArrayElementAtIndex(i);
            element.FindPropertyRelative("action").objectReferenceValue = rowRefs[i].Action;
            element.FindPropertyRelative("bindingId").stringValue = rowRefs[i].BindingId;
            element.FindPropertyRelative("bindingText").objectReferenceValue = rowRefs[i].BindingText;
        }

        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static Button FindKeyHudButton(Transform canvas)
    {
        return canvas.GetComponentsInChildren<Button>(true)
            .FirstOrDefault(button => button.name == KeyHudObjectName);
    }

    // Creates a KeyHUD button identical to the one hand-placed in FirstStage (top-right,
    // just below the GameSpeedHUD) so scenes without one still get the same look.
    private static Button CreateKeyHudButton(Transform canvas, GameCursorController cursorController)
    {
        Image image = CreateImage(KeyHudObjectName, canvas, KeyHudColor);
        SetRect(image.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f),
            new Vector2(-80f, -83.6f), new Vector2(110f, 26f));
        image.raycastTarget = true;
        Button button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;

        TMP_Text label = CreateText("KeyLabel", image.transform, "단축키", 28f, TextAlignmentOptions.Center);
        Stretch(label.rectTransform, 4f);

        ConfigureButtonCursor(image.gameObject, cursorController);
        Debug.Log($"Created '{KeyHudObjectName}' button under {canvas.name}.");
        return button;
    }

    private static InputActionReference FindReference(InputActionAsset asset, string actionName)
    {
        InputAction action = asset.FindAction("StageControls/" + actionName, true);
        InputActionReference reference = AssetDatabase.LoadAllAssetsAtPath(InputActionsPath)
            .OfType<InputActionReference>()
            .FirstOrDefault(value => value.action != null && value.action.id == action.id);
        if (reference == null) throw new InvalidOperationException($"Missing InputActionReference for {actionName}");
        return reference;
    }

    private static Button CreateButton(Transform parent, string name, string label, Vector2 position, Vector2 size)
    {
        Image image = CreateImage(name, parent, ButtonColor);
        SetRect(image.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), position, size);
        image.raycastTarget = true;
        Button button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        TMP_Text text = CreateText("Label", image.transform, label, 22f, TextAlignmentOptions.Center);
        Stretch(text.rectTransform, 4f);
        return button;
    }

    private static void ConfigureButtonCursor(GameObject buttonObject, GameCursorController cursorController)
    {
        if (cursorController == null) return;
        UIButtonCursorHover hover = buttonObject.GetComponent<UIButtonCursorHover>() ?? buttonObject.AddComponent<UIButtonCursorHover>();
        SetObject(hover, "cursorController", cursorController);
    }

    private static Canvas FindHudCanvas(Scene scene)
    {
        Canvas[] canvases = FindAllInScene<Canvas>(scene);
        return canvases.FirstOrDefault(canvas => canvas.name == "Canvas") ??
               canvases.FirstOrDefault(canvas => canvas.renderMode == RenderMode.ScreenSpaceOverlay) ??
               canvases.FirstOrDefault();
    }

    private static T FindInScene<T>(Scene scene) where T : Component
    {
        return FindAllInScene<T>(scene).FirstOrDefault();
    }

    private static T[] FindAllInScene<T>(Scene scene) where T : Component
    {
        return UnityEngine.Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Where(component => component != null && component.gameObject.scene == scene)
            .ToArray();
    }

    private static GameObject CreateUiObject(string name, Transform parent)
    {
        GameObject result = new GameObject(name, typeof(RectTransform));
        result.layer = 5;
        if (parent != null) result.transform.SetParent(parent, false);
        return result;
    }

    private static Image CreateImage(string name, Transform parent, Color color)
    {
        GameObject result = CreateUiObject(name, parent);
        Image image = result.AddComponent<Image>();
        image.color = color;
        return image;
    }

    private static TMP_Text CreateText(string name, Transform parent, string value, float size, TextAlignmentOptions alignment)
    {
        GameObject result = CreateUiObject(name, parent);
        TextMeshProUGUI text = result.AddComponent<TextMeshProUGUI>();
        text.text = value;
        text.fontSize = size;
        text.alignment = alignment;
        text.color = Color.white;
        text.raycastTarget = false;
        TMP_FontAsset koreanFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(KoreanFontPath);
        if (koreanFont != null) text.font = koreanFont;
        return text;
    }

    private static void SetRect(RectTransform rect, Vector2 min, Vector2 max, Vector2 pivot, Vector2 position, Vector2 size)
    {
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private static void Stretch(RectTransform rect, float inset = 0f)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(inset, inset);
        rect.offsetMax = new Vector2(-inset, -inset);
    }

    private static void DestroyChildIfPresent(Transform parent, string childName)
    {
        Transform existing = parent.Find(childName);
        if (existing != null) UnityEngine.Object.DestroyImmediate(existing.gameObject);
    }

    private static void SetObject(UnityEngine.Object target, string property, UnityEngine.Object value)
    {
        if (target == null) return;
        SerializedObject serialized = new SerializedObject(target);
        SerializedProperty serializedProperty = serialized.FindProperty(property);
        if (serializedProperty == null)
        {
            Debug.LogError($"Missing serialized property {target.GetType().Name}.{property}.", target);
            return;
        }

        serializedProperty.objectReferenceValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetBool(UnityEngine.Object target, string property, bool value)
    {
        SerializedObject serialized = new SerializedObject(target);
        serialized.FindProperty(property).boolValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }
}
#endif
