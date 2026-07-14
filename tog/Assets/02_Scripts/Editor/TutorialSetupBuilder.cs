using System;
using System.Collections.Generic;
using System.Linq;
using _02_Scripts._01_Datas;
using _02_Scripts._03_Manager;
using _02_Scripts._05_Enemy;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class TutorialSetupBuilder
{
    private const string ScenePath = "Assets/01_Scenes/TutorialStage.unity";
    private const string StageDataPath = "Assets/08_SO/Stage/Tutorial Stage Data.asset";
    private const string HighlightMaterialPath = "Assets/08_SO/Tutorial/Tutorial Highlight Material.mat";
    private const string MessageDataPath = "Assets/08_SO/Tutorial/Tutorial Message Data.asset";
    private const string MouseDataPath = "Assets/08_SO/Enemy/Mouse Enemy Data.asset";
    private const string ArcherDataPath = "Assets/08_SO/Tower/Archer Tower Data.asset";
    private const string LightningSkillPath = "Assets/08_SO/Skills/Lightning Skill.asset";
    private const string KoreanFontPath = "Assets/09_font/MyKoreanFont.asset";

    [MenuItem("Tools/Tower of Guardians/Setup Tutorial Stage")]
    public static void SetupTutorialStage()
    {
        StageData stageData = CreateOrUpdateStageData();
        TutorialMessageData messageData = CreateOrLoadMessageData();
        Material highlightMaterial = CreateOrLoadHighlightMaterial();
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        SceneManager.SetActiveScene(scene);

        EnemySpawner enemySpawner = RequireSingle<EnemySpawner>();
        WaveManager waveManager = RequireSingle<WaveManager>();
        PoolManager poolManager = RequireSingle<PoolManager>();
        TowerSpawner towerSpawner = RequireSingle<TowerSpawner>();
        TowerSelectionManager selectionManager = RequireSingle<TowerSelectionManager>();
        SkillController skillController = RequireSingle<SkillController>();
        GameTimeController timeController = RequireSingle<GameTimeController>();
        WaveIntermissionController intermission = RequireSingle<WaveIntermissionController>();
        PlayerGold playerGold = RequireSingle<PlayerGold>();

        Transform[] tutorialPath = GetDirectChildren(RequireSceneObject("FirstWayPoint").transform);
        RequireValidPath("Tutorial", tutorialPath);

        ConfigureEnemySpawner(enemySpawner, tutorialPath);
        SetObject(waveManager, "stageData", stageData);
        foreach (TextTMPViewer viewer in FindAll<TextTMPViewer>()) SetObject(viewer, "stageData", stageData);
        SetInt(playerGold, "currentGold", 300);

        Canvas canvas = FindAll<Canvas>().OrderByDescending(value => value.sortingOrder).FirstOrDefault();
        if (canvas == null) throw new InvalidOperationException("TutorialStage needs its existing Canvas.");
        TMP_FontAsset koreanFont = RequireAsset<TMP_FontAsset>(KoreanFontPath);
        Button styleButton = FindAll<Button>().FirstOrDefault();

        DestroySceneObjectIfPresent("TutorialRoot");
        DestroySceneObjectIfPresent("TutorialPracticeAreas");

        GameObject tutorialRoot = CreateUIObject("TutorialRoot", canvas.transform);
        Stretch(tutorialRoot.GetComponent<RectTransform>());
        TutorialSkillUseRule skillRule = tutorialRoot.AddComponent<TutorialSkillUseRule>();
        TutorialTowerPlacementRule placementRule = tutorialRoot.AddComponent<TutorialTowerPlacementRule>();
        SceneTransitionService transitionService = FindAll<SceneTransitionService>().FirstOrDefault();
        if (transitionService == null) transitionService = tutorialRoot.AddComponent<SceneTransitionService>();

        TutorialOverlayView overlay = CreateOverlay(tutorialRoot.transform, canvas, koreanFont, styleButton,
            out RectTransform focusFrame, out RectTransform secondaryFocusFrame);
        TutorialLaneHighlighter highlighter = CreateHighlighter(tutorialRoot.transform, highlightMaterial);
        TutorialCompletionPresenter completion = CreateCompletion(
            tutorialRoot.transform, koreanFont, styleButton, transitionService);
        TutorialSequenceController sequence = tutorialRoot.AddComponent<TutorialSequenceController>();

        Tile[] tiles = FindAll<Tile>().Where(tile => tile != null).ToArray();
        if (tiles.Length < 1) throw new InvalidOperationException("TutorialStage needs at least one Tile component.");
        Tile archerTile = FindBestTile(tiles, tutorialPath, null, null);

        GameObject practiceRoot = new GameObject("TutorialPracticeAreas");
        SceneManager.MoveGameObjectToScene(practiceRoot, scene);
        Collider2D lightningArea = CreatePracticeArea(practiceRoot.transform, "lightningPracticeArea", tutorialPath, 0.32f, new Vector2(2.4f, 2.1f));

        TowerData archerData = RequireAsset<TowerData>(ArcherDataPath);
        ConfigureTowerSpawner(towerSpawner, enemySpawner, waveManager, placementRule, archerData);
        ConfigureSkillController(skillController, skillRule);
        ConfigureSequence(sequence, timeController, enemySpawner, waveManager, intermission, towerSpawner,
            selectionManager, skillController, skillRule, placementRule, overlay, highlighter, completion, playerGold,
            archerData, tutorialPath, messageData, archerTile, lightningArea);
        ConfigureCompletionRecorder(sequence);

        DestroySceneObjectIfPresent("SecondWayPoint ");
        DestroySceneObjectIfPresent("SecondWayPoint");
        DestroySceneObjectIfPresent("ThirdWayPoint");

        AddTutorialToBuildSettings();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        CommonSettingsPrefabBuilder.CreateOrUpdatePrefab();
        StageSystemsSetupBuilder.SetupSettingsForScene(ScenePath);
        AudioIntegrationSetupBuilder.ConfigureSceneAudio(ScenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Scene verificationScene = SceneManager.GetSceneByPath(ScenePath);
        if (verificationScene.IsValid() == false)
        {
            verificationScene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }
        int missingScripts = CountMissingScripts(verificationScene);
        if (missingScripts != 0) throw new InvalidOperationException($"TutorialStage contains {missingScripts} Missing Script component(s).");
        Debug.Log("TutorialStage setup completed: typed paths, stage data, tutorial UI, practice areas, and Build Settings are serialized.");
    }

    private static void ConfigureTowerSpawner(
        TowerSpawner spawner,
        EnemySpawner enemySpawner,
        WaveManager waveManager,
        TutorialTowerPlacementRule placementRule,
        TowerData archer)
    {
        SerializedObject serialized = new SerializedObject(spawner);
        Set(serialized, "enemySpawner", enemySpawner);
        Set(serialized, "stagePathProviderSource", enemySpawner);
        Set(serialized, "waveManager", waveManager);
        Set(serialized, "placementRuleSource", placementRule);
        SerializedProperty available = serialized.FindProperty("availableTowerData");
        available.arraySize = 1;
        available.GetArrayElementAtIndex(0).objectReferenceValue = archer;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void ConfigureSkillController(SkillController controller, TutorialSkillUseRule rule)
    {
        SerializedObject serialized = new SerializedObject(controller);
        SerializedProperty slots = serialized.FindProperty("skillSlots");
        slots.arraySize = 1;
        slots.GetArrayElementAtIndex(0).objectReferenceValue = RequireAsset<SkillData>(LightningSkillPath);
        Set(serialized, "skillUseRuleSource", rule);
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    public static void SetupTutorialStageBatch()
    {
        try
        {
            SetupTutorialStage();
            EditorApplication.Exit(0);
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            EditorApplication.Exit(1);
        }
    }

    public static void VerifyMessagePersistenceBatch()
    {
        const string sentinel = "__TUTORIAL_MESSAGE_BUILDER_PRESERVATION_CHECK__";
        TutorialMessageData data = null;
        string original = null;
        int result = 1;
        try
        {
            data = CreateOrLoadMessageData();
            SerializedObject before = new SerializedObject(data);
            SerializedProperty field = before.FindProperty("pathIntroMessage");
            original = field.stringValue;
            field.stringValue = sentinel;
            before.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssets();

            SetupTutorialStage();

            data = AssetDatabase.LoadAssetAtPath<TutorialMessageData>(MessageDataPath);
            SerializedObject after = new SerializedObject(data);
            if (after.FindProperty("pathIntroMessage").stringValue != sentinel)
            {
                throw new InvalidOperationException("TutorialSetupBuilder overwrote an Inspector-edited tutorial message.");
            }

            Debug.Log("TUTORIAL_MESSAGE_BUILDER_PERSISTENCE_VERIFICATION_PASSED");
            result = 0;
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
        }
        finally
        {
            data = AssetDatabase.LoadAssetAtPath<TutorialMessageData>(MessageDataPath);
            if (data != null && original != null)
            {
                SerializedObject restore = new SerializedObject(data);
                restore.FindProperty("pathIntroMessage").stringValue = original;
                restore.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(data);
                AssetDatabase.SaveAssets();
            }

            EditorApplication.Exit(result);
        }
    }

    private static StageData CreateOrUpdateStageData()
    {
        StageData data = AssetDatabase.LoadAssetAtPath<StageData>(StageDataPath);
        if (data == null)
        {
            data = ScriptableObject.CreateInstance<StageData>();
            AssetDatabase.CreateAsset(data, StageDataPath);
        }

        SerializedObject serialized = new SerializedObject(data);
        SerializedProperty waves = serialized.FindProperty("waves");
        waves.arraySize = 1;
        ConfigureWave(waves.GetArrayElementAtIndex(0), RequireAsset<EnemyData>(MouseDataPath), 1, 0.2f, StagePathId.Ground);
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(data);
        return data;
    }

    private static TutorialMessageData CreateOrLoadMessageData()
    {
        EnsureFolder("Assets/08_SO/Tutorial");
        TutorialMessageData data = AssetDatabase.LoadAssetAtPath<TutorialMessageData>(MessageDataPath);
        if (data != null)
        {
            return data;
        }

        data = ScriptableObject.CreateInstance<TutorialMessageData>();
        AssetDatabase.CreateAsset(data, MessageDataPath);
        EditorUtility.SetDirty(data);
        return data;
    }

    private static void ConfigureWave(SerializedProperty wave, EnemyData enemy, int count, float spawnTime, StagePathId pathId)
    {
        SerializedProperty enemies = wave.FindPropertyRelative("enemies");
        enemies.arraySize = 1;
        enemies.GetArrayElementAtIndex(0).objectReferenceValue = enemy;
        wave.FindPropertyRelative("maxEnemyCount").intValue = count;
        wave.FindPropertyRelative("spawnTime").floatValue = spawnTime;
        wave.FindPropertyRelative("pathId").enumValueIndex = (int)pathId;
    }

    private static void ConfigureEnemySpawner(EnemySpawner spawner, Transform[] tutorialPath)
    {
        SerializedObject serialized = new SerializedObject(spawner);
        SetTransformArray(serialized.FindProperty("wayPoints"), tutorialPath);
        SerializedProperty paths = serialized.FindProperty("stagePaths");
        paths.arraySize = 3;
        ConfigurePath(paths.GetArrayElementAtIndex(0), StagePathId.Ground, tutorialPath);
        ConfigurePath(paths.GetArrayElementAtIndex(1), StagePathId.Air, tutorialPath);
        ConfigurePath(paths.GetArrayElementAtIndex(2), StagePathId.Boss, tutorialPath);
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void ConfigurePath(SerializedProperty definition, StagePathId id, Transform[] points)
    {
        definition.FindPropertyRelative("id").enumValueIndex = (int)id;
        SetTransformArray(definition.FindPropertyRelative("wayPoints"), points);
    }

    private static void SetTransformArray(SerializedProperty property, Transform[] values)
    {
        property.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
    }

    private static TutorialOverlayView CreateOverlay(
        Transform parent,
        Canvas canvas,
        TMP_FontAsset font,
        Button styleButton,
        out RectTransform focusFrame,
        out RectTransform secondaryFocusFrame)
    {
        GameObject overlayObject = CreateUIObject("TutorialOverlay", parent);
        Stretch(overlayObject.GetComponent<RectTransform>());
        Image overlayImage = overlayObject.AddComponent<Image>();
        overlayImage.color = new Color(0f, 0f, 0f, 0.06f);
        overlayImage.raycastTarget = false;
        TutorialOverlayView view = overlayObject.AddComponent<TutorialOverlayView>();

        GameObject panel = CreateUIObject("TutorialMessagePanel", overlayObject.transform);
        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = panelRect.anchorMax = new Vector2(0.5f, 1f);
        panelRect.pivot = new Vector2(0.5f, 1f);
        panelRect.anchoredPosition = new Vector2(0f, -28f);
        panelRect.sizeDelta = new Vector2(900f, 150f);
        Image panelImage = panel.AddComponent<Image>();
        panelImage.color = new Color(0.055f, 0.07f, 0.1f, 0.94f);

        TextMeshProUGUI message = CreateText("TutorialMessageText", panel.transform, font, 28f, TextAlignmentOptions.Center);
        Stretch(message.rectTransform, 28f, 115f, 22f, 16f);
        message.text = string.Empty;

        Button continueButton = CreateButton("ContinueButton", panel.transform, font, styleButton, "계속");
        RectTransform continueRect = continueButton.GetComponent<RectTransform>();
        continueRect.anchorMin = continueRect.anchorMax = new Vector2(0.5f, 0f);
        continueRect.pivot = new Vector2(0.5f, 0f);
        continueRect.anchoredPosition = new Vector2(0f, 12f);
        continueRect.sizeDelta = new Vector2(180f, 48f);

        focusFrame = CreateFocusFrame("FocusFrame", overlayObject.transform);
        secondaryFocusFrame = CreateFocusFrame("FocusArrow", overlayObject.transform);
        SerializedObject serialized = new SerializedObject(view);
        serialized.FindProperty("messagePanel").objectReferenceValue = panel;
        serialized.FindProperty("messageText").objectReferenceValue = message;
        serialized.FindProperty("continueButton").objectReferenceValue = continueButton;
        serialized.FindProperty("focusFrame").objectReferenceValue = focusFrame;
        serialized.FindProperty("secondaryFocusFrame").objectReferenceValue = secondaryFocusFrame;
        serialized.FindProperty("rootCanvas").objectReferenceValue = canvas;
        serialized.FindProperty("uiCamera").objectReferenceValue = canvas.worldCamera;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        return view;
    }

    private static TutorialLaneHighlighter CreateHighlighter(Transform parent, Material material)
    {
        LineRenderer lane = CreateLineRenderer("LaneHighlight", parent, material);
        LineRenderer area = CreateLineRenderer("SkillPracticeAreaHighlight", parent, material);
        TutorialLaneHighlighter highlighter = lane.gameObject.AddComponent<TutorialLaneHighlighter>();
        SerializedObject serialized = new SerializedObject(highlighter);
        serialized.FindProperty("laneRenderer").objectReferenceValue = lane;
        serialized.FindProperty("areaRenderer").objectReferenceValue = area;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        lane.gameObject.SetActive(false);
        area.gameObject.SetActive(false);
        return highlighter;
    }

    private static TutorialCompletionPresenter CreateCompletion(
        Transform parent,
        TMP_FontAsset font,
        Button styleButton,
        SceneTransitionService transition)
    {
        GameObject panel = CreateUIObject("TutorialCompletionPanel", parent);
        RectTransform rect = panel.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(720f, 330f);
        Image image = panel.AddComponent<Image>();
        image.color = new Color(0.04f, 0.055f, 0.08f, 0.98f);
        TextMeshProUGUI title = CreateText("CompletionTitle", panel.transform, font, 38f, TextAlignmentOptions.Center);
        title.text = "훈련 완료!\n이제 실전에서 왕국을 지켜주세요.";
        title.rectTransform.anchorMin = title.rectTransform.anchorMax = new Vector2(0.5f, 0.72f);
        title.rectTransform.sizeDelta = new Vector2(650f, 130f);

        Button first = CreateButton("StartGameButton", panel.transform, font, styleButton, "실전 시작");
        RectTransform firstRect = first.GetComponent<RectTransform>();
        firstRect.anchorMin = firstRect.anchorMax = new Vector2(0.32f, 0.22f);
        firstRect.sizeDelta = new Vector2(230f, 64f);
        Button select = CreateButton("StageSelectButton", panel.transform, font, styleButton, "스테이지 선택");
        RectTransform selectRect = select.GetComponent<RectTransform>();
        selectRect.anchorMin = selectRect.anchorMax = new Vector2(0.68f, 0.22f);
        selectRect.sizeDelta = new Vector2(230f, 64f);

        TutorialCompletionPresenter presenter = panel.AddComponent<TutorialCompletionPresenter>();
        SerializedObject serialized = new SerializedObject(presenter);
        serialized.FindProperty("panel").objectReferenceValue = panel;
        serialized.FindProperty("startGameButton").objectReferenceValue = first;
        serialized.FindProperty("stageSelectButton").objectReferenceValue = select;
        serialized.FindProperty("sceneTransitionService").objectReferenceValue = transition;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        panel.SetActive(false);
        return presenter;
    }

    private static void ConfigureSequence(
        TutorialSequenceController sequence,
        GameTimeController timeController,
        EnemySpawner enemySpawner,
        WaveManager waveManager,
        WaveIntermissionController intermission,
        TowerSpawner towerSpawner,
        TowerSelectionManager selectionManager,
        SkillController skillController,
        TutorialSkillUseRule skillRule,
        TutorialTowerPlacementRule placementRule,
        TutorialOverlayView overlay,
        TutorialLaneHighlighter highlighter,
        TutorialCompletionPresenter completion,
        PlayerGold playerGold,
        TowerData archerData,
        Transform[] tutorialPath,
        TutorialMessageData messageData,
        Tile archerTile,
        Collider2D lightningArea)
    {
        GameObject archerObject = RequireSceneObject("ArchorTowerImage");
        GameObject barracksObject = RequireSceneObject("BarracksTowerImage");
        GameObject wizardObject = RequireSceneObject("WizardTowerImage");
        GameObject waveObject = RequireSceneObject("WaveStartButton");
        GameObject speedObject = RequireSceneObject("GameSpeedHUD");
        GameObject towerPanel = RequireSceneObject("TowerInfoPanel");
        GameObject upgradeObject = RequireSceneObject("UpgradeButton");
        GameObject sellObject = RequireSceneObject("SellButton ");
        GameObject attackObject = RequireSceneObject("AttackModeButton");

        SerializedObject serialized = new SerializedObject(sequence);
        Set(serialized, "gameTimeController", timeController);
        Set(serialized, "enemySpawner", enemySpawner);
        Set(serialized, "waveManager", waveManager);
        Set(serialized, "intermissionController", intermission);
        Set(serialized, "towerSpawner", towerSpawner);
        Set(serialized, "towerSelectionManager", selectionManager);
        Set(serialized, "skillController", skillController);
        Set(serialized, "skillUseRule", skillRule);
        Set(serialized, "towerPlacementRule", placementRule);
        Set(serialized, "overlayView", overlay);
        Set(serialized, "laneHighlighter", highlighter);
        Set(serialized, "completionPresenter", completion);
        Set(serialized, "playerGold", playerGold);
        Set(serialized, "archerTowerData", archerData);
        Set(serialized, "barracksTowerData", null);
        Set(serialized, "wizardTowerData", null);
        SetTransformArray(serialized.FindProperty("tutorialPath"), tutorialPath);
        Set(serialized, "messageData", messageData);
        Set(serialized, "archerPlacementTile", archerTile);
        Set(serialized, "barracksPlacementTile", null);
        Set(serialized, "wizardPlacementTile", null);
        Set(serialized, "lightningPracticeArea", lightningArea);
        Set(serialized, "meteorPracticeArea", null);
        Set(serialized, "soldierPracticeArea", null);
        Set(serialized, "playerHpText", RectOf(RequireSceneObject("PlayerHPText")));
        Set(serialized, "playerGoldText", RectOf(RequireSceneObject("PlayerGoldText")));
        Set(serialized, "archerButtonTarget", RectOf(archerObject));
        Set(serialized, "barracksButtonTarget", RectOf(barracksObject));
        Set(serialized, "wizardButtonTarget", RectOf(wizardObject));
        Set(serialized, "waveButtonTarget", RectOf(waveObject));
        Set(serialized, "towerInfoPanelTarget", RectOf(towerPanel));
        Set(serialized, "upgradeButtonTarget", RectOf(upgradeObject));
        Set(serialized, "attackModeButtonTarget", RectOf(attackObject));
        Set(serialized, "skillHudTarget", RectOf(RequireSceneObject("SkillHUD")));
        Set(serialized, "skillSlot1Target", RectOf(RequireSceneObject("SkillSlot1")));
        Set(serialized, "skillSlot2Target", RectOf(RequireSceneObject("SkillSlot2")));
        Set(serialized, "skillSlot3Target", RectOf(RequireSceneObject("SkillSlot3")));
        Set(serialized, "gameSpeedTarget", RectOf(speedObject));
        Set(serialized, "archerButton", FindButton(archerObject));
        Set(serialized, "barracksButton", FindButton(barracksObject));
        Set(serialized, "wizardButton", FindButton(wizardObject));
        Set(serialized, "waveButton", FindButton(waveObject));
        Set(serialized, "upgradeButton", FindButton(upgradeObject));
        Set(serialized, "sellButton", FindButton(sellObject));
        Set(serialized, "attackModeButton", FindButton(attackObject));
        Set(serialized, "speedButton", FindButton(speedObject));
        Set(serialized, "skillSlot1Button", FindButton(RequireSceneObject("SkillSlot1")));
        Set(serialized, "skillSlot2Button", FindButton(RequireSceneObject("SkillSlot2")));
        Set(serialized, "skillSlot3Button", FindButton(RequireSceneObject("SkillSlot3")));
        Selectable[] gated = FindAll<Selectable>()
            .Where(selectable => selectable != null && selectable.transform.IsChildOf(sequence.transform) == false)
            .ToArray();
        SerializedProperty gatedProperty = serialized.FindProperty("gatedSelectables");
        gatedProperty.arraySize = gated.Length;
        for (int i = 0; i < gated.Length; i++) gatedProperty.GetArrayElementAtIndex(i).objectReferenceValue = gated[i];
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void ConfigureCompletionRecorder(TutorialSequenceController sequence)
    {
        StageCompletionRecorder recorder = sequence.GetComponent<StageCompletionRecorder>();
        if (recorder != null)
        {
            UnityEngine.Object.DestroyImmediate(recorder);
        }
    }

    private static Collider2D CreatePracticeArea(
        Transform parent,
        string name,
        Transform[] path,
        float pathT,
        Vector2 size,
        Vector2 offset = default)
    {
        GameObject area = new GameObject(name);
        area.transform.SetParent(parent, false);
        area.transform.position = GetPathPosition(path, pathT) + (Vector3)offset;
        BoxCollider2D collider = area.AddComponent<BoxCollider2D>();
        collider.isTrigger = true;
        collider.size = size;
        return collider;
    }

    private static Vector3 GetPathPosition(Transform[] path, float t)
    {
        if (path == null || path.Length < 2) return Vector3.zero;
        return Vector3.Lerp(path[0].position, path[path.Length - 1].position, Mathf.Clamp01(t));
    }

    private static Tile FindBestTile(Tile[] tiles, Transform[] primary, Transform[] secondary, HashSet<Tile> excluded)
    {
        Tile best = null;
        float bestScore = float.PositiveInfinity;
        foreach (Tile tile in tiles)
        {
            if (tile == null || excluded != null && excluded.Contains(tile)) continue;
            float score = DistanceToPath(tile.transform.position, primary);
            if (secondary != null) score += DistanceToPath(tile.transform.position, secondary) * 0.45f;
            if (score < bestScore)
            {
                best = tile;
                bestScore = score;
            }
        }
        if (best == null) throw new InvalidOperationException("No placement Tile could be selected for the tutorial.");
        return best;
    }

    private static float DistanceToPath(Vector2 point, Transform[] path)
    {
        float best = float.PositiveInfinity;
        for (int i = 0; i < path.Length - 1; i++)
        {
            Vector2 start = path[i].position;
            Vector2 end = path[i + 1].position;
            Vector2 segment = end - start;
            float length = segment.sqrMagnitude;
            float t = length <= Mathf.Epsilon ? 0f : Mathf.Clamp01(Vector2.Dot(point - start, segment) / length);
            best = Mathf.Min(best, Vector2.Distance(point, start + segment * t));
        }
        return best;
    }

    private static Material CreateOrLoadHighlightMaterial()
    {
        EnsureFolder("Assets/08_SO/Tutorial");
        Material material = AssetDatabase.LoadAssetAtPath<Material>(HighlightMaterialPath);
        if (material != null) return material;
        Shader shader = Shader.Find("Sprites/Default");
        if (shader == null) throw new InvalidOperationException("Sprites/Default shader is unavailable.");
        material = new Material(shader) { name = "Tutorial Highlight Material" };
        AssetDatabase.CreateAsset(material, HighlightMaterialPath);
        return material;
    }

    private static LineRenderer CreateLineRenderer(string name, Transform parent, Material material)
    {
        GameObject gameObject = new GameObject(name);
        gameObject.transform.SetParent(parent, false);
        LineRenderer renderer = gameObject.AddComponent<LineRenderer>();
        renderer.useWorldSpace = true;
        renderer.loop = false;
        renderer.material = material;
        renderer.numCapVertices = 5;
        renderer.numCornerVertices = 5;
        renderer.sortingOrder = 32000;
        return renderer;
    }

    private static RectTransform CreateFocusFrame(string name, Transform parent)
    {
        GameObject frame = CreateUIObject(name, parent);
        Image image = frame.AddComponent<Image>();
        image.color = new Color(1f, 0.8f, 0.1f, 0.22f);
        image.raycastTarget = false;
        frame.SetActive(false);
        return frame.GetComponent<RectTransform>();
    }

    private static Button CreateButton(string name, Transform parent, TMP_FontAsset font, Button style, string label)
    {
        GameObject gameObject = CreateUIObject(name, parent);
        Image image = gameObject.AddComponent<Image>();
        image.color = style != null && style.targetGraphic is Image styleImage
            ? styleImage.color
            : new Color(0.22f, 0.4f, 0.62f, 1f);
        Button button = gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        TextMeshProUGUI text = CreateText("Label", gameObject.transform, font, 24f, TextAlignmentOptions.Center);
        text.text = label;
        Stretch(text.rectTransform);
        return button;
    }

    private static TextMeshProUGUI CreateText(string name, Transform parent, TMP_FontAsset font, float size, TextAlignmentOptions alignment)
    {
        GameObject gameObject = CreateUIObject(name, parent);
        TextMeshProUGUI text = gameObject.AddComponent<TextMeshProUGUI>();
        text.font = font;
        text.fontSize = size;
        text.alignment = alignment;
        text.color = Color.white;
        text.raycastTarget = false;
        return text;
    }

    private static GameObject CreateUIObject(string name, Transform parent)
    {
        GameObject gameObject = new GameObject(name, typeof(RectTransform));
        gameObject.transform.SetParent(parent, false);
        return gameObject;
    }

    private static void Stretch(RectTransform rect, float left = 0f, float top = 0f, float right = 0f, float bottom = 0f)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(left, bottom);
        rect.offsetMax = new Vector2(-right, -top);
    }

    private static RectTransform RectOf(GameObject gameObject)
    {
        RectTransform rect = gameObject != null ? gameObject.GetComponent<RectTransform>() : null;
        if (rect == null) throw new InvalidOperationException($"{gameObject?.name ?? "Object"} needs a RectTransform.");
        return rect;
    }

    private static Button FindButton(GameObject gameObject)
    {
        Button button = gameObject.GetComponent<Button>() ?? gameObject.GetComponentInParent<Button>() ??
                        gameObject.GetComponentInChildren<Button>(true);
        if (button == null) throw new InvalidOperationException($"{gameObject.name} has no associated Button.");
        return button;
    }

    private static Transform[] GetDirectChildren(Transform parent)
    {
        Transform[] result = new Transform[parent.childCount];
        for (int i = 0; i < parent.childCount; i++) result[i] = parent.GetChild(i);
        return result;
    }

    private static void RequireValidPath(string label, Transform[] path)
    {
        if (path == null || path.Length < 2 || path.Any(point => point == null))
            throw new InvalidOperationException($"{label} path needs at least two non-null direct child WayPoints.");
    }

    private static T RequireSingle<T>() where T : UnityEngine.Object
    {
        T[] values = FindAll<T>();
        if (values.Length != 1) throw new InvalidOperationException($"TutorialStage needs exactly one {typeof(T).Name}; found {values.Length}.");
        return values[0];
    }

    private static T[] FindAll<T>() where T : UnityEngine.Object
    {
        return UnityEngine.Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Where(value => value != null && (!(value is Component component) || component.gameObject.scene.IsValid()))
            .ToArray();
    }

    private static GameObject RequireSceneObject(string exactName)
    {
        GameObject result = FindSceneObject(exactName);
        if (result == null) throw new InvalidOperationException($"TutorialStage is missing '{exactName}'.");
        return result;
    }

    private static GameObject FindSceneObject(string exactName)
    {
        foreach (Transform transform in FindAll<Transform>())
        {
            if (transform.name == exactName) return transform.gameObject;
        }
        return null;
    }

    private static void DestroySceneObjectIfPresent(string exactName)
    {
        GameObject existing = FindSceneObject(exactName);
        if (existing != null) UnityEngine.Object.DestroyImmediate(existing);
    }

    private static void SetObject(UnityEngine.Object target, string propertyName, UnityEngine.Object value)
    {
        SerializedObject serialized = new SerializedObject(target);
        Set(serialized, propertyName, value);
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetInt(UnityEngine.Object target, string propertyName, int value)
    {
        SerializedObject serialized = new SerializedObject(target);
        SerializedProperty property = serialized.FindProperty(propertyName) ??
                                      throw new InvalidOperationException($"{target.name}.{propertyName} was not found.");
        property.intValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void Set(SerializedObject serialized, string propertyName, UnityEngine.Object value)
    {
        SerializedProperty property = serialized.FindProperty(propertyName) ??
                                      throw new InvalidOperationException($"{serialized.targetObject.name}.{propertyName} was not found.");
        property.objectReferenceValue = value;
    }

    private static T RequireAsset<T>(string path) where T : UnityEngine.Object
    {
        T asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset == null) throw new InvalidOperationException($"Required asset is missing: {path}");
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

    private static void AddTutorialToBuildSettings()
    {
        List<EditorBuildSettingsScene> scenes = EditorBuildSettings.scenes.ToList();
        if (scenes.Any(scene => scene.path == ScenePath) == false)
            scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    private static int CountMissingScripts(Scene scene)
    {
        int count = 0;
        foreach (GameObject root in scene.GetRootGameObjects())
        foreach (Transform transform in root.GetComponentsInChildren<Transform>(true))
            count += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(transform.gameObject);
        return count;
    }
}
