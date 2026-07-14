#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using _02_Scripts._03_Manager;
using _02_Scripts._05_Enemy;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class StageSystemsSetupBuilder
{
    private const string FirstStagePath = "Assets/01_Scenes/FirstStage.unity";
    private const string SecondStagePath = "Assets/01_Scenes/SecondStage.unity";
    private const string TutorialStagePath = "Assets/01_Scenes/TutorialStage.unity";
    private const string MainMenuPath = "Assets/01_Scenes/MainMenu.unity";
    private const string InputActionsPath = "Assets/InputSystem_Actions.inputactions";
    private const string AudioPrefabPath = "Assets/05_Prefabs/Audio/GameAudioService.prefab";
    private const string HealSkillPath = "Assets/08_SO/Skills/Heal Skill.asset";

    private static readonly string[] TowerDataPaths =
    {
        "Assets/08_SO/Tower/Archer Tower Data.asset",
        "Assets/08_SO/Tower/Barracks Tower Data.asset",
        "Assets/08_SO/Tower/Wizard Tower Data.asset"
    };

    [MenuItem("Tools/Stage Systems/Setup First and Second Stage")]
    public static void SetupAllStages()
    {
        AssetDatabase.ImportAsset(InputActionsPath, ImportAssetOptions.ForceUpdate);
        CommonSettingsPrefabBuilder.CreateOrUpdatePrefab();
        StagePauseMenuPrefabBuilder.CreateOrUpdatePrefab();
        StageVictoryResultPrefabBuilder.CreateOrUpdatePrefab();
        SetupScene(FirstStagePath, false);
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(SecondStagePath) != null)
        {
            SetupScene(SecondStagePath, true);
        }
        else
        {
            Debug.LogWarning($"Optional stage scene was not found and was skipped: {SecondStagePath}");
        }
        SetupSettingsForScene(TutorialStagePath);
        SetupUiInputReferences(MainMenuPath);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("STAGE_SYSTEMS_SETUP_COMPLETE");
    }

    private static void SetupUiInputReferences(string scenePath)
    {
        Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        InputReferenceLookup inputReferences = new InputReferenceLookup(InputActionsPath);
        ConfigureUiInputModule(FindInScene<InputSystemUIInputModule>(scene), inputReferences);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, scenePath);
    }

    private static void SetupScene(
        string scenePath,
        bool createMissingStageUi)
    {
        Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        InputReferenceLookup inputReferences = new InputReferenceLookup(InputActionsPath);
        TowerData[] towerData = TowerDataPaths
            .Select(path => AssetDatabase.LoadMainAssetAtPath(path) as TowerData)
            .ToArray();
        for (int i = 0; i < towerData.Length; i++)
        {
            if (towerData[i] == null)
            {
                throw new InvalidOperationException($"TowerData asset could not be loaded: {TowerDataPaths[i]}");
            }
        }

        Camera mainCamera = FindInScene<Camera>(scene, component => component.CompareTag("MainCamera")) ?? FindInScene<Camera>(scene);
        CameraPanController cameraPan = FindInScene<CameraPanController>(scene);
        CameraDragInputReader cameraDragInput = FindInScene<CameraDragInputReader>(scene);
        ZoomInputReader zoomInput = FindInScene<ZoomInputReader>(scene);
        OrthographicZoomController zoomController = FindInScene<OrthographicZoomController>(scene);
        GameCursorController cursorController = FindInScene<GameCursorController>(scene);
        EnemySpawner enemySpawner = FindInScene<EnemySpawner>(scene);
        PlayerGold playerGold = FindInScene<PlayerGold>(scene);
        WaveManager waveManager = FindInScene<WaveManager>(scene);
        ObjectDetector objectDetector = FindInScene<ObjectDetector>(scene);
        InputSystemUIInputModule uiInputModule = FindInScene<InputSystemUIInputModule>(scene);
        TowerSpawner towerSpawner = FindInScene<TowerSpawner>(scene);
        BossIntroSpawnCoordinator bossCoordinator = FindInScene<BossIntroSpawnCoordinator>(scene);
        BossIntroDirector bossDirector = FindInScene<BossIntroDirector>(scene);
        Canvas hudCanvas = FindHudCanvas(scene);

        GameAudioService audioService = EnsureAudioService(scene, zoomController);
        TowerSelectionManager selectionManager = FindInScene<TowerSelectionManager>(scene);
        TowerSelectionPresentationController presentationController = FindInScene<TowerSelectionPresentationController>(scene);

        if (selectionManager == null || presentationController == null)
        {
            GameObject selectionRoot = FindOrCreateRoot(scene, "TowerSelectionManager");
            selectionManager = GetOrAdd<TowerSelectionManager>(selectionRoot);
            presentationController = GetOrAdd<TowerSelectionPresentationController>(selectionRoot);
        }

        TowerDataPanelViewer towerInfoPanel = FindInScene<TowerDataPanelViewer>(scene);
        if (towerInfoPanel == null && hudCanvas != null)
        {
            towerInfoPanel = CreateTowerInfoPanel(hudCanvas.transform, playerGold, cursorController);
        }

        GameObject stageSystems = FindOrCreateRoot(scene, "StageSystems");
        GameTimeController timeController = GetOrAdd<GameTimeController>(stageSystems);
        SkillController skillController = GetOrAdd<SkillController>(stageSystems);
        StageGameplayInputGate inputGate = GetOrAdd<StageGameplayInputGate>(stageSystems);
        TowerPurchaseSelectionController purchaseController = GetOrAdd<TowerPurchaseSelectionController>(stageSystems);
        TowerBuildHotkeyController hotkeyController = GetOrAdd<TowerBuildHotkeyController>(stageSystems);

        SkillTargetPreview targetPreview = EnsureSkillPreview(stageSystems.transform, cursorController);

        SetObject(cameraDragInput, "panButtonAction", inputReferences.Get("PanButton"));
        SetObject(cameraDragInput, "pointerPositionAction", inputReferences.Get("Point"));
        SetObject(zoomInput, "zoomAction", inputReferences.Get("ScrollWheel"));
        SetObject(zoomInput, "pointerPositionAction", inputReferences.Get("Point"));
        ConfigureUiInputModule(uiInputModule, inputReferences);

        ConfigureSkillController(
            skillController,
            timeController,
            enemySpawner,
            mainCamera,
            targetPreview,
            audioService,
            inputReferences);
        SetObject(inputGate, "gameTimeController", timeController);
        SetObject(inputGate, "skillController", skillController);

        SetObject(purchaseController, "towerSpawner", towerSpawner);
        SetObject(purchaseController, "towerSelectionManager", selectionManager);
        SetObject(purchaseController, "inputGate", inputGate);
        SetObject(purchaseController, "audioService", audioService);
        ConfigureTowerHotkeys(hotkeyController, purchaseController, inputGate, inputReferences);

        ConfigureTowerSpawner(towerSpawner, towerData, enemySpawner, playerGold, audioService, selectionManager, waveManager);
        ConfigureSelectionManager(
            selectionManager,
            presentationController,
            mainCamera,
            cursorController,
            cameraPan,
            towerSpawner,
            objectDetector,
            inputGate,
            audioService);
        SetObject(presentationController, "towerInfoPanel", towerInfoPanel);

        if (objectDetector != null)
        {
            ConfigureObjectDetector(objectDetector, towerSpawner, inputGate, audioService, inputReferences);
        }

        if (bossCoordinator != null)
        {
            SetObject(bossCoordinator, "gameTimeController", timeController);
            SetObject(bossCoordinator, "audioService", audioService);
        }

        SetObject(bossDirector, "audioService", audioService);
        SetObject(enemySpawner, "audioService", audioService);
        SetObject(waveManager, "audioService", audioService);

        TowerBuildButton[] buildButtons = FindAllInScene<TowerBuildButton>(scene);
        if (buildButtons.Length == 0 && createMissingStageUi && hudCanvas != null)
        {
            buildButtons = CreateTowerBuildPanel(
                hudCanvas.transform,
                towerSpawner,
                playerGold,
                purchaseController,
                cursorController,
                towerData);
        }

        for (int i = 0; i < buildButtons.Length; i++)
        {
            buildButtons[i].SetPurchaseSelectionController(purchaseController);
            EditorUtility.SetDirty(buildButtons[i]);
        }

        if (hudCanvas != null)
        {
            CreateOrReplaceSpeedHud(
                hudCanvas.transform,
                timeController,
                inputGate,
                audioService,
                cursorController,
                inputReferences.Get("CycleSpeed"));
            CreateOrReplaceSkillHud(hudCanvas.transform, skillController, cursorController);
            ConfigureCommonSettings(
                hudCanvas.transform,
                stageSystems,
                audioService,
                timeController,
                skillController,
                selectionManager,
                cursorController,
                inputReferences.Get("Cancel"));
            ConfigureVictoryResult(
                hudCanvas.transform,
                waveManager,
                timeController,
                FindInScene<SceneTransitionService>(scene),
                cursorController);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, scenePath);
    }

    public static void SetupSettingsForScene(string scenePath)
    {
        Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        InputReferenceLookup inputReferences = new InputReferenceLookup(InputActionsPath);
        Canvas canvas = FindHudCanvas(scene);
        GameObject stageSystems = FindOrCreateRoot(scene, "StageSystems");
        GameTimeController timeController = FindInScene<GameTimeController>(scene) ?? GetOrAdd<GameTimeController>(stageSystems);
        SkillController skillController = FindInScene<SkillController>(scene);
        TowerSelectionManager selectionManager = FindInScene<TowerSelectionManager>(scene);
        GameAudioService audioService = FindInScene<GameAudioService>(scene);
        GameCursorController cursorController = FindInScene<GameCursorController>(scene);
        if (canvas == null || audioService == null)
        {
            throw new InvalidOperationException($"{scenePath} needs an existing HUD Canvas and GameAudioService.");
        }

        ConfigureCommonSettings(canvas.transform, stageSystems, audioService, timeController, skillController,
            selectionManager, cursorController, inputReferences.Get("Cancel"));
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, scenePath);
    }

    private static void ConfigureCommonSettings(
        Transform canvas,
        GameObject stageSystems,
        GameAudioService audioService,
        GameTimeController timeController,
        SkillController skillController,
        TowerSelectionManager selectionManager,
        GameCursorController cursorController,
        InputActionReference cancelAction)
    {
        DestroyChildIfPresent(canvas, "SettingsButton");
        DestroyChildIfPresent(canvas, "CommonSettingsWindow");
        DestroyChildIfPresent(canvas, "StagePauseMenu");
        GameObject buttonObject = CreateUiObject("SettingsButton", canvas);
        SetRect(buttonObject.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-185f, -55f), new Vector2(110f, 52f));
        Image image = buttonObject.AddComponent<Image>();
        image.color = new Color(0.08f, 0.1f, 0.16f, 0.9f);
        Button button = buttonObject.AddComponent<Button>();
        button.targetGraphic = image;
        TMP_Text label = CreateText("Label", buttonObject.transform, "설정", 22, TextAlignmentOptions.Center);
        TMP_FontAsset koreanFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/09_font/MyKoreanFont.asset");
        if (koreanFont != null) label.font = koreanFont;
        Stretch(label.rectTransform, 4f);
        ConfigureButtonCursor(buttonObject, cursorController);

        GameAudioVolumeController volume = audioService.GetComponentInChildren<GameAudioVolumeController>(true);
        CommonSettingsWindow window = CommonSettingsPrefabBuilder.Instantiate(canvas, volume, timeController, button, cancelAction, false);
        Scene scene = canvas.gameObject.scene;
        SceneTransitionService transitionService = FindInScene<SceneTransitionService>(scene) ??
                                                   GetOrAdd<SceneTransitionService>(stageSystems);
        CanvasGroup fadeOverlay = EnsureSceneFadeOverlay(canvas);
        SetObject(transitionService, "sceneFadeOverlay", fadeOverlay);
        SetObject(transitionService, "audioService", audioService);
        StagePauseMenuController pauseMenu = StagePauseMenuPrefabBuilder.Instantiate(
            canvas,
            window,
            timeController,
            transitionService,
            audioService);
        fadeOverlay.transform.SetAsLastSibling();

        StageEscapeCoordinator coordinator = GetOrAdd<StageEscapeCoordinator>(stageSystems);
        SetObject(coordinator, "cancelAction", cancelAction);
        SetObject(coordinator, "settingsWindow", window);
        SetObject(coordinator, "pauseMenu", pauseMenu);
        SetObject(coordinator, "skillController", skillController);

        KeyInfoWindow keyInfoWindow = KeyInfoHudBuilder.Build(canvas, cursorController);
        if (keyInfoWindow != null)
        {
            SetObject(coordinator, "keyInfoWindow", keyInfoWindow);
        }
    }

    private static CanvasGroup EnsureSceneFadeOverlay(Transform canvas)
    {
        CanvasGroup overlay = canvas.GetComponentsInChildren<CanvasGroup>(true)
            .FirstOrDefault(candidate => candidate.name == "SceneFadeOverlay");
        if (overlay == null)
        {
            GameObject overlayObject = CreateUiObject("SceneFadeOverlay", canvas);
            Stretch(overlayObject.GetComponent<RectTransform>(), 0f);
            Image image = overlayObject.AddComponent<Image>();
            image.color = Color.black;
            overlay = overlayObject.AddComponent<CanvasGroup>();
        }

        overlay.alpha = 0f;
        overlay.interactable = false;
        overlay.blocksRaycasts = false;
        overlay.transform.SetAsLastSibling();
        return overlay;
    }

    private static void ConfigureVictoryResult(
        Transform canvas,
        WaveManager waveManager,
        GameTimeController timeController,
        SceneTransitionService transitionService,
        GameCursorController cursorController)
    {
        DestroyChildIfPresent(canvas, "StageVictoryResult");
        StageVictoryResultPresenter presenter = StageVictoryResultPrefabBuilder.Instantiate(
            canvas,
            waveManager,
            timeController,
            transitionService,
            cursorController);

        StageEscapeCoordinator coordinator = canvas.gameObject.scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<StageEscapeCoordinator>(true))
            .FirstOrDefault();
        SetObject(coordinator, "victoryResultPresenter", presenter);

        CanvasGroup fadeOverlay = canvas.GetComponentsInChildren<CanvasGroup>(true)
            .FirstOrDefault(candidate => candidate.name == "SceneFadeOverlay");
        if (fadeOverlay != null)
        {
            fadeOverlay.transform.SetAsLastSibling();
        }
    }

    private static void ConfigureObjectDetector(
        ObjectDetector objectDetector,
        TowerSpawner towerSpawner,
        StageGameplayInputGate inputGate,
        GameAudioService audioService,
        InputReferenceLookup inputReferences)
    {
        SerializedObject serialized = new SerializedObject(objectDetector);
        serialized.FindProperty("towerSpawner").objectReferenceValue = towerSpawner;
        serialized.FindProperty("inputGate").objectReferenceValue = inputGate;
        serialized.FindProperty("audioService").objectReferenceValue = audioService;
        SerializedProperty inputReader = serialized.FindProperty("inputReader");
        inputReader.FindPropertyRelative("placeTowerAction").objectReferenceValue = inputReferences.Get("Click");
        inputReader.FindPropertyRelative("pointerPositionAction").objectReferenceValue = inputReferences.Get("Point");
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void ConfigureUiInputModule(
        InputSystemUIInputModule module,
        InputReferenceLookup inputReferences)
    {
        if (module == null)
        {
            return;
        }

        SerializedObject serialized = new SerializedObject(module);
        serialized.FindProperty("m_ActionsAsset").objectReferenceValue = inputReferences.Asset;
        serialized.FindProperty("m_PointAction").objectReferenceValue = inputReferences.Get("Point");
        serialized.FindProperty("m_MoveAction").objectReferenceValue = inputReferences.Get("Navigate");
        serialized.FindProperty("m_SubmitAction").objectReferenceValue = inputReferences.Get("Submit");
        serialized.FindProperty("m_CancelAction").objectReferenceValue = inputReferences.Get("Cancel");
        serialized.FindProperty("m_LeftClickAction").objectReferenceValue = inputReferences.Get("Click");
        serialized.FindProperty("m_MiddleClickAction").objectReferenceValue = inputReferences.Get("PanButton");
        serialized.FindProperty("m_RightClickAction").objectReferenceValue = inputReferences.Get("RightClick");
        serialized.FindProperty("m_ScrollWheelAction").objectReferenceValue = inputReferences.Get("ScrollWheel");
        serialized.FindProperty("m_TrackedDevicePositionAction").objectReferenceValue = inputReferences.Get("TrackedDevicePosition");
        serialized.FindProperty("m_TrackedDeviceOrientationAction").objectReferenceValue = inputReferences.Get("TrackedDeviceOrientation");
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void ConfigureTowerSpawner(
        TowerSpawner towerSpawner,
        TowerData[] towerData,
        EnemySpawner enemySpawner,
        PlayerGold playerGold,
        GameAudioService audioService,
        TowerSelectionManager selectionManager,
        WaveManager waveManager)
    {
        if (towerSpawner == null)
        {
            return;
        }

        SerializedObject serialized = new SerializedObject(towerSpawner);
        serialized.FindProperty("selectedTowerData").objectReferenceValue = null;
        SetObjectArray(serialized.FindProperty("availableTowerData"), towerData.Cast<UnityEngine.Object>().ToArray());
        serialized.FindProperty("enemySpawner").objectReferenceValue = enemySpawner;
        serialized.FindProperty("stagePathProviderSource").objectReferenceValue = enemySpawner;
        serialized.FindProperty("playerGold").objectReferenceValue = playerGold;
        serialized.FindProperty("audioService").objectReferenceValue = audioService;
        serialized.FindProperty("towerSelectionManager").objectReferenceValue = selectionManager;
        serialized.FindProperty("waveManager").objectReferenceValue = waveManager;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void ConfigureSelectionManager(
        TowerSelectionManager manager,
        TowerSelectionPresentationController presentation,
        Camera mainCamera,
        GameCursorController cursorController,
        CameraPanController cameraPan,
        TowerSpawner towerSpawner,
        ObjectDetector objectDetector,
        StageGameplayInputGate inputGate,
        GameAudioService audioService)
    {
        if (manager == null)
        {
            return;
        }

        SetObject(manager, "presentationController", presentation);
        SetObject(manager, "targetCamera", mainCamera);
        SetObject(manager, "cursorController", cursorController);
        SetObject(manager, "cameraPanController", cameraPan);
        SetObject(manager, "towerSpawner", towerSpawner);
        SetObject(manager, "objectDetector", objectDetector);
        SetObject(manager, "inputGate", inputGate);
        SetObject(manager, "audioService", audioService);

        SerializedObject serialized = new SerializedObject(manager);
        serialized.FindProperty("clearSelectionOnEmptyClick").boolValue = true;
        serialized.FindProperty("selectableTowerMask").intValue = 1 << 14;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void ConfigureTowerHotkeys(
        TowerBuildHotkeyController controller,
        TowerPurchaseSelectionController purchaseController,
        StageGameplayInputGate inputGate,
        InputReferenceLookup inputReferences)
    {
        SerializedObject serialized = new SerializedObject(controller);
        serialized.FindProperty("purchaseSelectionController").objectReferenceValue = purchaseController;
        serialized.FindProperty("inputGate").objectReferenceValue = inputGate;
        SerializedProperty hotkeys = serialized.FindProperty("hotkeys");
        hotkeys.arraySize = 3;
        for (int i = 0; i < 3; i++)
        {
            SerializedProperty element = hotkeys.GetArrayElementAtIndex(i);
            element.FindPropertyRelative("action").objectReferenceValue = inputReferences.Get($"TowerSlot{i + 1}");
            element.FindPropertyRelative("towerDataIndex").intValue = i;
        }

        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void ConfigureSkillController(
        SkillController controller,
        GameTimeController timeController,
        EnemySpawner enemySpawner,
        Camera mainCamera,
        SkillTargetPreview preview,
        GameAudioService audioService,
        InputReferenceLookup inputReferences)
    {
        SerializedObject serialized = new SerializedObject(controller);
        SerializedProperty slots = serialized.FindProperty("skillSlots");
        if (slots.arraySize != 4)
        {
            slots.arraySize = 4;
        }

        SkillData heal = AssetDatabase.LoadAssetAtPath<SkillData>(HealSkillPath);
        if (heal != null)
        {
            slots.GetArrayElementAtIndex(3).objectReferenceValue = heal;
        }

        serialized.FindProperty("gameTimeController").objectReferenceValue = timeController;
        serialized.FindProperty("enemySpawner").objectReferenceValue = enemySpawner;
        serialized.FindProperty("targetOrigin").objectReferenceValue = null;
        serialized.FindProperty("targetCamera").objectReferenceValue = mainCamera;
        serialized.FindProperty("targetPreview").objectReferenceValue = preview;
        serialized.FindProperty("audioService").objectReferenceValue = audioService;

        SerializedProperty selectActions = serialized.FindProperty("selectSlotActions");
        selectActions.arraySize = 4;
        for (int i = 0; i < 4; i++)
        {
            selectActions.GetArrayElementAtIndex(i).objectReferenceValue = inputReferences.Get($"SkillSlot{i + 1}");
        }

        serialized.FindProperty("confirmAction").objectReferenceValue = inputReferences.Get("ConfirmSkillTarget");
        serialized.FindProperty("cancelAction").objectReferenceValue = inputReferences.Get("CancelSkillTarget");
        serialized.FindProperty("pointerPositionAction").objectReferenceValue = inputReferences.Get("PointerPosition");
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static SkillTargetPreview EnsureSkillPreview(Transform parent, GameCursorController cursorController)
    {
        Transform existing = parent.Find("SkillTargetPreview");
        GameObject previewObject = existing != null ? existing.gameObject : new GameObject("SkillTargetPreview");
        previewObject.transform.SetParent(parent, false);
        LineRenderer lineRenderer = GetOrAdd<LineRenderer>(previewObject);
        lineRenderer.useWorldSpace = false;
        lineRenderer.widthMultiplier = 0.06f;
        lineRenderer.sortingOrder = 32000;
        lineRenderer.sharedMaterial = AssetDatabase.GetBuiltinExtraResource<Material>("Default-Line.mat");

        SkillTargetPreview preview = GetOrAdd<SkillTargetPreview>(previewObject);
        SetObject(preview, "circleRenderer", lineRenderer);
        SetObject(preview, "cursorController", cursorController);
        return preview;
    }

    private static GameAudioService EnsureAudioService(Scene scene, OrthographicZoomController zoomController)
    {
        GameAudioService existing = FindInScene<GameAudioService>(scene);
        if (existing == null)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AudioPrefabPath);
            if (prefab == null)
            {
                Debug.LogError($"Missing audio prefab at {AudioPrefabPath}.");
                return null;
            }

            GameObject instance = PrefabUtility.InstantiatePrefab(prefab, scene) as GameObject;
            existing = instance != null ? instance.GetComponent<GameAudioService>() : null;
        }

        ZoomAudioController zoomAudio = existing != null ? existing.GetComponentInChildren<ZoomAudioController>(true) : null;
        SetObject(zoomAudio, "zoomSource", zoomController);
        return existing;
    }

    private static void CreateOrReplaceSpeedHud(
        Transform canvas,
        GameTimeController timeController,
        StageGameplayInputGate inputGate,
        GameAudioService audioService,
        GameCursorController cursorController,
        InputActionReference speedAction)
    {
        DestroyChildIfPresent(canvas, "GameSpeedHUD");
        GameObject root = CreateUiObject("GameSpeedHUD", canvas);
        RectTransform rootRect = root.GetComponent<RectTransform>();
        SetRect(rootRect, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-80f, -55f), new Vector2(110f, 52f));

        Image background = root.AddComponent<Image>();
        background.color = new Color(0.08f, 0.1f, 0.16f, 0.9f);
        Button button = root.AddComponent<Button>();
        button.targetGraphic = background;
        TMP_Text label = CreateText("SpeedLabel", root.transform, "x1", 28, TextAlignmentOptions.Center);
        Stretch(label.rectTransform, 4f);

        GameSpeedUIController controller = root.AddComponent<GameSpeedUIController>();
        SetObject(controller, "gameTimeController", timeController);
        SetObject(controller, "inputGate", inputGate);
        SetObject(controller, "audioService", audioService);
        SetObject(controller, "cycleButton", button);
        SetObject(controller, "speedLabel", label);
        SetObject(controller, "cycleSpeedAction", speedAction);
        ConfigureButtonCursor(root, cursorController);
    }

    private static void CreateOrReplaceSkillHud(
        Transform canvas,
        SkillController skillController,
        GameCursorController cursorController)
    {
        DestroyChildIfPresent(canvas, "SkillHUD");
        GameObject root = CreateUiObject("SkillHUD", canvas);
        RectTransform rootRect = root.GetComponent<RectTransform>();
        SetRect(rootRect, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 78f), new Vector2(430f, 92f));

        HorizontalLayoutGroup layout = root.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 12f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = false;
        layout.childControlHeight = false;

        GameObject[] slotObjects = new GameObject[4];
        Button[] buttons = new Button[4];
        Image[] icons = new Image[4];
        Image[] fills = new Image[4];
        TMP_Text[] hotkeys = new TMP_Text[4];
        TMP_Text[] names = new TMP_Text[4];
        TMP_Text[] cooldowns = new TMP_Text[4];

        string[] hotkeyLabels = { "Q", "W", "E", "R" };
        for (int i = 0; i < 4; i++)
        {
            GameObject slot = CreateUiObject($"SkillSlot{i + 1}", root.transform);
            slotObjects[i] = slot;
            slot.GetComponent<RectTransform>().sizeDelta = new Vector2(94f, 84f);
            LayoutElement element = slot.AddComponent<LayoutElement>();
            element.preferredWidth = 94f;
            element.preferredHeight = 84f;

            Image background = slot.AddComponent<Image>();
            background.color = new Color(0.07f, 0.09f, 0.14f, 0.92f);
            buttons[i] = slot.AddComponent<Button>();
            buttons[i].targetGraphic = background;
            ConfigureButtonCursor(slot, cursorController);

            icons[i] = CreateImage("Icon", slot.transform, new Color(1f, 1f, 1f, 0.95f));
            SetRect(icons[i].rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 5f), new Vector2(46f, 46f));
            icons[i].raycastTarget = false;

            fills[i] = CreateImage("CooldownFill", slot.transform, new Color(0f, 0f, 0f, 0.72f));
            Stretch(fills[i].rectTransform, 0f);
            fills[i].type = Image.Type.Filled;
            fills[i].fillMethod = Image.FillMethod.Radial360;
            fills[i].fillOrigin = 2;
            fills[i].raycastTarget = false;

            hotkeys[i] = CreateText("Hotkey", slot.transform, hotkeyLabels[i], 18, TextAlignmentOptions.TopLeft);
            SetRect(hotkeys[i].rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            hotkeys[i].margin = new Vector4(6f, 3f, 0f, 0f);
            names[i] = CreateText("Name", slot.transform, "Empty", 14, TextAlignmentOptions.Bottom);
            Stretch(names[i].rectTransform, 3f);
            cooldowns[i] = CreateText("Cooldown", slot.transform, string.Empty, 22, TextAlignmentOptions.Center);
            Stretch(cooldowns[i].rectTransform, 0f);
        }

        SkillHudController hud = root.AddComponent<SkillHudController>();
        SerializedObject serialized = new SerializedObject(hud);
        serialized.FindProperty("skillController").objectReferenceValue = skillController;
        SerializedProperty slots = serialized.FindProperty("slots");
        slots.arraySize = 4;
        for (int i = 0; i < 4; i++)
        {
            SerializedProperty slot = slots.GetArrayElementAtIndex(i);
            slot.FindPropertyRelative("button").objectReferenceValue = buttons[i];
            slot.FindPropertyRelative("icon").objectReferenceValue = icons[i];
            slot.FindPropertyRelative("cooldownFill").objectReferenceValue = fills[i];
            slot.FindPropertyRelative("hotkeyLabel").objectReferenceValue = hotkeys[i];
            slot.FindPropertyRelative("nameLabel").objectReferenceValue = names[i];
            slot.FindPropertyRelative("cooldownLabel").objectReferenceValue = cooldowns[i];
        }

        SerializedProperty labels = serialized.FindProperty("hotkeyLabels");
        labels.arraySize = hotkeyLabels.Length;
        for (int i = 0; i < hotkeyLabels.Length; i++)
        {
            labels.GetArrayElementAtIndex(i).stringValue = hotkeyLabels[i];
        }

        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static TowerBuildButton[] CreateTowerBuildPanel(
        Transform canvas,
        TowerSpawner towerSpawner,
        PlayerGold playerGold,
        TowerPurchaseSelectionController purchaseController,
        GameCursorController cursorController,
        TowerData[] towerData)
    {
        DestroyChildIfPresent(canvas, "SelectTowerPanel");
        GameObject root = CreateUiObject("SelectTowerPanel", canvas);
        RectTransform rootRect = root.GetComponent<RectTransform>();
        SetRect(rootRect, Vector2.zero, Vector2.zero, new Vector2(190f, 95f), new Vector2(360f, 100f));
        HorizontalLayoutGroup layout = root.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 10f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = false;
        layout.childControlHeight = false;

        List<TowerBuildButton> result = new List<TowerBuildButton>();
        for (int i = 0; i < towerData.Length; i++)
        {
            TowerData data = towerData[i];
            GameObject buttonObject = CreateUiObject($"TowerBuildSlot{i + 1}", root.transform);
            buttonObject.GetComponent<RectTransform>().sizeDelta = new Vector2(110f, 90f);
            LayoutElement layoutElement = buttonObject.AddComponent<LayoutElement>();
            layoutElement.preferredWidth = 110f;
            layoutElement.preferredHeight = 90f;

            Image background = buttonObject.AddComponent<Image>();
            background.color = new Color(0.09f, 0.11f, 0.16f, 0.94f);
            Button button = buttonObject.AddComponent<Button>();
            button.targetGraphic = background;
            ConfigureButtonCursor(buttonObject, cursorController);

            Image icon = CreateImage("Icon", buttonObject.transform, Color.white);
            SetRect(icon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(52f, 52f));
            icon.preserveAspect = true;
            icon.sprite = GetTowerIcon(data);
            icon.raycastTarget = false;
            TMP_Text cost = CreateText("Cost", buttonObject.transform, data != null ? data.BuildGold.ToString() : "-", 17, TextAlignmentOptions.Bottom);
            Stretch(cost.rectTransform, 4f);

            TowerBuildButtonSelectionView selectionView = buttonObject.AddComponent<TowerBuildButtonSelectionView>();
            TowerBuildButton buildButton = buttonObject.AddComponent<TowerBuildButton>();
            SetObject(buildButton, "towerSpawner", towerSpawner);
            SetInt(buildButton, "towerDataIndex", i);
            SetObject(buildButton, "button", button);
            SetObject(buildButton, "iconImage", icon);
            SetObject(buildButton, "costText", cost);
            SetObject(buildButton, "playerGold", playerGold);
            SetObject(buildButton, "selectionView", selectionView);
            SetObject(buildButton, "purchaseSelectionController", purchaseController);
            result.Add(buildButton);
        }

        return result.ToArray();
    }

    private static TowerDataPanelViewer CreateTowerInfoPanel(
        Transform canvas,
        PlayerGold playerGold,
        GameCursorController cursorController)
    {
        GameObject root = CreateUiObject("TowerInfoPanel", canvas);
        RectTransform rootRect = root.GetComponent<RectTransform>();
        SetRect(rootRect, Vector2.one, Vector2.one, new Vector2(-190f, 155f), new Vector2(350f, 280f));
        Image background = root.AddComponent<Image>();
        background.color = new Color(0.055f, 0.07f, 0.11f, 0.95f);

        Image towerImage = CreateImage("TowerImage", root.transform, Color.white);
        SetRect(towerImage.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(62f, -60f), new Vector2(90f, 90f));
        towerImage.preserveAspect = true;
        towerImage.raycastTarget = false;

        TMP_Text name = CreateText("TowerName", root.transform, "Tower", 24, TextAlignmentOptions.TopLeft);
        SetRect(name.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(82f, -30f), new Vector2(-175f, 42f));
        TMP_Text level = CreateText("Level", root.transform, "Lv. 1", 18, TextAlignmentOptions.TopLeft);
        SetRect(level.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(82f, -68f), new Vector2(-175f, 32f));
        TMP_Text damage = CreateText("Damage", root.transform, "Damage", 17, TextAlignmentOptions.Left);
        SetRect(damage.rectTransform, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(16f, 38f), new Vector2(-32f, 30f));
        TMP_Text rate = CreateText("Rate", root.transform, "Rate", 17, TextAlignmentOptions.Left);
        SetRect(rate.rectTransform, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(16f, 6f), new Vector2(-32f, 30f));
        TMP_Text range = CreateText("Range", root.transform, "Range", 17, TextAlignmentOptions.Left);
        SetRect(range.rectTransform, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(16f, -26f), new Vector2(-32f, 30f));

        Button upgradeButton = CreatePanelButton(root.transform, "UpgradeButton", "Upgrade", new Vector2(-82f, 28f), cursorController, out TMP_Text upgradeText);
        TMP_Text upgradeCost = CreateText("UpgradeCost", upgradeButton.transform, string.Empty, 13, TextAlignmentOptions.Bottom);
        Stretch(upgradeCost.rectTransform, 2f);
        Button sellButton = CreatePanelButton(root.transform, "SellButton", "Sell", new Vector2(82f, 28f), cursorController, out TMP_Text sellText);

        TowerDataPanelViewer viewer = root.AddComponent<TowerDataPanelViewer>();
        SetObject(viewer, "towerNameText", name);
        SetObject(viewer, "damageText", damage);
        SetObject(viewer, "rateText", rate);
        SetObject(viewer, "rangeText", range);
        SetObject(viewer, "levelText", level);
        SetObject(viewer, "towerImage", towerImage);
        SetObject(viewer, "upgradeButton", upgradeButton);
        SetObject(viewer, "sellButton", sellButton);
        SetObject(viewer, "upgradeButtonText", upgradeText);
        SetObject(viewer, "upgradeCostText", upgradeCost);
        SetObject(viewer, "sellButtonText", sellText);
        SetObject(viewer, "playerGold", playerGold);
        root.SetActive(false);
        return viewer;
    }

    private static Button CreatePanelButton(
        Transform parent,
        string name,
        string label,
        Vector2 position,
        GameCursorController cursorController,
        out TMP_Text labelText)
    {
        GameObject buttonObject = CreateUiObject(name, parent);
        SetRect(buttonObject.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), position, new Vector2(145f, 54f));
        Image image = buttonObject.AddComponent<Image>();
        image.color = new Color(0.16f, 0.28f, 0.42f, 1f);
        Button button = buttonObject.AddComponent<Button>();
        button.targetGraphic = image;
        labelText = CreateText("Label", buttonObject.transform, label, 18, TextAlignmentOptions.Center);
        Stretch(labelText.rectTransform, 4f);
        ConfigureButtonCursor(buttonObject, cursorController);
        return button;
    }

    private static Sprite GetTowerIcon(TowerData towerData)
    {
        if (towerData is BarracksTowerData barracksData)
        {
            return barracksData.GetBarracksLevelData(1)?.PanelSprite;
        }

        return towerData != null ? towerData.GetLevelData(1)?.PanelSprite : null;
    }

    private static Canvas FindHudCanvas(Scene scene)
    {
        Canvas[] canvases = FindAllInScene<Canvas>(scene);
        return canvases.FirstOrDefault(canvas => canvas.name == "Canvas") ??
               canvases.FirstOrDefault(canvas => canvas.renderMode == RenderMode.ScreenSpaceOverlay) ??
               canvases.FirstOrDefault();
    }

    private static T FindInScene<T>(Scene scene, Func<T, bool> predicate = null) where T : Component
    {
        T[] components = FindAllInScene<T>(scene);
        return predicate == null ? components.FirstOrDefault() : components.FirstOrDefault(predicate);
    }

    private static T[] FindAllInScene<T>(Scene scene) where T : Component
    {
        return UnityEngine.Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Where(component => component != null && component.gameObject.scene == scene)
            .ToArray();
    }

    private static GameObject FindOrCreateRoot(Scene scene, string objectName)
    {
        GameObject existing = scene.GetRootGameObjects().FirstOrDefault(root => root.name == objectName);
        if (existing != null)
        {
            return existing;
        }

        GameObject root = new GameObject(objectName);
        SceneManager.MoveGameObjectToScene(root, scene);
        return root;
    }

    private static T GetOrAdd<T>(GameObject gameObject) where T : Component
    {
        T component = gameObject.GetComponent<T>();
        return component != null ? component : gameObject.AddComponent<T>();
    }

    private static void SetObject(UnityEngine.Object target, string propertyName, UnityEngine.Object value)
    {
        if (target == null)
        {
            return;
        }

        SerializedObject serialized = new SerializedObject(target);
        SerializedProperty property = serialized.FindProperty(propertyName);
        if (property == null)
        {
            Debug.LogError($"Missing serialized property {target.GetType().Name}.{propertyName}.", target);
            return;
        }

        property.objectReferenceValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetInt(UnityEngine.Object target, string propertyName, int value)
    {
        SerializedObject serialized = new SerializedObject(target);
        serialized.FindProperty(propertyName).intValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetObjectArray(SerializedProperty arrayProperty, UnityEngine.Object[] values)
    {
        arrayProperty.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++)
        {
            arrayProperty.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }
    }

    private static void ConfigureButtonCursor(GameObject buttonObject, GameCursorController cursorController)
    {
        UIButtonCursorHover hover = GetOrAdd<UIButtonCursorHover>(buttonObject);
        SetObject(hover, "cursorController", cursorController);
    }

    private static GameObject CreateUiObject(string name, Transform parent)
    {
        GameObject gameObject = new GameObject(name, typeof(RectTransform));
        gameObject.layer = 5;
        gameObject.transform.SetParent(parent, false);
        return gameObject;
    }

    private static Image CreateImage(string name, Transform parent, Color color)
    {
        GameObject gameObject = CreateUiObject(name, parent);
        Image image = gameObject.AddComponent<Image>();
        image.color = color;
        return image;
    }

    private static TMP_Text CreateText(
        string name,
        Transform parent,
        string value,
        float fontSize,
        TextAlignmentOptions alignment)
    {
        GameObject gameObject = CreateUiObject(name, parent);
        TextMeshProUGUI text = gameObject.AddComponent<TextMeshProUGUI>();
        text.text = value;
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.color = Color.white;
        text.raycastTarget = false;
        if (TMP_Settings.defaultFontAsset != null)
        {
            text.font = TMP_Settings.defaultFontAsset;
        }

        return text;
    }

    private static void SetRect(
        RectTransform rect,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 anchoredPosition,
        Vector2 sizeDelta)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = sizeDelta;
    }

    private static void Stretch(RectTransform rect, float inset)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(inset, inset);
        rect.offsetMax = new Vector2(-inset, -inset);
    }

    private static void DestroyChildIfPresent(Transform parent, string childName)
    {
        Transform existing = parent.Find(childName);
        if (existing != null)
        {
            UnityEngine.Object.DestroyImmediate(existing.gameObject);
        }
    }

    private sealed class InputReferenceLookup
    {
        private readonly Dictionary<string, InputActionReference> references;

        public InputActionAsset Asset { get; }

        public InputReferenceLookup(string assetPath)
        {
            Asset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(assetPath);
            references = AssetDatabase.LoadAllAssetsAtPath(assetPath)
                .OfType<InputActionReference>()
                .Where(reference => reference.action != null)
                .GroupBy(reference => reference.action.name)
                .ToDictionary(group => group.Key, group => group.First());
        }

        public InputActionReference Get(string actionName)
        {
            if (references.TryGetValue(actionName, out InputActionReference reference))
            {
                return reference;
            }

            Debug.LogError($"Input action reference '{actionName}' is missing from {InputActionsPath}.");
            return null;
        }
    }
}
#endif
