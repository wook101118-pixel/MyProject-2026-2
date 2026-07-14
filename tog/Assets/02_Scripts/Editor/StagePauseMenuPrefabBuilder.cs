#if UNITY_EDITOR
using System;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class StagePauseMenuPrefabBuilder
{
    public const string PrefabPath = "Assets/05_Prefabs/UI/StagePauseMenu.prefab";
    private const string KoreanFontPath = "Assets/09_font/MyKoreanFont.asset";

    public static void CreateOrUpdatePrefab()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(PrefabPath));
        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(KoreanFontPath);
        if (font == null)
        {
            throw new InvalidOperationException($"Missing Korean TMP font: {KoreanFontPath}");
        }

        GameObject root = CreateUiObject("StagePauseMenu", null);
        Stretch(root.GetComponent<RectTransform>(), 0f);
        Image blocker = root.AddComponent<Image>();
        blocker.color = new Color(0f, 0f, 0f, 0.72f);
        blocker.raycastTarget = true;
        CanvasGroup rootGroup = root.AddComponent<CanvasGroup>();
        StagePauseMenuController controller = root.AddComponent<StagePauseMenuController>();

        GameObject mainPanel = CreatePanel("PauseMainPanel", root.transform, new Vector2(540f, 460f));
        CreateText("Title", mainPanel.transform, "일시정지", font, 42f,
            new Vector2(0f, 145f), new Vector2(460f, 72f));
        Button continueButton = CreateButton("ContinueButton", mainPanel.transform, "계속하기", font,
            new Vector2(0f, 55f), new Vector2(360f, 64f));
        Button settingsButton = CreateButton("SettingsButton", mainPanel.transform, "설정", font,
            new Vector2(0f, -25f), new Vector2(360f, 64f));
        Button exitButton = CreateButton("ExitButton", mainPanel.transform, "나가기", font,
            new Vector2(0f, -105f), new Vector2(360f, 64f));

        GameObject confirmPanel = CreatePanel("ExitConfirmationPanel", root.transform, new Vector2(820f, 410f));
        CreateText(
            "Message",
            confirmPanel.transform,
            "지금 나가면 현재 스테이지의 진행 상황이 저장되지 않습니다",
            font,
            28f,
            new Vector2(0f, 92f),
            new Vector2(730f, 115f));
        Button mainMenuButton = CreateButton("MainMenuButton", confirmPanel.transform, "메인 메뉴로 이동", font,
            new Vector2(-190f, -72f), new Vector2(330f, 70f));
        Button stageSelectButton = CreateButton("StageSelectButton", confirmPanel.transform, "스테이지 선택으로 이동", font,
            new Vector2(190f, -72f), new Vector2(330f, 70f));

        SerializedObject serialized = new SerializedObject(controller);
        serialized.FindProperty("root").objectReferenceValue = rootGroup;
        serialized.FindProperty("mainPanel").objectReferenceValue = mainPanel;
        serialized.FindProperty("exitConfirmationPanel").objectReferenceValue = confirmPanel;
        serialized.FindProperty("continueButton").objectReferenceValue = continueButton;
        serialized.FindProperty("settingsButton").objectReferenceValue = settingsButton;
        serialized.FindProperty("exitButton").objectReferenceValue = exitButton;
        serialized.FindProperty("mainMenuButton").objectReferenceValue = mainMenuButton;
        serialized.FindProperty("stageSelectButton").objectReferenceValue = stageSelectButton;
        serialized.ApplyModifiedPropertiesWithoutUndo();

        mainPanel.SetActive(false);
        confirmPanel.SetActive(false);
        rootGroup.alpha = 0f;
        rootGroup.interactable = false;
        rootGroup.blocksRaycasts = false;

        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        UnityEngine.Object.DestroyImmediate(root);
        AssetDatabase.ImportAsset(PrefabPath, ImportAssetOptions.ForceUpdate);
    }

    public static StagePauseMenuController Instantiate(
        Transform parent,
        CommonSettingsWindow settingsWindow,
        GameTimeController timeController,
        SceneTransitionService transitionService,
        GameAudioService audioService)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (prefab == null)
        {
            CreateOrUpdatePrefab();
            prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        }

        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        StagePauseMenuController controller = instance.GetComponent<StagePauseMenuController>();
        SerializedObject serialized = new SerializedObject(controller);
        serialized.FindProperty("settingsWindow").objectReferenceValue = settingsWindow;
        serialized.FindProperty("gameTimeController").objectReferenceValue = timeController;
        serialized.FindProperty("sceneTransitionService").objectReferenceValue = transitionService;
        serialized.FindProperty("audioService").objectReferenceValue = audioService;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        return controller;
    }

    private static GameObject CreatePanel(string name, Transform parent, Vector2 size)
    {
        GameObject panel = CreateUiObject(name, parent);
        RectTransform rect = panel.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = size;
        Image image = panel.AddComponent<Image>();
        image.color = new Color(0.035f, 0.055f, 0.09f, 0.98f);
        return panel;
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
        image.color = new Color(0.13f, 0.19f, 0.3f, 1f);
        Button button = buttonObject.AddComponent<Button>();
        button.targetGraphic = image;
        ColorBlock colors = button.colors;
        colors.highlightedColor = new Color(0.22f, 0.34f, 0.52f, 1f);
        colors.pressedColor = new Color(0.08f, 0.13f, 0.22f, 1f);
        button.colors = colors;
        TMP_Text text = CreateText("Label", buttonObject.transform, label, font, 25f, Vector2.zero, size - new Vector2(20f, 12f));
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
        text.textWrappingMode = TextWrappingModes.Normal;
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
}
#endif
