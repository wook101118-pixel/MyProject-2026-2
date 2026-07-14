using System;
using _02_Scripts._05_Enemy;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class ArcherBossSetupBuilder
{
    private const string FirstStagePath = "Assets/01_Scenes/FirstStage.unity";
    private const string ArcherPrefabPath = "Assets/05_Prefabs/Tower/Tower1/archer_level_1.prefab";
    private const string ArcherDataPath = "Assets/08_SO/Tower/Archer Tower Data.asset";
    private const string BarracksDataPath = "Assets/08_SO/Tower/Barracks Tower Data.asset";
    private const string WizardDataPath = "Assets/08_SO/Tower/Wizard Tower Data.asset";
    private const string BossDataPath = "Assets/08_SO/Enemy/Wizard Boss Enemy Data.asset";
    private const string ArcherSpritePath = "Assets/03_Assets/Map/Isometric Tower Defense Pack/Sprites/Towers/Archer/archer.png";
    private const string BowSpritePath = "Assets/03_Assets/Map/Isometric Tower Defense Pack/Sprites/Towers/Archer/bow_animation(1).png";
    private const float TowerBasePivotPixels = 66.4f;
    private static readonly string[] ArcherTowerSpritePaths =
    {
        "Assets/03_Assets/Map/Isometric Tower Defense Pack/Sprites/Towers/Archer/ArchorTower_1Level.png",
        "Assets/03_Assets/Map/Isometric Tower Defense Pack/Sprites/Towers/Archer/ArchorTower_2Level.png",
        "Assets/03_Assets/Map/Isometric Tower Defense Pack/Sprites/Towers/Archer/ArchorTower_3Level.png"
    };
    private const string KoreanFontPath = "Assets/09_font/MyKoreanFont.asset";
    private const string LatinFallbackPath = "Assets/07_TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";
    private const string RequiredKoreanCharacters = "궁수타워병영마법사데미지공격주기범위레벨업그레이드가격팔기최대공중지상";

    [MenuItem("Tools/Tower of Guardians/Setup Archer Orbit and Boss Explosion")]
    public static void Apply()
    {
        TowerData archerData = RequireAsset<TowerData>(ArcherDataPath);
        BarracksTowerData barracksData = RequireAsset<BarracksTowerData>(BarracksDataPath);
        TowerData wizardData = RequireAsset<TowerData>(WizardDataPath);
        EnemyData bossData = RequireAsset<EnemyData>(BossDataPath);
        Sprite bowSprite = RequireAsset<Sprite>(BowSpritePath);
        TMP_FontAsset koreanFont = RequireAsset<TMP_FontAsset>(KoreanFontPath);

        ConfigureTowerData(archerData, barracksData, wizardData, bowSprite);
        ConfigureBossData(bossData);
        EnsureKoreanFont(koreanFont);
        ConfigureArcherVisuals(archerData);
        TowerVisualSetupBuilder.ApplyArcherVisuals();
        ConfigureFirstStage(archerData, koreanFont);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Archer orbit visuals, shared panel visual, Korean UI, and Wizard Boss explosion setup completed.");
    }

    [MenuItem("Tools/Tower of Guardians/Setup Archer Orbit Visuals")]
    public static void ApplyArcherVisuals()
    {
        TowerData archerData = RequireAsset<TowerData>(ArcherDataPath);
        ConfigureArcherVisuals(archerData);
        TowerVisualSetupBuilder.ApplyArcherVisuals();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("ARCHER_ORBIT_SETUP_COMPLETED");
    }

    public static void ApplyArcherVisualsBatch()
    {
        try
        {
            ApplyArcherVisuals();
            EditorApplication.Exit(0);
        }
        catch (Exception exception)
        {
            Debug.LogError(exception);
            EditorApplication.Exit(1);
        }
    }

    public static void ApplyBatch()
    {
        try
        {
            Apply();
            EditorApplication.Exit(0);
        }
        catch (Exception exception)
        {
            Debug.LogError(exception);
            EditorApplication.Exit(1);
        }
    }

    public static void ValidateBatch()
    {
        int errors = TowerVisualSetupBuilder.ValidateAll();

        if (errors == 0)
        {
            Debug.Log("ARCHER_BOSS_STATIC_VALIDATION_PASSED: Castle body, two Black Archer slots, shared single-projectile path, and panel sprites are valid.");
        }

        EditorApplication.Exit(errors == 0 ? 0 : 1);
    }

    private static void ConfigureTowerData(
        TowerData archerData,
        BarracksTowerData barracksData,
        TowerData wizardData,
        Sprite bowSprite)
    {
        SetString(archerData, "towerName", "궁수타워");
        SetString(barracksData, "towerName", "병영타워");
        SetString(wizardData, "towerName", "마법사타워");

        SerializedObject archerObject = new SerializedObject(archerData);
        SerializedProperty levels = archerObject.FindProperty("levels");
        for (int i = 0; i < levels.arraySize; i++)
        {
            SerializedProperty level = levels.GetArrayElementAtIndex(i);
            level.FindPropertyRelative("panelOverlaySprite").objectReferenceValue = bowSprite;
            level.FindPropertyRelative("panelOverlayAnchor").vector2Value = new Vector2(0.62f, 0.5f);
            level.FindPropertyRelative("panelOverlaySizeRatio").vector2Value = new Vector2(0.285f, 0.285f);
            level.FindPropertyRelative("panelOverlayRotation").floatValue = 0f;
            level.FindPropertyRelative("panelOverlayFlipX").boolValue = false;
            level.FindPropertyRelative("panelOverlayFlipY").boolValue = false;
        }
        archerObject.ApplyModifiedPropertiesWithoutUndo();

        SerializedObject barracksObject = new SerializedObject(barracksData);
        SerializedProperty barracksLevels = barracksObject.FindProperty("barracksLevels");
        for (int i = 0; i < barracksLevels.arraySize; i++)
        {
            barracksLevels.GetArrayElementAtIndex(i)
                .FindPropertyRelative("displayName").stringValue = "병영타워";
        }
        barracksObject.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void ConfigureBossData(EnemyData bossData)
    {
        SerializedObject dataObject = new SerializedObject(bossData);
        dataObject.FindProperty("rangedExplosionRadius").floatValue = 1.25f;
        dataObject.FindProperty("rangedExplosionMaxTargets").intValue = 8;
        dataObject.FindProperty("rangedExplosionTargetLayers").intValue = 1;
        dataObject.FindProperty("rangedExplosionTargetFaction").enumValueIndex = (int)DamageFaction.Player;
        dataObject.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void EnsureKoreanFont(TMP_FontAsset koreanFont)
    {
        if (koreanFont.TryAddCharacters(RequiredKoreanCharacters, out string missingCharacters) == false)
        {
            throw new InvalidOperationException($"MyKoreanFont is missing required characters: {missingCharacters}");
        }

        TMP_FontAsset fallback = RequireAsset<TMP_FontAsset>(LatinFallbackPath);
        if (koreanFont.fallbackFontAssetTable == null)
        {
            koreanFont.fallbackFontAssetTable = new System.Collections.Generic.List<TMP_FontAsset>();
        }

        if (koreanFont.fallbackFontAssetTable.Contains(fallback) == false)
        {
            koreanFont.fallbackFontAssetTable.Add(fallback);
        }

        EditorUtility.SetDirty(koreanFont);
    }

    private static void ConfigureArcherVisuals(TowerData archerData)
    {
        ConfigureArcherTowerSpriteImporters();

        Sprite[] towerSprites = new Sprite[ArcherTowerSpritePaths.Length];
        for (int i = 0; i < towerSprites.Length; i++)
        {
            towerSprites[i] = RequireAsset<Sprite>(ArcherTowerSpritePaths[i]);
        }

        ConfigureArcherWorldSprites(archerData, towerSprites);
        ConfigureArcherPrefab(
            towerSprites[0],
            RequireAsset<Sprite>(ArcherSpritePath),
            RequireAsset<Sprite>(BowSpritePath));
    }

    private static void ConfigureArcherTowerSpriteImporters()
    {
        for (int i = 0; i < ArcherTowerSpritePaths.Length; i++)
        {
            string path = ArcherTowerSpritePaths[i];
            Texture2D texture = RequireAsset<Texture2D>(path);
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                throw new InvalidOperationException($"Archer tower sprite importer was not found: {path}");
            }

            Vector2 stableBasePivot = new Vector2(0.5f, TowerBasePivotPixels / texture.height);
            TextureImporterSettings settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            bool changed = importer.spritePixelsPerUnit != 100f ||
                           settings.spriteAlignment != (int)SpriteAlignment.Custom ||
                           Vector2.Distance(importer.spritePivot, stableBasePivot) > 0.00001f;
            if (changed == false)
            {
                continue;
            }

            importer.spritePixelsPerUnit = 100f;
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = stableBasePivot;
            importer.SetTextureSettings(settings);
            importer.spritePivot = stableBasePivot;
            importer.SaveAndReimport();
        }
    }

    private static void ConfigureArcherWorldSprites(TowerData archerData, Sprite[] towerSprites)
    {
        SerializedObject dataObject = new SerializedObject(archerData);
        SerializedProperty levels = dataObject.FindProperty("levels");
        if (levels == null || levels.arraySize != towerSprites.Length)
        {
            throw new InvalidOperationException("Archer Tower Data must contain exactly three levels.");
        }

        for (int i = 0; i < levels.arraySize; i++)
        {
            levels.GetArrayElementAtIndex(i)
                .FindPropertyRelative("worldSprite").objectReferenceValue = towerSprites[i];
        }

        dataObject.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(archerData);
    }

    private static void ConfigureArcherPrefab(
        Sprite levelOneTowerSprite,
        Sprite archerSprite,
        Sprite bowSprite)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(ArcherPrefabPath);
        try
        {
            BowOrbitAim aim = root.GetComponent<BowOrbitAim>();
            TowerWeapon weapon = root.GetComponent<TowerWeapon>();
            TowerLevelVisual levelVisual = root.GetComponent<TowerLevelVisual>();
            if (aim == null || weapon == null || levelVisual == null)
            {
                throw new InvalidOperationException("Archer prefab is missing BowOrbitAim, TowerWeapon, or TowerLevelVisual.");
            }

            root.name = "ArcherTower";
            root.transform.localRotation = Quaternion.identity;

            SpriteRenderer legacyRootRenderer = root.GetComponent<SpriteRenderer>();
            Transform towerBase = GetOrCreateChild(root.transform, "TowerBaseRenderer");
            towerBase.SetAsFirstSibling();
            towerBase.localPosition = Vector3.zero;
            towerBase.localRotation = Quaternion.identity;
            towerBase.localScale = Vector3.one;
            SpriteRenderer towerBaseRenderer = towerBase.GetComponent<SpriteRenderer>();
            if (towerBaseRenderer == null)
            {
                towerBaseRenderer = towerBase.gameObject.AddComponent<SpriteRenderer>();
            }

            if (legacyRootRenderer != null)
            {
                towerBaseRenderer.sharedMaterial = legacyRootRenderer.sharedMaterial;
                towerBaseRenderer.sortingLayerID = legacyRootRenderer.sortingLayerID;
                towerBaseRenderer.color = legacyRootRenderer.color;
            }

            towerBaseRenderer.sprite = levelOneTowerSprite;
            towerBaseRenderer.sortingOrder = 3;
            towerBaseRenderer.flipX = false;
            towerBaseRenderer.flipY = false;

            Transform visualRoot = GetOrCreateChild(root.transform, "ArcherVisualRoot");
            visualRoot.localPosition = Vector3.zero;
            visualRoot.localRotation = Quaternion.identity;
            visualRoot.localScale = Vector3.one;

            Transform archerRendererTransform = GetOrCreateChild(visualRoot, "ArcherRenderer");
            archerRendererTransform.localPosition = new Vector3(0.14f, 0.78f, 0f);
            archerRendererTransform.localRotation = Quaternion.identity;
            archerRendererTransform.localScale = Vector3.one;
            SpriteRenderer characterRenderer = archerRendererTransform.GetComponent<SpriteRenderer>();
            if (characterRenderer == null)
            {
                characterRenderer = archerRendererTransform.gameObject.AddComponent<SpriteRenderer>();
            }

            characterRenderer.sprite = archerSprite;
            characterRenderer.sharedMaterial = towerBaseRenderer.sharedMaterial;
            characterRenderer.sortingLayerID = towerBaseRenderer.sortingLayerID;
            characterRenderer.sortingOrder = 4;
            characterRenderer.flipX = false;
            characterRenderer.flipY = false;

            Transform orbitCenter = GetOrCreateChild(visualRoot, "BowOrbitCenter");
            orbitCenter.localPosition = new Vector3(0.14f, 0.78f, 0f);
            orbitCenter.localRotation = Quaternion.identity;
            orbitCenter.localScale = Vector3.one;

            Transform bow = orbitCenter.Find("ArcherBow");
            Transform legacyAnchor = root.transform.Find("ArcherCharacterAnchor") ?? root.transform.Find("BowOrbitCenter");
            if (bow == null && legacyAnchor != null)
            {
                bow = legacyAnchor.Find("ArcherBow");
                if (bow == null && legacyAnchor.childCount > 0)
                {
                    bow = legacyAnchor.GetChild(0);
                }
            }

            if (bow == null)
            {
                throw new InvalidOperationException("Archer prefab is missing its bow object.");
            }

            bow.name = "ArcherBow";
            bow.SetParent(orbitCenter, false);
            bow.localPosition = new Vector3(0.3f, 0f, 0f);
            bow.localRotation = Quaternion.identity;
            bow.localScale = Vector3.one;

            SpriteRenderer bowRenderer = bow.GetComponent<SpriteRenderer>();
            TowerAttackAnimation attackAnimation = bow.GetComponent<TowerAttackAnimation>();
            if (bowRenderer == null || attackAnimation == null)
            {
                throw new InvalidOperationException("Archer bow is missing its SpriteRenderer or TowerAttackAnimation.");
            }

            bowRenderer.sprite = bowSprite;
            bowRenderer.sharedMaterial = towerBaseRenderer.sharedMaterial;
            bowRenderer.sortingLayerID = towerBaseRenderer.sortingLayerID;
            bowRenderer.sortingOrder = 5;
            bowRenderer.flipX = false;
            bowRenderer.flipY = false;

            Transform obsoleteGrip = bow.Find("GripAnchor");
            if (obsoleteGrip != null)
            {
                UnityEngine.Object.DestroyImmediate(obsoleteGrip.gameObject);
            }

            Transform projectileSpawnPoint = GetOrCreateChild(bow, "ProjectileSpawnPoint");
            projectileSpawnPoint.localPosition = new Vector3(-0.19f, 0f, 0f);
            projectileSpawnPoint.localRotation = Quaternion.identity;

            TowerAttackPoint attackPoint = bow.GetComponent<TowerAttackPoint>();
            if (attackPoint == null)
            {
                attackPoint = bow.gameObject.AddComponent<TowerAttackPoint>();
            }

            SerializedObject pointObject = new SerializedObject(attackPoint);
            pointObject.FindProperty("projectileSpawnPoint").objectReferenceValue = projectileSpawnPoint;
            pointObject.FindProperty("attackAnimation").objectReferenceValue = attackAnimation;
            pointObject.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject aimObject = new SerializedObject(aim);
            aimObject.FindProperty("bow").objectReferenceValue = bow;
            aimObject.FindProperty("orbitCenter").objectReferenceValue = orbitCenter;
            aimObject.FindProperty("projectileSpawnPoint").objectReferenceValue = projectileSpawnPoint;
            aimObject.FindProperty("target").objectReferenceValue = null;
            aimObject.FindProperty("characterRenderer").objectReferenceValue = characterRenderer;
            aimObject.FindProperty("bowRenderer").objectReferenceValue = bowRenderer;
            aimObject.FindProperty("orbitRadii").vector2Value = new Vector2(0.3f, 0.3f);
            aimObject.FindProperty("orbitCenterOffset").vector2Value = Vector2.zero;
            aimObject.FindProperty("idleAngle").floatValue = 0f;
            aimObject.FindProperty("rotationSmoothTime").floatValue = 0.08f;
            aimObject.FindProperty("maxAngularSpeed").floatValue = 720f;
            aimObject.FindProperty("bowSpriteRotationOffset").floatValue = -180f;
            aimObject.FindProperty("projectileDirectionOffset").floatValue = 0f;
            aimObject.FindProperty("flipCharacterXWhenFacingLeft").boolValue = true;
            aimObject.FindProperty("horizontalFacingDeadZone").floatValue = 0.08f;
            aimObject.FindProperty("frontSortingOrder").intValue = 5;
            aimObject.FindProperty("backSortingOrder").intValue = 2;
            aimObject.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject levelVisualObject = new SerializedObject(levelVisual);
            levelVisualObject.FindProperty("targetRenderer").objectReferenceValue = towerBaseRenderer;
            levelVisualObject.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject weaponObject = new SerializedObject(weapon);
            weaponObject.FindProperty("spawnPoints").objectReferenceValue = projectileSpawnPoint;
            weaponObject.FindProperty("bowOrbitAim").objectReferenceValue = aim;
            weaponObject.FindProperty("attackPoint").objectReferenceValue = attackPoint;
            weaponObject.ApplyModifiedPropertiesWithoutUndo();

            if (legacyRootRenderer != null)
            {
                UnityEngine.Object.DestroyImmediate(legacyRootRenderer);
            }

            if (legacyAnchor != null && legacyAnchor != orbitCenter && legacyAnchor.childCount == 0)
            {
                UnityEngine.Object.DestroyImmediate(legacyAnchor.gameObject);
            }

            PrefabUtility.SaveAsPrefabAsset(root, ArcherPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void ConfigureFirstStage(TowerData archerData, TMP_FontAsset koreanFont)
    {
        Scene scene = EditorSceneManager.OpenScene(FirstStagePath, OpenSceneMode.Single);
        SceneManager.SetActiveScene(scene);

        TowerDataPanelViewer panel = FindSceneComponent<TowerDataPanelViewer>();
        if (panel == null)
        {
            throw new InvalidOperationException("FirstStage is missing TowerDataPanelViewer.");
        }

        SerializedObject panelObject = new SerializedObject(panel);
        Image towerImage = panelObject.FindProperty("towerImage").objectReferenceValue as Image;
        if (towerImage == null)
        {
            throw new InvalidOperationException("TowerDataPanelViewer.towerImage is not serialized.");
        }

        TowerPanelVisualPresenter panelPresenter = EnsurePresenter(towerImage, "TowerImageBowOverlay");
        panelObject.FindProperty("towerVisualPresenter").objectReferenceValue = panelPresenter;
        SetText(panelObject, "towerNameText", "타워", koreanFont);
        SetText(panelObject, "damageText", "데미지 : -", koreanFont);
        SetText(panelObject, "rateText", "공격주기 : -", koreanFont);
        SetText(panelObject, "rangeText", "공격범위 : -", koreanFont);
        SetText(panelObject, "levelText", "레벨 : -", koreanFont);
        SetText(panelObject, "upgradeButtonText", "업그레이드", koreanFont);
        SetText(panelObject, "upgradeCostText", "가격 : -", koreanFont);
        SetText(panelObject, "sellButtonText", "팔기", koreanFont);
        SetText(panelObject, "attackModeButtonText", "지상 공격", koreanFont);
        panelObject.ApplyModifiedPropertiesWithoutUndo();

        TowerBuildButton[] buttons = FindSceneComponents<TowerBuildButton>();
        TowerBuildButton archerButton = null;
        for (int i = 0; i < buttons.Length; i++)
        {
            SerializedObject buttonObject = new SerializedObject(buttons[i]);
            if (buttonObject.FindProperty("towerDataIndex").intValue == 0)
            {
                archerButton = buttons[i];
                break;
            }
        }

        if (archerButton == null)
        {
            throw new InvalidOperationException("FirstStage is missing the Archer TowerBuildButton at data index 0.");
        }

        SerializedObject archerButtonObject = new SerializedObject(archerButton);
        Image archerImage = archerButtonObject.FindProperty("iconImage").objectReferenceValue as Image;
        if (archerImage == null)
        {
            throw new InvalidOperationException("Archer TowerBuildButton.iconImage is not serialized.");
        }

        TowerPanelVisualPresenter buildPresenter = EnsurePresenter(archerImage, "ArcherBowOverlay");
        archerButtonObject.FindProperty("visualPresenter").objectReferenceValue = buildPresenter;
        archerButtonObject.ApplyModifiedPropertiesWithoutUndo();
        buildPresenter.Present(archerData.GetLevelData(1).PanelVisual);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, FirstStagePath);
    }

    private static TowerPanelVisualPresenter EnsurePresenter(Image primaryImage, string overlayName)
    {
        TowerPanelVisualPresenter presenter = primaryImage.GetComponent<TowerPanelVisualPresenter>();
        if (presenter == null)
        {
            presenter = primaryImage.gameObject.AddComponent<TowerPanelVisualPresenter>();
        }

        Transform existing = primaryImage.transform.Find(overlayName);
        Image overlayImage;
        if (existing != null)
        {
            overlayImage = existing.GetComponent<Image>();
        }
        else
        {
            GameObject overlayObject = new GameObject(overlayName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            overlayObject.layer = primaryImage.gameObject.layer;
            overlayObject.transform.SetParent(primaryImage.transform, false);
            overlayImage = overlayObject.GetComponent<Image>();
        }

        overlayImage.raycastTarget = false;
        SerializedObject presenterObject = new SerializedObject(presenter);
        presenterObject.FindProperty("primaryImage").objectReferenceValue = primaryImage;
        presenterObject.FindProperty("overlayImage").objectReferenceValue = overlayImage;
        presenterObject.ApplyModifiedPropertiesWithoutUndo();
        return presenter;
    }

    private static int ValidateData()
    {
        int errors = 0;
        TowerData archer = RequireAsset<TowerData>(ArcherDataPath);
        BarracksTowerData barracks = RequireAsset<BarracksTowerData>(BarracksDataPath);
        TowerData wizard = RequireAsset<TowerData>(WizardDataPath);
        EnemyData boss = RequireAsset<EnemyData>(BossDataPath);
        TMP_FontAsset font = RequireAsset<TMP_FontAsset>(KoreanFontPath);

        if (archer.TowerName != "궁수타워" || barracks.TowerName != "병영타워" || wizard.TowerName != "마법사타워") errors++;
        for (int i = 1; i <= archer.MaxLevel; i++)
        {
            if (archer.GetLevelData(i).PanelVisual.HasOverlay == false) errors++;
            Sprite expectedWorldSprite = RequireAsset<Sprite>(ArcherTowerSpritePaths[i - 1]);
            if (archer.GetLevelData(i).WorldSprite != expectedWorldSprite) errors++;
        }
        for (int i = 1; i <= barracks.BarracksLevelCount; i++)
        {
            if (barracks.GetBarracksLevelData(i).DisplayName != "병영타워") errors++;
        }
        if (boss.RangedExplosionRadius <= 0f || boss.RangedExplosionMaxTargets <= 0 || boss.RangedExplosionTargetLayers.value == 0) errors++;
        if (font.HasCharacters(RequiredKoreanCharacters) == false) errors++;
        return errors;
    }

    private static int ValidateArcherPrefab()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(ArcherPrefabPath);
        try
        {
            BowOrbitAim aim = root.GetComponent<BowOrbitAim>();
            TowerWeapon weapon = root.GetComponent<TowerWeapon>();
            TowerLevelVisual levelVisual = root.GetComponent<TowerLevelVisual>();
            TowerAttackPoint attackPoint = root.GetComponentInChildren<TowerAttackPoint>(true);
            Transform towerBase = root.transform.Find("TowerBaseRenderer");
            Transform visualRoot = root.transform.Find("ArcherVisualRoot");
            Transform archerRenderer = root.transform.Find("ArcherVisualRoot/ArcherRenderer");
            Transform orbitCenter = root.transform.Find("ArcherVisualRoot/BowOrbitCenter");
            Transform bow = root.transform.Find("ArcherVisualRoot/BowOrbitCenter/ArcherBow");
            Transform spawn = root.transform.Find("ArcherVisualRoot/BowOrbitCenter/ArcherBow/ProjectileSpawnPoint");

            if (aim == null || weapon == null || levelVisual == null || attackPoint == null ||
                towerBase == null || visualRoot == null || archerRenderer == null ||
                orbitCenter == null || bow == null || spawn == null)
            {
                return 1;
            }

            SpriteRenderer baseRenderer = towerBase.GetComponent<SpriteRenderer>();
            SpriteRenderer characterRenderer = archerRenderer.GetComponent<SpriteRenderer>();
            SpriteRenderer bowRenderer = bow.GetComponent<SpriteRenderer>();
            SerializedObject weaponObject = new SerializedObject(weapon);
            BowOrbitAim serializedAim = weaponObject.FindProperty("bowOrbitAim").objectReferenceValue as BowOrbitAim;
            TowerAttackPoint serializedAttackPoint = weaponObject.FindProperty("attackPoint").objectReferenceValue as TowerAttackPoint;
            if (root.GetComponent<SpriteRenderer>() != null ||
                baseRenderer == null || characterRenderer == null || bowRenderer == null ||
                levelVisual.TargetRenderer != baseRenderer ||
                serializedAim != aim || serializedAttackPoint != attackPoint ||
                aim.OrbitCenter != orbitCenter || aim.Bow != bow ||
                aim.CharacterRenderer != characterRenderer || aim.BowRenderer != bowRenderer ||
                aim.ProjectileSpawnPoint != spawn || attackPoint.ProjectileSpawnPoint != spawn ||
                spawn.IsChildOf(bow) == false)
            {
                return 1;
            }

            if (baseRenderer.flipX || baseRenderer.flipY ||
                towerBase.localRotation != Quaternion.identity || root.transform.localRotation != Quaternion.identity ||
                bow.Find("GripAnchor") != null)
            {
                return 1;
            }

            return 0;
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static int ValidateFirstStage()
    {
        Scene scene = EditorSceneManager.OpenScene(FirstStagePath, OpenSceneMode.Single);
        SceneManager.SetActiveScene(scene);
        TowerDataPanelViewer panel = FindSceneComponent<TowerDataPanelViewer>();
        if (panel == null) return 1;

        SerializedObject panelObject = new SerializedObject(panel);
        TowerPanelVisualPresenter panelPresenter = panelObject.FindProperty("towerVisualPresenter").objectReferenceValue as TowerPanelVisualPresenter;
        if (panelPresenter == null || panelPresenter.PrimaryImage == null || panelPresenter.OverlayImage == null) return 1;

        TowerBuildButton[] buttons = FindSceneComponents<TowerBuildButton>();
        for (int i = 0; i < buttons.Length; i++)
        {
            SerializedObject buttonObject = new SerializedObject(buttons[i]);
            if (buttonObject.FindProperty("towerDataIndex").intValue != 0) continue;
            TowerPanelVisualPresenter presenter = buttonObject.FindProperty("visualPresenter").objectReferenceValue as TowerPanelVisualPresenter;
            return presenter != null && presenter.PrimaryImage != null && presenter.OverlayImage != null ? 0 : 1;
        }

        return 1;
    }

    private static Transform GetOrCreateChild(Transform parent, string childName)
    {
        Transform child = parent.Find(childName);
        if (child != null) return child;

        GameObject childObject = new GameObject(childName);
        childObject.transform.SetParent(parent, false);
        return childObject.transform;
    }

    private static void SetString(UnityEngine.Object target, string propertyName, string value)
    {
        SerializedObject serializedObject = new SerializedObject(target);
        serializedObject.FindProperty(propertyName).stringValue = value;
        serializedObject.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetText(SerializedObject owner, string propertyName, string value, TMP_FontAsset font)
    {
        TextMeshProUGUI text = owner.FindProperty(propertyName).objectReferenceValue as TextMeshProUGUI;
        if (text == null)
        {
            throw new InvalidOperationException($"TowerDataPanelViewer.{propertyName} is not serialized.");
        }

        text.text = value;
        text.font = font;
        EditorUtility.SetDirty(text);
    }

    private static T RequireAsset<T>(string path) where T : UnityEngine.Object
    {
        T asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset == null)
        {
            throw new InvalidOperationException($"Missing required asset: {path}");
        }

        return asset;
    }

    private static T FindSceneComponent<T>() where T : Component
    {
        T[] components = FindSceneComponents<T>();
        return components.Length > 0 ? components[0] : null;
    }

    private static T[] FindSceneComponents<T>() where T : Component
    {
        return Array.FindAll(
            Resources.FindObjectsOfTypeAll<T>(),
            component => component != null && component.gameObject.scene.IsValid());
    }
}
