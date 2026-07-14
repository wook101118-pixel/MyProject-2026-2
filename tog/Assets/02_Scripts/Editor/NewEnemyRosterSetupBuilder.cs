using System;
using System.Collections.Generic;
using System.IO;
using _02_Scripts._01_Datas;
using _02_Scripts._05_Enemy;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.U2D.Sprites;
using UnityEngine;

public static class NewEnemyRosterSetupBuilder
{
    private const float FrameRate = 12f;
    private static readonly Vector2 SourceSpritePivot = new Vector2(0.5f, 0.1f);
    private const string EnemyPrefabFolder = "Assets/05_Prefabs/Enemy";
    private const string EnemyDataFolder = "Assets/08_SO/Enemy";
    private const string BossIntroFolder = "Assets/08_SO/BossIntro";
    private const string EnemyAbilityFolder = "Assets/08_SO/Enemy Abilities";
    private const string WizardEnemyDataPath = "Assets/08_SO/Enemy/Wizard Boss Enemy Data.asset";
    private const string WizardBossIntroPath = "Assets/08_SO/BossIntro/wizart Boss Intro Data.asset";
    private const string WizardTowerDestructionPath = "Assets/08_SO/Enemy Abilities/Wizard Boss Tower Destruction.asset";

    private static readonly MonsterSpec[] Specs =
    {
        new MonsterSpec(
            "Anubis", MonsterType.Anubis,
            "Assets/03_Assets/Enemy/desert-bosses-pixel-art-character-pack/1 Anubis",
            "Anubis", "Assets/06_Animation/EnemyAnimation/07_Anubis", true,
            new[] { "Anubis_attack1.png", "Anubis_attack2.png", "Anubis_attack3.png", "Anubis_attack4.png" },
            new[] { 4, 4, 3, 2 }),
        new MonsterSpec(
            "Manticore", MonsterType.Manticore,
            "Assets/03_Assets/Enemy/desert-bosses-pixel-art-character-pack/2 Manticore",
            "Manticore", "Assets/06_Animation/EnemyAnimation/08_Manticore", true,
            new[] { "Manticore_attack1.png", "Manticore_attack2.png", "Manticore_attack3.png", "Manticore_attack4.png" },
            new[] { 2, 2, 2, 2 }),
        new MonsterSpec(
            "Revived Statue", MonsterType.RevivedStatue,
            "Assets/03_Assets/Enemy/desert-bosses-pixel-art-character-pack/3 Revived statue",
            "Revived_statue", "Assets/06_Animation/EnemyAnimation/09_RevivedStatue", true,
            new[] { "Revived_statue_attack1.png", "Revived_statue_attack2.png", "Revived_statue_attack3.png", "Revived_statue_attack4.png" },
            new[] { 2, 2, 2, 2 },
            new BossSpec(
                "RevivedStatue", "BOSS APPEARS", "Revived Statue",
                "Assets/03_Assets/Enemy/desert-bosses-pixel-art-character-pack/3 Revived statue/Revived_statue_idle.png",
                "Assets/08_SO/BossIntro/Revived Statue Boss Intro Data.asset",
                "Assets/08_SO/Enemy Abilities/Revived Statue Boss Tower Destruction.asset")),
        new MonsterSpec(
            "Snowy", MonsterType.Snowy,
            "Assets/03_Assets/Enemy/snow-enemy-character-sprites-pixel-art/1 Snowy",
            "Snowy", "Assets/06_Animation/EnemyAnimation/10_Snowy", false,
            new[] { "Snowy_attack.png" }, new[] { 2 }),
        new MonsterSpec(
            "Elkman", MonsterType.Elkman,
            "Assets/03_Assets/Enemy/snow-enemy-character-sprites-pixel-art/2 Elkman",
            "Elkman", "Assets/06_Animation/EnemyAnimation/11_Elkman", true,
            new[] { "Elkman_attack.png" }, new[] { 3 }),
        new MonsterSpec(
            "Frost Golem", MonsterType.FrostGolem,
            "Assets/03_Assets/Enemy/snow-enemy-character-sprites-pixel-art/3 Frost_golem",
            "Frost_golem", "Assets/06_Animation/EnemyAnimation/12_FrostGolem", false,
            new[] { "Frost_golem_attack.png" }, new[] { 2 },
            new BossSpec(
                "FrostGolem", "BOSS APPEARS", "Frost Golem",
                "Assets/03_Assets/Enemy/snow-enemy-character-sprites-pixel-art/3 Frost_golem/Frost_golem_idle.png",
                "Assets/08_SO/BossIntro/Frost Golem Boss Intro Data.asset",
                "Assets/08_SO/Enemy Abilities/Frost Golem Boss Tower Destruction.asset")),
        new MonsterSpec(
            "Spiked Slime", MonsterType.SpikedSlime,
            "Assets/03_Assets/Enemy/snow-enemy-character-sprites-pixel-art/4 Spiked_slime",
            "Spiked_slime", "Assets/06_Animation/EnemyAnimation/13_SpikedSlime", false,
            new[] { "Spiked_slime_attack.png" }, new[] { 2 }),
        new MonsterSpec(
            "Northern", MonsterType.Northern,
            "Assets/03_Assets/Enemy/snow-enemy-character-sprites-pixel-art/5 Northern",
            "Northern", "Assets/06_Animation/EnemyAnimation/14_Northern", false,
            new[] { "Northern_attack.png" }, new[] { 3 }),
        new MonsterSpec(
            "Northerner", MonsterType.Northerner,
            "Assets/03_Assets/Enemy/snow-enemy-character-sprites-pixel-art/6 Northerner",
            "Northerner", "Assets/06_Animation/EnemyAnimation/15_Northerner", true,
            new[] { "Northerner_attack.png" }, new[] { 2 })
    };

    [MenuItem("Tools/Tower of Guardians/Setup New Enemy Roster")]
    public static void Setup()
    {
        EnsureFolder(EnemyPrefabFolder);
        EnsureFolder(EnemyDataFolder);
        EnsureFolder(BossIntroFolder);
        EnsureFolder(EnemyAbilityFolder);
        MigrateWizardTowerDestructionRange();

        for (int i = 0; i < Specs.Length; i++)
        {
            BuildMonster(Specs[i]);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("NEW_ENEMY_ROSTER_SETUP_COMPLETED: 9 enemies, controllers, clips, prefabs, projectiles, and EnemyData assets are ready.");
    }

    public static void SetupBatch()
    {
        try
        {
            Setup();
            EditorApplication.Exit(0);
        }
        catch (Exception exception)
        {
            Debug.LogError($"New enemy roster setup failed: {exception}");
            EditorApplication.Exit(1);
        }
    }

    public static void ValidateBatch()
    {
        int errors = ValidateAll();
        EditorApplication.Exit(errors == 0 ? 0 : 1);
    }

    [MenuItem("Tools/Tower of Guardians/Validate New Enemy Roster")]
    public static void ValidateMenu()
    {
        ValidateAll();
    }

    private static int ValidateAll()
    {
        int errors = 0;
        HashSet<int> enumValues = new HashSet<int>();
        Array values = Enum.GetValues(typeof(MonsterType));
        for (int i = 0; i < values.Length; i++)
        {
            int value = (int)values.GetValue(i);
            if (enumValues.Add(value) == false)
            {
                Debug.LogError($"MonsterType contains duplicate numeric value {value}.");
                errors++;
            }
        }

        int bossErrors = ValidateWizardTowerDestructionProfile();
        HashSet<string> bossIds = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < Specs.Length; i++)
        {
            errors += ValidateMonster(Specs[i]);
            bossErrors += ValidateBossConfiguration(Specs[i], bossIds);
        }
        errors += bossErrors;

        if (bossErrors == 0)
        {
            Debug.Log(
                "NEW_ENEMY_BOSS_EDITOR_VALIDATION_PASSED: Revived Statue and Frost Golem have unique BossIntroData, " +
                "independent Wizard-style tower-destruction profiles, one shared ability component, and preserved ranged/melee attack contracts.");
        }

        if (errors == 0)
        {
            Debug.Log("NEW_ENEMY_ROSTER_EDITOR_VALIDATION_PASSED: enum values, clips/events/loop flags, Animator parameters/states/transitions, prefab references, and ranged/melee data are valid.");
        }
        else
        {
            Debug.LogError($"New enemy roster Editor validation failed with {errors} error(s).");
        }

        return errors;
    }

    private static int ValidateWizardTowerDestructionProfile()
    {
        EnemyData wizardData = AssetDatabase.LoadAssetAtPath<EnemyData>(WizardEnemyDataPath);
        BossTowerDestructionAbilityData wizardAbility =
            AssetDatabase.LoadAssetAtPath<BossTowerDestructionAbilityData>(WizardTowerDestructionPath);
        int errors = 0;
        errors += Require(wizardData != null && wizardAbility != null,
            "Wizard Boss migration source assets are missing.");
        if (wizardData != null && wizardAbility != null)
        {
            errors += Require(Mathf.Approximately(wizardAbility.AttackRange, wizardData.RangedAttackRange),
                "Wizard Boss tower-destruction range was not migrated without changing its effective value.");
        }
        return errors;
    }

    private static int ValidateBossConfiguration(MonsterSpec spec, ISet<string> bossIds)
    {
        EnemyData enemyData = AssetDatabase.LoadAssetAtPath<EnemyData>(spec.EnemyDataPath);
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(spec.EnemyPrefabPath);
        if (enemyData == null || prefab == null)
        {
            return 0;
        }

        BossTowerDestructionAbility[] abilities = prefab.GetComponents<BossTowerDestructionAbility>();
        if (spec.Boss == null)
        {
            int regularErrors = 0;
            regularErrors += Require(enemyData.BossIntroData == null,
                $"{spec.DisplayName} is not a boss but has BossIntroData.");
            regularErrors += Require(enemyData.TowerDestructionAbility == null,
                $"{spec.DisplayName} is not a boss but has a tower-destruction profile.");
            regularErrors += Require(abilities.Length == 0,
                $"{spec.DisplayName} is not a boss but has BossTowerDestructionAbility.");
            return regularErrors;
        }

        int errors = 0;
        BossIntroData intro = AssetDatabase.LoadAssetAtPath<BossIntroData>(spec.Boss.IntroDataPath);
        BossTowerDestructionAbilityData ability =
            AssetDatabase.LoadAssetAtPath<BossTowerDestructionAbilityData>(spec.Boss.AbilityDataPath);
        Sprite expectedSprite = LoadPrimarySprite(spec.Boss.IntroSpritePath);
        BossIntroData wizardStyle = AssetDatabase.LoadAssetAtPath<BossIntroData>(WizardBossIntroPath);
        BossTowerDestructionAbilityData wizardAbility =
            AssetDatabase.LoadAssetAtPath<BossTowerDestructionAbilityData>(WizardTowerDestructionPath);

        errors += Require(intro != null && enemyData.BossIntroData == intro,
            $"{spec.DisplayName} BossIntroData asset or EnemyData connection is missing.");
        errors += Require(ability != null && enemyData.TowerDestructionAbility == ability,
            $"{spec.DisplayName} tower-destruction profile asset or EnemyData connection is missing.");
        errors += Require(abilities.Length == 1,
            $"{spec.DisplayName} prefab must contain exactly one shared BossTowerDestructionAbility.");
        if (intro != null)
        {
            errors += Require(intro.HasValidBossId && intro.BossId == spec.Boss.Id && bossIds.Add(intro.BossId),
                $"{spec.DisplayName} Boss Id is empty, incorrect, or duplicated.");
            errors += Require(intro.BossTitle == spec.Boss.Title && intro.BossName == spec.Boss.Name,
                $"{spec.DisplayName} boss title or name is incorrect.");
            errors += Require(intro.BossSprite == expectedSprite,
                $"{spec.DisplayName} boss intro does not use the first valid idle Sprite.");
            if (wizardStyle != null)
            {
                errors += Require(intro.BackgroundColor == wizardStyle.BackgroundColor &&
                                  intro.BannerColor == wizardStyle.BannerColor &&
                                  intro.TitleColor == wizardStyle.TitleColor &&
                                  intro.NameColor == wizardStyle.NameColor &&
                                  Mathf.Approximately(intro.DisplayDuration, wizardStyle.DisplayDuration),
                    $"{spec.DisplayName} boss intro did not retain the Wizard Boss presentation style.");
            }
        }
        if (ability != null && wizardAbility != null)
        {
            errors += Require(ability.AbilityEnabled == wizardAbility.AbilityEnabled &&
                              Mathf.Approximately(ability.Cooldown, wizardAbility.Cooldown) &&
                              Mathf.Approximately(ability.FirstCastDelay, wizardAbility.FirstCastDelay) &&
                              Mathf.Approximately(ability.CastDelay, wizardAbility.CastDelay) &&
                              Mathf.Approximately(ability.ImpactDelay, wizardAbility.ImpactDelay) &&
                              Mathf.Approximately(ability.AttackRange, wizardAbility.AttackRange) &&
                              ability.LightningVfxPrefab == wizardAbility.LightningVfxPrefab &&
                              ability.SoundId == wizardAbility.SoundId,
                $"{spec.DisplayName} tower-destruction profile does not match the Wizard Boss baseline.");
        }
        return errors;
    }

    private static void BuildMonster(MonsterSpec spec)
    {
        EnsureFolder(spec.AnimationFolder);
        ConfigureSourceSpritePivots(spec);

        AnimationClip run = CreateOrUpdateClip(
            spec.RunClipPath,
            LoadSprites(spec.SourceFolder + "/" + spec.SourceStem + "_walk.png"),
            true,
            Array.Empty<AnimationEvent>());

        List<AnimationClip> attacks = new List<AnimationClip>();
        for (int i = 0; i < spec.AttackSheets.Length; i++)
        {
            List<Sprite> sprites = LoadSprites(spec.SourceFolder + "/" + spec.AttackSheets[i]);
            int hitFrame = Mathf.Clamp(spec.AttackHitFrames[i], 0, sprites.Count - 1);
            string stateName = spec.AttackSheets.Length > 1 ? $"Attack{i + 1}" : "Attack";
            AnimationEvent[] events =
            {
                CreateEvent("OnEnemyAttackHit", hitFrame / FrameRate),
                CreateEvent("OnEnemyAttackComplete", LastFrameTime(sprites.Count))
            };
            attacks.Add(CreateOrUpdateClip(spec.GetAttackClipPath(i), sprites, false, events));
        }

        List<Sprite> deathSprites = LoadSprites(spec.SourceFolder + "/" + spec.SourceStem + "_death.png");
        AnimationClip death = CreateOrUpdateClip(
            spec.DeathClipPath,
            deathSprites,
            false,
            new[] { CreateEvent("OnEnemyDeathComplete", LastFrameTime(deathSprites.Count)) });

        Dictionary<string, AnimationClip> optionalClips = new Dictionary<string, AnimationClip>();
        AddOptionalClip(spec, optionalClips, "Idle", "_idle.png");
        AddOptionalClip(spec, optionalClips, "Hurt", "_hurt.png");
        AddOptionalClip(spec, optionalClips, "Sneer", "_sneer.png");

        AnimatorController controller = CreateOrUpdateController(spec, run, attacks, death, optionalClips);
        BossIntroData bossIntroData = CreateOrUpdateBossIntroData(spec);
        BossTowerDestructionAbilityData towerDestructionAbility = CreateOrUpdateTowerDestructionAbility(spec);
        GameObject projectilePrefab = spec.IsRanged ? CreateProjectilePrefab(spec) : null;
        GameObject enemyPrefab = CreateEnemyPrefab(spec, controller, run, attacks);
        ConfigureEnemyData(spec, enemyPrefab, projectilePrefab, bossIntroData, towerDestructionAbility);
    }

    private static void AddOptionalClip(
        MonsterSpec spec,
        IDictionary<string, AnimationClip> clips,
        string stateName,
        string sourceSuffix)
    {
        string sourcePath = spec.SourceFolder + "/" + spec.SourceStem + sourceSuffix;
        if (File.Exists(sourcePath) == false)
        {
            return;
        }

        clips[stateName] = CreateOrUpdateClip(
            spec.AnimationFolder + "/" + spec.DisplayName + " " + stateName + ".anim",
            LoadSprites(sourcePath),
            false,
            Array.Empty<AnimationEvent>());
    }

    private static AnimationClip CreateOrUpdateClip(
        string path,
        IList<Sprite> sprites,
        bool loop,
        AnimationEvent[] events)
    {
        if (sprites == null || sprites.Count == 0)
        {
            throw new InvalidOperationException($"Cannot create animation without sliced sprites: {path}");
        }

        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (clip == null)
        {
            clip = new AnimationClip();
            AssetDatabase.CreateAsset(clip, path);
        }

        clip.name = Path.GetFileNameWithoutExtension(path);
        clip.frameRate = FrameRate;

        EditorCurveBinding[] existingBindings = AnimationUtility.GetObjectReferenceCurveBindings(clip);
        for (int i = 0; i < existingBindings.Length; i++)
        {
            AnimationUtility.SetObjectReferenceCurve(clip, existingBindings[i], null);
        }

        ObjectReferenceKeyframe[] keyframes = new ObjectReferenceKeyframe[sprites.Count];
        for (int i = 0; i < sprites.Count; i++)
        {
            keyframes[i] = new ObjectReferenceKeyframe
            {
                time = i / FrameRate,
                value = sprites[i]
            };
        }

        EditorCurveBinding spriteBinding = new EditorCurveBinding
        {
            path = string.Empty,
            type = typeof(SpriteRenderer),
            propertyName = "m_Sprite"
        };
        AnimationUtility.SetObjectReferenceCurve(clip, spriteBinding, keyframes);
        AnimationUtility.SetAnimationEvents(clip, events ?? Array.Empty<AnimationEvent>());

        SerializedObject serializedClip = new SerializedObject(clip);
        SerializedProperty loopProperty = serializedClip.FindProperty("m_AnimationClipSettings.m_LoopTime");
        if (loopProperty != null)
        {
            loopProperty.boolValue = loop;
            serializedClip.ApplyModifiedPropertiesWithoutUndo();
        }

        EditorUtility.SetDirty(clip);
        return clip;
    }

    private static AnimatorController CreateOrUpdateController(
        MonsterSpec spec,
        AnimationClip run,
        IList<AnimationClip> attacks,
        AnimationClip death,
        IDictionary<string, AnimationClip> optionalClips)
    {
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(spec.ControllerPath);
        if (controller == null)
        {
            controller = AnimatorController.CreateAnimatorControllerAtPath(spec.ControllerPath);
        }

        while (controller.parameters.Length > 0)
        {
            controller.RemoveParameter(0);
        }

        controller.AddParameter(EnemyAnimation.AttackTriggerName, AnimatorControllerParameterType.Trigger);
        controller.AddParameter(EnemyAnimation.DeathBoolName, AnimatorControllerParameterType.Bool);
        if (attacks.Count > 1)
        {
            controller.AddParameter(EnemyAnimation.AttackVariantParameterName, AnimatorControllerParameterType.Int);
        }

        AnimatorStateMachine stateMachine = controller.layers[0].stateMachine;
        ChildAnimatorState[] oldStates = stateMachine.states;
        for (int i = 0; i < oldStates.Length; i++)
        {
            stateMachine.RemoveState(oldStates[i].state);
        }

        ChildAnimatorStateMachine[] oldStateMachines = stateMachine.stateMachines;
        for (int i = 0; i < oldStateMachines.Length; i++)
        {
            stateMachine.RemoveStateMachine(oldStateMachines[i].stateMachine);
        }

        AnimatorStateTransition[] oldAnyTransitions = stateMachine.anyStateTransitions;
        for (int i = 0; i < oldAnyTransitions.Length; i++)
        {
            stateMachine.RemoveAnyStateTransition(oldAnyTransitions[i]);
        }

        AnimatorTransition[] oldEntryTransitions = stateMachine.entryTransitions;
        for (int i = 0; i < oldEntryTransitions.Length; i++)
        {
            stateMachine.RemoveEntryTransition(oldEntryTransitions[i]);
        }

        AnimatorState runState = stateMachine.AddState(EnemyAnimation.DefaultStateName, new Vector3(220f, 20f));
        runState.motion = run;
        stateMachine.defaultState = runState;

        for (int i = 0; i < attacks.Count; i++)
        {
            string attackStateName = attacks.Count > 1 ? $"Attack{i + 1}" : "Attack";
            AnimatorState attackState = stateMachine.AddState(attackStateName, new Vector3(460f, i * 80f));
            attackState.motion = attacks[i];

            AnimatorStateTransition enterAttack = runState.AddTransition(attackState);
            enterAttack.hasExitTime = false;
            enterAttack.duration = 0f;
            enterAttack.AddCondition(AnimatorConditionMode.If, 0f, EnemyAnimation.AttackTriggerName);
            if (attacks.Count > 1)
            {
                enterAttack.AddCondition(
                    AnimatorConditionMode.Equals,
                    i,
                    EnemyAnimation.AttackVariantParameterName);
            }

            AnimatorStateTransition returnToRun = attackState.AddTransition(runState);
            returnToRun.hasExitTime = true;
            returnToRun.exitTime = 1f;
            returnToRun.duration = 0f;
        }

        AnimatorState deathState = stateMachine.AddState(EnemyAnimation.DeathStateName, new Vector3(220f, 260f));
        deathState.motion = death;
        AnimatorStateTransition enterDeath = stateMachine.AddAnyStateTransition(deathState);
        enterDeath.hasExitTime = false;
        enterDeath.duration = 0f;
        enterDeath.canTransitionToSelf = false;
        enterDeath.AddCondition(AnimatorConditionMode.If, 0f, EnemyAnimation.DeathBoolName);

        int optionalIndex = 0;
        foreach (KeyValuePair<string, AnimationClip> pair in optionalClips)
        {
            AnimatorState optionalState = stateMachine.AddState(pair.Key, new Vector3(-40f, optionalIndex * 80f));
            optionalState.motion = pair.Value;
            optionalIndex++;
        }

        EditorUtility.SetDirty(controller);
        return controller;
    }

    private static GameObject CreateEnemyPrefab(
        MonsterSpec spec,
        RuntimeAnimatorController controller,
        AnimationClip run,
        IList<AnimationClip> attacks)
    {
        List<Sprite> runSprites = GetClipSprites(run);
        GameObject root = new GameObject(spec.AssetStem);
        root.tag = "Enemy";
        int enemyLayer = LayerMask.NameToLayer("Enemy");
        if (enemyLayer >= 0)
        {
            root.layer = enemyLayer;
        }

        SpriteRenderer renderer = root.AddComponent<SpriteRenderer>();
        renderer.sprite = runSprites[0];
        renderer.flipX = true;
        renderer.sortingOrder = 3;

        Animator animator = root.AddComponent<Animator>();
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;

        root.AddComponent<Movement2D>();
        root.AddComponent<EnemyHp>();
        root.AddComponent<Enemy>();
        EnemyAnimation enemyAnimation = root.AddComponent<EnemyAnimation>();
        root.AddComponent<EnemyBaseAttack>();
        root.AddComponent<EnemyDeathHandler>();
        if (spec.IsRanged)
        {
            root.AddComponent<EnemyRangedBaseAttack>();
        }
        if (spec.Boss != null)
        {
            root.AddComponent<BossTowerDestructionAbility>();
        }

        CircleCollider2D collider = root.AddComponent<CircleCollider2D>();
        collider.isTrigger = true;
        collider.radius = 0.25f;

        SerializedObject animationObject = new SerializedObject(enemyAnimation);
        animationObject.FindProperty("animator").objectReferenceValue = animator;
        SerializedProperty attackClips = animationObject.FindProperty("attackClips");
        attackClips.arraySize = attacks.Count;
        for (int i = 0; i < attacks.Count; i++)
        {
            attackClips.GetArrayElementAtIndex(i).objectReferenceValue = attacks[i];
        }
        animationObject.ApplyModifiedPropertiesWithoutUndo();

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, spec.EnemyPrefabPath);
        UnityEngine.Object.DestroyImmediate(root);
        return prefab;
    }

    private static GameObject CreateProjectilePrefab(MonsterSpec spec)
    {
        string sourcePath = spec.SourceFolder + "/ProjectTile.png";
        Sprite projectileSprite = LoadPrimarySprite(sourcePath);
        if (projectileSprite == null)
        {
            throw new InvalidOperationException($"Ranged monster is missing ProjectTile sprite: {sourcePath}");
        }

        GameObject root = new GameObject(spec.AssetStem + " Projectile");
        SpriteRenderer renderer = root.AddComponent<SpriteRenderer>();
        renderer.sprite = projectileSprite;
        renderer.sortingOrder = 4;
        root.AddComponent<WizardProjectile>();

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, spec.ProjectilePrefabPath);
        UnityEngine.Object.DestroyImmediate(root);
        return prefab;
    }

    private static void MigrateWizardTowerDestructionRange()
    {
        EnemyData wizardEnemyData = AssetDatabase.LoadAssetAtPath<EnemyData>(WizardEnemyDataPath);
        BossTowerDestructionAbilityData wizardAbility =
            AssetDatabase.LoadAssetAtPath<BossTowerDestructionAbilityData>(WizardTowerDestructionPath);
        if (wizardEnemyData == null || wizardAbility == null)
        {
            throw new InvalidOperationException("Wizard Boss EnemyData or tower-destruction profile is missing.");
        }

        SerializedObject serialized = new SerializedObject(wizardAbility);
        SetFloat(serialized, "attackRange", wizardEnemyData.RangedAttackRange);
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(wizardAbility);
    }

    private static BossIntroData CreateOrUpdateBossIntroData(MonsterSpec spec)
    {
        if (spec.Boss == null)
        {
            return null;
        }

        BossIntroData wizardStyle = AssetDatabase.LoadAssetAtPath<BossIntroData>(WizardBossIntroPath);
        if (wizardStyle == null)
        {
            throw new InvalidOperationException($"Wizard Boss intro style is missing: {WizardBossIntroPath}");
        }

        Sprite bossSprite = LoadPrimarySprite(spec.Boss.IntroSpritePath);
        if (bossSprite == null)
        {
            throw new InvalidOperationException($"Boss intro sprite is missing: {spec.Boss.IntroSpritePath}");
        }

        BossIntroData data = AssetDatabase.LoadAssetAtPath<BossIntroData>(spec.Boss.IntroDataPath);
        if (data == null)
        {
            data = ScriptableObject.CreateInstance<BossIntroData>();
            AssetDatabase.CreateAsset(data, spec.Boss.IntroDataPath);
        }

        SerializedObject serialized = new SerializedObject(data);
        SetString(serialized, "bossId", spec.Boss.Id);
        SetString(serialized, "bossTitle", spec.Boss.Title);
        SetString(serialized, "bossName", spec.Boss.Name);
        SetObject(serialized, "bossSprite", bossSprite);
        SetColor(serialized, "backgroundColor", wizardStyle.BackgroundColor);
        SetColor(serialized, "bannerColor", wizardStyle.BannerColor);
        SetColor(serialized, "titleColor", wizardStyle.TitleColor);
        SetColor(serialized, "nameColor", wizardStyle.NameColor);
        SetBool(serialized, "hasIntroSound", wizardStyle.HasIntroSound);
        SetInt(serialized, "introSoundId", (int)wizardStyle.IntroSoundId);
        SetFloat(serialized, "displayDuration", wizardStyle.DisplayDuration);
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(data);
        return data;
    }

    private static BossTowerDestructionAbilityData CreateOrUpdateTowerDestructionAbility(MonsterSpec spec)
    {
        if (spec.Boss == null)
        {
            return null;
        }

        BossTowerDestructionAbilityData wizardProfile =
            AssetDatabase.LoadAssetAtPath<BossTowerDestructionAbilityData>(WizardTowerDestructionPath);
        if (wizardProfile == null)
        {
            throw new InvalidOperationException($"Wizard Boss tower-destruction profile is missing: {WizardTowerDestructionPath}");
        }

        BossTowerDestructionAbilityData data =
            AssetDatabase.LoadAssetAtPath<BossTowerDestructionAbilityData>(spec.Boss.AbilityDataPath);
        if (data == null)
        {
            data = ScriptableObject.CreateInstance<BossTowerDestructionAbilityData>();
            AssetDatabase.CreateAsset(data, spec.Boss.AbilityDataPath);
        }

        SerializedObject serialized = new SerializedObject(data);
        SetBool(serialized, "abilityEnabled", wizardProfile.AbilityEnabled);
        SetFloat(serialized, "cooldown", wizardProfile.Cooldown);
        SetFloat(serialized, "firstCastDelay", wizardProfile.FirstCastDelay);
        SetFloat(serialized, "castDelay", wizardProfile.CastDelay);
        SetFloat(serialized, "impactDelay", wizardProfile.ImpactDelay);
        SetFloat(serialized, "attackRange", wizardProfile.AttackRange);
        SetObject(serialized, "lightningVfxPrefab", wizardProfile.LightningVfxPrefab);
        SetInt(serialized, "soundId", (int)wizardProfile.SoundId);
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(data);
        return data;
    }

    private static void ConfigureEnemyData(
        MonsterSpec spec,
        GameObject enemyPrefab,
        GameObject projectilePrefab,
        BossIntroData bossIntroData,
        BossTowerDestructionAbilityData towerDestructionAbility)
    {
        EnemyData data = AssetDatabase.LoadAssetAtPath<EnemyData>(spec.EnemyDataPath);
        if (data == null)
        {
            data = ScriptableObject.CreateInstance<EnemyData>();
            AssetDatabase.CreateAsset(data, spec.EnemyDataPath);
        }

        SerializedObject serialized = new SerializedObject(data);
        SetString(serialized, "enemyName", spec.DisplayName);
        SetInt(serialized, "monsterType", (int)spec.MonsterType);
        SetObject(serialized, "enemyPrefab", enemyPrefab);
        SetBool(serialized, "usesRangedSoldierAttack", spec.IsRanged);
        SetObject(serialized, "rangedProjectilePrefab", projectilePrefab);
        SetObject(serialized, "rangedImpactEffectPrefab", null);
        SetFloat(serialized, "rangedImpactEffectSize", 1f);
        SetFloat(serialized, "rangedExplosionRadius", 0f);
        SetInt(serialized, "rangedExplosionMaxTargets", 1);
        SetBool(serialized, "providesMoveSpeedSupport", false);
        SetObject(serialized, "bossIntroData", bossIntroData);
        SetObject(serialized, "towerDestructionAbility", towerDestructionAbility);
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(data);
    }

    private static int ValidateMonster(MonsterSpec spec)
    {
        int errors = ValidateSourceSpritePivots(spec);
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(spec.ControllerPath);
        EnemyData data = AssetDatabase.LoadAssetAtPath<EnemyData>(spec.EnemyDataPath);
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(spec.EnemyPrefabPath);

        errors += Require(controller != null, $"Missing Animator Controller: {spec.ControllerPath}");
        errors += Require(data != null, $"Missing EnemyData: {spec.EnemyDataPath}");
        errors += Require(prefab != null, $"Missing enemy prefab: {spec.EnemyPrefabPath}");
        if (controller == null || data == null || prefab == null)
        {
            return errors;
        }

        errors += Require((int)data.MonsterType == (int)spec.MonsterType,
            $"{spec.DisplayName} EnemyData has the wrong MonsterType.");
        errors += Require(data.EnemyPrefab == prefab,
            $"{spec.DisplayName} EnemyData does not reference its prefab.");
        errors += Require(data.UsesRangedSoldierAttack == spec.IsRanged,
            $"{spec.DisplayName} ranged flag is incorrect.");

        Sprite expectedProjectileSprite = spec.IsRanged
            ? LoadPrimarySprite(spec.SourceFolder + "/ProjectTile.png")
            : null;
        if (spec.IsRanged)
        {
            errors += Require(data.RangedProjectilePrefab != null,
                $"{spec.DisplayName} is missing its projectile prefab.");
            if (data.RangedProjectilePrefab != null)
            {
                SpriteRenderer projectileRenderer = data.RangedProjectilePrefab.GetComponent<SpriteRenderer>();
                errors += Require(data.RangedProjectilePrefab.GetComponent<WizardProjectile>() != null &&
                                  projectileRenderer != null &&
                                  projectileRenderer.sprite == expectedProjectileSprite,
                    $"{spec.DisplayName} projectile does not use its ProjectTile sprite and shared WizardProjectile.");
            }
            errors += Require(data.RangedExplosionRadius <= 0f && data.RangedExplosionMaxTargets == 1 &&
                              data.RangedImpactEffectPrefab == null,
                $"{spec.DisplayName} projectile is not configured as plain single-target damage.");
        }
        else
        {
            errors += Require(data.RangedProjectilePrefab == null,
                $"{spec.DisplayName} is melee but has a ranged projectile.");
        }

        Animator animator = prefab.GetComponent<Animator>();
        SpriteRenderer renderer = prefab.GetComponent<SpriteRenderer>();
        EnemyAnimation enemyAnimation = prefab.GetComponent<EnemyAnimation>();
        errors += Require(prefab.GetComponent<Enemy>() != null &&
                          prefab.GetComponent<EnemyHp>() != null &&
                          prefab.GetComponent<Movement2D>() != null &&
                          prefab.GetComponent<EnemyBaseAttack>() != null &&
                          prefab.GetComponent<EnemyDeathHandler>() != null &&
                          animator != null && renderer != null && enemyAnimation != null,
            $"{spec.DisplayName} prefab is missing a required common enemy component.");
        errors += Require(animator != null && animator.runtimeAnimatorController == controller,
            $"{spec.DisplayName} prefab Animator Controller is incorrect.");
        errors += Require(renderer != null && renderer.sprite != null,
            $"{spec.DisplayName} prefab SpriteRenderer is unassigned.");
        errors += Require((prefab.GetComponent<EnemyRangedBaseAttack>() != null) == spec.IsRanged,
            $"{spec.DisplayName} prefab ranged attack component classification is incorrect.");

        if (enemyAnimation != null)
        {
            SerializedProperty attackClips = new SerializedObject(enemyAnimation).FindProperty("attackClips");
            errors += Require(attackClips != null && attackClips.arraySize == spec.AttackSheets.Length,
                $"{spec.DisplayName} EnemyAnimation attack clip array is incomplete.");
        }

        errors += ValidateController(spec, controller);
        errors += ValidateClip(spec.RunClipPath, true, null, null);
        for (int i = 0; i < spec.AttackSheets.Length; i++)
        {
            errors += ValidateClip(
                spec.GetAttackClipPath(i),
                false,
                "OnEnemyAttackHit",
                "OnEnemyAttackComplete");
        }
        errors += ValidateClip(spec.DeathClipPath, false, "OnEnemyDeathComplete", null);
        return errors;
    }

    private static void ConfigureSourceSpritePivots(MonsterSpec spec)
    {
        string[] texturePaths = GetSourceTexturePaths(spec);
        SpriteDataProviderFactories factories = new SpriteDataProviderFactories();
        factories.Init();

        for (int i = 0; i < texturePaths.Length; i++)
        {
            string path = texturePaths[i];
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null || importer.textureType != TextureImporterType.Sprite)
            {
                continue;
            }

            bool changed = false;
            ISpriteEditorDataProvider provider = factories.GetSpriteEditorDataProviderFromObject(importer);
            provider.InitSpriteEditorDataProvider();
            SpriteRect[] rects = provider.GetSpriteRects();
            for (int j = 0; j < rects.Length; j++)
            {
                if (rects[j].alignment == SpriteAlignment.Custom &&
                    Approximately(rects[j].pivot, SourceSpritePivot))
                {
                    continue;
                }

                rects[j].alignment = SpriteAlignment.Custom;
                rects[j].pivot = SourceSpritePivot;
                changed = true;
            }

            if (changed)
            {
                provider.SetSpriteRects(rects);
                provider.Apply();
            }

            if (changed)
            {
                importer.SaveAndReimport();
            }
        }
    }

    private static int ValidateSourceSpritePivots(MonsterSpec spec)
    {
        int errors = 0;
        string[] texturePaths = GetSourceTexturePaths(spec);
        SpriteDataProviderFactories factories = new SpriteDataProviderFactories();
        factories.Init();

        for (int i = 0; i < texturePaths.Length; i++)
        {
            string path = texturePaths[i];
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null || importer.textureType != TextureImporterType.Sprite)
            {
                errors += Require(false, $"Source sprite importer is missing: {path}");
                continue;
            }

            ISpriteEditorDataProvider provider = factories.GetSpriteEditorDataProviderFromObject(importer);
            provider.InitSpriteEditorDataProvider();
            SpriteRect[] rects = provider.GetSpriteRects();
            errors += Require(rects.Length > 0, $"Source sprite has no slices: {path}");
            for (int j = 0; j < rects.Length; j++)
            {
                errors += Require(
                    rects[j].alignment == SpriteAlignment.Custom &&
                    Approximately(rects[j].pivot, SourceSpritePivot),
                    $"{path} slice {rects[j].name} pivot is not (0.5, 0.1).");
            }
        }

        return errors;
    }

    private static string[] GetSourceTexturePaths(MonsterSpec spec)
    {
        string[] files = Directory.GetFiles(spec.SourceFolder, "*.png", SearchOption.TopDirectoryOnly);
        for (int i = 0; i < files.Length; i++)
        {
            files[i] = files[i].Replace('\\', '/');
        }
        Array.Sort(files, StringComparer.OrdinalIgnoreCase);
        return files;
    }

    private static bool Approximately(Vector2 left, Vector2 right)
    {
        return Mathf.Abs(left.x - right.x) <= 0.0001f &&
               Mathf.Abs(left.y - right.y) <= 0.0001f;
    }

    private static int ValidateController(MonsterSpec spec, AnimatorController controller)
    {
        int errors = 0;
        Dictionary<string, AnimatorControllerParameterType> parameters = new Dictionary<string, AnimatorControllerParameterType>();
        AnimatorControllerParameter[] controllerParameters = controller.parameters;
        for (int i = 0; i < controllerParameters.Length; i++)
        {
            parameters[controllerParameters[i].name] = controllerParameters[i].type;
        }

        errors += Require(parameters.TryGetValue(EnemyAnimation.AttackTriggerName, out AnimatorControllerParameterType attackType) &&
                          attackType == AnimatorControllerParameterType.Trigger,
            $"{spec.DisplayName} controller is missing IsAttack Trigger.");
        errors += Require(parameters.TryGetValue(EnemyAnimation.DeathBoolName, out AnimatorControllerParameterType deathType) &&
                          deathType == AnimatorControllerParameterType.Bool,
            $"{spec.DisplayName} controller is missing IsDeath Bool.");
        bool hasVariant = parameters.TryGetValue(EnemyAnimation.AttackVariantParameterName, out AnimatorControllerParameterType variantType) &&
                          variantType == AnimatorControllerParameterType.Int;
        errors += Require(hasVariant == (spec.AttackSheets.Length > 1),
            $"{spec.DisplayName} controller AttackVariant parameter classification is incorrect.");

        AnimatorStateMachine stateMachine = controller.layers[0].stateMachine;
        errors += Require(stateMachine.defaultState != null && stateMachine.defaultState.name == EnemyAnimation.DefaultStateName,
            $"{spec.DisplayName} controller default state is not Run.");
        AnimatorState run = FindState(stateMachine, EnemyAnimation.DefaultStateName);
        AnimatorState death = FindState(stateMachine, EnemyAnimation.DeathStateName);
        errors += Require(run != null && death != null,
            $"{spec.DisplayName} controller is missing Run or Death state.");
        if (run == null || death == null)
        {
            return errors;
        }

        int validAttackTransitions = 0;
        for (int i = 0; i < spec.AttackSheets.Length; i++)
        {
            string stateName = spec.AttackSheets.Length > 1 ? $"Attack{i + 1}" : "Attack";
            AnimatorState attack = FindState(stateMachine, stateName);
            errors += Require(attack != null && attack.motion is AnimationClip,
                $"{spec.DisplayName} controller is missing {stateName}.");
            if (attack == null)
            {
                continue;
            }

            if (HasAttackTransition(run, attack, i, spec.AttackSheets.Length > 1))
            {
                validAttackTransitions++;
            }
            errors += Require(HasExitTransition(attack, run),
                $"{spec.DisplayName} {stateName} does not return to Run with Exit Time.");
        }

        errors += Require(validAttackTransitions == spec.AttackSheets.Length,
            $"{spec.DisplayName} Run attack transitions or conditions are incomplete.");
        errors += Require(HasDeathTransition(stateMachine, death),
            $"{spec.DisplayName} controller is missing Any State -> Death on IsDeath.");
        return errors;
    }

    private static int ValidateClip(string path, bool expectedLoop, string requiredEventA, string requiredEventB)
    {
        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        int errors = Require(clip != null, $"Missing animation clip: {path}");
        if (clip == null)
        {
            return errors;
        }

        SerializedProperty loopProperty = new SerializedObject(clip).FindProperty("m_AnimationClipSettings.m_LoopTime");
        errors += Require(loopProperty != null && loopProperty.boolValue == expectedLoop,
            $"Animation loop flag is incorrect: {path}");

        AnimationEvent[] events = AnimationUtility.GetAnimationEvents(clip);
        if (requiredEventA != null)
        {
            errors += Require(CountEvents(events, requiredEventA) == 1,
                $"{path} must contain exactly one {requiredEventA} event.");
        }
        if (requiredEventB != null)
        {
            errors += Require(CountEvents(events, requiredEventB) == 1,
                $"{path} must contain exactly one {requiredEventB} event.");
        }

        return errors;
    }

    private static bool HasAttackTransition(AnimatorState run, AnimatorState attack, int variant, bool usesVariant)
    {
        AnimatorStateTransition[] transitions = run.transitions;
        for (int i = 0; i < transitions.Length; i++)
        {
            AnimatorStateTransition transition = transitions[i];
            if (transition.destinationState != attack || transition.hasExitTime)
            {
                continue;
            }

            bool hasTrigger = false;
            bool hasVariant = usesVariant == false;
            AnimatorCondition[] conditions = transition.conditions;
            for (int j = 0; j < conditions.Length; j++)
            {
                AnimatorCondition condition = conditions[j];
                if (condition.parameter == EnemyAnimation.AttackTriggerName &&
                    condition.mode == AnimatorConditionMode.If)
                {
                    hasTrigger = true;
                }
                else if (usesVariant &&
                         condition.parameter == EnemyAnimation.AttackVariantParameterName &&
                         condition.mode == AnimatorConditionMode.Equals &&
                         Mathf.Approximately(condition.threshold, variant))
                {
                    hasVariant = true;
                }
            }

            if (hasTrigger && hasVariant)
            {
                return true;
            }
        }

        return false;
    }

    private static bool HasExitTransition(AnimatorState from, AnimatorState to)
    {
        AnimatorStateTransition[] transitions = from.transitions;
        for (int i = 0; i < transitions.Length; i++)
        {
            if (transitions[i].destinationState == to && transitions[i].hasExitTime)
            {
                return true;
            }
        }
        return false;
    }

    private static bool HasDeathTransition(AnimatorStateMachine stateMachine, AnimatorState death)
    {
        AnimatorStateTransition[] transitions = stateMachine.anyStateTransitions;
        for (int i = 0; i < transitions.Length; i++)
        {
            AnimatorStateTransition transition = transitions[i];
            if (transition.destinationState != death || transition.hasExitTime)
            {
                continue;
            }

            AnimatorCondition[] conditions = transition.conditions;
            for (int j = 0; j < conditions.Length; j++)
            {
                if (conditions[j].parameter == EnemyAnimation.DeathBoolName &&
                    conditions[j].mode == AnimatorConditionMode.If)
                {
                    return true;
                }
            }
        }
        return false;
    }

    private static AnimatorState FindState(AnimatorStateMachine stateMachine, string stateName)
    {
        ChildAnimatorState[] states = stateMachine.states;
        for (int i = 0; i < states.Length; i++)
        {
            if (states[i].state != null && states[i].state.name == stateName)
            {
                return states[i].state;
            }
        }
        return null;
    }

    private static int CountEvents(AnimationEvent[] events, string functionName)
    {
        int count = 0;
        for (int i = 0; i < events.Length; i++)
        {
            if (events[i].functionName == functionName)
            {
                count++;
            }
        }
        return count;
    }

    private static List<Sprite> LoadSprites(string path)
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

        sprites.Sort((left, right) => GetFrameIndex(left.name).CompareTo(GetFrameIndex(right.name)));
        if (sprites.Count == 0)
        {
            throw new InvalidOperationException($"No sliced sprites found at {path}.");
        }
        return sprites;
    }

    private static Sprite LoadPrimarySprite(string path)
    {
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite != null)
        {
            return sprite;
        }

        List<Sprite> sprites = LoadSprites(path);
        return sprites.Count > 0 ? sprites[0] : null;
    }

    private static List<Sprite> GetClipSprites(AnimationClip clip)
    {
        EditorCurveBinding[] bindings = AnimationUtility.GetObjectReferenceCurveBindings(clip);
        for (int i = 0; i < bindings.Length; i++)
        {
            if (bindings[i].type != typeof(SpriteRenderer) || bindings[i].propertyName != "m_Sprite")
            {
                continue;
            }

            ObjectReferenceKeyframe[] frames = AnimationUtility.GetObjectReferenceCurve(clip, bindings[i]);
            List<Sprite> sprites = new List<Sprite>();
            for (int j = 0; j < frames.Length; j++)
            {
                if (frames[j].value is Sprite sprite)
                {
                    sprites.Add(sprite);
                }
            }
            return sprites;
        }

        return new List<Sprite>();
    }

    private static int GetFrameIndex(string spriteName)
    {
        int separator = spriteName.LastIndexOf('_');
        if (separator >= 0 && separator < spriteName.Length - 1 &&
            int.TryParse(spriteName.Substring(separator + 1), out int index))
        {
            return index;
        }
        return 0;
    }

    private static AnimationEvent CreateEvent(string functionName, float time)
    {
        return new AnimationEvent
        {
            functionName = functionName,
            time = Mathf.Max(0f, time)
        };
    }

    private static float LastFrameTime(int frameCount)
    {
        return Mathf.Max(0f, frameCount - 1) / FrameRate;
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
        {
            return;
        }

        string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
        string folderName = Path.GetFileName(path);
        if (string.IsNullOrWhiteSpace(parent) || string.IsNullOrWhiteSpace(folderName))
        {
            throw new InvalidOperationException($"Invalid Unity folder path: {path}");
        }

        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, folderName);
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

    private static void SetBool(SerializedObject serialized, string propertyName, bool value)
    {
        SerializedProperty property = serialized.FindProperty(propertyName);
        if (property != null)
        {
            property.boolValue = value;
        }
    }

    private static void SetColor(SerializedObject serialized, string propertyName, Color value)
    {
        SerializedProperty property = serialized.FindProperty(propertyName);
        if (property != null)
        {
            property.colorValue = value;
        }
    }

    private sealed class MonsterSpec
    {
        public MonsterSpec(
            string displayName,
            MonsterType monsterType,
            string sourceFolder,
            string sourceStem,
            string animationFolder,
            bool isRanged,
            string[] attackSheets,
            int[] attackHitFrames,
            BossSpec boss = null)
        {
            DisplayName = displayName;
            MonsterType = monsterType;
            SourceFolder = sourceFolder;
            SourceStem = sourceStem;
            AnimationFolder = animationFolder;
            IsRanged = isRanged;
            AttackSheets = attackSheets;
            AttackHitFrames = attackHitFrames;
            Boss = boss;
            AssetStem = monsterType.ToString();
        }

        public string DisplayName { get; }
        public MonsterType MonsterType { get; }
        public string SourceFolder { get; }
        public string SourceStem { get; }
        public string AnimationFolder { get; }
        public bool IsRanged { get; }
        public string[] AttackSheets { get; }
        public int[] AttackHitFrames { get; }
        public BossSpec Boss { get; }
        public string AssetStem { get; }
        public string ControllerPath => AnimationFolder + "/" + AssetStem + ".controller";
        public string RunClipPath => AnimationFolder + "/" + DisplayName + " Run.anim";
        public string DeathClipPath => AnimationFolder + "/" + DisplayName + " Death.anim";
        public string EnemyPrefabPath => EnemyPrefabFolder + "/" + AssetStem + ".prefab";
        public string ProjectilePrefabPath => EnemyPrefabFolder + "/" + AssetStem + " Projectile.prefab";
        public string EnemyDataPath => EnemyDataFolder + "/" + DisplayName + " Enemy Data.asset";

        public string GetAttackClipPath(int index)
        {
            string suffix = AttackSheets.Length > 1 ? $"Attack{index + 1}" : "Attack";
            return AnimationFolder + "/" + DisplayName + " " + suffix + ".anim";
        }
    }

    private sealed class BossSpec
    {
        public BossSpec(
            string id,
            string title,
            string name,
            string introSpritePath,
            string introDataPath,
            string abilityDataPath)
        {
            Id = id;
            Title = title;
            Name = name;
            IntroSpritePath = introSpritePath;
            IntroDataPath = introDataPath;
            AbilityDataPath = abilityDataPath;
        }

        public string Id { get; }
        public string Title { get; }
        public string Name { get; }
        public string IntroSpritePath { get; }
        public string IntroDataPath { get; }
        public string AbilityDataPath { get; }
    }
}
