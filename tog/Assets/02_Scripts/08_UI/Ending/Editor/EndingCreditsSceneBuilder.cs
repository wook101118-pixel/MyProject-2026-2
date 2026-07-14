#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class EndingCreditsSceneBuilder
{
    private const string ScenePath = "Assets/01_Scenes/Ending.unity";
    private const string KoreanFontPath = "Assets/09_font/MyKoreanFont.asset";
    private const string MainMenuScenePath = "Assets/01_Scenes/MainMenu.unity";
    private const string DefaultCursorPath = "Assets/03_Assets/UI/Tiny Swords/UI Elements/Cursors/Cursor_01.png";
    private const string InteractionCursorPath = "Assets/03_Assets/UI/Tiny Swords/UI Elements/Cursors/Cursor_02.png";
    private const string BlockedCursorPath = "Assets/03_Assets/UI/Tiny Swords/UI Elements/Cursors/Cursor_03.png";

    [MenuItem("Tools/Tower of Guardians/Ending/Build Ending Credits Scene")]
    public static void BuildEndingCreditsScene()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        BuildAndSave(scene);
    }

    [MenuItem("Tools/Tower of Guardians/Ending/Validate Ending Credits Scene")]
    public static void ValidateEndingCreditsScene()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        ValidateScene(scene);
        Debug.Log("ENDING_CREDITS_SCENE_VALIDATION_COMPLETE");
    }

    public static void RunBatch()
    {
        BuildEndingCreditsScene();
        ValidateEndingCreditsScene();
        Debug.Log("ENDING_CREDITS_BUILD_COMPLETE");
    }

    public static void ValidateBatch()
    {
        ValidateEndingCreditsScene();
    }

    private static void BuildAndSave(Scene scene)
    {
        GameObject canvasObject = RequireRoot(scene, "Canvas");
        GameObject backgroundObject = RequireRootChild(canvasObject.transform, "BackGroundPanel");
        RequireRoot(scene, "Main Camera");
        RequireRoot(scene, "EventSystem");

        Canvas canvas = RequireComponent<Canvas>(canvasObject);
        CanvasScaler scaler = RequireComponent<CanvasScaler>(canvasObject);
        RequireComponent<GraphicRaycaster>(canvasObject);
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        canvasObject.transform.localScale = Vector3.one;

        Image background = RequireComponent<Image>(backgroundObject);
        background.color = Color.black;
        background.raycastTarget = false;
        Stretch(background.rectTransform);

        DestroyDirectChildIfPresent(canvasObject.transform, "EndingCreditsRoot");
        DestroyDirectChildIfPresent(canvasObject.transform, "SceneFadeOverlay");

        TMP_FontAsset koreanFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(KoreanFontPath);
        if (koreanFont == null)
        {
            throw new InvalidOperationException($"Ending credits builder could not load Korean font at '{KoreanFontPath}'.");
        }

        GameObject endingRoot = CreateUIObject("EndingCreditsRoot", canvasObject.transform);
        Stretch(endingRoot.GetComponent<RectTransform>());
        EndingCreditsController controller = endingRoot.AddComponent<EndingCreditsController>();
        SceneTransitionService transitionService = endingRoot.AddComponent<SceneTransitionService>();
        GameCursorController cursorController = endingRoot.AddComponent<GameCursorController>();

        GameObject viewportObject = CreateUIObject("CreditsViewport", endingRoot.transform);
        RectTransform viewport = viewportObject.GetComponent<RectTransform>();
        Stretch(viewport);
        viewportObject.AddComponent<RectMask2D>();

        GameObject contentObject = CreateUIObject("CreditsContent", viewportObject.transform);
        RectTransform content = contentObject.GetComponent<RectTransform>();
        content.anchorMin = new Vector2(0f, 0.5f);
        content.anchorMax = new Vector2(1f, 0.5f);
        content.pivot = new Vector2(0.5f, 1f);
        content.anchoredPosition = new Vector2(0f, -588f);
        content.sizeDelta = new Vector2(0f, 1000f);

        GameObject textObject = CreateUIObject("CreditsText", contentObject.transform);
        TextMeshProUGUI creditsText = textObject.AddComponent<TextMeshProUGUI>();
        Stretch(creditsText.rectTransform);
        creditsText.font = koreanFont;
        creditsText.fontSize = 27f;
        creditsText.color = Color.white;
        creditsText.alignment = TextAlignmentOptions.Top;
        creditsText.textWrappingMode = TextWrappingModes.Normal;
        creditsText.overflowMode = TextOverflowModes.Overflow;
        creditsText.richText = true;
        creditsText.raycastTarget = false;
        creditsText.text = EndingCreditsController.DefaultCreditsTemplate;

        GameObject imagesRootObject = CreateUIObject("CreditImagesRoot", contentObject.transform);
        RectTransform imagesRoot = imagesRootObject.GetComponent<RectTransform>();
        Stretch(imagesRoot);

        Image firstPhoto = CreateCreditPhotoSlot("CreditImage01", imagesRoot);
        Image secondPhoto = CreateCreditPhotoSlot("CreditImage02", imagesRoot);

        GameObject actionsObject = CreateUIObject("EndActions", endingRoot.transform);
        RectTransform actionsRect = actionsObject.GetComponent<RectTransform>();
        SetRect(actionsRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(440f, 120f));
        CanvasGroup actionsGroup = actionsObject.AddComponent<CanvasGroup>();
        actionsGroup.alpha = 0f;
        actionsGroup.interactable = false;
        actionsGroup.blocksRaycasts = false;

        Button mainMenuButton = CreateMainMenuButton(actionsObject.transform, koreanFont);
        ConfigureCursor(cursorController);
        ConfigureButtonCursor(mainMenuButton, cursorController);

        Image fadeImage = CreateImage("SceneFadeOverlay", canvasObject.transform, Color.black);
        Stretch(fadeImage.rectTransform);
        CanvasGroup fadeGroup = fadeImage.gameObject.AddComponent<CanvasGroup>();
        fadeGroup.alpha = 0f;
        fadeGroup.interactable = false;
        fadeGroup.blocksRaycasts = false;

        SetObject(controller, "creditsViewport", viewport);
        SetObject(controller, "creditsContent", content);
        SetObject(controller, "creditsText", creditsText);
        SetObject(controller, "creditImagesRoot", imagesRoot);
        SetObject(controller, "endActions", actionsGroup);
        SetObject(controller, "mainMenuButton", mainMenuButton);
        SetObject(controller, "sceneTransitionService", transitionService);
        SetString(controller, "gameTitle", "타워 오브 가디언즈");
        SetString(controller, "developerName", "개발자 이름");
        SetString(controller, "creditsTemplate", EndingCreditsController.DefaultCreditsTemplate);
        SetCreditPhotoEntries(
            controller,
            new[] { firstPhoto, secondPhoto },
            new[] { "GAME DIRECTOR", "PROGRAMMING" });
        SetFloat(controller, "centerTextWidth", 760f);
        SetFloat(controller, "photoGap", 70f);
        SetColor(controller, "nameHighlightColor", new Color(1f, 0.92f, 0.25f, 0.75f));
        SetColor(controller, "highlightedNameTextColor", Color.black);
        SetFloat(controller, "initialDelay", 2f);
        SetFloat(controller, "scrollSpeed", 45f);
        SetFloat(controller, "endHoldDuration", 2f);
        SetFloat(controller, "endActionsFadeDuration", 1f);
        SetFloat(controller, "bgmFadeInDuration", 2.5f);

        SetString(transitionService, "targetSceneName", "MainMenu");
        SetBool(transitionService, "validateSceneBeforeLoad", true);
        SetObject(transitionService, "sceneFadeOverlay", fadeGroup);
        SetFloat(transitionService, "screenFadeOutDuration", 2.5f);
        SetFloat(transitionService, "bgmFadeOutDuration", 2.5f);
        SetFloat(transitionService, "screenFadeInDuration", 2.5f);
        SetBool(transitionService, "fadeInOnEnter", true);

        backgroundObject.transform.SetSiblingIndex(0);
        endingRoot.transform.SetSiblingIndex(1);
        fadeImage.transform.SetAsLastSibling();
        SetLayerRecursively(canvasObject, LayerMask.NameToLayer("UI"));

        EnsureEndingIsLastBuildScene();
        EditorSceneManager.MarkSceneDirty(scene);
        if (EditorSceneManager.SaveScene(scene, ScenePath) == false)
        {
            throw new InvalidOperationException($"Failed to save ending scene at '{ScenePath}'.");
        }

        AudioIntegrationSetupBuilder.ConfigureSceneAudio(ScenePath);
        AssetDatabase.SaveAssets();
    }

    private static Button CreateMainMenuButton(Transform parent, TMP_FontAsset font)
    {
        Image image = CreateImage("MainMenuButton", parent, new Color(0.12f, 0.12f, 0.12f, 0.98f));
        SetRect(image.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(360f, 84f));
        Button button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
        colors.pressedColor = new Color(0.65f, 0.65f, 0.65f, 1f);
        button.colors = colors;

        Outline outline = image.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(1f, 1f, 1f, 0.65f);
        outline.effectDistance = new Vector2(2f, -2f);

        GameObject labelObject = CreateUIObject("Label", image.transform);
        TextMeshProUGUI label = labelObject.AddComponent<TextMeshProUGUI>();
        Stretch(label.rectTransform, 8f);
        label.font = font;
        label.fontSize = 31f;
        label.color = Color.white;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        label.text = "메인 메뉴로";
        return button;
    }

    private static Image CreateCreditPhotoSlot(string objectName, Transform parent)
    {
        Image image = CreateImage(objectName, parent, Color.white);
        SetRect(
            image.rectTransform,
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            Vector2.zero,
            new Vector2(320f, 180f));
        image.preserveAspect = true;
        image.raycastTarget = false;
        image.enabled = false;
        return image;
    }

    private static void EnsureEndingIsLastBuildScene()
    {
        List<EditorBuildSettingsScene> scenes = EditorBuildSettings.scenes
            .Where(scene => scene.path != ScenePath)
            .ToList();
        scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    private static void ValidateScene(Scene scene)
    {
        GameObject canvasObject = RequireRoot(scene, "Canvas");
        RequireRoot(scene, "Main Camera");
        RequireRoot(scene, "EventSystem");
        RequireRootChild(canvasObject.transform, "BackGroundPanel");

        CanvasScaler scaler = GetRequiredComponent<CanvasScaler>(canvasObject);
        if (scaler.uiScaleMode != CanvasScaler.ScaleMode.ScaleWithScreenSize || scaler.referenceResolution != new Vector2(1920f, 1080f))
        {
            throw new InvalidOperationException("Ending Canvas must use Scale With Screen Size at 1920 x 1080.");
        }

        Transform endingRoot = RequirePath(canvasObject.transform, "EndingCreditsRoot");
        RectTransform viewport = RequirePath(endingRoot, "CreditsViewport").GetComponent<RectTransform>();
        RectTransform content = RequirePath(endingRoot, "CreditsViewport/CreditsContent").GetComponent<RectTransform>();
        TMP_Text text = RequirePath(endingRoot, "CreditsViewport/CreditsContent/CreditsText").GetComponent<TMP_Text>();
        RectTransform imagesRoot = RequirePath(endingRoot, "CreditsViewport/CreditsContent/CreditImagesRoot").GetComponent<RectTransform>();
        CanvasGroup actions = RequirePath(endingRoot, "EndActions").GetComponent<CanvasGroup>();
        Button button = RequirePath(endingRoot, "EndActions/MainMenuButton").GetComponent<Button>();
        CanvasGroup fade = RequirePath(canvasObject.transform, "SceneFadeOverlay").GetComponent<CanvasGroup>();
        EndingCreditsController controller = GetRequiredComponent<EndingCreditsController>(endingRoot.gameObject);
        SceneTransitionService transition = GetRequiredComponent<SceneTransitionService>(endingRoot.gameObject);
        GameCursorController cursorController = GetRequiredComponent<GameCursorController>(endingRoot.gameObject);
        UIButtonCursorHover cursorHover = GetRequiredComponent<UIButtonCursorHover>(button.gameObject);

        GetRequiredComponent<RectMask2D>(viewport.gameObject);
        ValidateObjectReference(controller, "creditsViewport", viewport);
        ValidateObjectReference(controller, "creditsContent", content);
        ValidateObjectReference(controller, "creditsText", text);
        ValidateObjectReference(controller, "creditImagesRoot", imagesRoot);
        ValidateObjectReference(controller, "endActions", actions);
        ValidateObjectReference(controller, "mainMenuButton", button);
        ValidateObjectReference(controller, "sceneTransitionService", transition);
        ValidateObjectReference(transition, "sceneFadeOverlay", fade);
        ValidateObjectReference(cursorHover, "cursorController", cursorController);
        ValidateObjectReference(cursorController, "defaultCursor", AssetDatabase.LoadAssetAtPath<Texture2D>(DefaultCursorPath));
        ValidateObjectReference(cursorController, "interactionCursor", AssetDatabase.LoadAssetAtPath<Texture2D>(InteractionCursorPath));
        ValidateObjectReference(cursorController, "blockedInteractionCursor", AssetDatabase.LoadAssetAtPath<Texture2D>(BlockedCursorPath));

        SerializedObject transitionData = new SerializedObject(transition);
        if (transitionData.FindProperty("targetSceneName").stringValue != "MainMenu")
        {
            throw new InvalidOperationException("Ending SceneTransitionService target must be MainMenu.");
        }

        TMP_FontAsset expectedFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(KoreanFontPath);
        if (text == null || text.font != expectedFont)
        {
            throw new InvalidOperationException("CreditsText is not using MyKoreanFont.asset.");
        }

        ValidateCreditPhotoEntries(controller, imagesRoot);

        int missingScriptCount = CountMissingScripts(scene);
        if (missingScriptCount != 0)
        {
            throw new InvalidOperationException($"Ending scene contains {missingScriptCount} missing script component(s).");
        }

        string[] expectedBuildOrder =
        {
            MainMenuScenePath,
            "Assets/01_Scenes/StageSelectScene.unity",
            "Assets/01_Scenes/FirstStage.unity",
            "Assets/01_Scenes/SecondStage.unity",
            "Assets/01_Scenes/ThirdStage.unity",
            ScenePath
        };
        string[] actualBuildOrder = EditorBuildSettings.scenes.Where(value => value.enabled).Select(value => value.path).ToArray();
        if (actualBuildOrder.SequenceEqual(expectedBuildOrder) == false)
        {
            throw new InvalidOperationException($"Build Settings order is incorrect. Actual: {string.Join(", ", actualBuildOrder)}");
        }
    }

    private static int CountMissingScripts(Scene scene)
    {
        int count = 0;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            {
                count += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(child.gameObject);
            }
        }

        return count;
    }

    private static void ValidateCreditPhotoEntries(EndingCreditsController controller, RectTransform imagesRoot)
    {
        SerializedObject serialized = new SerializedObject(controller);
        SerializedProperty photos = serialized.FindProperty("creditPhotos")
            ?? throw new InvalidOperationException("EndingCreditsController is missing serialized creditPhotos data.");

        for (int index = 0; index < photos.arraySize; index++)
        {
            SerializedProperty entry = photos.GetArrayElementAtIndex(index);
            Image image = entry.FindPropertyRelative("image").objectReferenceValue as Image;
            string anchorText = entry.FindPropertyRelative("anchorText").stringValue;
            List<string> missing = new List<string>();
            if (image == null)
            {
                missing.Add("image");
            }

            if (string.IsNullOrWhiteSpace(anchorText))
            {
                missing.Add("anchorText");
            }

            if (missing.Count > 0)
            {
                Debug.LogWarning($"Ending credit photo entry #{index + 1} is missing required value(s): {string.Join(", ", missing)}.", controller);
                continue;
            }

            if (image.transform.IsChildOf(imagesRoot) == false)
            {
                throw new InvalidOperationException($"Ending credit photo entry #{index + 1} image '{image.name}' must be a child of CreditImagesRoot.");
            }

            if (image.raycastTarget || image.preserveAspect == false)
            {
                throw new InvalidOperationException($"Ending credit photo entry #{index + 1} image '{image.name}' must preserve aspect and have Raycast Target disabled.");
            }
        }
    }

    private static GameObject RequireRoot(Scene scene, string objectName)
    {
        GameObject result = scene.GetRootGameObjects().FirstOrDefault(root => root.name == objectName);
        if (result == null)
        {
            throw new InvalidOperationException($"Ending scene is missing required root object '{objectName}'.");
        }

        return result;
    }

    private static GameObject RequireRootChild(Transform parent, string objectName)
    {
        Transform result = FindDirectChild(parent, objectName);
        if (result == null)
        {
            throw new InvalidOperationException($"'{parent.name}' is missing required child '{objectName}'.");
        }

        return result.gameObject;
    }

    private static Transform RequirePath(Transform parent, string path)
    {
        Transform result = parent.Find(path);
        if (result == null)
        {
            throw new InvalidOperationException($"Ending scene is missing required path '{parent.name}/{path}'.");
        }

        return result;
    }

    private static T RequireComponent<T>(GameObject target) where T : Component
    {
        T component = target.GetComponent<T>();
        if (component == null)
        {
            component = target.AddComponent<T>();
        }

        return component;
    }

    private static T GetRequiredComponent<T>(GameObject target) where T : Component
    {
        T component = target.GetComponent<T>();
        if (component == null)
        {
            throw new InvalidOperationException($"'{target.name}' is missing required component {typeof(T).Name}.");
        }

        return component;
    }

    private static void DestroyDirectChildIfPresent(Transform parent, string childName)
    {
        Transform child = FindDirectChild(parent, childName);
        if (child != null)
        {
            UnityEngine.Object.DestroyImmediate(child.gameObject);
        }
    }

    private static Transform FindDirectChild(Transform parent, string childName)
    {
        for (int index = 0; index < parent.childCount; index++)
        {
            Transform child = parent.GetChild(index);
            if (child.name == childName)
            {
                return child;
            }
        }

        return null;
    }

    private static GameObject CreateUIObject(string objectName, Transform parent)
    {
        GameObject target = new GameObject(objectName, typeof(RectTransform));
        target.transform.SetParent(parent, false);
        return target;
    }

    private static Image CreateImage(string objectName, Transform parent, Color color)
    {
        GameObject target = CreateUIObject(objectName, parent);
        Image image = target.AddComponent<Image>();
        image.color = color;
        return image;
    }

    private static void Stretch(RectTransform rect, float inset = 0f)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = new Vector2(inset, inset);
        rect.offsetMax = new Vector2(-inset, -inset);
    }

    private static void SetRect(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 size)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private static void SetLayerRecursively(GameObject target, int layer)
    {
        if (layer < 0)
        {
            return;
        }

        target.layer = layer;
        foreach (Transform child in target.transform)
        {
            SetLayerRecursively(child.gameObject, layer);
        }
    }

    private static void SetObject(UnityEngine.Object target, string propertyName, UnityEngine.Object value)
    {
        SerializedObject serialized = new SerializedObject(target);
        SerializedProperty property = serialized.FindProperty(propertyName) ?? throw new InvalidOperationException($"Missing serialized property '{propertyName}' on {target.GetType().Name}.");
        property.objectReferenceValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetString(UnityEngine.Object target, string propertyName, string value)
    {
        SerializedObject serialized = new SerializedObject(target);
        SerializedProperty property = serialized.FindProperty(propertyName) ?? throw new InvalidOperationException($"Missing serialized property '{propertyName}' on {target.GetType().Name}.");
        property.stringValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetFloat(UnityEngine.Object target, string propertyName, float value)
    {
        SerializedObject serialized = new SerializedObject(target);
        SerializedProperty property = serialized.FindProperty(propertyName) ?? throw new InvalidOperationException($"Missing serialized property '{propertyName}' on {target.GetType().Name}.");
        property.floatValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetColor(UnityEngine.Object target, string propertyName, Color value)
    {
        SerializedObject serialized = new SerializedObject(target);
        SerializedProperty property = serialized.FindProperty(propertyName) ?? throw new InvalidOperationException($"Missing serialized property '{propertyName}' on {target.GetType().Name}.");
        property.colorValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetCreditPhotoEntries(EndingCreditsController controller, IReadOnlyList<Image> images, IReadOnlyList<string> anchorTexts)
    {
        if (images.Count != anchorTexts.Count)
        {
            throw new ArgumentException("Credit photo images and anchor texts must have matching counts.");
        }

        SerializedObject serialized = new SerializedObject(controller);
        SerializedProperty photos = serialized.FindProperty("creditPhotos") ?? throw new InvalidOperationException("Missing serialized property 'creditPhotos'.");
        photos.arraySize = images.Count;
        for (int index = 0; index < images.Count; index++)
        {
            SerializedProperty entry = photos.GetArrayElementAtIndex(index);
            entry.FindPropertyRelative("image").objectReferenceValue = images[index];
            entry.FindPropertyRelative("anchorText").stringValue = anchorTexts[index];
            entry.FindPropertyRelative("anchorOccurrence").intValue = 1;
            entry.FindPropertyRelative("displaySize").vector2Value = new Vector2(320f, 180f);
            entry.FindPropertyRelative("verticalOffset").floatValue = 0f;
        }

        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetBool(UnityEngine.Object target, string propertyName, bool value)
    {
        SerializedObject serialized = new SerializedObject(target);
        SerializedProperty property = serialized.FindProperty(propertyName) ?? throw new InvalidOperationException($"Missing serialized property '{propertyName}' on {target.GetType().Name}.");
        property.boolValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void ConfigureCursor(GameCursorController cursorController)
    {
        Texture2D defaultCursor = AssetDatabase.LoadAssetAtPath<Texture2D>(DefaultCursorPath);
        Texture2D interactionCursor = AssetDatabase.LoadAssetAtPath<Texture2D>(InteractionCursorPath);
        Texture2D blockedCursor = AssetDatabase.LoadAssetAtPath<Texture2D>(BlockedCursorPath);
        if (defaultCursor == null || interactionCursor == null || blockedCursor == null)
        {
            throw new InvalidOperationException("Ending cursor textures are missing.");
        }

        SetObject(cursorController, "defaultCursor", defaultCursor);
        SetObject(cursorController, "interactionCursor", interactionCursor);
        SetObject(cursorController, "blockedInteractionCursor", blockedCursor);
    }

    private static void ConfigureButtonCursor(Button button, GameCursorController cursorController)
    {
        UIButtonCursorHover hover = button.GetComponent<UIButtonCursorHover>() ?? button.gameObject.AddComponent<UIButtonCursorHover>();
        SetObject(hover, "cursorController", cursorController);
    }

    private static void ValidateObjectReference(UnityEngine.Object target, string propertyName, UnityEngine.Object expected)
    {
        SerializedObject serialized = new SerializedObject(target);
        SerializedProperty property = serialized.FindProperty(propertyName);
        if (property == null || property.objectReferenceValue != expected)
        {
            throw new InvalidOperationException($"{target.GetType().Name}.{propertyName} is not wired to '{expected?.name}'.");
        }
    }
}
#endif
