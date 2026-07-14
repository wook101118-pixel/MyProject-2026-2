#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public static class CommonSettingsPrefabBuilder
{
    public const string PrefabPath = "Assets/05_Prefabs/UI/CommonSettingsWindow.prefab";
    private const string InputActionsPath = "Assets/InputSystem_Actions.inputactions";
    private const string AudioPrefabPath = "Assets/05_Prefabs/Audio/GameAudioService.prefab";
    private const string KoreanFontPath = "Assets/09_font/MyKoreanFont.asset";

    private static readonly (string action, string label)[] RebindRows =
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

    public static GameObject CreateOrUpdatePrefab()
    {
        EnsureFolder("Assets/05_Prefabs/UI");
        InputActionAsset actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);
        if (actions == null) throw new InvalidOperationException($"Missing InputActionAsset: {InputActionsPath}");

        GameObject root = CreateUiObject("CommonSettingsWindow", null);
        Stretch(root.GetComponent<RectTransform>());
        CommonSettingsWindow window = root.AddComponent<CommonSettingsWindow>();
        SettingsController settingsController = root.AddComponent<SettingsController>();
        InputBindingSettingsController bindingController = root.AddComponent<InputBindingSettingsController>();

        Image backdrop = CreateImage("SettingsPanel", root.transform, new Color(0.025f, 0.035f, 0.055f, 0.96f));
        Stretch(backdrop.rectTransform);
        CanvasGroup canvasGroup = backdrop.gameObject.AddComponent<CanvasGroup>();
        SettingsView view = backdrop.gameObject.AddComponent<SettingsView>();

        TMP_Text title = CreateText("Title", backdrop.transform, "설정", 46f, TextAlignmentOptions.Center);
        SetRect(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -22f), new Vector2(700f, 64f));

        GameObject left = CreateUiObject("AudioAndDisplay", backdrop.transform);
        SetRect(left.GetComponent<RectTransform>(), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(70f, 20f), new Vector2(760f, 760f));
        TMP_Text audioHeader = CreateText("AudioHeader", left.transform, "오디오", 30f, TextAlignmentOptions.Left);
        SetRect(audioHeader.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(650f, 45f));

        Slider master = CreateSlider(left.transform, "MasterSlider", "전체 음량", -60f);
        Slider bgm = CreateSlider(left.transform, "BgmSlider", "BGM", -130f);
        Slider sfx = CreateSlider(left.transform, "SfxSlider", "SFX", -200f);
        Slider ui = CreateSlider(left.transform, "UiSlider", "UI", -270f);
        Slider environment = CreateSlider(left.transform, "EnvironmentSlider", "환경음", -340f);

        TMP_Text displayHeader = CreateText("DisplayHeader", left.transform, "화면", 30f, TextAlignmentOptions.Left);
        SetRect(displayHeader.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -430f), new Vector2(650f, 45f));
        Toggle fullscreen = CreateToggle(left.transform, "FullscreenToggle", "전체 화면", -492f);
        TMP_Dropdown resolution = CreateDropdown(left.transform, -565f);

        GameObject right = CreateUiObject("KeyBindings", backdrop.transform);
        SetRect(right.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-70f, 20f), new Vector2(820f, 760f));
        TMP_Text keyHeader = CreateText("KeyHeader", right.transform, "키 설정", 30f, TextAlignmentOptions.Left);
        SetRect(keyHeader.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(700f, 45f));

        RebindActionRowView[] rows = new RebindActionRowView[RebindRows.Length];
        for (int i = 0; i < RebindRows.Length; i++)
        {
            InputActionReference reference = FindReference(actions, RebindRows[i].action);
            rows[i] = CreateRebindRow(right.transform, RebindRows[i].label, reference, -58f - i * 64f);
        }

        TMP_Text status = CreateText("StatusText", right.transform, string.Empty, 19f, TextAlignmentOptions.Left);
        status.color = new Color(1f, 0.82f, 0.35f, 1f);
        SetRect(status.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -578f), new Vector2(740f, 80f));

        Button apply = CreateButton(backdrop.transform, "ApplyButton", "적용", new Vector2(-330f, 45f), new Vector2(170f, 56f));
        Button cancel = CreateButton(backdrop.transform, "CancelButton", "취소", new Vector2(-145f, 45f), new Vector2(170f, 56f));
        Button defaults = CreateButton(backdrop.transform, "DefaultsButton", "기본값 복원", new Vector2(75f, 45f), new Vector2(240f, 56f));
        Button close = CreateButton(backdrop.transform, "CloseButton", "닫기", new Vector2(300f, 45f), new Vector2(170f, 56f));

        SetObject(window, "window", canvasGroup);
        SetObject(view, "masterSlider", master);
        SetObject(view, "bgmSlider", bgm);
        SetObject(view, "sfxSlider", sfx);
        SetObject(view, "uiSlider", ui);
        SetObject(view, "environmentSlider", environment);
        SetObject(view, "fullscreenToggle", fullscreen);
        SetObject(view, "resolutionDropdown", resolution);
        SetObject(view, "applyButton", apply);
        SetObject(view, "cancelButton", cancel);
        SetObject(view, "defaultsButton", defaults);
        SetObject(view, "closeButton", close);
        SetObject(settingsController, "view", view);
        SetObject(settingsController, "panelController", window);
        SetObject(settingsController, "bindingController", bindingController);
        SetObject(bindingController, "inputActions", actions);
        SetObject(bindingController, "statusText", status);
        SetObjectArray(bindingController, "rows", rows);

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        UnityEngine.Object.DestroyImmediate(root);
        EnsureInputOverrideLoader(actions);
        AssetDatabase.SaveAssets();
        return prefab;
    }

    public static CommonSettingsWindow Instantiate(
        Transform parent,
        GameAudioVolumeController volumeController,
        GameTimeController timeController,
        Button openButton,
        InputActionReference cancelAction,
        bool handleCancelAction)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) ?? CreateOrUpdatePrefab();
        GameObject instance = PrefabUtility.InstantiatePrefab(prefab, parent) as GameObject;
        CommonSettingsWindow window = instance.GetComponent<CommonSettingsWindow>();
        SettingsController controller = instance.GetComponent<SettingsController>();
        SetObject(window, "openButton", openButton);
        SetObject(window, "cancelAction", cancelAction);
        SetObject(window, "gameTimeController", timeController);
        SetObject(window, "audioService",
            volumeController != null ? volumeController.GetComponentInParent<GameAudioService>(true) : null);
        SetBool(window, "handleCancelAction", handleCancelAction);
        SetObject(controller, "volumeController", volumeController);
        return window;
    }

    private static void EnsureInputOverrideLoader(InputActionAsset actions)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(AudioPrefabPath);
        try
        {
            InputBindingOverrideLoader loader = root.GetComponent<InputBindingOverrideLoader>() ?? root.AddComponent<InputBindingOverrideLoader>();
            SetObject(loader, "inputActions", actions);
            PrefabUtility.SaveAsPrefabAsset(root, AudioPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static RebindActionRowView CreateRebindRow(Transform parent, string label, InputActionReference reference, float y)
    {
        GameObject row = CreateUiObject(reference.action.name + "Row", parent);
        SetRect(row.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, y), new Vector2(740f, 60f));
        RebindActionRowView view = row.AddComponent<RebindActionRowView>();
        TMP_Text name = CreateText("Name", row.transform, label, 22f, TextAlignmentOptions.Left);
        SetRect(name.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(260f, 50f));
        Button rebind = CreateButton(row.transform, "RebindButton", "변경", new Vector2(395f, 0f), new Vector2(310f, 48f));
        TMP_Text binding = rebind.GetComponentInChildren<TMP_Text>();
        Button reset = CreateButton(row.transform, "ResetButton", "초기화", new Vector2(660f, 0f), new Vector2(130f, 48f));
        SetString(view, "displayName", label);
        SetObject(view, "actionReference", reference);
        SetString(view, "bindingId", reference.action.bindings[0].id.ToString());
        SetObject(view, "nameText", name);
        SetObject(view, "bindingText", binding);
        SetObject(view, "rebindButton", rebind);
        SetObject(view, "resetButton", reset);
        return view;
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

    private static Slider CreateSlider(Transform parent, string name, string label, float y)
    {
        GameObject row = CreateUiObject(name + "Row", parent);
        SetRect(row.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, y), new Vector2(650f, 54f));
        TMP_Text text = CreateText("Label", row.transform, label, 22f, TextAlignmentOptions.Left);
        SetRect(text.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(210f, 48f));
        GameObject sliderObject = CreateUiObject(name, row.transform);
        SetRect(sliderObject.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(420f, 40f));
        Slider slider = sliderObject.AddComponent<Slider>();
        Image background = CreateImage("Background", sliderObject.transform, new Color(1f, 1f, 1f, 0.18f));
        Stretch(background.rectTransform, 0f, 15f);
        Image fill = CreateImage("Fill", sliderObject.transform, new Color(0.2f, 0.7f, 1f, 1f));
        Stretch(fill.rectTransform, 0f, 15f);
        Image handle = CreateImage("Handle", sliderObject.transform, Color.white);
        handle.rectTransform.sizeDelta = new Vector2(24f, 36f);
        slider.fillRect = fill.rectTransform;
        slider.handleRect = handle.rectTransform;
        slider.targetGraphic = handle;
        slider.value = 1f;
        return slider;
    }

    private static Toggle CreateToggle(Transform parent, string name, string label, float y)
    {
        GameObject row = CreateUiObject(name, parent);
        SetRect(row.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, y), new Vector2(650f, 54f));
        Toggle toggle = row.AddComponent<Toggle>();
        Image box = CreateImage("Background", row.transform, new Color(1f, 1f, 1f, 0.2f));
        SetRect(box.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(18f, 0f), new Vector2(38f, 38f));
        Image check = CreateImage("Checkmark", box.transform, new Color(0.2f, 0.75f, 1f, 1f));
        Stretch(check.rectTransform, 7f, 7f);
        TMP_Text text = CreateText("Label", row.transform, label, 22f, TextAlignmentOptions.Left);
        SetRect(text.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(65f, 0f), new Vector2(300f, 48f));
        toggle.targetGraphic = box;
        toggle.graphic = check;
        toggle.isOn = true;
        return toggle;
    }

    private static TMP_Dropdown CreateDropdown(Transform parent, float y)
    {
        GameObject row = CreateUiObject("ResolutionRow", parent);
        SetRect(row.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, y), new Vector2(650f, 58f));
        TMP_Text label = CreateText("Label", row.transform, "해상도", 22f, TextAlignmentOptions.Left);
        SetRect(label.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(210f, 48f));
        Image image = CreateImage("ResolutionDropdown", row.transform, new Color(1f, 1f, 1f, 0.14f));
        SetRect(image.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(420f, 48f));
        TMP_Dropdown dropdown = image.gameObject.AddComponent<TMP_Dropdown>();
        TMP_Text caption = CreateText("Label", image.transform, "1920 x 1080", 21f, TextAlignmentOptions.Center);
        Stretch(caption.rectTransform, 10f, 4f);
        Image template = CreateImage("Template", image.transform, new Color(0.06f, 0.08f, 0.12f, 1f));
        SetRect(template.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 1f), new Vector2(0f, -2f), new Vector2(0f, 150f));
        ScrollRect scroll = template.gameObject.AddComponent<ScrollRect>();
        Image viewport = CreateImage("Viewport", template.transform, Color.clear);
        Stretch(viewport.rectTransform);
        Mask mask = viewport.gameObject.AddComponent<Mask>();
        mask.showMaskGraphic = false;
        GameObject content = CreateUiObject("Content", viewport.transform);
        Stretch(content.GetComponent<RectTransform>());
        Toggle item = CreateToggle(content.transform, "Item", "Option", -25f);
        item.gameObject.GetComponent<RectTransform>().anchorMax = new Vector2(1f, 1f);
        scroll.viewport = viewport.rectTransform;
        scroll.content = content.GetComponent<RectTransform>();
        dropdown.targetGraphic = image;
        dropdown.captionText = caption;
        dropdown.template = template.rectTransform;
        dropdown.itemText = item.GetComponentInChildren<TMP_Text>();
        template.gameObject.SetActive(false);
        return dropdown;
    }

    private static Button CreateButton(Transform parent, string name, string label, Vector2 position, Vector2 size)
    {
        Image image = CreateImage(name, parent, new Color(0.12f, 0.24f, 0.36f, 0.95f));
        SetRect(image.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), position, size);
        Button button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        TMP_Text text = CreateText("Label", image.transform, label, 21f, TextAlignmentOptions.Center);
        Stretch(text.rectTransform, 4f, 4f);
        return button;
    }

    private static GameObject CreateUiObject(string name, Transform parent)
    {
        GameObject result = new GameObject(name, typeof(RectTransform));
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
        rect.anchorMin = min; rect.anchorMax = max; rect.pivot = pivot; rect.anchoredPosition = position; rect.sizeDelta = size;
    }

    private static void Stretch(RectTransform rect, float horizontal = 0f, float vertical = 0f)
    {
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = new Vector2(horizontal, vertical); rect.offsetMax = new Vector2(-horizontal, -vertical);
    }

    private static void SetObject(UnityEngine.Object target, string property, UnityEngine.Object value)
    {
        if (target == null) return;
        SerializedObject serialized = new SerializedObject(target);
        serialized.FindProperty(property).objectReferenceValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetObjectArray(UnityEngine.Object target, string property, UnityEngine.Object[] values)
    {
        SerializedObject serialized = new SerializedObject(target);
        SerializedProperty array = serialized.FindProperty(property);
        array.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetString(UnityEngine.Object target, string property, string value)
    {
        SerializedObject serialized = new SerializedObject(target);
        serialized.FindProperty(property).stringValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetBool(UnityEngine.Object target, string property, bool value)
    {
        SerializedObject serialized = new SerializedObject(target);
        serialized.FindProperty(property).boolValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void EnsureFolder(string path)
    {
        string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
        if (string.IsNullOrEmpty(parent) == false && AssetDatabase.IsValidFolder(parent) == false) EnsureFolder(parent);
        if (AssetDatabase.IsValidFolder(path) == false && string.IsNullOrEmpty(parent) == false) AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
#endif
