#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using _02_Scripts._03_Manager;
using _02_Scripts._05_Enemy;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class GameplayExpansionSetupBuilder
{
    private const string FirstStagePath = "Assets/01_Scenes/FirstStage.unity";
    private const string SkillDataDirectory = "Assets/08_SO/Skills";
    private const string SkillPrefabDirectory = "Assets/05_Prefabs/Skills";
    private const string LightningDataPath = SkillDataDirectory + "/Lightning Skill.asset";
    private const string MeteorDataPath = SkillDataDirectory + "/Meteor Skill.asset";
    private const string SoldierDataPath = SkillDataDirectory + "/Soldier Squad Skill.asset";
    private const string HealDataPath = SkillDataDirectory + "/Heal Skill.asset";
    private const string BossAbilityDataPath = "Assets/08_SO/Enemy Abilities/Wizard Boss Tower Destruction.asset";
    private const string LightningPrefabPath = SkillPrefabDirectory + "/Lightning Skill Effect.prefab";
    private const string MeteorPrefabPath = SkillPrefabDirectory + "/Meteor Skill Effect.prefab";
    private const string SoldierPrefabPath = SkillPrefabDirectory + "/Soldier Squad Skill Effect.prefab";
    private const string HealPrefabPath = SkillPrefabDirectory + "/Heal Skill Effect.prefab";
    private const string HealVisualPrefabPath = SkillPrefabDirectory + "/Heal Visual.prefab";
    private const string HealSpritePath = "Assets/03_Assets/UI/Tiny Swords/Units/Extra/Heal Effect/Heal_Effect.png";
    private const string HealControllerPath = "Assets/03_Assets/UI/Tiny Swords/Units/Extra/Heal Effect/Heal.controller";
    private const string BossLightningPrefabPath = SkillPrefabDirectory + "/Boss Tower Lightning VFX.prefab";
    private const string BarracksSoldierPrefabPath = "Assets/05_Prefabs/Units/Soldiers/BarracksSoldier.prefab";
    private const string YellowThunderAsepritePath = "Assets/03_Assets/UI/Pixel Art Thunder VFX Pack - 8 Colors/Yellow/Thunder-Yellow.aseprite";
    private const string PurpleThunderDirectory = "Assets/03_Assets/UI/Pixel Art Thunder VFX Pack - 8 Colors/Purple/PNG";
    private const string MeteorSpriteDirectory = "Assets/03_Assets/craftpix-788112-free-stone-tower-game-assets/PNG";
    private const string WizardExplosionPrefabPath = "Assets/05_Prefabs/Tower/Wizard/WizardExplosion.prefab";
    private const string BlackPawnDirectory = "Assets/03_Assets/UI/Tiny Swords/Pawn and Resources/Pawn/Black Pawn";
    private const string BlackPawnAnimationDirectory = BlackPawnDirectory + "/Pawn Black Animations";
    private const string PickaxeControllerPath = SkillPrefabDirectory + "/Pickaxe Soldier Skill.controller";
    private const string AxeControllerPath = SkillPrefabDirectory + "/Axe Soldier Skill.controller";
    private const string WizardBossDataPath = "Assets/08_SO/Enemy/Wizard Boss Enemy Data.asset";
    private const string WizardPrefabPath = "Assets/05_Prefabs/Enemy/Wizard.prefab";
    private const string AudioPrefabPath = "Assets/05_Prefabs/Audio/GameAudioService.prefab";

    [MenuItem("Tools/Tower of Guardians/Setup Gameplay Expansion")]
    public static void Setup()
    {
        Directory.CreateDirectory(SkillDataDirectory);
        Directory.CreateDirectory(SkillPrefabDirectory);
        Directory.CreateDirectory(Path.GetDirectoryName(BossAbilityDataPath));
        AssetDatabase.Refresh();

        LoadYellowThunderAnimation(
            out Sprite[] yellowThunderFrames,
            out RuntimeAnimatorController yellowThunderController,
            out float yellowThunderDuration);
        Sprite[] purpleThunderFrames = LoadThunderFrames(PurpleThunderDirectory, "Thunder-Purple");
        Sprite meteorSprite = LoadFirstSprite(MeteorSpriteDirectory + "/50.png");
        Sprite pickaxeIdle = LoadFirstSprite(BlackPawnDirectory + "/Pawn_Idle Pickaxe.png");
        Sprite axeIdle = LoadFirstSprite(BlackPawnDirectory + "/Pawn_Idle Axe.png");
        GameObject wizardExplosion = AssetDatabase.LoadAssetAtPath<GameObject>(WizardExplosionPrefabPath);
        if (wizardExplosion == null || wizardExplosion.GetComponent<WizardExplosionEffect>() == null)
        {
            throw new InvalidOperationException($"Wizard ground-attack explosion is missing: {WizardExplosionPrefabPath}");
        }

        GameObject lightningEffect = CreateLightningPrefab(
            LightningPrefabPath, yellowThunderFrames, yellowThunderController, yellowThunderDuration, true);
        GameObject bossLightningEffect = CreateLightningPrefab(
            BossLightningPrefabPath, purpleThunderFrames, null, 0f, false);
        GameObject meteorEffect = CreateMeteorPrefab(meteorSprite, wizardExplosion);
        GameObject soldierEffect = CreateSoldierSquadPrefab(pickaxeIdle, axeIdle);
        Sprite healIcon = LoadFirstHealSprite();
        GameObject healVisual = CreateHealVisualPrefab(healIcon);
        GameObject healEffect = CreateHealSkillPrefab(healVisual);

        SkillData lightningData = CreateOrUpdateSkill(
            LightningDataPath, "lightning", "LIGHTNING", 45f, 100f, 2.25f, 20, 0.2f,
            lightningEffect, yellowThunderFrames[Mathf.Min(2, yellowThunderFrames.Length - 1)]);
        SkillData meteorData = CreateOrUpdateSkill(
            MeteorDataPath, "meteor", "METEOR", 45f, 100f, 2.75f, 30, 0.25f,
            meteorEffect, meteorSprite);
        SkillData soldierData = CreateOrUpdateSkill(
            SoldierDataPath, "soldier-squad", "MILITIA x2", 15f, 100f, 1.5f, 0, 30f,
            soldierEffect, pickaxeIdle);
        SkillData healData = CreateOrUpdateHealSkill(healEffect, healIcon);

        BossTowerDestructionAbilityData bossAbility = CreateOrUpdateBossAbility(bossLightningEffect);
        ConfigureWizardBossData(bossAbility);
        ConfigureWizardPrefab();
        ConfigureAudioPrefab();
        ConfigureFirstStage(lightningData, meteorData, soldierData, healData);
        AssetDatabase.SaveAssets();
        Debug.Log("GAMEPLAY_EXPANSION_SETUP_COMPLETE");
    }

    public static void RunBatch()
    {
        Setup();
    }

    public static void RunVisualAssetsBatch()
    {
        LoadYellowThunderAnimation(
            out Sprite[] yellowThunderFrames,
            out RuntimeAnimatorController yellowThunderController,
            out float yellowThunderDuration);
        CreateLightningPrefab(
            LightningPrefabPath, yellowThunderFrames, yellowThunderController, yellowThunderDuration, true);

        Sprite meteorSprite = LoadFirstSprite(MeteorSpriteDirectory + "/50.png");
        GameObject wizardExplosion = AssetDatabase.LoadAssetAtPath<GameObject>(WizardExplosionPrefabPath);
        if (wizardExplosion == null || wizardExplosion.GetComponent<WizardExplosionEffect>() == null)
        {
            throw new InvalidOperationException($"Wizard ground-attack explosion is missing: {WizardExplosionPrefabPath}");
        }
        CreateMeteorPrefab(meteorSprite, wizardExplosion);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("GAMEPLAY_VISUAL_ASSETS_SETUP_COMPLETE");
    }

    private static GameObject CreateLightningPrefab(
        string path,
        Sprite[] frames,
        RuntimeAnimatorController animatorController,
        float visualDuration,
        bool addSkillEffect)
    {
        RequireSprites(frames, path);
        GameObject root = new GameObject(Path.GetFileNameWithoutExtension(path), typeof(SpriteRenderer));
        SpriteRenderer renderer = root.GetComponent<SpriteRenderer>();
        renderer.sprite = frames[0];
        renderer.sortingOrder = 32000;
        root.transform.localScale = Vector3.one * 1.35f;
        if (animatorController != null)
        {
            Animator animator = root.AddComponent<Animator>();
            animator.runtimeAnimatorController = animatorController;
        }
        else
        {
            SpriteSequenceAnimator sequence = root.AddComponent<SpriteSequenceAnimator>();
            ConfigureSequence(sequence, renderer, frames, Mathf.Max(1f, frames.Length / 0.2f), true);
        }
        if (addSkillEffect)
        {
            LightningAreaDamageSkillEffect effect = root.AddComponent<LightningAreaDamageSkillEffect>();
            SerializedObject serialized = new SerializedObject(effect);
            serialized.FindProperty("minimumVisualDuration").floatValue = Mathf.Max(0.18f, visualDuration);
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        UnityEngine.Object.DestroyImmediate(root);
        return prefab;
    }

    private static GameObject CreateMeteorPrefab(Sprite meteorSprite, GameObject impactPrefab)
    {
        if (meteorSprite == null) throw new InvalidOperationException("Meteor sprite 50.png is missing.");
        GameObject root = new GameObject("Meteor Skill Effect", typeof(SpriteRenderer), typeof(MeteorAreaDamageSkillEffect));
        SpriteRenderer renderer = root.GetComponent<SpriteRenderer>();
        renderer.sprite = meteorSprite;
        renderer.sortingOrder = 32000;
        root.transform.localScale = Vector3.one * 1.05f;
        SetObject(root.GetComponent<MeteorAreaDamageSkillEffect>(), "impactEffectPrefab", impactPrefab);
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, MeteorPrefabPath);
        UnityEngine.Object.DestroyImmediate(root);
        return prefab;
    }

    private static GameObject CreateSoldierSquadPrefab(Sprite pickaxeIdle, Sprite axeIdle)
    {
        GameObject barracksSoldier = AssetDatabase.LoadAssetAtPath<GameObject>(BarracksSoldierPrefabPath);
        if (barracksSoldier == null || pickaxeIdle == null || axeIdle == null)
        {
            throw new InvalidOperationException("Barracks soldier prefab or Black Pawn sprites are missing.");
        }

        RuntimeAnimatorController pickaxeController = CreateSoldierAnimatorController(
            PickaxeControllerPath,
            BlackPawnAnimationDirectory + "/Pawn_Idle Pickaxe_Black.anim",
            BlackPawnAnimationDirectory + "/Pawn_Run Pickaxe_Black.anim",
            BlackPawnAnimationDirectory + "/Pawn_Interact Pickaxe_Black.anim");
        RuntimeAnimatorController axeController = CreateSoldierAnimatorController(
            AxeControllerPath,
            BlackPawnAnimationDirectory + "/Pawn_Idle Axe_Black.anim",
            BlackPawnAnimationDirectory + "/Pawn_Run Axe_Black.anim",
            BlackPawnAnimationDirectory + "/Pawn_Interact Axe_Black.anim");

        GameObject root = new GameObject("Soldier Squad Skill Effect", typeof(SoldierSpawnController), typeof(TemporarySoldierSquadSkillEffect));
        TemporarySoldierSquadSkillEffect effect = root.GetComponent<TemporarySoldierSquadSkillEffect>();
        SetObject(effect, "soldierPrefab", barracksSoldier);
        SerializedObject serialized = new SerializedObject(effect);
        SerializedProperty profiles = serialized.FindProperty("visualProfiles");
        profiles.arraySize = 2;
        SetVisualProfile(profiles.GetArrayElementAtIndex(0), pickaxeController, pickaxeIdle);
        SetVisualProfile(profiles.GetArrayElementAtIndex(1), axeController, axeIdle);
        serialized.FindProperty("lifetime").floatValue = 30f;
        SerializedProperty soldier = serialized.FindProperty("soldierData");
        soldier.FindPropertyRelative("maxHealth").floatValue = 16f;
        soldier.FindPropertyRelative("armor").floatValue = 0.05f;
        soldier.FindPropertyRelative("minDamage").intValue = 1;
        soldier.FindPropertyRelative("maxDamage").intValue = 2;
        soldier.FindPropertyRelative("attackInterval").floatValue = 1.25f;
        soldier.FindPropertyRelative("moveSpeed").floatValue = 2.4f;
        soldier.FindPropertyRelative("detectionRange").floatValue = 1.75f;
        soldier.FindPropertyRelative("activityRange").floatValue = 2.75f;
        soldier.FindPropertyRelative("attackRange").floatValue = 0.35f;
        soldier.FindPropertyRelative("respawnDelay").floatValue = 999f;
        serialized.ApplyModifiedPropertiesWithoutUndo();

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, SoldierPrefabPath);
        UnityEngine.Object.DestroyImmediate(root);
        return prefab;
    }

    private static SkillData CreateOrUpdateSkill(
        string path,
        string id,
        string displayName,
        float cooldown,
        float range,
        float radius,
        int damage,
        float duration,
        GameObject effectPrefab,
        Sprite icon)
    {
        SkillData data = AssetDatabase.LoadAssetAtPath<SkillData>(path);
        if (data == null)
        {
            data = ScriptableObject.CreateInstance<SkillData>();
            AssetDatabase.CreateAsset(data, path);
        }

        SerializedObject serialized = new SerializedObject(data);
        serialized.FindProperty("skillId").stringValue = id;
        serialized.FindProperty("displayName").stringValue = displayName;
        serialized.FindProperty("description").stringValue = displayName;
        serialized.FindProperty("icon").objectReferenceValue = icon;
        serialized.FindProperty("cooldown").floatValue = cooldown;
        serialized.FindProperty("targetMode").enumValueIndex = (int)SkillTargetMode.Area;
        serialized.FindProperty("range").floatValue = range;
        serialized.FindProperty("effectRadius").floatValue = radius;
        serialized.FindProperty("requireTargetCollider").boolValue = false;
        serialized.FindProperty("validTargetLayers").intValue = 1 << 7;
        serialized.FindProperty("useSoundId").enumValueIndex = (int)SoundId.SkillUse;
        serialized.FindProperty("effectPrefab").objectReferenceValue = effectPrefab;
        serialized.FindProperty("damage").intValue = damage;
        serialized.FindProperty("duration").floatValue = duration;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(data);
        return data;
    }

    private static Sprite LoadFirstHealSprite()
    {
        Sprite sprite = AssetDatabase.LoadAllAssetsAtPath(HealSpritePath)
            .OfType<Sprite>()
            .FirstOrDefault(candidate => candidate.name == "Heal_Effect_0");
        if (sprite == null)
        {
            throw new InvalidOperationException($"The first Heal sprite is missing from {HealSpritePath}.");
        }

        return sprite;
    }

    private static GameObject CreateHealVisualPrefab(Sprite firstSprite)
    {
        RuntimeAnimatorController controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(HealControllerPath);
        if (controller == null)
        {
            throw new InvalidOperationException($"Heal animator controller is missing: {HealControllerPath}");
        }

        GameObject root = new GameObject("Heal Visual", typeof(SpriteRenderer), typeof(Animator));
        SpriteRenderer renderer = root.GetComponent<SpriteRenderer>();
        renderer.sprite = firstSprite;
        renderer.sortingOrder = 32000;
        root.GetComponent<Animator>().runtimeAnimatorController = controller;

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, HealVisualPrefabPath);
        UnityEngine.Object.DestroyImmediate(root);
        return prefab;
    }

    private static GameObject CreateHealSkillPrefab(GameObject healVisualPrefab)
    {
        GameObject root = new GameObject("Heal Skill Effect");
        GlobalFullHealSkillEffect effect = root.AddComponent<GlobalFullHealSkillEffect>();
        SerializedObject serialized = new SerializedObject(effect);
        serialized.FindProperty("healVisualPrefab").objectReferenceValue = healVisualPrefab;
        serialized.FindProperty("visualOffset").vector3Value = new Vector3(0f, 0.8f, 0f);
        serialized.FindProperty("visualScale").vector3Value = Vector3.one;
        serialized.FindProperty("visualDuration").floatValue = 1.1f;
        serialized.ApplyModifiedPropertiesWithoutUndo();

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, HealPrefabPath);
        UnityEngine.Object.DestroyImmediate(root);
        return prefab;
    }

    private static SkillData CreateOrUpdateHealSkill(GameObject effectPrefab, Sprite icon)
    {
        SkillData data = AssetDatabase.LoadAssetAtPath<SkillData>(HealDataPath);
        if (data == null)
        {
            data = ScriptableObject.CreateInstance<SkillData>();
            AssetDatabase.CreateAsset(data, HealDataPath);
        }

        SerializedObject serialized = new SerializedObject(data);
        serialized.FindProperty("skillId").stringValue = "heal";
        serialized.FindProperty("displayName").stringValue = "HEAL";
        serialized.FindProperty("description").stringValue = "HEAL";
        serialized.FindProperty("icon").objectReferenceValue = icon;
        serialized.FindProperty("cooldown").floatValue = 30f;
        serialized.FindProperty("targetMode").enumValueIndex = (int)SkillTargetMode.Global;
        serialized.FindProperty("range").floatValue = 0f;
        serialized.FindProperty("effectRadius").floatValue = 0f;
        serialized.FindProperty("requireTargetCollider").boolValue = false;
        serialized.FindProperty("validTargetLayers").intValue = ~0;
        serialized.FindProperty("useSoundId").enumValueIndex = (int)SoundId.SkillUse;
        serialized.FindProperty("effectPrefab").objectReferenceValue = effectPrefab;
        serialized.FindProperty("damage").intValue = 0;
        serialized.FindProperty("duration").floatValue = 1.1f;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(data);
        return data;
    }

    private static BossTowerDestructionAbilityData CreateOrUpdateBossAbility(GameObject vfx)
    {
        BossTowerDestructionAbilityData data = AssetDatabase.LoadAssetAtPath<BossTowerDestructionAbilityData>(BossAbilityDataPath);
        if (data == null)
        {
            data = ScriptableObject.CreateInstance<BossTowerDestructionAbilityData>();
            AssetDatabase.CreateAsset(data, BossAbilityDataPath);
        }

        SerializedObject serialized = new SerializedObject(data);
        serialized.FindProperty("abilityEnabled").boolValue = true;
        serialized.FindProperty("cooldown").floatValue = 12f;
        serialized.FindProperty("firstCastDelay").floatValue = 4f;
        serialized.FindProperty("castDelay").floatValue = 0.6f;
        serialized.FindProperty("impactDelay").floatValue = 0.7f;
        serialized.FindProperty("lightningVfxPrefab").objectReferenceValue = vfx;
        serialized.FindProperty("soundId").enumValueIndex = (int)SoundId.TowerAttackMagic;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(data);
        return data;
    }

    private static void ConfigureWizardBossData(BossTowerDestructionAbilityData ability)
    {
        EnemyData data = AssetDatabase.LoadAssetAtPath<EnemyData>(WizardBossDataPath);
        if (data == null)
        {
            throw new InvalidOperationException("Wizard Boss Enemy Data.asset is missing.");
        }

        SetObject(data, "towerDestructionAbility", ability);
        EditorUtility.SetDirty(data);
    }

    private static void ConfigureWizardPrefab()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(WizardPrefabPath);
        try
        {
            if (root.GetComponent<BossTowerDestructionAbility>() == null)
            {
                root.AddComponent<BossTowerDestructionAbility>();
            }

            PrefabUtility.SaveAsPrefabAsset(root, WizardPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void ConfigureAudioPrefab()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(AudioPrefabPath);
        try
        {
            GameObjectUtility.RemoveMonoBehavioursWithMissingScript(root);
            GameAudioVolumeController volume = root.GetComponentInChildren<GameAudioVolumeController>(true);
            PersistedGameSettingsApplier applier = root.GetComponent<PersistedGameSettingsApplier>() ?? root.AddComponent<PersistedGameSettingsApplier>();
            SetObject(applier, "volumeController", volume);
            PrefabUtility.SaveAsPrefabAsset(root, AudioPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void ConfigureFirstStage(SkillData lightning, SkillData meteor, SkillData soldier, SkillData heal)
    {
        Scene scene = EditorSceneManager.OpenScene(FirstStagePath, OpenSceneMode.Single);
        SkillController skillController = FindSingle<SkillController>(scene);
        EnemySpawner enemySpawner = FindSingle<EnemySpawner>(scene);
        TowerSpawner towerSpawner = FindSingle<TowerSpawner>(scene);
        GameTimeController timeController = FindSingle<GameTimeController>(scene);
        WaveManager waveManager = FindSingle<WaveManager>(scene);
        Camera camera = FindSingle<Camera>(scene);
        WaveIntermissionController intermission = FindSingle<WaveIntermissionController>(scene);
        if (skillController == null || enemySpawner == null || towerSpawner == null || timeController == null || waveManager == null || camera == null)
        {
            throw new InvalidOperationException("FirstStage required gameplay references are missing.");
        }

        SerializedObject skills = new SerializedObject(skillController);
        SerializedProperty slots = skills.FindProperty("skillSlots");
        slots.arraySize = 4;
        slots.GetArrayElementAtIndex(0).objectReferenceValue = lightning;
        slots.GetArrayElementAtIndex(1).objectReferenceValue = meteor;
        slots.GetArrayElementAtIndex(2).objectReferenceValue = soldier;
        slots.GetArrayElementAtIndex(3).objectReferenceValue = heal;
        skills.FindProperty("targetOrigin").objectReferenceValue = camera.transform;
        skills.FindProperty("targetCamera").objectReferenceValue = camera;
        skills.FindProperty("enemySpawner").objectReferenceValue = enemySpawner;
        skills.ApplyModifiedPropertiesWithoutUndo();

        SetObject(enemySpawner, "towerSpawner", towerSpawner);
        SetObject(enemySpawner, "gameTimeController", timeController);
        SetObject(enemySpawner, "waveManager", waveManager);
        if (intermission != null)
        {
            SetObject(intermission, "gameTimeController", timeController);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, FirstStagePath);
        int missingScripts = scene.GetRootGameObjects().Sum(root => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(root));
        if (missingScripts != 0)
        {
            throw new InvalidOperationException($"FirstStage contains {missingScripts} missing scripts after gameplay setup.");
        }
    }

    private static void LoadYellowThunderAnimation(
        out Sprite[] frames,
        out RuntimeAnimatorController controller,
        out float duration)
    {
        UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(YellowThunderAsepritePath);
        frames = assets
            .OfType<Sprite>()
            .Where(sprite => sprite.name.StartsWith("Frame_", StringComparison.Ordinal))
            .OrderBy(sprite => ExtractTrailingNumber(sprite.name))
            .ToArray();

        controller = assets
            .OfType<AnimatorController>()
            .FirstOrDefault(value => value.name == "Thunder-Yellow");
        AnimationClip clip = assets
            .OfType<AnimationClip>()
            .FirstOrDefault(value => value.name == "Thunder-Yellow_Clip");

        if (frames.Length < 13 || controller == null || clip == null)
        {
            throw new InvalidOperationException(
                $"Thunder-Yellow Aseprite animation is incomplete: {YellowThunderAsepritePath}");
        }

        duration = clip.length;
    }

    private static Sprite[] LoadThunderFrames(string directory, string filePrefix)
    {
        string[] paths = Enumerable.Range(1, 13)
            .Select(index => $"{directory}/{filePrefix}{index}.png")
            .ToArray();
        return LoadSpritesInFileOrder(paths);
    }

    private static Sprite LoadFirstSprite(string path)
    {
        Sprite[] sprites = LoadSpritesInFileOrder(new[] { path });
        return sprites[0];
    }

    private static Sprite[] LoadSpritesInFileOrder(string[] paths)
    {
        List<Sprite> result = new List<Sprite>();
        for (int i = 0; i < paths.Length; i++)
        {
            Sprite[] sprites = AssetDatabase.LoadAllAssetsAtPath(paths[i])
                .OfType<Sprite>()
                .OrderBy(sprite => ExtractTrailingNumber(sprite.name))
                .ThenBy(sprite => sprite.name, StringComparer.Ordinal)
                .ToArray();
            if (sprites.Length == 0)
            {
                throw new InvalidOperationException($"No imported sprites were found at {paths[i]}.");
            }

            result.AddRange(sprites);
        }

        return result.ToArray();
    }

    private static int ExtractTrailingNumber(string value)
    {
        if (string.IsNullOrEmpty(value)) return int.MaxValue;
        int start = value.Length;
        while (start > 0 && char.IsDigit(value[start - 1])) start--;
        return start < value.Length && int.TryParse(value.Substring(start), out int number) ? number : int.MaxValue;
    }

    private static void RequireSprites(Sprite[] frames, string description)
    {
        if (frames == null || frames.Length == 0 || frames.Any(frame => frame == null))
        {
            throw new InvalidOperationException($"Sprite sequence is missing frames for {description}.");
        }
    }

    private static void ConfigureSequence(
        SpriteSequenceAnimator animator,
        SpriteRenderer renderer,
        Sprite[] frames,
        float framesPerSecond,
        bool loop)
    {
        SerializedObject serialized = new SerializedObject(animator);
        serialized.FindProperty("spriteRenderer").objectReferenceValue = renderer;
        SerializedProperty frameArray = serialized.FindProperty("frames");
        frameArray.arraySize = frames.Length;
        for (int i = 0; i < frames.Length; i++)
        {
            frameArray.GetArrayElementAtIndex(i).objectReferenceValue = frames[i];
        }

        serialized.FindProperty("framesPerSecond").floatValue = framesPerSecond;
        serialized.FindProperty("loop").boolValue = loop;
        serialized.FindProperty("playOnEnable").boolValue = true;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetVisualProfile(
        SerializedProperty profile,
        RuntimeAnimatorController controller,
        Sprite idleSprite)
    {
        profile.FindPropertyRelative("animatorController").objectReferenceValue = controller;
        profile.FindPropertyRelative("idleSprite").objectReferenceValue = idleSprite;
    }

    private static RuntimeAnimatorController CreateSoldierAnimatorController(
        string controllerPath,
        string idleClipPath,
        string runClipPath,
        string attackClipPath)
    {
        AnimationClip idleClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(idleClipPath);
        AnimationClip runClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(runClipPath);
        AnimationClip attackClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(attackClipPath);
        if (idleClip == null || runClip == null || attackClip == null)
        {
            throw new InvalidOperationException($"Black Pawn animation clips are missing for {controllerPath}.");
        }

        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
        if (controller == null)
        {
            controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
        }

        AnimatorControllerParameter[] parameters = controller.parameters.ToArray();
        for (int i = 0; i < parameters.Length; i++)
        {
            controller.RemoveParameter(parameters[i]);
        }
        controller.AddParameter("IsMoving", AnimatorControllerParameterType.Bool);
        controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);

        AnimatorControllerLayer[] layers = controller.layers;
        if (layers == null || layers.Length == 0)
        {
            controller.AddLayer("Base Layer");
            layers = controller.layers;
        }
        if (layers.Length > 1)
        {
            controller.layers = new[] { layers[0] };
            layers = controller.layers;
        }

        AnimatorStateMachine machine = layers[0].stateMachine;
        ChildAnimatorState[] existingStates = machine.states;
        for (int i = 0; i < existingStates.Length; i++)
        {
            machine.RemoveState(existingStates[i].state);
        }
        AnimatorStateTransition[] anyTransitions = machine.anyStateTransitions;
        for (int i = 0; i < anyTransitions.Length; i++)
        {
            machine.RemoveAnyStateTransition(anyTransitions[i]);
        }

        AnimatorState idle = machine.AddState("Idle", new Vector3(250f, 80f));
        AnimatorState run = machine.AddState("Run", new Vector3(500f, 80f));
        AnimatorState attack = machine.AddState("Attack", new Vector3(375f, 230f));
        idle.motion = idleClip;
        run.motion = runClip;
        attack.motion = attackClip;
        machine.defaultState = idle;

        AnimatorStateTransition idleToRun = idle.AddTransition(run);
        idleToRun.hasExitTime = false;
        idleToRun.duration = 0.05f;
        idleToRun.AddCondition(AnimatorConditionMode.If, 0f, "IsMoving");
        AnimatorStateTransition runToIdle = run.AddTransition(idle);
        runToIdle.hasExitTime = false;
        runToIdle.duration = 0.05f;
        runToIdle.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsMoving");
        AnimatorStateTransition anyToAttack = machine.AddAnyStateTransition(attack);
        anyToAttack.hasExitTime = false;
        anyToAttack.duration = 0.02f;
        anyToAttack.canTransitionToSelf = false;
        anyToAttack.AddCondition(AnimatorConditionMode.If, 0f, "Attack");
        AnimatorStateTransition attackToIdle = attack.AddTransition(idle);
        attackToIdle.hasExitTime = true;
        attackToIdle.exitTime = 0.95f;
        attackToIdle.duration = 0.05f;

        EditorUtility.SetDirty(machine);
        EditorUtility.SetDirty(controller);
        AssetDatabase.ImportAsset(controllerPath, ImportAssetOptions.ForceUpdate);
        return controller;
    }

    private static void SetObject(UnityEngine.Object target, string propertyName, UnityEngine.Object value)
    {
        SerializedObject serialized = new SerializedObject(target);
        SerializedProperty property = serialized.FindProperty(propertyName);
        if (property == null)
        {
            throw new InvalidOperationException($"Missing serialized property {target.GetType().Name}.{propertyName}.");
        }

        property.objectReferenceValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static T FindSingle<T>(Scene scene) where T : Component
    {
        return scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).FirstOrDefault();
    }
}
#endif
