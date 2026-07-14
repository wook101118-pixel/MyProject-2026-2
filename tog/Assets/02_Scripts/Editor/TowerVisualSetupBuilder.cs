using System;
using System.Linq;
using _02_Scripts._05_Enemy;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class TowerVisualSetupBuilder
{
    private const string FirstStagePath = "Assets/01_Scenes/FirstStage.unity";
    private const string ArcherPrefabPath = "Assets/05_Prefabs/Tower/Tower1/archer_level_1.prefab";
    private const string ArrowPrefabPath = "Assets/05_Prefabs/Tower/Tower1/arrow.prefab";
    private const string BarracksPrefabPath = "Assets/05_Prefabs/Tower/Barracks/BarracksTower.prefab";
    private const string SoldierPrefabPath = "Assets/05_Prefabs/Units/Soldiers/BarracksSoldier.prefab";
    private const string WizardPrefabPath = "Assets/05_Prefabs/Tower/Wizard/WizardTower.prefab";
    private const string ArcherDataPath = "Assets/08_SO/Tower/Archer Tower Data.asset";
    private const string BarracksDataPath = "Assets/08_SO/Tower/Barracks Tower Data.asset";
    private const string WizardDataPath = "Assets/08_SO/Tower/Wizard Tower Data.asset";

    // Level visuals keep the same building shape and only change color: L1 = Blue, L2 = Purple, L3 = Black.
    private const string BuildingsFolder = "Assets/03_Assets/UI/Tiny Swords/Buildings";
    private static readonly string[] LevelColorFolders = { "Blue Buildings", "Purple Buildings", "Black Buildings" };
    private static readonly string[] LevelColorNames = { "Blue", "Purple", "Black" };
    private const string CastleFile = "Castle.png";
    private const string BarracksFile = "Barracks.png";
    private const string TowerFile = "Tower.png";
    private const float ExpectedSpritePixelsPerUnit = 72f;
    private const string ArrowPath = "Assets/03_Assets/UI/Tiny Swords/Units/Extra/Arrow/Arrow.png";

    private const string ArcherIdleSource = "Assets/03_Assets/UI/Tiny Swords/Units/Black Units/Archer/Archer Black Animations/Archer_Idle_Black.anim";
    private const string ArcherShootSource = "Assets/03_Assets/UI/Tiny Swords/Units/Black Units/Archer/Archer Black Animations/Archer_Shoot_Black.anim";
    private const string MonkIdleSource = "Assets/03_Assets/UI/Tiny Swords/Units/Black Units/Monk/Monk Black Animations/Monk_Idle_Black.anim";
    private const string MonkHealSource = "Assets/03_Assets/UI/Tiny Swords/Units/Black Units/Monk/Monk Black Animations/Monk_Heal_Black.anim";
    private const string WarriorIdleSource = "Assets/03_Assets/UI/Tiny Swords/Units/Black Units/Warrior/Warrior Black Animations/Warrior_Idle_Black.anim";
    private const string WarriorRunSource = "Assets/03_Assets/UI/Tiny Swords/Units/Black Units/Warrior/Warrior Black Animations/Warrior_Run_Black.anim";
    private const string WarriorAttack1Source = "Assets/03_Assets/UI/Tiny Swords/Units/Black Units/Warrior/Warrior Black Animations/Warrior_Attack1_Black.anim";
    private const string WarriorAttack2Source = "Assets/03_Assets/UI/Tiny Swords/Units/Black Units/Warrior/Warrior Black Animations/Warrior_Attack2_Black.anim";

    private const string AnimationFolder = "Assets/06_Animation/Towers/BlackUnits";
    private const string ArcherIdlePath = AnimationFolder + "/Archer_Idle_Black_Tower.anim";
    private const string ArcherShootPath = AnimationFolder + "/Archer_Shoot_Black_Tower.anim";
    private const string ArcherControllerPath = AnimationFolder + "/Archer_Black_Tower.controller";
    private const string MonkIdlePath = AnimationFolder + "/Monk_Idle_Black_Tower.anim";
    private const string MonkHealPath = AnimationFolder + "/Monk_Heal_Black_Tower.anim";
    private const string MonkControllerPath = AnimationFolder + "/Monk_Black_Tower.controller";
    private const string WarriorIdlePath = AnimationFolder + "/Warrior_Idle_Black_Soldier.anim";
    private const string WarriorRunPath = AnimationFolder + "/Warrior_Run_Black_Soldier.anim";
    private const string WarriorAttack1Path = AnimationFolder + "/Warrior_Attack1_Black_Soldier.anim";
    private const string WarriorAttack2Path = AnimationFolder + "/Warrior_Attack2_Black_Soldier.anim";
    private const string WarriorControllerPath = AnimationFolder + "/Warrior_Black_Soldier.controller";

    [MenuItem("Tools/Tower of Guardians/Apply Black Tower Visuals")]
    public static void ApplyAll()
    {
        PrepareAnimationAssets(out TowerAnimationAssets assets);
        ApplyArcherVisualsInternal(assets);
        ApplyWizardVisualsInternal(assets);
        ApplyBarracksVisualsInternal(assets);
        UpdateFirstStageUi();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("BLACK_TOWER_VISUAL_SETUP_COMPLETED");
    }

    public static void ApplyArcherVisuals()
    {
        PrepareAnimationAssets(out TowerAnimationAssets assets);
        ApplyArcherVisualsInternal(assets);
        UpdateFirstStageUi();
        AssetDatabase.SaveAssets();
    }

    public static void ApplyWizardVisuals()
    {
        PrepareAnimationAssets(out TowerAnimationAssets assets);
        ApplyWizardVisualsInternal(assets);
        UpdateFirstStageUi();
        AssetDatabase.SaveAssets();
    }

    public static void ApplyBarracksVisuals()
    {
        PrepareAnimationAssets(out TowerAnimationAssets assets);
        ApplyBarracksVisualsInternal(assets);
        UpdateFirstStageUi();
        AssetDatabase.SaveAssets();
    }

    public static void ApplyAllBatch()
    {
        try
        {
            ApplyAll();
            EditorApplication.Exit(0);
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            EditorApplication.Exit(1);
        }
    }

    public static void ValidateBatch()
    {
        int errors = ValidateAll();
        EditorApplication.Exit(errors == 0 ? 0 : 1);
    }

    public static int ValidateAll()
    {
        int errors = 0;
        try
        {
            Sprite[] castleLevels = LoadLevelSprites(CastleFile);
            Sprite[] barracksLevels = LoadLevelSprites(BarracksFile);
            Sprite[] towerLevels = LoadLevelSprites(TowerFile);
            Sprite arrow = LoadSprite(ArrowPath);
            errors += ValidateSpriteImportSettings(CastleFile);
            errors += ValidateSpriteImportSettings(BarracksFile);
            errors += ValidateSpriteImportSettings(TowerFile);
            BarracksTowerData barracksData = RequireAsset<BarracksTowerData>(BarracksDataPath);
            errors += ValidateTowerData(RequireAsset<TowerData>(ArcherDataPath), castleLevels, "Archer");
            errors += ValidateTowerData(RequireAsset<TowerData>(WizardDataPath), towerLevels, "Wizard");
            errors += ValidateTowerData(barracksData, barracksLevels, "Barracks base");
            errors += ValidateBarracksLevels(barracksData, barracksLevels);
            errors += ValidateArcherPrefab(castleLevels[0], arrow);
            errors += ValidateWizardPrefab(towerLevels[0]);
            errors += ValidateBarracksPrefab(barracksLevels[0]);
            errors += ValidateFirstStageUi(castleLevels[0], barracksLevels[0], towerLevels[0]);
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            errors++;
        }

        if (errors == 0)
        {
            Debug.Log("BLACK_TOWER_VISUAL_STATIC_VALIDATION_PASSED");
        }

        return errors;
    }

    private static void PrepareAnimationAssets(out TowerAnimationAssets assets)
    {
        EnsureFolder(AnimationFolder);
        AnimationClip archerIdle = CopyClip(ArcherIdleSource, ArcherIdlePath, true);
        AnimationClip archerShoot = CopyClip(ArcherShootSource, ArcherShootPath, false);
        AnimationClip monkIdle = CopyClip(MonkIdleSource, MonkIdlePath, true);
        AnimationClip monkHeal = CopyClip(MonkHealSource, MonkHealPath, false);
        AnimationClip warriorIdle = CopyClip(WarriorIdleSource, WarriorIdlePath, true);
        AnimationClip warriorRun = CopyClip(WarriorRunSource, WarriorRunPath, true);
        AnimationClip warriorAttack1 = CopyClip(WarriorAttack1Source, WarriorAttack1Path, false);
        AnimationClip warriorAttack2 = CopyClip(WarriorAttack2Source, WarriorAttack2Path, false);

        assets = new TowerAnimationAssets
        {
            ArcherIdle = archerIdle,
            ArcherAttack = archerShoot,
            ArcherController = CreateTowerController(ArcherControllerPath, archerIdle, archerShoot),
            MonkIdle = monkIdle,
            MonkAttack = monkHeal,
            MonkController = CreateTowerController(MonkControllerPath, monkIdle, monkHeal),
            WarriorIdle = warriorIdle,
            WarriorRun = warriorRun,
            WarriorAttack1 = warriorAttack1,
            WarriorAttack2 = warriorAttack2,
            WarriorController = CreateWarriorController(
                WarriorControllerPath,
                warriorIdle,
                warriorRun,
                warriorAttack1,
                warriorAttack2)
        };
    }

    private static void ApplyArcherVisualsInternal(TowerAnimationAssets assets)
    {
        Sprite[] castleLevels = LoadLevelSprites(CastleFile);
        TowerData data = RequireAsset<TowerData>(ArcherDataPath);
        ConfigureTowerDataSprites(data, castleLevels, assets.ArcherController);

        GameObject root = PrefabUtility.LoadPrefabContents(ArcherPrefabPath);
        try
        {
            DestroyChild(root.transform, "TowerBaseRenderer");
            DestroyChild(root.transform, "ArcherVisualRoot");
            DestroyChild(root.transform, "ArcherCharacterAnchor");
            DestroyChild(root.transform, "BowOrbitCenter");
            RemoveComponent<SpriteRenderer>(root);
            RemoveComponent<BowOrbitAim>(root);

            SpriteRenderer building = CreateBuildingRenderer(root.transform, castleLevels[0], new Vector3(0f, 0.68f, 0f), 0.48f);
            CharacterParts left = CreateTowerCharacter(
                root.transform,
                "LeftArcherAnchor",
                new Vector3(-0.68f, 1.25f, 0f),
                0.62f,
                assets.ArcherController,
                assets.ArcherIdle,
                assets.ArcherAttack,
                new Vector3(-0.18f, 0.02f, 0f));
            CharacterParts right = CreateTowerCharacter(
                root.transform,
                "RightArcherAnchor",
                new Vector3(0.68f, 1.25f, 0f),
                0.62f,
                assets.ArcherController,
                assets.ArcherIdle,
                assets.ArcherAttack,
                new Vector3(0.18f, 0.02f, 0f));

            ConfigureTowerRuntime(root, building, new[] { left, right });
            PrefabUtility.SaveAsPrefabAsset(root, ArcherPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        ConfigureArrowPrefab();
    }

    private static void ApplyWizardVisualsInternal(TowerAnimationAssets assets)
    {
        Sprite[] towerLevels = LoadLevelSprites(TowerFile);
        TowerData data = RequireAsset<TowerData>(WizardDataPath);
        ConfigureTowerDataSprites(data, towerLevels, assets.MonkController);

        GameObject root = PrefabUtility.LoadPrefabContents(WizardPrefabPath);
        try
        {
            DestroyChild(root.transform, "ProjectileSpawnPoint");
            DestroyChild(root.transform, "BuildingRenderer");
            DestroyChild(root.transform, "MonkAnchor");
            RemoveComponent<SpriteRenderer>(root);
            RemoveComponent<BowOrbitAim>(root);

            SpriteRenderer building = CreateBuildingRenderer(root.transform, towerLevels[0], new Vector3(0f, 0.82f, 0f), 0.62f);
            CharacterParts monk = CreateTowerCharacter(
                root.transform,
                "MonkAnchor",
                new Vector3(0f, 1.67f, 0f),
                0.64f,
                assets.MonkController,
                assets.MonkIdle,
                assets.MonkAttack,
                new Vector3(0.18f, 0.05f, 0f));

            ConfigureTowerRuntime(root, building, new[] { monk });
            PrefabUtility.SaveAsPrefabAsset(root, WizardPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void ApplyBarracksVisualsInternal(TowerAnimationAssets assets)
    {
        Sprite[] barracksLevels = LoadLevelSprites(BarracksFile);
        BarracksTowerData data = RequireAsset<BarracksTowerData>(BarracksDataPath);
        ConfigureTowerDataSprites(data, barracksLevels, null);
        ConfigureBarracksLevelVisuals(data, barracksLevels, assets.WarriorController, GetFirstSprite(assets.WarriorIdle));

        GameObject root = PrefabUtility.LoadPrefabContents(BarracksPrefabPath);
        try
        {
            Transform visual = GetOrCreateChild(root.transform, "Visual");
            visual.localPosition = new Vector3(0f, 0.62f, 0f);
            visual.localRotation = Quaternion.identity;
            visual.localScale = new Vector3(0.55f, 0.55f, 1f);
            SpriteRenderer renderer = GetOrAdd<SpriteRenderer>(visual.gameObject);
            renderer.sprite = barracksLevels[0];
            renderer.sortingOrder = 3;
            TowerLevelVisual levelVisual = GetOrAdd<TowerLevelVisual>(root);
            SetObject(levelVisual, "targetRenderer", renderer);
            PrefabUtility.SaveAsPrefabAsset(root, BarracksPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        GameObject soldierRoot = PrefabUtility.LoadPrefabContents(SoldierPrefabPath);
        try
        {
            Transform visual = GetOrCreateChild(soldierRoot.transform, "Visual");
            visual.localPosition = Vector3.zero;
            visual.localRotation = Quaternion.identity;
            visual.localScale = new Vector3(0.68f, 0.68f, 1f);
            SpriteRenderer renderer = GetOrAdd<SpriteRenderer>(visual.gameObject);
            renderer.sprite = GetFirstSprite(assets.WarriorIdle);
            renderer.sortingOrder = 3;
            Animator animator = GetOrAdd<Animator>(visual.gameObject);
            animator.runtimeAnimatorController = assets.WarriorController;
            SoldierAnimationController controller = GetOrAdd<SoldierAnimationController>(soldierRoot);
            SetObject(controller, "spriteRenderer", renderer);
            SetObject(controller, "animator", animator);
            SetObjectArray(controller, "attackAnimations", assets.WarriorAttack1, assets.WarriorAttack2);
            PrefabUtility.SaveAsPrefabAsset(soldierRoot, SoldierPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(soldierRoot);
        }
    }

    private static void ConfigureTowerRuntime(GameObject root, SpriteRenderer building, CharacterParts[] characters)
    {
        TowerLevelVisual levelVisual = GetOrAdd<TowerLevelVisual>(root);
        TowerWeapon weapon = GetOrAdd<TowerWeapon>(root);
        TowerAttackPoint attackPoint = GetOrAdd<TowerAttackPoint>(root);
        TowerCharacterAim characterAim = GetOrAdd<TowerCharacterAim>(root);

        SetObject(levelVisual, "targetRenderer", building);
        SetObject(attackPoint, "projectileSpawnPoint", characters[0].SpawnPoint);
        SetObject(attackPoint, "attackAnimation", characters[0].AttackAnimation);

        SerializedObject pointObject = new SerializedObject(attackPoint);
        SerializedProperty slots = pointObject.FindProperty("attackSlots");
        slots.arraySize = characters.Length;
        for (int i = 0; i < characters.Length; i++)
        {
            SerializedProperty slot = slots.GetArrayElementAtIndex(i);
            slot.FindPropertyRelative("projectileSpawnPoint").objectReferenceValue = characters[i].SpawnPoint;
            slot.FindPropertyRelative("attackAnimation").objectReferenceValue = characters[i].AttackAnimation;
        }
        pointObject.ApplyModifiedPropertiesWithoutUndo();

        SerializedObject aimObject = new SerializedObject(characterAim);
        SerializedProperty aimSlots = aimObject.FindProperty("slots");
        aimSlots.arraySize = characters.Length;
        for (int i = 0; i < characters.Length; i++)
        {
            SerializedProperty slot = aimSlots.GetArrayElementAtIndex(i);
            slot.FindPropertyRelative("anchor").objectReferenceValue = characters[i].Anchor;
            slot.FindPropertyRelative("characterRenderer").objectReferenceValue = characters[i].Renderer;
            slot.FindPropertyRelative("projectileSpawnPoint").objectReferenceValue = characters[i].SpawnPoint;
        }
        aimObject.FindProperty("flipXWhenFacingLeft").boolValue = true;
        aimObject.FindProperty("horizontalFacingDeadZone").floatValue = 0.05f;
        aimObject.FindProperty("projectileDirectionOffset").floatValue = 0f;
        aimObject.ApplyModifiedPropertiesWithoutUndo();

        SetObject(weapon, "spawnPoints", characters[0].SpawnPoint);
        SetObject(weapon, "levelVisual", levelVisual);
        SetObject(weapon, "bowOrbitAim", null);
        SetObject(weapon, "characterAim", characterAim);
        SetObject(weapon, "attackPoint", attackPoint);
    }

    private static CharacterParts CreateTowerCharacter(
        Transform parent,
        string anchorName,
        Vector3 anchorPosition,
        float scale,
        RuntimeAnimatorController controller,
        AnimationClip idleClip,
        AnimationClip attackClip,
        Vector3 spawnPosition)
    {
        DestroyChild(parent, anchorName);
        Transform anchor = GetOrCreateChild(parent, anchorName);
        anchor.localPosition = anchorPosition;
        anchor.localRotation = Quaternion.identity;
        anchor.localScale = Vector3.one;

        Transform visual = GetOrCreateChild(anchor, "CharacterVisual");
        visual.localPosition = Vector3.zero;
        visual.localRotation = Quaternion.identity;
        visual.localScale = new Vector3(scale, scale, 1f);
        SpriteRenderer renderer = GetOrAdd<SpriteRenderer>(visual.gameObject);
        renderer.sprite = GetFirstSprite(idleClip);
        renderer.sortingOrder = 5;
        Animator animator = GetOrAdd<Animator>(visual.gameObject);
        animator.runtimeAnimatorController = controller;
        animator.updateMode = AnimatorUpdateMode.Normal;
        TowerAttackAnimation attackAnimation = GetOrAdd<TowerAttackAnimation>(visual.gameObject);
        SetObject(attackAnimation, "animator", animator);
        SetString(attackAnimation, "attackTriggerName", TowerAttackAnimation.AttackTriggerName);
        SetString(attackAnimation, "attackSpeedMultiplierName", TowerAttackAnimation.AttackSpeedMultiplierName);
        SetString(attackAnimation, "attackStateName", "Attack");
        SetString(attackAnimation, "idleStateName", "Idle");
        SetObject(attackAnimation, "attackClip", attackClip);
        SetFloat(attackAnimation, "fallbackFireNormalizedTime", 0.62f);
        SetFloat(attackAnimation, "defaultClipLength", Mathf.Max(0.01f, attackClip.length));

        Transform spawn = GetOrCreateChild(anchor, "ProjectileSpawnPoint");
        spawn.localPosition = spawnPosition;
        spawn.localRotation = Quaternion.identity;
        spawn.localScale = Vector3.one;

        return new CharacterParts(anchor, renderer, spawn, attackAnimation);
    }

    private static SpriteRenderer CreateBuildingRenderer(Transform root, Sprite sprite, Vector3 position, float scale)
    {
        DestroyChild(root, "BuildingRenderer");
        Transform building = GetOrCreateChild(root, "BuildingRenderer");
        building.SetAsFirstSibling();
        building.localPosition = position;
        building.localRotation = Quaternion.identity;
        building.localScale = new Vector3(scale, scale, 1f);
        SpriteRenderer renderer = GetOrAdd<SpriteRenderer>(building.gameObject);
        renderer.sprite = sprite;
        renderer.sortingOrder = 3;
        renderer.flipX = false;
        renderer.flipY = false;
        return renderer;
    }

    private static void ConfigureArrowPrefab()
    {
        Sprite arrow = LoadSprite(ArrowPath);
        GameObject root = PrefabUtility.LoadPrefabContents(ArrowPrefabPath);
        try
        {
            root.transform.localRotation = Quaternion.identity;
            root.transform.localScale = new Vector3(0.72f, 0.72f, 1f);
            SpriteRenderer renderer = GetOrAdd<SpriteRenderer>(root);
            renderer.sprite = arrow;
            renderer.sortingOrder = 4;
            Projectile projectile = GetOrAdd<Projectile>(root);
            SetFloat(projectile, "rotationOffset", 0f);
            BoxCollider2D collider = GetOrAdd<BoxCollider2D>(root);
            collider.isTrigger = true;
            collider.offset = Vector2.zero;
            collider.size = new Vector2(0.7f, 0.22f);
            PrefabUtility.SaveAsPrefabAsset(root, ArrowPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void ConfigureTowerDataSprites(TowerData data, Sprite[] levelSprites, RuntimeAnimatorController attackController)
    {
        SerializedObject serialized = new SerializedObject(data);
        SerializedProperty levels = serialized.FindProperty("levels");
        for (int i = 0; i < levels.arraySize; i++)
        {
            Sprite sprite = LevelSprite(levelSprites, i);
            SerializedProperty level = levels.GetArrayElementAtIndex(i);
            level.FindPropertyRelative("worldSprite").objectReferenceValue = sprite;
            level.FindPropertyRelative("panelSprite").objectReferenceValue = sprite;
            level.FindPropertyRelative("panelOverlaySprite").objectReferenceValue = null;
        }
        serialized.FindProperty("attackAnimatorController").objectReferenceValue = attackController;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(data);
    }

    private static void ConfigureBarracksLevelVisuals(
        BarracksTowerData data,
        Sprite[] levelSprites,
        RuntimeAnimatorController soldierController,
        Sprite idleSprite)
    {
        SerializedObject serialized = new SerializedObject(data);
        SerializedProperty levels = serialized.FindProperty("barracksLevels");
        for (int i = 0; i < levels.arraySize; i++)
        {
            Sprite sprite = LevelSprite(levelSprites, i);
            SerializedProperty level = levels.GetArrayElementAtIndex(i);
            level.FindPropertyRelative("worldSprite").objectReferenceValue = sprite;
            level.FindPropertyRelative("panelSprite").objectReferenceValue = sprite;
            level.FindPropertyRelative("soldierAnimatorController").objectReferenceValue = soldierController;
            level.FindPropertyRelative("soldierIdleSprite").objectReferenceValue = idleSprite;
        }
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(data);
    }

    private static void UpdateFirstStageUi()
    {
        Scene scene = EditorSceneManager.OpenScene(FirstStagePath, OpenSceneMode.Single);
        TowerData archer = RequireAsset<TowerData>(ArcherDataPath);
        TowerData barracks = RequireAsset<TowerData>(BarracksDataPath);
        TowerData wizard = RequireAsset<TowerData>(WizardDataPath);
        PresentBuildButton("ArchorTowerImage", archer);
        PresentBuildButton("BarracksTowerImage", barracks);
        PresentBuildButton("WizardTowerImage", wizard);

        TowerDataPanelViewer viewer = FindSceneComponent<TowerDataPanelViewer>();
        if (viewer != null)
        {
            SerializedObject serialized = new SerializedObject(viewer);
            Image image = serialized.FindProperty("towerImage").objectReferenceValue as Image;
            TowerPanelVisualPresenter presenter = serialized.FindProperty("towerVisualPresenter").objectReferenceValue as TowerPanelVisualPresenter;
            if (presenter != null)
            {
                presenter.Present(archer.GetLevelData(1).PanelVisual);
            }
            else if (image != null)
            {
                image.sprite = archer.GetLevelData(1).PanelSprite;
                image.enabled = true;
                image.preserveAspect = true;
            }
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static void PresentBuildButton(string objectName, TowerData data)
    {
        GameObject buttonObject = FindSceneObject(objectName);
        if (buttonObject == null)
        {
            throw new InvalidOperationException($"FirstStage is missing {objectName}.");
        }

        TowerBuildButton button = buttonObject.GetComponent<TowerBuildButton>();
        if (button == null)
        {
            throw new InvalidOperationException($"{objectName} is missing TowerBuildButton.");
        }

        SerializedObject serialized = new SerializedObject(button);
        TowerPanelVisualPresenter presenter = serialized.FindProperty("visualPresenter").objectReferenceValue as TowerPanelVisualPresenter;
        Image icon = serialized.FindProperty("iconImage").objectReferenceValue as Image;
        if (presenter != null)
        {
            presenter.Present(data.GetLevelData(1).PanelVisual);
        }
        else if (icon != null)
        {
            icon.sprite = data.GetLevelData(1).PanelSprite;
            icon.enabled = true;
            icon.preserveAspect = true;
        }
    }

    private static int ValidateTowerData(TowerData data, Sprite[] expectedLevels, string label)
    {
        int errors = 0;
        if (data.MaxLevel != TowerData.SharedMaxLevel)
        {
            Debug.LogError($"{label} MaxLevel is {data.MaxLevel} but the shared rule requires {TowerData.SharedMaxLevel}.");
            errors++;
        }
        for (int level = 1; level <= data.MaxLevel; level++)
        {
            Sprite expected = LevelSprite(expectedLevels, level - 1);
            TowerLevelData levelData = data.GetLevelData(level);
            if (levelData.WorldSprite != expected || levelData.PanelSprite != expected || levelData.PanelVisual.HasOverlay)
            {
                Debug.LogError($"{label} level {level} world/panel sprite is not the expected {ColorName(level)} building sprite.");
                errors++;
            }
        }
        return errors;
    }

    private static int ValidateBarracksLevels(BarracksTowerData data, Sprite[] expectedLevels)
    {
        int errors = 0;
        if (data.BarracksLevelCount != TowerData.SharedMaxLevel)
        {
            Debug.LogError(
                $"Barracks has {data.BarracksLevelCount} barracksLevels but the shared rule requires {TowerData.SharedMaxLevel}.");
            errors++;
        }
        for (int level = 1; level <= data.BarracksLevelCount; level++)
        {
            Sprite expected = LevelSprite(expectedLevels, level - 1);
            BarracksLevelData levelData = data.GetBarracksLevelData(level);
            if (levelData == null || levelData.WorldSprite != expected || levelData.PanelSprite != expected)
            {
                Debug.LogError($"Barracks barracksLevels {level} world/panel sprite is not the expected {ColorName(level)} building sprite.");
                errors++;
            }
        }
        return errors;
    }

    private static int ValidateSpriteImportSettings(string fileName)
    {
        int errors = 0;
        string[] paths = LevelSpritePaths(fileName);
        for (int i = 0; i < paths.Length; i++)
        {
            errors += ValidateSpriteImporter(paths[i], $"{LevelColorNames[i]} {fileName}");
        }

        return errors;
    }

    private static int ValidateSpriteImporter(string path, string label)
    {
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null)
        {
            Debug.LogError($"{label} has no TextureImporter at {path}.");
            return 1;
        }

        int errors = 0;
        if (Mathf.Approximately(importer.spritePixelsPerUnit, ExpectedSpritePixelsPerUnit) == false)
        {
            Debug.LogError(
                $"{label} PPU is {importer.spritePixelsPerUnit} but must be {ExpectedSpritePixelsPerUnit} so every level keeps the same size.");
            errors++;
        }

        if (importer.spriteImportMode != SpriteImportMode.Single)
        {
            Debug.LogError($"{label} sprite mode is {importer.spriteImportMode} but must be Single.");
            errors++;
        }

        if (importer.filterMode != FilterMode.Point)
        {
            Debug.LogError($"{label} filter mode is {importer.filterMode} but must be Point.");
            errors++;
        }

        TextureImporterSettings settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        if (settings.spriteAlignment != (int)SpriteAlignment.Center)
        {
            Debug.LogError($"{label} pivot is not Center (0.5, 0.5).");
            errors++;
        }

        return errors;
    }

    private static int ValidateArcherPrefab(Sprite castle, Sprite arrow)
    {
        int errors = ValidatePrefabNoMissingScripts(ArcherPrefabPath);
        GameObject root = PrefabUtility.LoadPrefabContents(ArcherPrefabPath);
        try
        {
            TowerAttackPoint point = root.GetComponent<TowerAttackPoint>();
            TowerCharacterAim aim = root.GetComponent<TowerCharacterAim>();
            TowerLevelVisual visual = root.GetComponent<TowerLevelVisual>();
            errors += Require(root.transform.Find("LeftArcherAnchor") != null, "Archer prefab is missing LeftArcherAnchor.");
            errors += Require(root.transform.Find("RightArcherAnchor") != null, "Archer prefab is missing RightArcherAnchor.");
            errors += Require(point != null && point.AttackSlotCount == 2, "Archer attack point must contain exactly two serialized slots.");
            errors += Require(aim != null && aim.SlotCount == 2, "Archer character aim must contain exactly two serialized slots.");
            errors += Require(visual != null && visual.TargetRenderer != null && visual.TargetRenderer.sprite == castle,
                "Archer building renderer does not use Castle.png.");
            errors += Require(root.GetComponent<SpriteRenderer>() == null && root.GetComponent<BowOrbitAim>() == null,
                "Archer still has a legacy root/combined renderer or BowOrbitAim.");
            for (int i = 0; i < 2 && point != null; i++)
            {
                TowerAttackAnimation animation = point.GetSlotAnimation(i);
                errors += Require(animation != null && animation.AttackClip != null && animation.AttackClip.name.Contains("Archer_Shoot_Black"),
                    $"Archer slot {i} is not wired to Archer_Shoot_Black.");
            }
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        GameObject arrowRoot = PrefabUtility.LoadPrefabContents(ArrowPrefabPath);
        try
        {
            errors += Require(arrowRoot.GetComponent<SpriteRenderer>()?.sprite == arrow, "Arrow prefab does not use Extra/Arrow/Arrow.png.");
            errors += Require(arrowRoot.GetComponent<BoxCollider2D>() != null, "Arrow prefab is missing its aligned BoxCollider2D.");
            SerializedObject projectile = new SerializedObject(arrowRoot.GetComponent<Projectile>());
            errors += Require(Mathf.Approximately(projectile.FindProperty("rotationOffset").floatValue, 0f),
                "Arrow rotation offset is not aligned to the horizontal source sprite.");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(arrowRoot);
        }
        return errors;
    }

    private static int ValidateWizardPrefab(Sprite tower)
    {
        int errors = ValidatePrefabNoMissingScripts(WizardPrefabPath);
        GameObject root = PrefabUtility.LoadPrefabContents(WizardPrefabPath);
        try
        {
            TowerAttackPoint point = root.GetComponent<TowerAttackPoint>();
            TowerLevelVisual visual = root.GetComponent<TowerLevelVisual>();
            errors += Require(root.transform.Find("MonkAnchor") != null, "Wizard prefab is missing MonkAnchor.");
            errors += Require(point != null && point.AttackSlotCount == 1, "Wizard attack point must contain one Monk slot.");
            errors += Require(visual != null && visual.TargetRenderer != null && visual.TargetRenderer.sprite == tower,
                "Wizard building renderer does not use Tower.png.");
            TowerAttackAnimation animation = point != null ? point.GetSlotAnimation(0) : null;
            errors += Require(animation != null && animation.AttackClip != null && animation.AttackClip.name.Contains("Monk_Heal_Black"),
                "Wizard attack animation is not Monk_Heal_Black.");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
        return errors;
    }

    private static int ValidateBarracksPrefab(Sprite barracks)
    {
        int errors = ValidatePrefabNoMissingScripts(BarracksPrefabPath) + ValidatePrefabNoMissingScripts(SoldierPrefabPath);
        GameObject root = PrefabUtility.LoadPrefabContents(BarracksPrefabPath);
        try
        {
            TowerLevelVisual visual = root.GetComponent<TowerLevelVisual>();
            errors += Require(visual != null && visual.TargetRenderer != null && visual.TargetRenderer.sprite == barracks,
                "Barracks building renderer does not use Barracks.png.");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        GameObject soldier = PrefabUtility.LoadPrefabContents(SoldierPrefabPath);
        try
        {
            SoldierAnimationController animation = soldier.GetComponent<SoldierAnimationController>();
            Animator animator = soldier.GetComponentInChildren<Animator>(true);
            errors += Require(animation != null && animation.AttackAnimationCount == 2,
                "Barracks soldier must expose two randomized attack clips.");
            errors += Require(animator != null && animator.runtimeAnimatorController != null,
                "Barracks soldier is missing the Warrior animator controller.");
            if (animator != null && animator.runtimeAnimatorController != null)
            {
                string[] names = animator.runtimeAnimatorController.animationClips.Select(clip => clip.name).ToArray();
                errors += Require(names.Any(name => name.Contains("Warrior_Idle_Black")) &&
                                  names.Any(name => name.Contains("Warrior_Run_Black")) &&
                                  names.Any(name => name.Contains("Warrior_Attack1_Black")) &&
                                  names.Any(name => name.Contains("Warrior_Attack2_Black")) &&
                                  names.All(name => name.Contains("Guard") == false),
                    "Barracks soldier controller does not contain exactly the requested Warrior role clips.");
            }
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(soldier);
        }
        return errors;
    }

    private static int ValidateFirstStageUi(Sprite castle, Sprite barracks, Sprite tower)
    {
        Scene scene = EditorSceneManager.OpenScene(FirstStagePath, OpenSceneMode.Single);
        int errors = 0;
        errors += ValidateBuildButtonSprite("ArchorTowerImage", castle);
        errors += ValidateBuildButtonSprite("BarracksTowerImage", barracks);
        errors += ValidateBuildButtonSprite("WizardTowerImage", tower);
        errors += Require(scene.IsValid(), "FirstStage could not be opened for UI validation.");
        return errors;
    }

    private static int ValidateBuildButtonSprite(string objectName, Sprite expected)
    {
        GameObject sceneObject = FindSceneObject(objectName);
        TowerBuildButton button = sceneObject != null ? sceneObject.GetComponent<TowerBuildButton>() : null;
        if (button == null)
        {
            Debug.LogError($"FirstStage is missing {objectName}/TowerBuildButton.");
            return 1;
        }

        SerializedObject serialized = new SerializedObject(button);
        TowerPanelVisualPresenter presenter = serialized.FindProperty("visualPresenter").objectReferenceValue as TowerPanelVisualPresenter;
        Image icon = presenter != null ? presenter.PrimaryImage : serialized.FindProperty("iconImage").objectReferenceValue as Image;
        return Require(icon != null && icon.sprite == expected, $"{objectName} does not display the requested building sprite.");
    }

    private static int ValidatePrefabNoMissingScripts(string path)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            int missing = root.GetComponentsInChildren<Transform>(true)
                .Sum(item => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(item.gameObject));
            if (missing > 0)
            {
                Debug.LogError($"{path} contains {missing} missing script reference(s).");
            }
            return missing;
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static AnimationClip CopyClip(string sourcePath, string destinationPath, bool loop)
    {
        AnimationClip source = RequireAsset<AnimationClip>(sourcePath);
        AnimationClip destination = AssetDatabase.LoadAssetAtPath<AnimationClip>(destinationPath);
        if (destination == null)
        {
            destination = UnityEngine.Object.Instantiate(source);
            AssetDatabase.CreateAsset(destination, destinationPath);
        }
        else
        {
            EditorUtility.CopySerialized(source, destination);
        }

        destination.name = System.IO.Path.GetFileNameWithoutExtension(destinationPath);
        destination.wrapMode = loop ? WrapMode.Loop : WrapMode.Once;
        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(destination);
        settings.loopTime = loop;
        settings.loopBlend = false;
        AnimationUtility.SetAnimationClipSettings(destination, settings);
        AnimationUtility.SetAnimationEvents(destination, Array.Empty<AnimationEvent>());
        EditorUtility.SetDirty(destination);
        return destination;
    }

    private static AnimatorController CreateTowerController(string path, AnimationClip idleClip, AnimationClip attackClip)
    {
        AnimatorController controller = LoadOrCreateController(path);
        ResetController(controller);
        controller.AddParameter(TowerAttackAnimation.AttackTriggerName, AnimatorControllerParameterType.Trigger);
        controller.AddParameter(TowerAttackAnimation.AttackSpeedMultiplierName, AnimatorControllerParameterType.Float);
        AnimatorStateMachine machine = controller.layers[0].stateMachine;
        AnimatorState idle = machine.AddState("Idle", new Vector3(220f, 100f, 0f));
        AnimatorState attack = machine.AddState("Attack", new Vector3(480f, 100f, 0f));
        idle.motion = idleClip;
        attack.motion = attackClip;
        attack.speedParameterActive = true;
        attack.speedParameter = TowerAttackAnimation.AttackSpeedMultiplierName;
        machine.defaultState = idle;

        AnimatorStateTransition anyToAttack = machine.AddAnyStateTransition(attack);
        ConfigureImmediate(anyToAttack);
        anyToAttack.AddCondition(AnimatorConditionMode.If, 0f, TowerAttackAnimation.AttackTriggerName);
        AnimatorStateTransition attackToIdle = attack.AddTransition(idle);
        attackToIdle.hasExitTime = true;
        attackToIdle.exitTime = 1f;
        attackToIdle.duration = 0f;
        EditorUtility.SetDirty(controller);
        return controller;
    }

    private static AnimatorController CreateWarriorController(
        string path,
        AnimationClip idleClip,
        AnimationClip runClip,
        AnimationClip attack1Clip,
        AnimationClip attack2Clip)
    {
        AnimatorController controller = LoadOrCreateController(path);
        ResetController(controller);
        controller.AddParameter("IsMoving", AnimatorControllerParameterType.Bool);
        controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
        AnimatorStateMachine machine = controller.layers[0].stateMachine;
        AnimatorState idle = machine.AddState("Idle", new Vector3(180f, 100f, 0f));
        AnimatorState run = machine.AddState("Run", new Vector3(430f, 100f, 0f));
        AnimatorState attack1 = machine.AddState(attack1Clip.name, new Vector3(300f, 260f, 0f));
        AnimatorState attack2 = machine.AddState(attack2Clip.name, new Vector3(560f, 260f, 0f));
        idle.motion = idleClip;
        run.motion = runClip;
        attack1.motion = attack1Clip;
        attack2.motion = attack2Clip;
        machine.defaultState = idle;

        AnimatorStateTransition idleToRun = idle.AddTransition(run);
        ConfigureImmediate(idleToRun);
        idleToRun.AddCondition(AnimatorConditionMode.If, 0f, "IsMoving");
        AnimatorStateTransition runToIdle = run.AddTransition(idle);
        ConfigureImmediate(runToIdle);
        runToIdle.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsMoving");
        AnimatorStateTransition anyToAttack = machine.AddAnyStateTransition(attack1);
        ConfigureImmediate(anyToAttack);
        anyToAttack.AddCondition(AnimatorConditionMode.If, 0f, "Attack");
        ConfigureAttackExit(attack1.AddTransition(idle));
        ConfigureAttackExit(attack2.AddTransition(idle));
        EditorUtility.SetDirty(controller);
        return controller;
    }

    private static AnimatorController LoadOrCreateController(string path)
    {
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        return controller != null ? controller : AnimatorController.CreateAnimatorControllerAtPath(path);
    }

    private static void ResetController(AnimatorController controller)
    {
        while (controller.parameters.Length > 0)
        {
            controller.RemoveParameter(0);
        }
        while (controller.layers.Length > 0)
        {
            controller.RemoveLayer(0);
        }
        controller.AddLayer("Base Layer");
    }

    private static void ConfigureImmediate(AnimatorStateTransition transition)
    {
        transition.hasExitTime = false;
        transition.duration = 0f;
        transition.canTransitionToSelf = false;
    }

    private static void ConfigureAttackExit(AnimatorStateTransition transition)
    {
        transition.hasExitTime = true;
        transition.exitTime = 1f;
        transition.duration = 0f;
    }

    private static Sprite GetFirstSprite(AnimationClip clip)
    {
        EditorCurveBinding[] bindings = AnimationUtility.GetObjectReferenceCurveBindings(clip);
        for (int i = 0; i < bindings.Length; i++)
        {
            ObjectReferenceKeyframe[] frames = AnimationUtility.GetObjectReferenceCurve(clip, bindings[i]);
            if (frames.Length > 0 && frames[0].value is Sprite sprite)
            {
                return sprite;
            }
        }
        throw new InvalidOperationException($"{clip.name} has no Sprite keyframes.");
    }

    private static Sprite LoadSprite(string path)
    {
        Sprite sprite = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault();
        if (sprite == null)
        {
            throw new InvalidOperationException($"Sprite could not be loaded: {path}");
        }
        return sprite;
    }

    private static string[] LevelSpritePaths(string fileName)
    {
        string[] paths = new string[LevelColorFolders.Length];
        for (int i = 0; i < paths.Length; i++)
        {
            paths[i] = $"{BuildingsFolder}/{LevelColorFolders[i]}/{fileName}";
        }

        return paths;
    }

    private static Sprite[] LoadLevelSprites(string fileName)
    {
        string[] paths = LevelSpritePaths(fileName);
        Sprite[] sprites = new Sprite[paths.Length];
        for (int i = 0; i < paths.Length; i++)
        {
            sprites[i] = LoadSprite(paths[i]);
        }

        return sprites;
    }

    // Levels beyond the supplied colors clamp to the last (Black) so the shared 3-level rule degrades safely.
    private static Sprite LevelSprite(Sprite[] levelSprites, int index)
    {
        if (levelSprites == null || levelSprites.Length == 0)
        {
            return null;
        }

        return levelSprites[Mathf.Clamp(index, 0, levelSprites.Length - 1)];
    }

    private static string ColorName(int level)
    {
        return LevelColorNames[Mathf.Clamp(level - 1, 0, LevelColorNames.Length - 1)];
    }

    private static T RequireAsset<T>(string path) where T : UnityEngine.Object
    {
        T asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset == null)
        {
            throw new InvalidOperationException($"Required asset is missing: {path}");
        }
        return asset;
    }

    private static void EnsureFolder(string path)
    {
        string[] parts = path.Split('/');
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

    private static Transform GetOrCreateChild(Transform parent, string childName)
    {
        Transform child = parent.Find(childName);
        if (child != null)
        {
            return child;
        }
        GameObject childObject = new GameObject(childName);
        childObject.transform.SetParent(parent, false);
        return childObject.transform;
    }

    private static void DestroyChild(Transform parent, string childName)
    {
        Transform child = parent.Find(childName);
        if (child != null)
        {
            UnityEngine.Object.DestroyImmediate(child.gameObject);
        }
    }

    private static void RemoveComponent<T>(GameObject owner) where T : Component
    {
        T component = owner.GetComponent<T>();
        if (component != null)
        {
            UnityEngine.Object.DestroyImmediate(component);
        }
    }

    private static T GetOrAdd<T>(GameObject owner) where T : Component
    {
        T component = owner.GetComponent<T>();
        return component != null ? component : owner.AddComponent<T>();
    }

    private static void SetObject(UnityEngine.Object target, string propertyName, UnityEngine.Object value)
    {
        SerializedObject serialized = new SerializedObject(target);
        SerializedProperty property = serialized.FindProperty(propertyName);
        if (property == null)
        {
            throw new InvalidOperationException($"{target.GetType().Name}.{propertyName} was not found.");
        }
        property.objectReferenceValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetObjectArray(UnityEngine.Object target, string propertyName, params UnityEngine.Object[] values)
    {
        SerializedObject serialized = new SerializedObject(target);
        SerializedProperty property = serialized.FindProperty(propertyName);
        property.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++)
        {
            property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetString(UnityEngine.Object target, string propertyName, string value)
    {
        SerializedObject serialized = new SerializedObject(target);
        serialized.FindProperty(propertyName).stringValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetFloat(UnityEngine.Object target, string propertyName, float value)
    {
        SerializedObject serialized = new SerializedObject(target);
        serialized.FindProperty(propertyName).floatValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static int Require(bool condition, string message)
    {
        if (condition)
        {
            return 0;
        }
        Debug.LogError(message);
        return 1;
    }

    private static T FindSceneComponent<T>() where T : Component
    {
        return Resources.FindObjectsOfTypeAll<T>()
            .FirstOrDefault(item => item != null && item.gameObject.scene.IsValid());
    }

    private static GameObject FindSceneObject(string objectName)
    {
        return Resources.FindObjectsOfTypeAll<Transform>()
            .Where(item => item != null && item.gameObject.scene.IsValid())
            .Select(item => item.gameObject)
            .FirstOrDefault(item => item.name == objectName);
    }

    private readonly struct CharacterParts
    {
        public CharacterParts(Transform anchor, SpriteRenderer renderer, Transform spawnPoint, TowerAttackAnimation attackAnimation)
        {
            Anchor = anchor;
            Renderer = renderer;
            SpawnPoint = spawnPoint;
            AttackAnimation = attackAnimation;
        }

        public Transform Anchor { get; }
        public SpriteRenderer Renderer { get; }
        public Transform SpawnPoint { get; }
        public TowerAttackAnimation AttackAnimation { get; }
    }

    private struct TowerAnimationAssets
    {
        public AnimationClip ArcherIdle;
        public AnimationClip ArcherAttack;
        public AnimatorController ArcherController;
        public AnimationClip MonkIdle;
        public AnimationClip MonkAttack;
        public AnimatorController MonkController;
        public AnimationClip WarriorIdle;
        public AnimationClip WarriorRun;
        public AnimationClip WarriorAttack1;
        public AnimationClip WarriorAttack2;
        public AnimatorController WarriorController;
    }
}
