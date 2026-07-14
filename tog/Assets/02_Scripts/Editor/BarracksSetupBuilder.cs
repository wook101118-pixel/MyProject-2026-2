using System;
using System.Collections.Generic;
using System.IO;
using _02_Scripts._05_Enemy;
using _02_Scripts._03_Manager;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class BarracksSetupBuilder
{
    private const string FirstStageScenePath = "Assets/01_Scenes/FirstStage.unity";
    private const string BarracksAssetFolder = "Assets/03_Assets/Map/Isometric Tower Defense Pack/Sprites/Towers/Barrack";
    private const string AnimationFolder = "Assets/06_Animation/Towers/Barracks/Soldier";
    private const string SoldierPrefabFolder = "Assets/05_Prefabs/Units/Soldiers";
    private const string TowerPrefabFolder = "Assets/05_Prefabs/Tower/Barracks";
    private const string BarracksDataPath = "Assets/08_SO/Tower/Barracks Tower Data.asset";
    private const string ArcherDataPath = "Assets/08_SO/Tower/Archer Tower Data.asset";
    private const string SoldierPrefabPath = SoldierPrefabFolder + "/BarracksSoldier.prefab";
    private const string BarracksPrefabPath = TowerPrefabFolder + "/BarracksTower.prefab";

    [MenuItem("Tools/Tower of Guardians/Setup Barracks Tower")]
    public static void SetupBarracksTower()
    {
        EnsureFolder(AnimationFolder);
        EnsureFolder(SoldierPrefabFolder);
        EnsureFolder(TowerPrefabFolder);

        Sprite barracksLevel1 = LoadFirstSprite($"{BarracksAssetFolder}/barrack_level_1.png");
        Sprite barracksLevel2 = LoadFirstSprite($"{BarracksAssetFolder}/barrack_level_2.png");
        Sprite rallyMarkerSprite = LoadFirstSprite($"{BarracksAssetFolder}/shield.png");

        Sprite[] level1Idle = LoadSprites($"{BarracksAssetFolder}/Knight 1Level Idle.png");
        Sprite[] level1Walk = LoadSprites($"{BarracksAssetFolder}/Knight 1Level Run.png");
        Sprite[] level1Attack = LoadSprites($"{BarracksAssetFolder}/Knight 1Level.png");
        Sprite[] level2Idle = LoadSprites($"{BarracksAssetFolder}/Kight 2Level Idle.png");
        Sprite[] level2Walk = LoadSprites($"{BarracksAssetFolder}/Knight 2Level Run.png");
        Sprite[] level2Attack = LoadSprites($"{BarracksAssetFolder}/Kight 2Level.png");

        SoldierAnimationAssets level1Animation = CreateSoldierAnimationSet(
            "Soldier_Level1",
            level1Idle,
            level1Walk,
            level1Attack);
        SoldierAnimationAssets level2Animation = CreateSoldierAnimationSet(
            "Soldier_Level2",
            level2Idle,
            level2Walk,
            level2Attack);

        BarracksTowerData barracksData = LoadOrCreateBarracksData();
        GameObject soldierPrefab = CreateSoldierPrefab(level1Animation);
        GameObject barracksPrefab = CreateBarracksPrefab(barracksData, barracksLevel1, rallyMarkerSprite);

        ConfigureBarracksData(
            barracksData,
            barracksPrefab,
            soldierPrefab,
            barracksLevel1,
            barracksLevel2,
            level1Animation,
            level2Animation);

        UpdateBarracksPrefabDataReference(barracksPrefab, barracksData);
        UpdateEnemyDataAssets();
        UpdateFirstStageScene(barracksData, barracksLevel1);
        TowerVisualSetupBuilder.ApplyBarracksVisuals();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Barracks Tower setup completed.");
    }

    public static void SetupBarracksTowerBatch()
    {
        SetupBarracksTower();
        EditorApplication.Exit(0);
    }

    private static BarracksTowerData LoadOrCreateBarracksData()
    {
        BarracksTowerData data = AssetDatabase.LoadAssetAtPath<BarracksTowerData>(BarracksDataPath);
        if (data != null)
        {
            return data;
        }

        data = ScriptableObject.CreateInstance<BarracksTowerData>();
        AssetDatabase.CreateAsset(data, BarracksDataPath);
        return data;
    }

    private static SoldierAnimationAssets CreateSoldierAnimationSet(
        string prefix,
        Sprite[] idleSprites,
        Sprite[] walkSprites,
        Sprite[] attackSprites)
    {
        AnimationClip idleClip = CreateSpriteClip(
            $"{AnimationFolder}/{prefix}_Idle.anim",
            idleSprites,
            4,
            true,
            false);
        AnimationClip walkClip = CreateSpriteClip(
            $"{AnimationFolder}/{prefix}_Walk.anim",
            walkSprites.Length > 0 ? walkSprites : idleSprites,
            6,
            true,
            false);
        AnimationClip attackClip = CreateSpriteClip(
            $"{AnimationFolder}/{prefix}_Attack.anim",
            attackSprites.Length > 0 ? attackSprites : idleSprites,
            10,
            false,
            true);

        AnimatorController controller = CreateSoldierController(
            $"{AnimationFolder}/{prefix}.controller",
            idleClip,
            walkClip,
            attackClip);

        return new SoldierAnimationAssets
        {
            IdleClip = idleClip,
            WalkClip = walkClip,
            AttackClip = attackClip,
            Controller = controller,
            IdleSprite = idleSprites.Length > 0 ? idleSprites[0] : null
        };
    }

    private static AnimationClip CreateSpriteClip(
        string path,
        Sprite[] sprites,
        int samples,
        bool loop,
        bool addAttackEvent)
    {
        if (sprites == null || sprites.Length == 0)
        {
            Debug.LogWarning($"No sprites found for {path}. Animation clip was not created.");
            return null;
        }

        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (clip == null)
        {
            clip = new AnimationClip();
            AssetDatabase.CreateAsset(clip, path);
        }

        clip.ClearCurves();
        clip.frameRate = Mathf.Max(1, samples);
        clip.wrapMode = loop ? WrapMode.Loop : WrapMode.Once;

        ObjectReferenceKeyframe[] keyframes = new ObjectReferenceKeyframe[sprites.Length];
        for (int i = 0; i < sprites.Length; i++)
        {
            keyframes[i] = new ObjectReferenceKeyframe
            {
                time = i / clip.frameRate,
                value = sprites[i]
            };
        }

        EditorCurveBinding spriteBinding = EditorCurveBinding.PPtrCurve(
            string.Empty,
            typeof(SpriteRenderer),
            "m_Sprite");
        AnimationUtility.SetObjectReferenceCurve(clip, spriteBinding, keyframes);
        SetClipLoopTime(clip, loop);

        if (addAttackEvent)
        {
            float lastFrameTime = Mathf.Max(0.01f, (sprites.Length - 1) / clip.frameRate);
            AnimationUtility.SetAnimationEvents(
                clip,
                new[]
                {
                    new AnimationEvent
                    {
                        functionName = nameof(SoldierAnimationEventRelay.ApplyAttackHit),
                        time = Mathf.Clamp(lastFrameTime * 0.55f, 0.01f, lastFrameTime)
                    }
                });
        }
        else
        {
            AnimationUtility.SetAnimationEvents(clip, Array.Empty<AnimationEvent>());
        }

        EditorUtility.SetDirty(clip);
        return clip;
    }

    private static AnimatorController CreateSoldierController(
        string path,
        AnimationClip idleClip,
        AnimationClip walkClip,
        AnimationClip attackClip)
    {
        AssetDatabase.DeleteAsset(path);
        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(path);
        controller.AddParameter("IsMoving", AnimatorControllerParameterType.Bool);
        controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);

        AnimatorStateMachine stateMachine = controller.layers[0].stateMachine;
        AnimatorState idle = stateMachine.AddState("Idle", new Vector3(240f, 60f, 0f));
        AnimatorState walk = stateMachine.AddState("Walk", new Vector3(500f, 60f, 0f));
        AnimatorState attack = stateMachine.AddState("Attack", new Vector3(370f, 230f, 0f));

        idle.motion = idleClip;
        walk.motion = walkClip;
        attack.motion = attackClip;
        stateMachine.defaultState = idle;

        AnimatorStateTransition idleToWalk = idle.AddTransition(walk);
        ConfigureInstantTransition(idleToWalk);
        idleToWalk.AddCondition(AnimatorConditionMode.If, 0f, "IsMoving");

        AnimatorStateTransition walkToIdle = walk.AddTransition(idle);
        ConfigureInstantTransition(walkToIdle);
        walkToIdle.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsMoving");

        AnimatorStateTransition idleToAttack = idle.AddTransition(attack);
        ConfigureInstantTransition(idleToAttack);
        idleToAttack.AddCondition(AnimatorConditionMode.If, 0f, "Attack");

        AnimatorStateTransition walkToAttack = walk.AddTransition(attack);
        ConfigureInstantTransition(walkToAttack);
        walkToAttack.AddCondition(AnimatorConditionMode.If, 0f, "Attack");

        AnimatorStateTransition attackToIdle = attack.AddTransition(idle);
        attackToIdle.hasExitTime = true;
        attackToIdle.exitTime = 0.95f;
        attackToIdle.duration = 0.02f;

        EditorUtility.SetDirty(controller);
        return controller;
    }

    private static void ConfigureInstantTransition(AnimatorStateTransition transition)
    {
        transition.hasExitTime = false;
        transition.duration = 0f;
        transition.canTransitionToSelf = false;
    }

    private static GameObject CreateSoldierPrefab(SoldierAnimationAssets level1Animation)
    {
        GameObject root = new GameObject("BarracksSoldier");
        Rigidbody2D body = root.AddComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;
        body.gravityScale = 0f;
        body.constraints = RigidbodyConstraints2D.FreezeRotation;

        CircleCollider2D bodyCollider = root.AddComponent<CircleCollider2D>();
        bodyCollider.isTrigger = true;
        bodyCollider.radius = 0.22f;
        bodyCollider.offset = new Vector2(0f, 0.2f);

        SoldierHealth health = root.AddComponent<SoldierHealth>();
        SoldierMovement movement = root.AddComponent<SoldierMovement>();
        SoldierBlockController block = root.AddComponent<SoldierBlockController>();
        SoldierCombat combat = root.AddComponent<SoldierCombat>();
        SoldierTargetDetector targetDetector = root.AddComponent<SoldierTargetDetector>();
        SoldierAnimationController animationController = root.AddComponent<SoldierAnimationController>();
        HealthBarPresenter healthBarPresenter = root.AddComponent<HealthBarPresenter>();
        SoldierUnit unit = root.AddComponent<SoldierUnit>();
        _ = health;
        _ = movement;
        _ = block;
        _ = combat;
        _ = targetDetector;
        _ = healthBarPresenter;
        _ = unit;

        GameObject visual = new GameObject("Visual");
        visual.transform.SetParent(root.transform, false);
        SpriteRenderer spriteRenderer = visual.AddComponent<SpriteRenderer>();
        spriteRenderer.sprite = level1Animation.IdleSprite;
        spriteRenderer.sortingOrder = 3;

        Animator animator = visual.AddComponent<Animator>();
        animator.runtimeAnimatorController = level1Animation.Controller;
        animator.updateMode = AnimatorUpdateMode.Normal;

        SoldierAnimationEventRelay relay = visual.AddComponent<SoldierAnimationEventRelay>();
        SetObjectReference(animationController, "spriteRenderer", spriteRenderer);
        SetObjectReference(animationController, "animator", animator);
        SetObjectReference(relay, "soldierUnit", unit);

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, SoldierPrefabPath);
        UnityEngine.Object.DestroyImmediate(root);
        return prefab;
    }

    private static GameObject CreateBarracksPrefab(
        BarracksTowerData data,
        Sprite level1Sprite,
        Sprite rallyMarkerSprite)
    {
        GameObject root = new GameObject("BarracksTower");
        root.transform.position = new Vector3(0f, 0f, -1f);

        BarracksBlockadeController blockadeController = root.AddComponent<BarracksBlockadeController>();
        BarracksTower barracksTower = root.AddComponent<BarracksTower>();
        TowerLevelVisual levelVisual = root.AddComponent<TowerLevelVisual>();
        SoldierSpawnController spawnController = root.AddComponent<SoldierSpawnController>();
        RallyPointController rallyPointController = root.AddComponent<RallyPointController>();
        TowerSelectionHitbox hitbox = root.AddComponent<TowerSelectionHitbox>();

        GameObject visual = new GameObject("Visual");
        visual.transform.SetParent(root.transform, false);
        SpriteRenderer towerSpriteRenderer = visual.AddComponent<SpriteRenderer>();
        towerSpriteRenderer.sprite = level1Sprite;
        towerSpriteRenderer.sortingOrder = 3;
        SetObjectReference(levelVisual, "targetRenderer", towerSpriteRenderer);

        GameObject rallyPoint = new GameObject("RallyPoint");
        rallyPoint.transform.SetParent(root.transform, false);
        rallyPoint.transform.localPosition = new Vector3(0f, -1.5f, 0f);
        int selectionLayer = LayerMask.NameToLayer("TowerSelectionHitbox");
        if (selectionLayer >= 0)
        {
            rallyPoint.layer = selectionLayer;
        }

        SpriteRenderer rallySpriteRenderer = rallyPoint.AddComponent<SpriteRenderer>();
        rallySpriteRenderer.sprite = rallyMarkerSprite;
        rallySpriteRenderer.sortingOrder = 6;
        rallySpriteRenderer.color = new Color(0.65f, 0.95f, 0.75f, 0.9f);
        CircleCollider2D rallyCollider = rallyPoint.AddComponent<CircleCollider2D>();
        rallyCollider.isTrigger = true;
        rallyCollider.radius = 0.25f;
        rallyPoint.SetActive(false);

        GameObject spawnOrigin = new GameObject("SoldierSpawnOrigin");
        spawnOrigin.transform.SetParent(root.transform, false);
        spawnOrigin.transform.localPosition = new Vector3(0f, -0.55f, 0f);

        SetObjectReference(barracksTower, "barracksData", data);
        SetObjectReference(barracksTower, "levelVisual", levelVisual);
        SetObjectReference(barracksTower, "soldierSpawnOrigin", spawnOrigin.transform);
        SetObjectReference(barracksTower, "rallyPointController", rallyPointController);
        SetObjectReference(barracksTower, "spawnController", spawnController);
        SetObjectReference(barracksTower, "blockadeController", blockadeController);
        SetObjectReference(rallyPointController, "markerRoot", rallyPoint.transform);
        SetObjectReference(rallyPointController, "markerCollider", rallyCollider);
        hitbox.ApplySettings();

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, BarracksPrefabPath);
        UnityEngine.Object.DestroyImmediate(root);
        return prefab;
    }

    private static void ConfigureBarracksData(
        BarracksTowerData data,
        GameObject barracksPrefab,
        GameObject soldierPrefab,
        Sprite towerLevel1,
        Sprite towerLevel2,
        SoldierAnimationAssets level1Animation,
        SoldierAnimationAssets level2Animation)
    {
        SerializedObject serialized = new SerializedObject(data);
        SetString(serialized, "towerName", "Barracks Tower");
        SetObject(serialized, "towerPrefab", barracksPrefab);
        SetObject(serialized, "projectilePrefab", null);
        SetInt(serialized, "buildGold", 70);
        SetFloat(serialized, "attackRange", 2.5f);
        SetFloat(serialized, "attackRate", 1f);
        SetInt(serialized, "attackDamage", 1);
        SetInt(serialized, "maxLevel", 2);

        SerializedProperty baseLevels = serialized.FindProperty("levels");
        if (baseLevels != null)
        {
            baseLevels.arraySize = 2;
            ConfigureBaseTowerLevel(baseLevels.GetArrayElementAtIndex(0), 1, 1f, 2.5f, 0);
            ConfigureBaseTowerLevel(baseLevels.GetArrayElementAtIndex(1), 3, 1.67f, 2.5f, 110);
        }

        SerializedProperty barracksLevels = serialized.FindProperty("barracksLevels");
        if (barracksLevels != null)
        {
            barracksLevels.arraySize = 2;
            ConfigureBarracksLevel(
                barracksLevels.GetArrayElementAtIndex(0),
                "Militia Barracks",
                towerLevel1,
                soldierPrefab,
                level1Animation,
                110,
                30f,
                0f,
                1,
                3,
                1f,
                5f);
            ConfigureBarracksLevel(
                barracksLevels.GetArrayElementAtIndex(1),
                "Footmen Barracks",
                towerLevel2,
                soldierPrefab,
                level2Animation,
                0,
                90f,
                0.15f,
                3,
                4,
                1.67f,
                7f);
        }

        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(data);
    }

    private static void ConfigureBaseTowerLevel(
        SerializedProperty level,
        int damage,
        float rate,
        float range,
        int upgradeGold)
    {
        level.FindPropertyRelative("attackDamage").intValue = damage;
        level.FindPropertyRelative("attackRate").floatValue = rate;
        level.FindPropertyRelative("attackRange").floatValue = range;
        level.FindPropertyRelative("upgradeGold").intValue = upgradeGold;
    }

    private static void ConfigureBarracksLevel(
        SerializedProperty level,
        string displayName,
        Sprite towerSprite,
        GameObject soldierPrefab,
        SoldierAnimationAssets animationAssets,
        int upgradeCost,
        float maxHealth,
        float armor,
        int minDamage,
        int maxDamage,
        float attackInterval,
        float idleRegeneration)
    {
        level.FindPropertyRelative("displayName").stringValue = displayName;
        level.FindPropertyRelative("worldSprite").objectReferenceValue = towerSprite;
        level.FindPropertyRelative("panelSprite").objectReferenceValue = towerSprite;
        level.FindPropertyRelative("soldierPrefab").objectReferenceValue = soldierPrefab;
        level.FindPropertyRelative("soldierAnimatorController").objectReferenceValue = animationAssets.Controller;
        level.FindPropertyRelative("soldierIdleSprite").objectReferenceValue = animationAssets.IdleSprite;
        level.FindPropertyRelative("soldierCount").intValue = 3;
        level.FindPropertyRelative("rallyRange").floatValue = 2.5f;
        level.FindPropertyRelative("upgradeCost").intValue = upgradeCost;

        SerializedProperty offsets = level.FindPropertyRelative("soldierSpawnOffsets");
        offsets.arraySize = 3;
        offsets.GetArrayElementAtIndex(0).vector2Value = new Vector2(-0.35f, 0.15f);
        offsets.GetArrayElementAtIndex(1).vector2Value = new Vector2(0f, -0.2f);
        offsets.GetArrayElementAtIndex(2).vector2Value = new Vector2(0.35f, 0.15f);

        SerializedProperty soldierData = level.FindPropertyRelative("soldierData");
        soldierData.FindPropertyRelative("maxHealth").floatValue = maxHealth;
        soldierData.FindPropertyRelative("armor").floatValue = armor;
        soldierData.FindPropertyRelative("minDamage").intValue = minDamage;
        soldierData.FindPropertyRelative("maxDamage").intValue = maxDamage;
        soldierData.FindPropertyRelative("attackInterval").floatValue = attackInterval;
        soldierData.FindPropertyRelative("moveSpeed").floatValue = 2.5f;
        soldierData.FindPropertyRelative("detectionRange").floatValue = 1.5f;
        soldierData.FindPropertyRelative("activityRange").floatValue = 2.25f;
        soldierData.FindPropertyRelative("attackRange").floatValue = 0.35f;
        soldierData.FindPropertyRelative("respawnDelay").floatValue = 10f;
        soldierData.FindPropertyRelative("idleRegenerationPerSecond").floatValue = idleRegeneration;
        soldierData.FindPropertyRelative("combatRegenerationPercentPerSecond").floatValue = 0.01f;
        soldierData.FindPropertyRelative("regenerationDelayAfterDamage").floatValue = 10f;
        soldierData.FindPropertyRelative("targetScanInterval").floatValue = 0.15f;
        soldierData.FindPropertyRelative("blockadeRadius").floatValue = 0.65f;
        soldierData.FindPropertyRelative("waitingSpacing").floatValue = 0.45f;
        soldierData.FindPropertyRelative("blockadeCheckInterval").floatValue = 0.1f;
        soldierData.FindPropertyRelative("attackImpactNormalizedTime").floatValue = 0.55f;
        soldierData.FindPropertyRelative("deathFadeDuration").floatValue = 0.3f;
    }

    private static void UpdateBarracksPrefabDataReference(GameObject prefab, BarracksTowerData data)
    {
        if (prefab == null || data == null)
        {
            return;
        }

        string path = AssetDatabase.GetAssetPath(prefab);
        GameObject contents = PrefabUtility.LoadPrefabContents(path);
        BarracksTower tower = contents.GetComponent<BarracksTower>();
        if (tower != null)
        {
            SetObjectReference(tower, "barracksData", data);
        }

        PrefabUtility.SaveAsPrefabAsset(contents, path);
        PrefabUtility.UnloadPrefabContents(contents);
    }

    private static void UpdateEnemyDataAssets()
    {
        string[] guids = AssetDatabase.FindAssets("t:EnemyData", new[] { "Assets/08_SO/Enemy" });
        for (int i = 0; i < guids.Length; i++)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[i]);
            EnemyData data = AssetDatabase.LoadAssetAtPath<EnemyData>(path);
            if (data == null)
            {
                continue;
            }

            SerializedObject serialized = new SerializedObject(data);
            string enemyName = serialized.FindProperty("enemyName")?.stringValue ?? string.Empty;
            int damageToPlayer = serialized.FindProperty("damageToPlayer")?.intValue ?? 0;
            bool isBeeSupport = enemyName.Equals("Bee Support", StringComparison.OrdinalIgnoreCase);

            SetBool(serialized, "isFlying", isBeeSupport);
            SetBool(serialized, "canBeBlocked", isBeeSupport == false);
            SetInt(serialized, "soldierAttackDamage", Mathf.Max(0, damageToPlayer));
            SetFloat(serialized, "soldierAttackInterval", 1f);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(data);
        }
    }

    private static void UpdateFirstStageScene(BarracksTowerData barracksData, Sprite barracksIcon)
    {
        if (barracksData == null)
        {
            return;
        }

        Scene scene = EditorSceneManager.OpenScene(FirstStageScenePath, OpenSceneMode.Single);
        TowerData archerData = AssetDatabase.LoadAssetAtPath<TowerData>(ArcherDataPath);
        TowerSpawner towerSpawner = FindSceneComponent<TowerSpawner>();
        PlayerGold playerGold = FindSceneComponent<PlayerGold>();

        if (towerSpawner != null)
        {
            SerializedObject spawnerObject = new SerializedObject(towerSpawner);
            TowerSelectionManager selectionManager = FindSceneComponent<TowerSelectionManager>();
            SetObject(spawnerObject, "selectedTowerData", null);
            SerializedProperty available = spawnerObject.FindProperty("availableTowerData");
            if (available != null)
            {
                available.arraySize = 2;
                available.GetArrayElementAtIndex(0).objectReferenceValue = archerData;
                available.GetArrayElementAtIndex(1).objectReferenceValue = barracksData;
            }

            SetObject(spawnerObject, "playerGold", playerGold);
            EnemySpawner enemySpawner = FindSceneComponent<EnemySpawner>();
            SetObject(spawnerObject, "enemySpawner", enemySpawner);
            SetObject(spawnerObject, "stagePathProviderSource", enemySpawner);
            SetObject(spawnerObject, "towerSelectionManager", selectionManager);
            SetObject(spawnerObject, "waveManager", FindSceneComponent<WaveManager>());
            SetObject(spawnerObject, "audioService", FindSceneComponent<GameAudioService>());
            spawnerObject.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(towerSpawner);

            if (selectionManager != null)
            {
                SetObjectReference(selectionManager, "towerSpawner", towerSpawner);
                ConfigureTowerSelectionPresentation(selectionManager);
            }
        }

        GameObject towerBuyPanel = FindSceneObject("TowerBuyPanel");
        if (towerBuyPanel != null)
        {
            towerBuyPanel.SetActive(true);
            ConfigureBuildButtons(towerBuyPanel, towerSpawner, playerGold, archerData, barracksData, barracksIcon);
            EditorUtility.SetDirty(towerBuyPanel);
        }

        ConfigureTowerInfoPanel();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static void ConfigureTowerSelectionPresentation(TowerSelectionManager selectionManager)
    {
        if (selectionManager == null)
        {
            return;
        }

        TowerSelectionPresentationController presentationController =
            selectionManager.GetComponent<TowerSelectionPresentationController>();
        if (presentationController == null)
        {
            presentationController = selectionManager.gameObject.AddComponent<TowerSelectionPresentationController>();
        }

        SetObjectReference(selectionManager, "presentationController", presentationController);
        SetObjectReference(presentationController, "towerInfoPanel", FindSceneComponent<TowerDataPanelViewer>());
    }

    private static void ConfigureBuildButtons(
        GameObject towerBuyPanel,
        TowerSpawner towerSpawner,
        PlayerGold playerGold,
        TowerData archerData,
        BarracksTowerData barracksData,
        Sprite barracksIcon)
    {
        GameObject archerButtonObject = FindSceneObject("ArchorTowerImage");
        if (archerButtonObject == null)
        {
            return;
        }

        ConfigureBuildButton(archerButtonObject, towerSpawner, playerGold, 0, archerData, null);

        GameObject barracksButtonObject = FindChildByName(towerBuyPanel.transform, "BarracksTowerImage");
        if (barracksButtonObject == null)
        {
            barracksButtonObject = UnityEngine.Object.Instantiate(archerButtonObject, archerButtonObject.transform.parent);
            barracksButtonObject.name = "BarracksTowerImage";
            RectTransform archerRect = archerButtonObject.GetComponent<RectTransform>();
            RectTransform barracksRect = barracksButtonObject.GetComponent<RectTransform>();
            if (archerRect != null && barracksRect != null)
            {
                barracksRect.anchorMin = archerRect.anchorMin;
                barracksRect.anchorMax = archerRect.anchorMax;
                barracksRect.pivot = archerRect.pivot;
                barracksRect.sizeDelta = archerRect.sizeDelta;
                barracksRect.anchoredPosition = archerRect.anchoredPosition + new Vector2(115f, 0f);
            }
        }

        ConfigureBuildButton(barracksButtonObject, towerSpawner, playerGold, 1, barracksData, barracksIcon);
        barracksButtonObject.SetActive(true);
        EditorUtility.SetDirty(barracksButtonObject);
    }

    private static void ConfigureBuildButton(
        GameObject buttonObject,
        TowerSpawner towerSpawner,
        PlayerGold playerGold,
        int index,
        TowerData data,
        Sprite fallbackIcon)
    {
        if (buttonObject == null || data == null)
        {
            return;
        }

        Image image = buttonObject.GetComponent<Image>();
        if (image == null)
        {
            image = buttonObject.AddComponent<Image>();
        }

        Button button = buttonObject.GetComponent<Button>();
        if (button == null)
        {
            button = buttonObject.AddComponent<Button>();
        }

        button.targetGraphic = image;
        Sprite icon = fallbackIcon != null ? fallbackIcon : TryGetTowerIcon(data);
        if (icon != null)
        {
            image.sprite = icon;
            image.preserveAspect = true;
        }

        TextMeshProUGUI costText = GetOrCreateCostText(buttonObject, data.BuildGold);
        TowerBuildButton buildButton = buttonObject.GetComponent<TowerBuildButton>();
        if (buildButton == null)
        {
            buildButton = buttonObject.AddComponent<TowerBuildButton>();
        }

        TowerBuildButtonSelectionView selectionView = buttonObject.GetComponent<TowerBuildButtonSelectionView>();
        if (selectionView == null)
        {
            selectionView = buttonObject.AddComponent<TowerBuildButtonSelectionView>();
        }

        Image selectionBorder = GetOrCreateSelectionBorderImage(buttonObject);
        buildButton.Configure(towerSpawner, index, playerGold, icon, data.BuildGold);
        SetObjectReference(buildButton, "button", button);
        SetObjectReference(buildButton, "iconImage", image);
        SetObjectReference(buildButton, "costText", costText);
        SetObjectReference(buildButton, "selectionView", selectionView);
        SetObjectReference(selectionView, "selectionBorder", selectionBorder);
        EditorUtility.SetDirty(buttonObject);
        EditorUtility.SetDirty(buildButton);
        EditorUtility.SetDirty(selectionView);
    }

    private static TextMeshProUGUI GetOrCreateCostText(GameObject parent, int cost)
    {
        TextMeshProUGUI[] texts = parent.GetComponentsInChildren<TextMeshProUGUI>(true);
        TextMeshProUGUI costText = texts.Length > 0 ? texts[0] : null;
        if (costText == null)
        {
            GameObject textObject = new GameObject("CostText");
            textObject.transform.SetParent(parent.transform, false);
            RectTransform rect = textObject.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.sizeDelta = new Vector2(0f, 28f);
            rect.anchoredPosition = new Vector2(0f, -30f);
            costText = textObject.AddComponent<TextMeshProUGUI>();
            costText.alignment = TextAlignmentOptions.Center;
            costText.fontSize = 18f;
        }

        costText.text = cost.ToString();
        return costText;
    }

    private static Image GetOrCreateSelectionBorderImage(GameObject parent)
    {
        GameObject borderObject = FindChildByName(parent.transform, "SelectionBorder");
        if (borderObject == null)
        {
            borderObject = new GameObject("SelectionBorder");
            borderObject.transform.SetParent(parent.transform, false);
            RectTransform rect = borderObject.AddComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        Image image = borderObject.GetComponent<Image>();
        if (image == null)
        {
            image = borderObject.AddComponent<Image>();
        }

        image.color = new Color(1f, 1f, 1f, 0f);
        image.raycastTarget = false;
        return image;
    }

    private static void ConfigureTowerInfoPanel()
    {
        TowerDataPanelViewer panel = FindSceneComponent<TowerDataPanelViewer>();
        if (panel == null)
        {
            return;
        }

        SerializedObject serialized = new SerializedObject(panel);
        SetObject(serialized, "playerGold", FindSceneComponent<PlayerGold>());

        SerializedProperty nameProp = serialized.FindProperty("towerNameText");
        if (nameProp != null && nameProp.objectReferenceValue == null)
        {
            TextMeshProUGUI nameText = GetOrCreateTowerNameText(panel.gameObject);
            nameProp.objectReferenceValue = nameText;
        }

        GameObject upgradeButtonObject = FindChildByName(panel.transform, "UpgradeButton");
        if (upgradeButtonObject != null)
        {
            Button upgradeButton = upgradeButtonObject.GetComponent<Button>();
            SetObject(serialized, "upgradeButton", upgradeButton);
            SetObject(serialized, "upgradeButtonText", FindUpgradeCommandText(upgradeButtonObject));

            GameObject upgradeCostObject = FindChildByName(upgradeButtonObject.transform, "UpgradeText");
            TextMeshProUGUI upgradeCostText = upgradeCostObject != null
                ? upgradeCostObject.GetComponent<TextMeshProUGUI>()
                : null;
            SetObject(serialized, "upgradeCostText", upgradeCostText);
        }

        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(panel);
    }

    private static TextMeshProUGUI FindUpgradeCommandText(GameObject upgradeButtonObject)
    {
        if (upgradeButtonObject == null)
        {
            return null;
        }

        TextMeshProUGUI[] texts = upgradeButtonObject.GetComponentsInChildren<TextMeshProUGUI>(true);
        for (int i = 0; i < texts.Length; i++)
        {
            TextMeshProUGUI text = texts[i];
            if (text == null)
            {
                continue;
            }

            if (string.Equals(text.name, "Text (TMP)", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(text.text, "UPGRADE", StringComparison.OrdinalIgnoreCase))
            {
                return text;
            }
        }

        return null;
    }

    private static TextMeshProUGUI GetOrCreateTowerNameText(GameObject panel)
    {
        GameObject existing = FindChildByName(panel.transform, "TextTowerName");
        if (existing != null)
        {
            TextMeshProUGUI existingText = existing.GetComponent<TextMeshProUGUI>();
            if (existingText != null)
            {
                return existingText;
            }
        }

        TextMeshProUGUI template = panel.GetComponentInChildren<TextMeshProUGUI>(true);
        GameObject textObject = new GameObject("TextTowerName");
        textObject.transform.SetParent(panel.transform, false);
        RectTransform rect = textObject.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 1f);
        rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.sizeDelta = new Vector2(280f, 34f);
        rect.anchoredPosition = new Vector2(0f, -16f);

        TextMeshProUGUI text = textObject.AddComponent<TextMeshProUGUI>();
        if (template != null)
        {
            text.font = template.font;
            text.fontMaterial = template.fontMaterial;
            text.color = template.color;
        }

        text.alignment = TextAlignmentOptions.Center;
        text.fontSize = template != null ? template.fontSize : 20f;
        text.text = "Tower";
        return text;
    }

    private static Sprite TryGetTowerIcon(TowerData data)
    {
        if (data == null || data.TowerPrefab == null)
        {
            return null;
        }

        SpriteRenderer renderer = data.TowerPrefab.GetComponentInChildren<SpriteRenderer>(true);
        return renderer != null ? renderer.sprite : null;
    }

    private static Sprite LoadFirstSprite(string path)
    {
        Sprite[] sprites = LoadSprites(path);
        return sprites.Length > 0 ? sprites[0] : null;
    }

    private static Sprite[] LoadSprites(string path)
    {
        UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(path);
        List<Sprite> sprites = new List<Sprite>();
        for (int i = 0; i < assets.Length; i++)
        {
            if (assets[i] is Sprite sprite)
            {
                sprites.Add(sprite);
            }
        }

        sprites.Sort((left, right) => string.CompareOrdinal(left.name, right.name));
        return sprites.ToArray();
    }

    private static void SetClipLoopTime(AnimationClip clip, bool loop)
    {
        SerializedObject serialized = new SerializedObject(clip);
        SerializedProperty loopTime = serialized.FindProperty("m_AnimationClipSettings.m_LoopTime");
        if (loopTime != null)
        {
            loopTime.boolValue = loop;
        }

        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void EnsureFolder(string folderPath)
    {
        string[] parts = folderPath.Split('/');
        string current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = current + "/" + parts[i];
            if (AssetDatabase.IsValidFolder(next) == false)
            {
                AssetDatabase.CreateFolder(current, parts[i]);
            }

            current = next;
        }
    }

    private static void SetObjectReference(UnityEngine.Object target, string propertyName, UnityEngine.Object value)
    {
        if (target == null)
        {
            return;
        }

        SerializedObject serialized = new SerializedObject(target);
        SetObject(serialized, propertyName, value);
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(target);
    }

    private static void SetObject(SerializedObject serialized, string propertyName, UnityEngine.Object value)
    {
        SerializedProperty property = serialized.FindProperty(propertyName);
        if (property != null)
        {
            property.objectReferenceValue = value;
        }
    }

    private static void SetString(SerializedObject serialized, string propertyName, string value)
    {
        SerializedProperty property = serialized.FindProperty(propertyName);
        if (property != null)
        {
            property.stringValue = value;
        }
    }

    private static void SetBool(SerializedObject serialized, string propertyName, bool value)
    {
        SerializedProperty property = serialized.FindProperty(propertyName);
        if (property != null)
        {
            property.boolValue = value;
        }
    }

    private static void SetInt(SerializedObject serialized, string propertyName, int value)
    {
        SerializedProperty property = serialized.FindProperty(propertyName);
        if (property != null)
        {
            property.intValue = value;
        }
    }

    private static void SetFloat(SerializedObject serialized, string propertyName, float value)
    {
        SerializedProperty property = serialized.FindProperty(propertyName);
        if (property != null)
        {
            property.floatValue = value;
        }
    }

    private static T FindSceneComponent<T>() where T : Component
    {
        T[] components = Resources.FindObjectsOfTypeAll<T>();
        for (int i = 0; i < components.Length; i++)
        {
            if (components[i] != null && components[i].gameObject.scene.IsValid())
            {
                return components[i];
            }
        }

        return null;
    }

    private static GameObject FindSceneObject(string objectName)
    {
        GameObject[] objects = Resources.FindObjectsOfTypeAll<GameObject>();
        for (int i = 0; i < objects.Length; i++)
        {
            GameObject candidate = objects[i];
            if (candidate != null &&
                candidate.name == objectName &&
                candidate.scene.IsValid())
            {
                return candidate;
            }
        }

        return null;
    }

    private static GameObject FindChildByName(Transform root, string objectName)
    {
        if (root == null)
        {
            return null;
        }

        for (int i = 0; i < root.childCount; i++)
        {
            Transform child = root.GetChild(i);
            if (child.name == objectName)
            {
                return child.gameObject;
            }

            GameObject nested = FindChildByName(child, objectName);
            if (nested != null)
            {
                return nested;
            }
        }

        return null;
    }

    private sealed class SoldierAnimationAssets
    {
        public AnimationClip IdleClip;
        public AnimationClip WalkClip;
        public AnimationClip AttackClip;
        public AnimatorController Controller;
        public Sprite IdleSprite;
    }
}
