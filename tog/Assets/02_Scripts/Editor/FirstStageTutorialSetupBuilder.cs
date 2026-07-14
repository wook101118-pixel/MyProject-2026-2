#if UNITY_EDITOR
using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class FirstStageTutorialSetupBuilder
{
    private const string ScenePath = "Assets/01_Scenes/FirstStage.unity";
    private const string DataPath = "Assets/08_SO/Tutorial/First Stage Tutorial Page Data.asset";
    private const string FontPath = "Assets/09_font/MyKoreanFont.asset";
    private const string RootName = "FirstStageTutorialRoot";

    [MenuItem("Tools/Tower of Guardians/Setup First Stage Page Tutorial")]
    public static void Setup()
    {
        StageTutorialPageData data = CreateOrLoadData();
        TMP_FontAsset font = RequireAsset<TMP_FontAsset>(FontPath);
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        Canvas canvas = FindComponentsInScene<Canvas>(scene)
            .OrderByDescending(value => value.gameObject.name == "Canvas")
            .ThenByDescending(value => value.sortingOrder)
            .FirstOrDefault();
        if (canvas == null) throw new InvalidOperationException("FirstStage needs an existing Canvas.");

        GameTimeController timeController = FindComponentsInScene<GameTimeController>(scene).FirstOrDefault();
        if (timeController == null) throw new InvalidOperationException("FirstStage needs its existing GameTimeController.");

        GameAudioService audioService = FindComponentsInScene<GameAudioService>(scene).FirstOrDefault();
        DestroyRootIfPresent(scene);
        CreateTutorialRoot(canvas.transform, data, font, timeController, audioService);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        VerifySetup(scene);
        Debug.Log("FIRST_STAGE_TUTORIAL_SETUP_COMPLETE");
    }

    public static void SetupBatch()
    {
        RunBatch(Setup);
    }

    public static void VerifyBatch()
    {
        RunBatch(() =>
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            VerifySetup(scene);
            Debug.Log("FIRST_STAGE_TUTORIAL_SETUP_VERIFICATION_PASSED");
        });
    }

    private static void RunBatch(Action action)
    {
        try
        {
            action();
            EditorApplication.Exit(0);
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            EditorApplication.Exit(1);
        }
    }

    private static StageTutorialPageData CreateOrLoadData()
    {
        EnsureFolder("Assets/08_SO/Tutorial");
        StageTutorialPageData data = AssetDatabase.LoadAssetAtPath<StageTutorialPageData>(DataPath);
        if (data != null)
        {
            return data;
        }

        data = ScriptableObject.CreateInstance<StageTutorialPageData>();
        AssetDatabase.CreateAsset(data, DataPath);
        SerializedObject serialized = new SerializedObject(data);
        SerializedProperty pages = serialized.FindProperty("pages");
        pages.arraySize = 1;
        SerializedProperty firstPage = pages.GetArrayElementAtIndex(0);
        firstPage.FindPropertyRelative("title").stringValue = "1스테이지 기본 안내";
        firstPage.FindPropertyRelative("body").stringValue =
            "이곳에 1스테이지 튜토리얼 설명을 입력하세요.\n\n" +
            "Project 창에서 First Stage Tutorial Page Data를 선택하면 이미지, 제목, 본문을 수정하고 페이지를 추가할 수 있습니다.";
        firstPage.FindPropertyRelative("image").objectReferenceValue = null;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(data);
        return data;
    }

    private static void CreateTutorialRoot(
        Transform canvas,
        StageTutorialPageData data,
        TMP_FontAsset font,
        GameTimeController timeController,
        GameAudioService audioService)
    {
        GameObject root = CreateUIObject(RootName, canvas);
        Stretch(root.GetComponent<RectTransform>());
        root.transform.SetAsLastSibling();

        StageTutorialPanel controller = root.AddComponent<StageTutorialPanel>();
        GameObject overlay = CreateUIObject("TutorialPageOverlay", root.transform);
        Stretch(overlay.GetComponent<RectTransform>());
        Image overlayImage = overlay.AddComponent<Image>();
        overlayImage.color = new Color(0.015f, 0.022f, 0.035f, 0.82f);

        GameObject panel = CreateUIObject("TutorialPagePanel", overlay.transform);
        SetRect(panel.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1240f, 760f));
        Image panelImage = panel.AddComponent<Image>();
        panelImage.color = new Color(0.055f, 0.075f, 0.105f, 0.99f);

        TMP_Text panelHeading = CreateText("PanelHeading", panel.transform, font, "스테이지 안내", 26f, TextAlignmentOptions.Center);
        SetRect(panelHeading.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(500f, 42f));
        panelHeading.color = new Color(0.72f, 0.84f, 1f, 1f);

        GameObject imageFrame = CreateUIObject("TutorialImageFrame", panel.transform);
        SetRect(imageFrame.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(-310f, 5f), new Vector2(520f, 530f));
        Image imageFrameGraphic = imageFrame.AddComponent<Image>();
        imageFrameGraphic.color = new Color(0.018f, 0.027f, 0.043f, 1f);

        GameObject contentImageObject = CreateUIObject("TutorialImage", imageFrame.transform);
        Stretch(contentImageObject.GetComponent<RectTransform>(), 22f, 22f, 22f, 22f);
        Image contentImage = contentImageObject.AddComponent<Image>();
        contentImage.preserveAspect = true;
        contentImage.raycastTarget = false;

        TMP_Text placeholder = CreateText(
            "ImagePlaceholder",
            imageFrame.transform,
            font,
            "SO의 Image 칸에\n사진(Sprite)을 넣어주세요",
            24f,
            TextAlignmentOptions.Center);
        Stretch(placeholder.rectTransform, 30f, 30f, 30f, 30f);
        placeholder.color = new Color(0.52f, 0.6f, 0.7f, 1f);

        TMP_Text title = CreateText("TutorialTitle", panel.transform, font, string.Empty, 42f, TextAlignmentOptions.Left);
        SetRect(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(300f, 220f), new Vector2(530f, 90f));
        title.fontStyle = FontStyles.Bold;
        title.color = new Color(0.96f, 0.98f, 1f, 1f);

        TMP_Text body = CreateText("TutorialBody", panel.transform, font, string.Empty, 28f, TextAlignmentOptions.TopLeft);
        SetRect(body.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(300f, -35f), new Vector2(530f, 390f));
        body.color = new Color(0.86f, 0.9f, 0.96f, 1f);

        TMP_Text counter = CreateText("PageCounter", panel.transform, font, "1 / 1", 22f, TextAlignmentOptions.Center);
        SetRect(counter.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -322f), new Vector2(150f, 42f));
        counter.color = new Color(0.65f, 0.73f, 0.84f, 1f);

        Button previous = CreateButton("PreviousButton", panel.transform, font, "이전", audioService);
        SetRect(previous.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(-185f, -322f), new Vector2(210f, 58f));
        Button next = CreateButton("NextButton", panel.transform, font, "시작", audioService);
        SetRect(next.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(185f, -322f), new Vector2(210f, 58f));
        TMP_Text nextLabel = next.GetComponentInChildren<TMP_Text>(true);

        Button close = CreateButton("CloseButton", panel.transform, font, "×", audioService);
        SetRect(close.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(-38f, -38f), new Vector2(54f, 54f));
        TMP_Text closeLabel = close.GetComponentInChildren<TMP_Text>(true);
        closeLabel.fontSize = 38f;

        SerializedObject serialized = new SerializedObject(controller);
        Set(serialized, "data", data);
        Set(serialized, "panelRoot", overlay);
        Set(serialized, "contentImage", contentImage);
        Set(serialized, "imagePlaceholder", placeholder.gameObject);
        Set(serialized, "titleText", title);
        Set(serialized, "bodyText", body);
        Set(serialized, "pageCounterText", counter);
        Set(serialized, "previousButton", previous);
        Set(serialized, "nextButton", next);
        Set(serialized, "nextButtonText", nextLabel);
        Set(serialized, "closeButton", close);
        Set(serialized, "gameTimeController", timeController);
        serialized.FindProperty("showOnStart").boolValue = true;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static Button CreateButton(string name, Transform parent, TMP_FontAsset font, string label, GameAudioService audioService)
    {
        GameObject buttonObject = CreateUIObject(name, parent);
        Image image = buttonObject.AddComponent<Image>();
        image.color = new Color(0.12f, 0.25f, 0.4f, 1f);
        Button button = buttonObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        ColorBlock colors = button.colors;
        colors.highlightedColor = new Color(0.18f, 0.36f, 0.56f, 1f);
        colors.pressedColor = new Color(0.08f, 0.18f, 0.3f, 1f);
        colors.disabledColor = new Color(0.08f, 0.1f, 0.14f, 0.55f);
        button.colors = colors;

        TMP_Text text = CreateText("Label", buttonObject.transform, font, label, 25f, TextAlignmentOptions.Center);
        Stretch(text.rectTransform, 8f, 8f, 5f, 5f);

        UIButtonSound sound = buttonObject.AddComponent<UIButtonSound>();
        SerializedObject serializedSound = new SerializedObject(sound);
        Set(serializedSound, "audioService", audioService);
        Set(serializedSound, "button", button);
        serializedSound.FindProperty("clickSound").enumValueIndex = (int)SoundId.UIClick;
        serializedSound.ApplyModifiedPropertiesWithoutUndo();
        return button;
    }

    private static TMP_Text CreateText(
        string name,
        Transform parent,
        TMP_FontAsset font,
        string value,
        float size,
        TextAlignmentOptions alignment)
    {
        GameObject textObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        textObject.layer = 5;
        textObject.transform.SetParent(parent, false);
        TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
        text.font = font;
        text.text = value;
        text.fontSize = size;
        text.alignment = alignment;
        text.raycastTarget = false;
        return text;
    }

    private static GameObject CreateUIObject(string name, Transform parent)
    {
        GameObject gameObject = new GameObject(name, typeof(RectTransform));
        gameObject.layer = 5;
        gameObject.transform.SetParent(parent, false);
        return gameObject;
    }

    private static void SetRect(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
    {
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private static void Stretch(RectTransform rect, float left = 0f, float right = 0f, float top = 0f, float bottom = 0f)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = new Vector2(left, bottom);
        rect.offsetMax = new Vector2(-right, -top);
    }

    private static void Set(SerializedObject serialized, string propertyName, UnityEngine.Object value)
    {
        SerializedProperty property = serialized.FindProperty(propertyName);
        if (property == null) throw new InvalidOperationException($"Missing serialized property: {propertyName}");
        property.objectReferenceValue = value;
    }

    private static void DestroyRootIfPresent(Scene scene)
    {
        GameObject existing = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
            .Select(value => value.gameObject)
            .FirstOrDefault(value => value.name == RootName);
        if (existing != null) UnityEngine.Object.DestroyImmediate(existing);
    }

    private static void VerifySetup(Scene scene)
    {
        StageTutorialPageData data = AssetDatabase.LoadAssetAtPath<StageTutorialPageData>(DataPath);
        if (data == null || data.PageCount < 1) throw new InvalidOperationException("First Stage tutorial data needs at least one page.");

        StageTutorialPanel[] panels = FindComponentsInScene<StageTutorialPanel>(scene).ToArray();
        if (panels.Length != 1) throw new InvalidOperationException($"FirstStage needs exactly one StageTutorialPanel; found {panels.Length}.");
        SerializedObject serialized = new SerializedObject(panels[0]);
        string[] requiredReferences =
        {
            "data", "panelRoot", "contentImage", "imagePlaceholder", "titleText", "bodyText",
            "pageCounterText", "previousButton", "nextButton", "nextButtonText", "closeButton", "gameTimeController"
        };
        foreach (string propertyName in requiredReferences)
        {
            if (serialized.FindProperty(propertyName).objectReferenceValue == null)
            {
                throw new InvalidOperationException($"StageTutorialPanel is missing '{propertyName}'.");
            }
        }

        int missingScripts = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
            .Sum(value => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(value.gameObject));
        if (missingScripts != 0) throw new InvalidOperationException($"FirstStage contains {missingScripts} Missing Script component(s).");
    }

    private static T[] FindComponentsInScene<T>(Scene scene) where T : Component
    {
        return scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).ToArray();
    }

    private static T RequireAsset<T>(string path) where T : UnityEngine.Object
    {
        T asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset == null) throw new InvalidOperationException($"Required asset not found: {path}");
        return asset;
    }

    private static void EnsureFolder(string path)
    {
        string[] parts = path.Split('/');
        string current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = current + "/" + parts[i];
            if (AssetDatabase.IsValidFolder(next) == false) AssetDatabase.CreateFolder(current, parts[i]);
            current = next;
        }
    }
}
#endif
