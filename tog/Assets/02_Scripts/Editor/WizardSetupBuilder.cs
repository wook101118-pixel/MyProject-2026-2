using System;
using System.Collections.Generic;
using _02_Scripts._03_Manager;
using _02_Scripts._05_Enemy;
using _02_Scripts._06_Tower;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class WizardSetupBuilder
{
    private const string FirstStageScenePath = "Assets/01_Scenes/FirstStage.unity";
    private const string WizardArtFolder = "Assets/03_Assets/Map/Isometric Tower Defense Pack/Sprites/Towers/Wizard";
    private const string ExplosionControllerPath = "Assets/03_Assets/UI/Tiny Swords/Particle FX/Explosion 1 Animation/Explosion 1.controller";
    private const string WizardPrefabFolder = "Assets/05_Prefabs/Tower/Wizard";
    private const string WizardDataPath = "Assets/08_SO/Tower/Wizard Tower Data.asset";
    private const string WizardTowerPrefabPath = WizardPrefabFolder + "/WizardTower.prefab";
    private const string WizardProjectilePrefabPath = WizardPrefabFolder + "/WizardProjectile.prefab";
    private const string WizardExplosionPrefabPath = WizardPrefabFolder + "/WizardExplosion.prefab";
    private const string ArcherDataPath = "Assets/08_SO/Tower/Archer Tower Data.asset";
    private const string BarracksDataPath = "Assets/08_SO/Tower/Barracks Tower Data.asset";
    private const string WizardBossDataPath = "Assets/08_SO/Enemy/Wizard Boss Enemy Data.asset";
    private const string WizardEnemyPrefabPath = "Assets/05_Prefabs/Enemy/Wizard.prefab";
    private const string WizardBossProjectilePath = "Assets/05_Prefabs/Projectile(Wizard).prefab";

    [MenuItem("Tools/Tower of Guardians/Setup Wizard Tower")]
    public static void SetupWizardTower()
    {
        EnsureFolder(WizardPrefabFolder);

        Sprite level1 = RequireAsset<Sprite>(WizardArtFolder + "/wizard_level_1.png");
        Sprite level2 = RequireAsset<Sprite>(WizardArtFolder + "/wizard_level_2.png");
        Sprite level3 = RequireAsset<Sprite>(WizardArtFolder + "/wizard_level_3.png");
        Sprite bullet = RequireAsset<Sprite>(WizardArtFolder + "/wizard_bullet.png");
        RuntimeAnimatorController explosionController = RequireAsset<RuntimeAnimatorController>(ExplosionControllerPath);

        WizardTowerData data = LoadOrCreateWizardData();
        GameObject explosionPrefab = CreateExplosionPrefab(explosionController);
        GameObject projectilePrefab = CreateProjectilePrefab(bullet);
        GameObject towerPrefab = CreateTowerPrefab(level1);

        ConfigureWizardData(data, towerPrefab, projectilePrefab, explosionPrefab, level1, level2, level3);
        ConfigureWizardBoss(explosionPrefab);
        AddSlowControllersToEnemyPrefabs();
        UpdateFirstStageScene(data, level1);
        TowerVisualSetupBuilder.ApplyWizardVisuals();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Wizard Tower setup completed.");
    }

    public static void SetupWizardTowerBatch()
    {
        SetupWizardTower();
        EditorApplication.Exit(0);
    }

    public static void ValidateWizardSetupBatch()
    {
        int errors = TowerVisualSetupBuilder.ValidateAll();
        WizardTowerData wizardData = AssetDatabase.LoadAssetAtPath<WizardTowerData>(WizardDataPath);
        TowerData archerData = AssetDatabase.LoadAssetAtPath<TowerData>(ArcherDataPath);
        TowerData barracksData = AssetDatabase.LoadAssetAtPath<TowerData>(BarracksDataPath);

        if (wizardData == null || wizardData.TowerPrefab == null || wizardData.ProjectilePrefab == null ||
            wizardData.ExplosionEffectPrefab == null)
        {
            Debug.LogError("Wizard Tower Data has a missing required prefab reference.");
            errors++;
        }

        if (archerData == null || archerData.TowerPrefab == null || archerData.ProjectilePrefab == null ||
            barracksData == null || barracksData.TowerPrefab == null)
        {
            Debug.LogError("Archer or Barracks data lost an existing required prefab reference.");
            errors++;
        }
        else
        {
            errors += ValidatePrefab(AssetDatabase.GetAssetPath(archerData.TowerPrefab), root => 0);
            errors += ValidatePrefab(AssetDatabase.GetAssetPath(archerData.ProjectilePrefab), root => 0);
            errors += ValidatePrefab(AssetDatabase.GetAssetPath(barracksData.TowerPrefab), root => 0);
        }

        errors += ValidatePrefab(WizardTowerPrefabPath, root =>
        {
            TowerWeapon weapon = root.GetComponent<TowerWeapon>();
            TowerRuntimeState runtimeState = root.GetComponent<TowerRuntimeState>();
            TowerSelectionHitbox hitbox = root.GetComponent<TowerSelectionHitbox>();
            TowerLevelVisual levelVisual = root.GetComponent<TowerLevelVisual>();
            WizardTowerAttackModeController modeController = root.GetComponent<WizardTowerAttackModeController>();
            TowerAttackPoint attackPoint = root.GetComponentInChildren<TowerAttackPoint>(true);
            SpriteRenderer renderer = levelVisual != null ? levelVisual.TargetRenderer : null;

            if (weapon == null || runtimeState == null || hitbox == null || levelVisual == null || modeController == null ||
                attackPoint == null || renderer == null || attackPoint.ProjectileSpawnPoint == null)
            {
                Debug.LogError("WizardTower.prefab is missing a required tower component or spawn reference.");
                return 1;
            }

            SerializedObject weaponObject = new SerializedObject(weapon);
            if (weaponObject.FindProperty("spawnPoints").objectReferenceValue == null ||
                weaponObject.FindProperty("levelVisual").objectReferenceValue == null)
            {
                Debug.LogError("WizardTower.prefab has an unassigned TowerWeapon reference.");
                return 1;
            }

            return 0;
        });

        errors += ValidatePrefab(WizardProjectilePrefabPath, root =>
            root.GetComponent<WizardTowerProjectile>() is ITowerProjectile &&
            root.GetComponent<ProjectileSparkleEffect>() != null &&
            root.GetComponent<TrailRenderer>() != null ? 0 : 1);
        errors += ValidatePrefab(WizardExplosionPrefabPath, root =>
            root.GetComponent<WizardExplosionEffect>() != null &&
            root.GetComponent<Animator>()?.runtimeAnimatorController != null ? 0 : 1);
        errors += ValidatePrefab(WizardBossProjectilePath, root =>
            root.GetComponent<WizardProjectile>() != null &&
            root.GetComponent<ProjectileSparkleEffect>() != null &&
            root.GetComponent<TrailRenderer>() != null ? 0 : 1);
        errors += ValidatePrefab(WizardEnemyPrefabPath, root =>
            root.GetComponent<EnemyRangedAttackRangeIndicator>() != null &&
            root.GetComponentInChildren<RangeIndicator2D>(true) != null ? 0 : 1);

        string[] enemyPrefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/05_Prefabs/Enemy" });
        for (int i = 0; i < enemyPrefabGuids.Length; i++)
        {
            string path = AssetDatabase.GUIDToAssetPath(enemyPrefabGuids[i]);
            errors += ValidatePrefab(path, root =>
            {
                Enemy enemy = root.GetComponent<Enemy>();
                return enemy == null || root.GetComponent<EnemyTimedSlowController>() != null ? 0 : 1;
            });
        }

        Scene scene = EditorSceneManager.OpenScene(FirstStageScenePath, OpenSceneMode.Single);
        SceneManager.SetActiveScene(scene);
        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            errors += GetMissingScriptCount(roots[i]);
        }

        TowerSpawner spawner = FindSceneComponent<TowerSpawner>();
        if (spawner == null)
        {
            Debug.LogError("FirstStage is missing TowerSpawner.");
            errors++;
        }
        else
        {
            SerializedProperty available = new SerializedObject(spawner).FindProperty("availableTowerData");
            bool correctOrder = available != null && available.arraySize == 3 &&
                                available.GetArrayElementAtIndex(0).objectReferenceValue == archerData &&
                                available.GetArrayElementAtIndex(1).objectReferenceValue == barracksData &&
                                available.GetArrayElementAtIndex(2).objectReferenceValue == wizardData;
            if (correctOrder == false)
            {
                Debug.LogError("FirstStage TowerSpawner.availableTowerData is not Archer, Barracks, Wizard.");
                errors++;
            }
        }

        TowerDataPanelViewer panelViewer = FindSceneComponent<TowerDataPanelViewer>();
        if (panelViewer == null)
        {
            Debug.LogError("FirstStage is missing TowerDataPanelViewer.");
            errors++;
        }
        else
        {
            SerializedObject panelObject = new SerializedObject(panelViewer);
            if (panelObject.FindProperty("attackModeButton").objectReferenceValue == null ||
                panelObject.FindProperty("attackModeButtonText").objectReferenceValue == null)
            {
                Debug.LogError("TowerInfoPanel attack mode button references are missing.");
                errors++;
            }
        }

        GameObject wizardButton = FindSceneObject("WizardTowerImage");
        TowerBuildButton buildButton = wizardButton != null ? wizardButton.GetComponent<TowerBuildButton>() : null;
        if (buildButton == null)
        {
            Debug.LogError("FirstStage is missing the Wizard Tower build button.");
            errors++;
        }
        else
        {
            SerializedObject buttonObject = new SerializedObject(buildButton);
            TextMeshProUGUI costText = buttonObject.FindProperty("costText").objectReferenceValue as TextMeshProUGUI;
            if (buttonObject.FindProperty("towerDataIndex").intValue != 2 ||
                buttonObject.FindProperty("towerSpawner").objectReferenceValue != spawner ||
                costText == null || costText.text != "100")
            {
                Debug.LogError("Wizard build button index, spawner, or cost text is invalid.");
                errors++;
            }
        }

        if (errors == 0)
        {
            Debug.Log("Wizard static validation passed: required references, scene order, buy button, enemy slow components, and Missing Scripts are valid.");
        }
        else
        {
            Debug.LogError($"Wizard static validation failed with {errors} error(s).");
        }

        EditorApplication.Exit(errors == 0 ? 0 : 1);
    }

    private static int ValidatePrefab(string path, Func<GameObject, int> validate)
    {
        GameObject contents = PrefabUtility.LoadPrefabContents(path);
        if (contents == null)
        {
            Debug.LogError($"Missing prefab: {path}");
            return 1;
        }

        int errors = GetMissingScriptCount(contents) + validate(contents);
        if (errors > 0)
        {
            Debug.LogError($"Prefab validation failed: {path}");
        }

        PrefabUtility.UnloadPrefabContents(contents);
        return errors;
    }

    private static int GetMissingScriptCount(GameObject root)
    {
        int count = 0;
        Transform[] transforms = root.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < transforms.Length; i++)
        {
            count += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(transforms[i].gameObject);
        }

        return count;
    }

    private static WizardTowerData LoadOrCreateWizardData()
    {
        WizardTowerData data = AssetDatabase.LoadAssetAtPath<WizardTowerData>(WizardDataPath);
        if (data != null)
        {
            return data;
        }

        data = ScriptableObject.CreateInstance<WizardTowerData>();
        AssetDatabase.CreateAsset(data, WizardDataPath);
        return data;
    }

    private static GameObject CreateTowerPrefab(Sprite level1Sprite)
    {
        GameObject root = new GameObject("WizardTower");
        root.transform.position = new Vector3(0f, 0f, -1f);

        SpriteRenderer renderer = root.AddComponent<SpriteRenderer>();
        renderer.sprite = level1Sprite;
        renderer.sortingOrder = 3;

        TowerWeapon weapon = root.AddComponent<TowerWeapon>();
        _ = root.AddComponent<TowerRuntimeState>();
        _ = root.AddComponent<WizardTowerAttackModeController>();
        TowerLevelVisual levelVisual = root.AddComponent<TowerLevelVisual>();
        TowerSelectionHitbox hitbox = root.AddComponent<TowerSelectionHitbox>();
        TowerPanelClick panelClick = root.AddComponent<TowerPanelClick>();

        GameObject spawnObject = new GameObject("ProjectileSpawnPoint");
        spawnObject.transform.SetParent(root.transform, false);
        spawnObject.transform.localPosition = new Vector3(0f, 0.72f, 0f);
        TowerAttackPoint attackPoint = spawnObject.AddComponent<TowerAttackPoint>();

        SetObjectReference(weapon, "spawnPoints", spawnObject.transform);
        SetObjectReference(weapon, "levelVisual", levelVisual);
        SetObjectReference(levelVisual, "targetRenderer", renderer);
        SetObjectReference(attackPoint, "projectileSpawnPoint", spawnObject.transform);
        SetObjectReference(panelClick, "towerWeapon", weapon);
        SetVector2(hitbox, "sizePadding", new Vector2(0.35f, 0.35f));
        SetVector2(hitbox, "offset", new Vector2(0f, 0.65f));
        SetVector2(hitbox, "explicitSize", new Vector2(1.5f, 1.8f));
        SetBool(hitbox, "useSpriteBounds", false);
        hitbox.ApplySettings();

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, WizardTowerPrefabPath);
        UnityEngine.Object.DestroyImmediate(root);
        return prefab;
    }

    private static GameObject CreateProjectilePrefab(Sprite bulletSprite)
    {
        GameObject root = new GameObject("WizardProjectile");
        SpriteRenderer renderer = root.AddComponent<SpriteRenderer>();
        renderer.sprite = bulletSprite;
        renderer.sortingOrder = 4;
        root.transform.localScale = new Vector3(1.35f, 1.35f, 1f);
        _ = root.AddComponent<WizardTowerProjectile>();
        AddSparkleTrail(root);

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, WizardProjectilePrefabPath);
        UnityEngine.Object.DestroyImmediate(root);
        return prefab;
    }

    private static GameObject CreateExplosionPrefab(RuntimeAnimatorController controller)
    {
        GameObject root = new GameObject("WizardExplosion");
        SpriteRenderer renderer = root.AddComponent<SpriteRenderer>();
        renderer.sortingOrder = 5;
        Animator animator = root.AddComponent<Animator>();
        animator.runtimeAnimatorController = controller;
        _ = root.AddComponent<WizardExplosionEffect>();

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, WizardExplosionPrefabPath);
        UnityEngine.Object.DestroyImmediate(root);
        return prefab;
    }

    private static void AddSparkleTrail(GameObject root)
    {
        TrailRenderer trail = root.GetComponent<TrailRenderer>();
        if (trail == null)
        {
            trail = root.AddComponent<TrailRenderer>();
        }

        trail.sharedMaterial = AssetDatabase.GetBuiltinExtraResource<Material>("Default-Line.mat");
        trail.time = 0.22f;
        trail.startWidth = 0.14f;
        trail.endWidth = 0f;
        trail.minVertexDistance = 0.03f;
        trail.sortingOrder = 3;
        trail.enabled = false;
        trail.emitting = false;

        ProjectileSparkleEffect sparkle = root.GetComponent<ProjectileSparkleEffect>();
        if (sparkle == null)
        {
            sparkle = root.AddComponent<ProjectileSparkleEffect>();
        }

        SetObjectReference(sparkle, "trail", trail);
    }

    private static void ConfigureWizardBoss(GameObject explosionPrefab)
    {
        EnemyData bossData = RequireAsset<EnemyData>(WizardBossDataPath);
        SerializedObject bossDataObject = new SerializedObject(bossData);
        SetObject(bossDataObject, "rangedImpactEffectPrefab", explosionPrefab);
        SetFloat(bossDataObject, "rangedImpactEffectSize", 1f);
        bossDataObject.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(bossData);

        GameObject projectileRoot = PrefabUtility.LoadPrefabContents(WizardBossProjectilePath);
        if (projectileRoot.GetComponent<WizardProjectile>() == null)
        {
            projectileRoot.AddComponent<WizardProjectile>();
        }

        SpriteRenderer bossProjectileRenderer = projectileRoot.GetComponent<SpriteRenderer>();
        if (bossProjectileRenderer != null)
        {
            bossProjectileRenderer.sortingOrder = 4;
        }

        AddSparkleTrail(projectileRoot);
        PrefabUtility.SaveAsPrefabAsset(projectileRoot, WizardBossProjectilePath);
        PrefabUtility.UnloadPrefabContents(projectileRoot);

        GameObject enemyRoot = PrefabUtility.LoadPrefabContents(WizardEnemyPrefabPath);
        EnemyRangedAttackRangeIndicator controller = enemyRoot.GetComponent<EnemyRangedAttackRangeIndicator>();
        if (controller == null)
        {
            controller = enemyRoot.AddComponent<EnemyRangedAttackRangeIndicator>();
        }

        GameObject indicatorObject = FindChildByName(enemyRoot.transform, "RangedAttackRangeIndicator");
        if (indicatorObject == null)
        {
            indicatorObject = new GameObject("RangedAttackRangeIndicator");
            indicatorObject.transform.SetParent(enemyRoot.transform, false);
        }

        LineRenderer line = indicatorObject.GetComponent<LineRenderer>();
        if (line == null)
        {
            line = indicatorObject.AddComponent<LineRenderer>();
        }

        line.sharedMaterial = AssetDatabase.GetBuiltinExtraResource<Material>("Default-Line.mat");
        line.sortingOrder = 2;

        RangeIndicator2D range = indicatorObject.GetComponent<RangeIndicator2D>();
        if (range == null)
        {
            range = indicatorObject.AddComponent<RangeIndicator2D>();
        }

        SetObjectReference(range, "lineRenderer", line);
        range.SetColor(new Color(0.55f, 0.25f, 1f, 0.55f));
        range.SetLineWidth(0.055f);
        SetObjectReference(controller, "rangeIndicator", range);

        PrefabUtility.SaveAsPrefabAsset(enemyRoot, WizardEnemyPrefabPath);
        PrefabUtility.UnloadPrefabContents(enemyRoot);
    }

    private static void ConfigureWizardData(
        WizardTowerData data,
        GameObject towerPrefab,
        GameObject projectilePrefab,
        GameObject explosionPrefab,
        Sprite level1,
        Sprite level2,
        Sprite level3)
    {
        SerializedObject serialized = new SerializedObject(data);
        SetString(serialized, "towerName", "Wizard Tower");
        SetObject(serialized, "towerPrefab", towerPrefab);
        SetObject(serialized, "projectilePrefab", projectilePrefab);
        SetInt(serialized, "attackSoundId", (int)SoundId.TowerAttackMagic);
        SetInt(serialized, "buildGold", 100);
        SetFloat(serialized, "attackRange", 3.5f);
        SetFloat(serialized, "attackRate", 1.8f);
        SetInt(serialized, "attackDamage", 15);
        SetInt(serialized, "maxLevel", 3);
        SetObject(serialized, "explosionEffectPrefab", explosionPrefab);

        SerializedProperty levels = serialized.FindProperty("levels");
        levels.arraySize = 3;
        ConfigureTowerLevel(levels.GetArrayElementAtIndex(0), 15, 1.8f, 0.9f, 3.5f, 0, level1);
        ConfigureTowerLevel(levels.GetArrayElementAtIndex(1), 30, 1.7f, 0.85f, 4f, 170, level2);
        ConfigureTowerLevel(levels.GetArrayElementAtIndex(2), 55, 1.6f, 0.8f, 4.5f, 260, level3);

        SerializedProperty wizardLevels = serialized.FindProperty("wizardLevels");
        wizardLevels.arraySize = 3;
        ConfigureWizardLevel(wizardLevels.GetArrayElementAtIndex(0), 0.7f, 3, 0f, 1f);
        ConfigureWizardLevel(wizardLevels.GetArrayElementAtIndex(1), 0.9f, 5, 0f, 1f);
        ConfigureWizardLevel(wizardLevels.GetArrayElementAtIndex(2), 1.15f, 7, 0.8f, 1f);

        SerializedProperty groundAndAirLevels = serialized.FindProperty("groundAndAirLevels");
        groundAndAirLevels.arraySize = 3;
        ConfigureSingleTargetLevel(groundAndAirLevels.GetArrayElementAtIndex(0), 9, 1.26f, 0.63f, 3.5f);
        ConfigureSingleTargetLevel(groundAndAirLevels.GetArrayElementAtIndex(1), 18, 1.19f, 0.595f, 4f);
        ConfigureSingleTargetLevel(groundAndAirLevels.GetArrayElementAtIndex(2), 33, 1.12f, 0.56f, 4.5f);

        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(data);
    }

    private static void ConfigureTowerLevel(
        SerializedProperty level,
        int damage,
        float rate,
        float firstAttackTime,
        float range,
        int upgradeGold,
        Sprite sprite)
    {
        level.FindPropertyRelative("attackDamage").intValue = damage;
        level.FindPropertyRelative("attackRate").floatValue = rate;
        level.FindPropertyRelative("firstAttackTime").floatValue = firstAttackTime;
        level.FindPropertyRelative("attackTimingVersion").intValue = 1;
        level.FindPropertyRelative("attackRange").floatValue = range;
        level.FindPropertyRelative("upgradeGold").intValue = upgradeGold;
        level.FindPropertyRelative("worldSprite").objectReferenceValue = sprite;
        level.FindPropertyRelative("panelSprite").objectReferenceValue = sprite;
    }

    private static void ConfigureSingleTargetLevel(
        SerializedProperty level,
        int damage,
        float rate,
        float firstAttackTime,
        float range)
    {
        level.FindPropertyRelative("attackDamage").intValue = damage;
        level.FindPropertyRelative("attackRate").floatValue = rate;
        level.FindPropertyRelative("firstAttackTime").floatValue = firstAttackTime;
        level.FindPropertyRelative("attackRange").floatValue = range;
    }

    private static void ConfigureWizardLevel(
        SerializedProperty level,
        float radius,
        int maxTargets,
        float slowMultiplier,
        float slowDuration)
    {
        level.FindPropertyRelative("explosionRadius").floatValue = radius;
        level.FindPropertyRelative("maxTargets").intValue = maxTargets;
        level.FindPropertyRelative("slowMultiplier").floatValue = slowMultiplier;
        level.FindPropertyRelative("slowDuration").floatValue = slowDuration;
    }

    private static void AddSlowControllersToEnemyPrefabs()
    {
        string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/05_Prefabs/Enemy" });
        for (int i = 0; i < guids.Length; i++)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[i]);
            GameObject contents = PrefabUtility.LoadPrefabContents(path);
            Enemy enemy = contents.GetComponent<Enemy>();
            if (enemy != null && contents.GetComponent<EnemyTimedSlowController>() == null)
            {
                contents.AddComponent<EnemyTimedSlowController>();
                PrefabUtility.SaveAsPrefabAsset(contents, path);
            }

            PrefabUtility.UnloadPrefabContents(contents);
        }
    }

    private static void UpdateFirstStageScene(WizardTowerData wizardData, Sprite wizardIcon)
    {
        Scene scene = EditorSceneManager.OpenScene(FirstStageScenePath, OpenSceneMode.Single);
        SceneManager.SetActiveScene(scene);
        TowerSpawner towerSpawner = FindSceneComponent<TowerSpawner>();
        PlayerGold playerGold = FindSceneComponent<PlayerGold>();
        TowerData archerData = RequireAsset<TowerData>(ArcherDataPath);
        TowerData barracksData = RequireAsset<TowerData>(BarracksDataPath);

        if (towerSpawner == null || playerGold == null)
        {
            throw new InvalidOperationException("FirstStage needs TowerSpawner and PlayerGold before Wizard setup can run.");
        }

        SerializedObject spawnerObject = new SerializedObject(towerSpawner);
        SerializedProperty available = spawnerObject.FindProperty("availableTowerData");
        available.arraySize = 3;
        available.GetArrayElementAtIndex(0).objectReferenceValue = archerData;
        available.GetArrayElementAtIndex(1).objectReferenceValue = barracksData;
        available.GetArrayElementAtIndex(2).objectReferenceValue = wizardData;
        spawnerObject.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(towerSpawner);

        GameObject towerBuyPanel = FindSceneObject("TowerBuyPanel");
        if (towerBuyPanel == null)
        {
            towerBuyPanel = FindSceneObject("SelectTowerPanel");
        }
        GameObject archerButton = FindSceneObject("ArchorTowerImage");
        if (towerBuyPanel == null || archerButton == null)
        {
            throw new InvalidOperationException(
                $"FirstStage buy UI is incomplete. TowerBuyPanel found: {towerBuyPanel != null}, " +
                $"ArchorTowerImage found: {archerButton != null}.");
        }

        GameObject wizardButton = FindChildByName(towerBuyPanel.transform, "WizardTowerImage");
        if (wizardButton == null)
        {
            wizardButton = UnityEngine.Object.Instantiate(archerButton, archerButton.transform.parent);
            wizardButton.name = "WizardTowerImage";
        }

        RectTransform archerRect = archerButton.GetComponent<RectTransform>();
        RectTransform wizardRect = wizardButton.GetComponent<RectTransform>();
        if (archerRect != null && wizardRect != null)
        {
            wizardRect.anchorMin = archerRect.anchorMin;
            wizardRect.anchorMax = archerRect.anchorMax;
            wizardRect.pivot = archerRect.pivot;
            wizardRect.sizeDelta = archerRect.sizeDelta;
            wizardRect.anchoredPosition = archerRect.anchoredPosition + new Vector2(230f, 0f);
        }

        ConfigureBuildButton(wizardButton, towerSpawner, playerGold, wizardData, wizardIcon);
        wizardButton.SetActive(true);
        EditorUtility.SetDirty(wizardButton);
        ConfigureAttackModeButton();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static void ConfigureAttackModeButton()
    {
        TowerDataPanelViewer viewer = FindSceneComponent<TowerDataPanelViewer>();
        GameObject panel = FindSceneObject("TowerInfoPanel");
        GameObject upgradeObject = FindSceneObject("UpgradeButton");
        if (viewer == null || panel == null || upgradeObject == null)
        {
            throw new InvalidOperationException("FirstStage TowerInfoPanel needs its existing viewer and UpgradeButton.");
        }

        GameObject modeObject = FindChildByName(panel.transform, "AttackModeButton");
        if (modeObject == null)
        {
            modeObject = UnityEngine.Object.Instantiate(upgradeObject, panel.transform);
            modeObject.name = "AttackModeButton";
        }

        Button modeButton = modeObject.GetComponent<Button>();
        if (modeButton == null)
        {
            throw new InvalidOperationException("AttackModeButton template lost its Button component.");
        }

        modeButton.onClick.RemoveAllListeners();
        RectTransform rect = modeObject.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.zero;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(160f, 110f);
        rect.sizeDelta = new Vector2(300f, 50f);

        TextMeshProUGUI modeText = null;
        TextMeshProUGUI[] texts = modeObject.GetComponentsInChildren<TextMeshProUGUI>(true);
        for (int i = 0; i < texts.Length; i++)
        {
            TextMeshProUGUI text = texts[i];
            if (modeText == null && (text.name == "Text (TMP)" || text.text == "UPGRADE"))
            {
                modeText = text;
                continue;
            }

            UnityEngine.Object.DestroyImmediate(text.gameObject);
        }

        if (modeText == null)
        {
            GameObject textObject = new GameObject("ModeLabel");
            textObject.transform.SetParent(modeObject.transform, false);
            RectTransform textRect = textObject.AddComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;
            modeText = textObject.AddComponent<TextMeshProUGUI>();
            modeText.alignment = TextAlignmentOptions.Center;
            modeText.fontSize = 22f;
        }

        modeText.name = "ModeLabel";
        modeText.text = "지상 공격";
        modeObject.SetActive(false);

        SetObjectReference(viewer, "attackModeButton", modeButton);
        SetObjectReference(viewer, "attackModeButtonText", modeText);
        EditorUtility.SetDirty(modeObject);
        EditorUtility.SetDirty(viewer);
    }

    private static void ConfigureBuildButton(
        GameObject buttonObject,
        TowerSpawner towerSpawner,
        PlayerGold playerGold,
        TowerData towerData,
        Sprite icon)
    {
        Image image = buttonObject.GetComponent<Image>();
        Button button = buttonObject.GetComponent<Button>();
        TowerBuildButton buildButton = buttonObject.GetComponent<TowerBuildButton>();
        TowerBuildButtonSelectionView selectionView = buttonObject.GetComponent<TowerBuildButtonSelectionView>();

        if (image == null || button == null || buildButton == null || selectionView == null)
        {
            throw new InvalidOperationException("The Wizard buy button template is missing existing build-button components.");
        }

        image.sprite = icon;
        image.preserveAspect = true;
        button.targetGraphic = image;

        TextMeshProUGUI costText = GetOrCreateCostText(buttonObject);
        costText.text = towerData.BuildGold.ToString();
        Image selectionBorder = GetOrCreateSelectionBorder(buttonObject);

        buildButton.Configure(towerSpawner, 2, playerGold, icon, towerData.BuildGold);
        SetObjectReference(buildButton, "button", button);
        SetObjectReference(buildButton, "iconImage", image);
        SetObjectReference(buildButton, "costText", costText);
        SetObjectReference(buildButton, "selectionView", selectionView);
        SetObjectReference(selectionView, "selectionBorder", selectionBorder);
    }

    private static TextMeshProUGUI GetOrCreateCostText(GameObject parent)
    {
        TextMeshProUGUI[] texts = parent.GetComponentsInChildren<TextMeshProUGUI>(true);
        if (texts.Length > 0)
        {
            return texts[0];
        }

        GameObject textObject = new GameObject("CostText");
        textObject.transform.SetParent(parent.transform, false);
        RectTransform rect = textObject.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.sizeDelta = new Vector2(0f, 28f);
        rect.anchoredPosition = new Vector2(0f, -30f);
        TextMeshProUGUI text = textObject.AddComponent<TextMeshProUGUI>();
        text.alignment = TextAlignmentOptions.Center;
        text.fontSize = 18f;
        return text;
    }

    private static Image GetOrCreateSelectionBorder(GameObject parent)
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

    private static T RequireAsset<T>(string path) where T : UnityEngine.Object
    {
        T asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset == null)
        {
            throw new InvalidOperationException($"Required Wizard setup asset is missing: {path}");
        }

        return asset;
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
        SerializedObject serialized = new SerializedObject(target);
        SetObject(serialized, propertyName, value);
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(target);
    }

    private static void SetVector2(UnityEngine.Object target, string propertyName, Vector2 value)
    {
        SerializedObject serialized = new SerializedObject(target);
        SerializedProperty property = serialized.FindProperty(propertyName);
        if (property != null)
        {
            property.vector2Value = value;
        }

        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(target);
    }

    private static void SetBool(UnityEngine.Object target, string propertyName, bool value)
    {
        SerializedObject serialized = new SerializedObject(target);
        SerializedProperty property = serialized.FindProperty(propertyName);
        if (property != null)
        {
            property.boolValue = value;
        }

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
        Scene scene = SceneManager.GetActiveScene();
        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            Transform[] transforms = roots[i].GetComponentsInChildren<Transform>(true);
            for (int j = 0; j < transforms.Length; j++)
            {
                if (transforms[j] != null && transforms[j].name == objectName)
                {
                    return transforms[j].gameObject;
                }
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
}
