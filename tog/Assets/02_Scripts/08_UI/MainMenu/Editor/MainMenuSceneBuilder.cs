#if UNITY_EDITOR
using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class MainMenuSceneBuilder
{
    private const string ScenePath = "Assets/01_Scenes/MainMenu.unity";
    private const string InputActionsPath = "Assets/InputSystem_Actions.inputactions";
    private const string AudioPrefabPath = "Assets/05_Prefabs/Audio/GameAudioService.prefab";
    private const string KoreanFontPath = "Assets/09_font/MyKoreanFont.asset";
    private const string LogoSpritePath = "Assets/03_Assets/UI/Tiny Swords/UI Elements/Swords/Swords 5.png";
    private const string DefaultCursorPath = "Assets/03_Assets/UI/Tiny Swords/UI Elements/Cursors/Cursor_01.png";
    private const string InteractionCursorPath = "Assets/03_Assets/UI/Tiny Swords/UI Elements/Cursors/Cursor_02.png";
    private const string BlockedCursorPath = "Assets/03_Assets/UI/Tiny Swords/UI Elements/Cursors/Cursor_03.png";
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

    [MenuItem("Tools/Tower of Guardians/Create Main Menu")]
    public static void CreateMainMenuInCurrentScene() => BuildAndSave(EditorSceneManager.GetActiveScene(), false);

    public static void CreateMainMenuSceneAsset()
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        BuildAndSave(scene, true);
    }

    public static void RunBatch() => CreateMainMenuSceneAsset();

    private static void BuildAndSave(Scene scene, bool saveAtFixedPath)
    {
        foreach (GameObject root in scene.GetRootGameObjects()) UnityEngine.Object.DestroyImmediate(root);
        CommonSettingsPrefabBuilder.CreateOrUpdatePrefab();
        InputActionAsset actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);

        GameObject canvasObject = new GameObject("MainMenuRoot", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(MainMenuView));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        MainMenuView view = canvasObject.GetComponent<MainMenuView>();

        Image background = CreateImage("Background", canvasObject.transform, new Color(0.035f, 0.055f, 0.085f, 1f));
        Stretch(background.rectTransform);
        // CenterGlow lives inside Background to match the saved scene hierarchy (Background -> CenterGlow).
        Image glow = CreateImage("CenterGlow", background.transform, new Color(0.08f, 0.22f, 0.32f, 0.45f));
        SetRect(glow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(850f, 760f));

        RectTransform towerImageLayer = CreateTowerImageLayer(canvasObject.transform);
        Camera worldCamera = CreateWorldCamera();
        CreateTowerImageRain(worldCamera, towerImageLayer);

        // LogoImage (Swords 5 sprite) hosts LogoText as a child, matching the saved scene structure.
        Image logoImage = CreateImage("LogoImage", canvasObject.transform, Color.white);
        SetRect(logoImage.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 360f), new Vector2(1000f, 300f));
        Sprite logoSprite = AssetDatabase.LoadAssetAtPath<Sprite>(LogoSpritePath);
        if (logoSprite != null)
        {
            logoImage.sprite = logoSprite;
            logoImage.type = Image.Type.Sliced;
            logoImage.pixelsPerUnitMultiplier = 0.86f;
        }

        TMP_Text logo = CreateText("LogoText", logoImage.transform, "타워 오브 가디언즈", 72f, TextAlignmentOptions.Center);
        SetRect(logo.rectTransform, new Vector2(0.5f, 0.8f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -60f), new Vector2(1100f, 96f));

        GameObject buttonRoot = new GameObject("MenuButtons", typeof(RectTransform), typeof(VerticalLayoutGroup));
        buttonRoot.transform.SetParent(canvasObject.transform, false);
        SetRect(buttonRoot.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -40f), new Vector2(420f, 400f));
        VerticalLayoutGroup layout = buttonRoot.GetComponent<VerticalLayoutGroup>();
        layout.spacing = 24f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlHeight = false;
        layout.childControlWidth = true;
        layout.childForceExpandHeight = false;
        // Drives the group fade/raycast-block during the intro tween.
        CanvasGroup buttonGroup = buttonRoot.AddComponent<CanvasGroup>();

        Button start = CreateMenuButton("StartButton", "시작", buttonRoot.transform);
        Button settings = CreateMenuButton("SettingsButton", "설정", buttonRoot.transform);
        Button credits = CreateMenuButton("CreditsButton", "크레딧", buttonRoot.transform);
        Button quit = CreateMenuButton("QuitButton", "나가기", buttonRoot.transform);

        SaveSlotView saveSlotView = CreateSaveSlotPanel(canvasObject.transform);
        CreateQuitConfirmation(canvasObject.transform, view);

        Image fadeImage = CreateImage("SceneFadeOverlay", canvasObject.transform, Color.black);
        Stretch(fadeImage.rectTransform);
        CanvasGroup fade = fadeImage.gameObject.AddComponent<CanvasGroup>();
        fade.alpha = 0f;
        fade.interactable = false;
        fade.blocksRaycasts = false;

        GameObject audioPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(AudioPrefabPath);
        GameObject audioInstance = PrefabUtility.InstantiatePrefab(audioPrefab) as GameObject;
        audioInstance.name = "GameAudioService";
        GameAudioVolumeController volume = audioInstance.GetComponentInChildren<GameAudioVolumeController>(true);

        GameObject systems = new GameObject("Systems");
        MainMenuController controller = systems.AddComponent<MainMenuController>();
        SaveSlotController saveSlotController = systems.AddComponent<SaveSlotController>();
        SceneTransitionService transition = systems.AddComponent<SceneTransitionService>();
        ApplicationQuitService quitService = systems.AddComponent<ApplicationQuitService>();
        MainMenuBootstrapper bootstrapper = systems.AddComponent<MainMenuBootstrapper>();
        GameCursorController cursorController = systems.AddComponent<GameCursorController>();
        InputActionReference cancelAction = FindReference(actions, "UI/Cancel");
        CommonSettingsWindow settingsWindow = CommonSettingsPrefabBuilder.Instantiate(canvasObject.transform, volume, null, null, cancelAction, true);

        ConfigureCursor(cursorController);
        ConfigureButtonCursors(canvasObject.transform, cursorController);

        // Intro / idle DOTween presenter, wired to the center UI it animates.
        MainMenuIntroTweenPresenter introPresenter = canvasObject.AddComponent<MainMenuIntroTweenPresenter>();
        SetObject(introPresenter, "centerGlowRect", glow.rectTransform);
        SetObject(introPresenter, "centerGlowImage", glow);
        SetObject(introPresenter, "logoImageRect", logoImage.rectTransform);
        SetObject(introPresenter, "logoImage", logoImage);
        SetObject(introPresenter, "logoTextRect", logo.rectTransform);
        SetObject(introPresenter, "logoText", logo);
        SetObject(introPresenter, "menuButtonsRect", buttonRoot.GetComponent<RectTransform>());
        SetObject(introPresenter, "menuButtonsGroup", buttonGroup);
        SetObject(introPresenter, "startButtonRect", start.GetComponent<RectTransform>());
        SetObject(introPresenter, "settingsButtonRect", settings.GetComponent<RectTransform>());
        SetObject(introPresenter, "creditsButtonRect", credits.GetComponent<RectTransform>());
        SetObject(introPresenter, "quitButtonRect", quit.GetComponent<RectTransform>());
        SetObject(introPresenter, "mainMenuView", view);

        SetObject(view, "startButton", start);
        SetObject(view, "settingsButton", settings);
        SetObject(view, "creditsButton", credits);
        SetObject(view, "quitButton", quit);
        SetString(controller, "endingSceneName", "Ending");
        SetObject(settingsWindow, "openButton", settings);
        SetObject(transition, "sceneFadeOverlay", fade);
        SetObject(bootstrapper, "view", view);
        SetObject(bootstrapper, "controller", controller);
        SetObject(bootstrapper, "panelController", settingsWindow);
        SetObject(bootstrapper, "sceneTransitionService", transition);
        SetObject(bootstrapper, "saveSlotView", saveSlotView);
        SetObject(bootstrapper, "saveSlotController", saveSlotController);
        SetObject(bootstrapper, "applicationQuitService", quitService);

        // The settings window is parented after the overlay; keep the overlay last so it
        // covers every other UI element while fading.
        fade.transform.SetAsLastSibling();

        CreateEventSystem(actions);
        EditorSceneManager.MarkSceneDirty(scene);
        string path = saveAtFixedPath || string.IsNullOrEmpty(scene.path) ? ScenePath : scene.path;
        EditorSceneManager.SaveScene(scene, path);
        AudioIntegrationSetupBuilder.ConfigureSceneAudio(path);
        PreserveBuildSettings(path);
        AssetDatabase.SaveAssets();
        Debug.Log("MAIN_MENU_SETTINGS_BUILD_COMPLETE");
    }

    private static RectTransform CreateTowerImageLayer(Transform parent)
    {
        GameObject layerObject = new GameObject("TowerImageVisualLayer", typeof(RectTransform));
        layerObject.transform.SetParent(parent, false);
        RectTransform layer = layerObject.GetComponent<RectTransform>();
        Stretch(layer);
        return layer;
    }

    private static Camera CreateWorldCamera()
    {
        GameObject cameraObject = new GameObject("MainCamera", typeof(Camera), typeof(AudioListener));
        cameraObject.tag = "MainCamera";
        cameraObject.transform.position = new Vector3(0f, 0f, -10f);

        Camera camera = cameraObject.GetComponent<Camera>();
        camera.orthographic = true;
        camera.orthographicSize = 17f;
        camera.backgroundColor = new Color(0.192f, 0.302f, 0.475f, 1f);
        return camera;
    }

    private static void CreateTowerImageRain(Camera worldCamera, RectTransform visualLayer)
    {
        GameObject deadZoneObject = new GameObject("DeadZone", typeof(BoxCollider2D));
        deadZoneObject.transform.position = new Vector3(0f, -21f, 0f);
        BoxCollider2D deadZone = deadZoneObject.GetComponent<BoxCollider2D>();
        deadZone.isTrigger = true;
        deadZone.size = new Vector2(70f, 1f);

        GameObject spawnerObject = new GameObject("TowerImageSpawner", typeof(TowerImageSpawner));
        TowerImageSpawner spawner = spawnerObject.GetComponent<TowerImageSpawner>();
        Transform[] spawnPoints = new Transform[11];
        for (int i = 0; i < spawnPoints.Length; i++)
        {
            GameObject point = new GameObject(i == 0 ? "Point" : $"Point ({i})");
            point.transform.SetParent(spawnerObject.transform, false);
            point.transform.localPosition = new Vector3(-30f + i * 6f, 21f, 0f);
            spawnPoints[i] = point.transform;
        }

        GameObject[] prefabs = TowerImagePrefabPaths
            .Select(AssetDatabase.LoadAssetAtPath<GameObject>)
            .ToArray();
        if (prefabs.Any(value => value == null))
        {
            throw new InvalidOperationException("One or more main-menu tower image prefabs are missing.");
        }

        SetObjectArray(spawner, "spawnPoints", spawnPoints);
        SetObjectArray(spawner, "towerPrefabs", prefabs);
        SetObject(spawner, "deadZone", deadZone);
        SetObject(spawner, "worldCamera", worldCamera);
        SetObject(spawner, "visualLayer", visualLayer);
    }

    private static void CreateEventSystem(InputActionAsset actions)
    {
        GameObject eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        InputSystemUIInputModule module = eventSystem.GetComponent<InputSystemUIInputModule>();
        module.actionsAsset = actions;
        module.move = FindReference(actions, "UI/Navigate");
        module.submit = FindReference(actions, "UI/Submit");
        module.cancel = FindReference(actions, "UI/Cancel");
        module.point = FindReference(actions, "UI/Point");
        module.leftClick = FindReference(actions, "UI/Click");
        module.rightClick = FindReference(actions, "UI/RightClick");
        module.scrollWheel = FindReference(actions, "UI/ScrollWheel");
    }

    private static InputActionReference FindReference(InputActionAsset asset, string path)
    {
        InputAction action = asset.FindAction(path, true);
        return AssetDatabase.LoadAllAssetsAtPath(InputActionsPath).OfType<InputActionReference>().First(value => value.action != null && value.action.id == action.id);
    }

    private static Button CreateMenuButton(string name, string label, Transform parent)
    {
        Image image = CreateImage(name, parent, new Color(0.11f, 0.25f, 0.38f, 0.96f));
        LayoutElement element = image.gameObject.AddComponent<LayoutElement>();
        element.preferredHeight = 76f;
        Button button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        // Hover / select / press scale feedback (self-contained, operates on its own RectTransform).
        image.gameObject.AddComponent<MainMenuButtonScaleReaction>();
        TMP_Text text = CreateText("Label", image.transform, label, 32f, TextAlignmentOptions.Center);
        Stretch(text.rectTransform, 6f);
        return button;
    }

    private static SaveSlotView CreateSaveSlotPanel(Transform parent)
    {
        GameObject root = new GameObject("SaveSlotPanel", typeof(RectTransform), typeof(Image), typeof(CanvasGroup), typeof(SaveSlotView));
        root.transform.SetParent(parent, false);
        Stretch(root.GetComponent<RectTransform>());
        root.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.78f);
        CanvasGroup panelRoot = root.GetComponent<CanvasGroup>();
        SaveSlotView view = root.GetComponent<SaveSlotView>();

        Image panel = CreateImage("Panel", root.transform, new Color(0.035f, 0.065f, 0.105f, 0.99f));
        SetRect(panel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1160f, 800f));

        TMP_Text title = CreateText("Title", panel.transform, "세이브 파일 선택", 48f, TextAlignmentOptions.Center);
        SetRect(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 315f), new Vector2(720f, 80f));
        Button closeButton = CreatePositionedButton("CloseButton", "닫기", panel.transform, new Vector2(465f, 320f), new Vector2(150f, 58f), 25f);

        Button[] selectButtons = new Button[StageProgressSlotRepository.SlotCount];
        Button[] deleteButtons = new Button[StageProgressSlotRepository.SlotCount];
        TMP_Text[] nameTexts = new TMP_Text[StageProgressSlotRepository.SlotCount];
        TMP_Text[] statusTexts = new TMP_Text[StageProgressSlotRepository.SlotCount];
        TMP_Text[] progressTexts = new TMP_Text[StageProgressSlotRepository.SlotCount];

        for (int i = 0; i < StageProgressSlotRepository.SlotCount; i++)
        {
            int slotNumber = i + 1;
            float y = 165f - i * 175f;
            Image row = CreateImage($"Slot{slotNumber}Row", panel.transform, new Color(0.075f, 0.12f, 0.18f, 1f));
            SetRect(row.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(1000f, 145f));

            Button select = CreatePositionedButton("SelectButton", string.Empty, row.transform, new Vector2(-100f, 0f), new Vector2(760f, 115f), 1f);
            select.GetComponent<Image>().color = new Color(0.10f, 0.20f, 0.30f, 1f);
            Transform emptyLabel = select.transform.Find("Label");
            if (emptyLabel != null) UnityEngine.Object.DestroyImmediate(emptyLabel.gameObject);

            TMP_Text nameText = CreateText("FileNameText", select.transform, $"파일 {slotNumber}", 32f, TextAlignmentOptions.Left);
            SetRect(nameText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-245f, 22f), new Vector2(220f, 50f));
            TMP_Text statusText = CreateText("StatusText", select.transform, "저장 데이터 없음", 24f, TextAlignmentOptions.Left);
            statusText.color = new Color(0.75f, 0.84f, 0.92f, 1f);
            SetRect(statusText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-245f, -25f), new Vector2(360f, 42f));
            TMP_Text progressText = CreateText("ProgressText", select.transform, "진행도 0%", 30f, TextAlignmentOptions.Right);
            SetRect(progressText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(235f, 0f), new Vector2(250f, 60f));

            Button delete = CreatePositionedButton("DeleteButton", "삭제", row.transform, new Vector2(405f, 0f), new Vector2(170f, 88f), 27f);
            delete.GetComponent<Image>().color = new Color(0.42f, 0.13f, 0.14f, 1f);

            selectButtons[i] = select;
            deleteButtons[i] = delete;
            nameTexts[i] = nameText;
            statusTexts[i] = statusText;
            progressTexts[i] = progressText;
        }

        GameObject confirmationObject = new GameObject("DeleteConfirmation", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
        confirmationObject.transform.SetParent(root.transform, false);
        Stretch(confirmationObject.GetComponent<RectTransform>());
        confirmationObject.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.82f);
        CanvasGroup confirmationRoot = confirmationObject.GetComponent<CanvasGroup>();
        Image confirmationPanel = CreateImage("Panel", confirmationObject.transform, new Color(0.045f, 0.07f, 0.11f, 1f));
        SetRect(confirmationPanel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(780f, 340f));
        TMP_Text confirmationMessage = CreateText("Message", confirmationPanel.transform, "저장 데이터를 삭제하시겠습니까?", 31f, TextAlignmentOptions.Center);
        SetRect(confirmationMessage.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 65f), new Vector2(680f, 105f));
        Button confirmButton = CreatePositionedButton("ConfirmDeleteButton", "삭제", confirmationPanel.transform, new Vector2(-135f, -78f), new Vector2(220f, 70f), 28f);
        confirmButton.GetComponent<Image>().color = new Color(0.48f, 0.12f, 0.14f, 1f);
        Button cancelButton = CreatePositionedButton("CancelDeleteButton", "취소", confirmationPanel.transform, new Vector2(135f, -78f), new Vector2(220f, 70f), 28f);

        SetObject(view, "panelRoot", panelRoot);
        SetObject(view, "closeButton", closeButton);
        SetObjectArray(view, "slotSelectButtons", selectButtons);
        SetObjectArray(view, "slotDeleteButtons", deleteButtons);
        SetObjectArray(view, "slotNameTexts", nameTexts);
        SetObjectArray(view, "slotStatusTexts", statusTexts);
        SetObjectArray(view, "slotProgressTexts", progressTexts);
        SetObject(view, "deleteConfirmationRoot", confirmationRoot);
        SetObject(view, "deleteConfirmationMessage", confirmationMessage);
        SetObject(view, "deleteConfirmButton", confirmButton);
        SetObject(view, "deleteCancelButton", cancelButton);

        confirmationRoot.alpha = 0f;
        confirmationRoot.interactable = false;
        confirmationRoot.blocksRaycasts = false;
        confirmationObject.SetActive(false);
        panelRoot.alpha = 0f;
        panelRoot.interactable = false;
        panelRoot.blocksRaycasts = false;
        root.SetActive(false);
        return view;
    }

    private static void CreateQuitConfirmation(Transform parent, MainMenuView view)
    {
        GameObject confirmationObject = new GameObject("QuitConfirmation", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
        confirmationObject.transform.SetParent(parent, false);
        Stretch(confirmationObject.GetComponent<RectTransform>());
        confirmationObject.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.82f);
        CanvasGroup confirmationRoot = confirmationObject.GetComponent<CanvasGroup>();

        Image panel = CreateImage("Panel", confirmationObject.transform, new Color(0.045f, 0.07f, 0.11f, 1f));
        SetRect(panel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(780f, 340f));
        TMP_Text message = CreateText("Message", panel.transform, "정말 게임을 종료하시겠습니까?", 31f, TextAlignmentOptions.Center);
        SetRect(message.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 65f), new Vector2(680f, 105f));
        Button confirmButton = CreatePositionedButton("ConfirmQuitButton", "종료", panel.transform, new Vector2(-135f, -78f), new Vector2(220f, 70f), 28f);
        confirmButton.GetComponent<Image>().color = new Color(0.48f, 0.12f, 0.14f, 1f);
        Button cancelButton = CreatePositionedButton("CancelQuitButton", "취소", panel.transform, new Vector2(135f, -78f), new Vector2(220f, 70f), 28f);

        SetObject(view, "quitConfirmationRoot", confirmationRoot);
        SetObject(view, "quitConfirmButton", confirmButton);
        SetObject(view, "quitCancelButton", cancelButton);

        confirmationRoot.alpha = 0f;
        confirmationRoot.interactable = false;
        confirmationRoot.blocksRaycasts = false;
        confirmationObject.SetActive(false);
    }

    private static Button CreatePositionedButton(string name, string label, Transform parent, Vector2 position, Vector2 size, float fontSize)
    {
        Image image = CreateImage(name, parent, new Color(0.11f, 0.25f, 0.38f, 0.98f));
        SetRect(image.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), position, size);
        Button button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        TMP_Text text = CreateText("Label", image.transform, label, fontSize, TextAlignmentOptions.Center);
        Stretch(text.rectTransform, 5f);
        return button;
    }

    private static Image CreateImage(string name, Transform parent, Color color)
    {
        GameObject gameObject = new GameObject(name, typeof(RectTransform), typeof(Image));
        gameObject.transform.SetParent(parent, false);
        Image image = gameObject.GetComponent<Image>();
        image.color = color;
        return image;
    }

    private static TMP_Text CreateText(string name, Transform parent, string value, float size, TextAlignmentOptions alignment)
    {
        GameObject gameObject = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        gameObject.transform.SetParent(parent, false);
        TextMeshProUGUI text = gameObject.GetComponent<TextMeshProUGUI>();
        text.text = value;
        text.fontSize = size;
        text.alignment = alignment;
        text.color = Color.white;
        text.raycastTarget = false;
        TMP_FontAsset koreanFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(KoreanFontPath);
        if (koreanFont != null) text.font = koreanFont;
        return text;
    }

    private static void Stretch(RectTransform rect, float inset = 0f)
    {
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = new Vector2(inset, inset); rect.offsetMax = new Vector2(-inset, -inset);
    }

    private static void SetRect(RectTransform rect, Vector2 min, Vector2 max, Vector2 pivot, Vector2 position, Vector2 size)
    {
        rect.anchorMin = min; rect.anchorMax = max; rect.pivot = pivot; rect.anchoredPosition = position; rect.sizeDelta = size;
    }

    private static void SetObject(UnityEngine.Object target, string property, UnityEngine.Object value)
    {
        SerializedObject serialized = new SerializedObject(target);
        serialized.FindProperty(property).objectReferenceValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void ConfigureCursor(GameCursorController cursorController)
    {
        Texture2D defaultCursor = AssetDatabase.LoadAssetAtPath<Texture2D>(DefaultCursorPath);
        Texture2D interactionCursor = AssetDatabase.LoadAssetAtPath<Texture2D>(InteractionCursorPath);
        Texture2D blockedCursor = AssetDatabase.LoadAssetAtPath<Texture2D>(BlockedCursorPath);
        if (defaultCursor == null || interactionCursor == null || blockedCursor == null)
        {
            throw new InvalidOperationException("Main menu cursor textures are missing.");
        }

        SetObject(cursorController, "defaultCursor", defaultCursor);
        SetObject(cursorController, "interactionCursor", interactionCursor);
        SetObject(cursorController, "blockedInteractionCursor", blockedCursor);
    }

    private static void ConfigureButtonCursors(Transform root, GameCursorController cursorController)
    {
        foreach (Button button in root.GetComponentsInChildren<Button>(true))
        {
            UIButtonCursorHover hover = button.GetComponent<UIButtonCursorHover>() ?? button.gameObject.AddComponent<UIButtonCursorHover>();
            SetObject(hover, "cursorController", cursorController);
        }
    }

    private static void SetString(UnityEngine.Object target, string property, string value)
    {
        SerializedObject serialized = new SerializedObject(target);
        serialized.FindProperty(property).stringValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetObjectArray<T>(UnityEngine.Object target, string property, T[] values) where T : UnityEngine.Object
    {
        SerializedObject serialized = new SerializedObject(target);
        SerializedProperty array = serialized.FindProperty(property);
        array.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++)
        {
            array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void PreserveBuildSettings(string scenePath)
    {
        EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
        if (scenes.Any(value => value.path == scenePath)) return;
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(scenePath, true) }.Concat(scenes).ToArray();
    }
}
#endif
