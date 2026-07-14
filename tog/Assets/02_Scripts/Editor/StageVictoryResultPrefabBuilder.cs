#if UNITY_EDITOR
using System;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class StageVictoryResultPrefabBuilder
{
    public const string PrefabPath = "Assets/05_Prefabs/UI/StageVictoryResult.prefab";
    private const string KoreanFontPath = "Assets/09_font/MyKoreanFont.asset";

    public static void CreateOrUpdatePrefab()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(PrefabPath));
        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(KoreanFontPath);
        if (font == null)
        {
            throw new InvalidOperationException($"Missing Korean TMP font: {KoreanFontPath}");
        }

        GameObject root = CreateUiObject("StageVictoryResult", null);
        Stretch(root.GetComponent<RectTransform>(), 0f);
        Image blocker = root.AddComponent<Image>();
        blocker.color = new Color(0f, 0f, 0f, 0.76f);
        blocker.raycastTarget = true;
        CanvasGroup rootGroup = root.AddComponent<CanvasGroup>();
        StageVictoryResultPresenter presenter = root.AddComponent<StageVictoryResultPresenter>();

        GameObject panel = CreateUiObject("ResultPanel", root.transform);
        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = panelRect.anchorMax = panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.anchoredPosition = Vector2.zero;
        panelRect.sizeDelta = new Vector2(660f, 430f);
        Image panelImage = panel.AddComponent<Image>();
        panelImage.color = new Color(0.035f, 0.055f, 0.09f, 0.98f);

        CreateText("Title", panel.transform, "스테이지 클리어", font, 46f,
            new Vector2(0f, 115f), new Vector2(580f, 90f));
        Button stageSelectButton = CreateButton("StageSelectButton", panel.transform, "스테이지 선택", font,
            new Vector2(0f, 15f), new Vector2(400f, 70f));
        Button mainMenuButton = CreateButton("MainMenuButton", panel.transform, "메인 메뉴", font,
            new Vector2(0f, -75f), new Vector2(400f, 70f));

        SerializedObject serialized = new SerializedObject(presenter);
        serialized.FindProperty("root").objectReferenceValue = rootGroup;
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

    public static StageVictoryResultPresenter Instantiate(
        Transform parent,
        _02_Scripts._03_Manager.WaveManager waveManager,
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
        StageVictoryResultPresenter presenter = instance.GetComponent<StageVictoryResultPresenter>();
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
        image.color = new Color(0.13f, 0.19f, 0.3f, 1f);
        Button button = buttonObject.AddComponent<Button>();
        button.targetGraphic = image;
        ColorBlock colors = button.colors;
        colors.highlightedColor = new Color(0.22f, 0.34f, 0.52f, 1f);
        colors.pressedColor = new Color(0.08f, 0.13f, 0.22f, 1f);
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
}
#endif
