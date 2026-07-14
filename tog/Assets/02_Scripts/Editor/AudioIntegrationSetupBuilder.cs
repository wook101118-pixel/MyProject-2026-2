#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class AudioIntegrationSetupBuilder
{
    private const string CatalogPath = "Assets/08_SO/Audio/Default Sound Catalog.asset";
    private const string AudioPrefabPath = "Assets/05_Prefabs/Audio/GameAudioService.prefab";
    private const string CompleteUiSfxRoot = "Assets/10_Sounds/CelerisLab/CompleteUISFX/";
    private const string StageBgmPath = "Assets/02_Scripts/11_Audio/Sounds/BGM/Tower of Guardians First Stage BGM-2026-06-14.wav";
    private const string EndingBgmPath = "Assets/10_Sounds/Tower of Guardians Ending BGM-2026-06-21 (2).wav";
    private const string ArrowAttackPath = "Assets/10_Sounds/Free Fantasy SFX Pack By TomMusic/Free Fantasy SFX Pack By TomMusic/OGG Files/SFX/Attacks/Bow Attacks Hits and Blocks/Bow Attack 1.ogg";
    private const string MagicAttackPath = "Assets/10_Sounds/Free Fantasy SFX Pack By TomMusic/Free Fantasy SFX Pack By TomMusic/OGG Files/SFX/Spells/Fireball 1.ogg";

    private static readonly string[] ScenePaths =
    {
        "Assets/01_Scenes/MainMenu.unity",
        "Assets/01_Scenes/StageSelectScene.unity",
        "Assets/01_Scenes/FirstStage.unity",
        "Assets/01_Scenes/TutorialStage.unity",
        "Assets/01_Scenes/Ending.unity"
    };

    private static readonly Dictionary<SoundId, string> ClipPaths = new Dictionary<SoundId, string>
    {
        { SoundId.StageBGM, StageBgmPath },
        { SoundId.VictoryMusic, null },
        { SoundId.DefeatMusic, null },
        { SoundId.UIHover, CompleteUiSfxRoot + "basic_interactions_and_navigation/navigation_04.wav" },
        { SoundId.UIClick, CompleteUiSfxRoot + "basic_interactions_and_navigation/button_click_03.wav" },
        { SoundId.UICancel, CompleteUiSfxRoot + "basic_interactions_and_navigation/menu_close_03.wav" },
        { SoundId.UIError, CompleteUiSfxRoot + "negative_feedback_and_warnings/error_message_03.wav" },
        { SoundId.Pause, CompleteUiSfxRoot + "basic_interactions_and_navigation/menu_open_fast_02.wav" },
        { SoundId.Resume, CompleteUiSfxRoot + "basic_interactions_and_navigation/menu_close_01.wav" },
        { SoundId.WaveReady, CompleteUiSfxRoot + "social_and_communication/notification_06.wav" },
        { SoundId.WaveStart, CompleteUiSfxRoot + "basic_interactions_and_navigation/game_state_change_12.wav" },
        { SoundId.WaveClear, CompleteUiSfxRoot + "positive_feedback_and_success/objective_reached_02.wav" },
        { SoundId.LastWaveWarning, CompleteUiSfxRoot + "negative_feedback_and_warnings/warning_pop_up_01.wav" },
        { SoundId.TowerSelect, CompleteUiSfxRoot + "basic_interactions_and_navigation/selection_03.wav" },
        { SoundId.TowerPlace, CompleteUiSfxRoot + "basic_interactions_and_navigation/buttons/wooden_button/wooden_button_02.wav" },
        { SoundId.TowerUpgrade, CompleteUiSfxRoot + "crafting_and_upgrading/upgrade_applied_14.wav" },
        { SoundId.TowerSell, CompleteUiSfxRoot + "shop_and_economy/item_sold_02.wav" },
        { SoundId.TowerAttackArrow, ArrowAttackPath },
        { SoundId.TowerAttackMagic, MagicAttackPath },
        { SoundId.TowerAttackCannon, CompleteUiSfxRoot + "basic_interactions_and_navigation/buttons/heavy_mechanical_button/heavy_mechanical_button_07.wav" },
        { SoundId.EnemySpawn, CompleteUiSfxRoot + "miscellaneous_and_unique_ui/debuff_applied_deep_01.wav" },
        { SoundId.EnemyHit, CompleteUiSfxRoot + "basic_interactions_and_navigation/buttons/metallic_button/metallic_button_07.wav" },
        { SoundId.EnemyDeath, CompleteUiSfxRoot + "miscellaneous_and_unique_ui/debuff_applied_07.wav" },
        { SoundId.EnemyReachBase, CompleteUiSfxRoot + "negative_feedback_and_warnings/warning_pop_up_03.wav" },
        { SoundId.GoldGain, CompleteUiSfxRoot + "positive_feedback_and_success/currency_gained.wav" },
        { SoundId.GoldSpend, CompleteUiSfxRoot + "shop_and_economy/transaction_complete.wav" },
        { SoundId.Water, CompleteUiSfxRoot + "basic_interactions_and_navigation/buttons/liquid_button/liquid_button_04.wav" },
        { SoundId.Wind, CompleteUiSfxRoot + "basic_interactions_and_navigation/menu_open_fast_05.wav" },
        { SoundId.TowerDeselect, CompleteUiSfxRoot + "basic_interactions_and_navigation/menu_close_02.wav" },
        { SoundId.InvalidTowerPlacement, CompleteUiSfxRoot + "negative_feedback_and_warnings/action_failed_02.wav" },
        { SoundId.GameSpeedChanged, CompleteUiSfxRoot + "basic_interactions_and_navigation/toggle_switch_04.wav" },
        { SoundId.SkillSelect, CompleteUiSfxRoot + "basic_interactions_and_navigation/buttons/magic_button/magic_button_02.wav" },
        { SoundId.SkillUse, CompleteUiSfxRoot + "basic_interactions_and_navigation/buttons/magic_button/magic_button_06.wav" },
        { SoundId.SkillUnavailable, CompleteUiSfxRoot + "negative_feedback_and_warnings/access_denied_03.wav" },
        { SoundId.BossIntroStart, CompleteUiSfxRoot + "basic_interactions_and_navigation/dramatic_button_05.wav" },
        { SoundId.BossIntroEnd, CompleteUiSfxRoot + "positive_feedback_and_success/objective_reached_01.wav" },
        { SoundId.EndingBGM, EndingBgmPath }
    };

    private static readonly HashSet<SoundId> PreservedClipIds = new HashSet<SoundId>
    {
        SoundId.StageBGM,
        SoundId.EndingBGM,
        SoundId.TowerAttackArrow,
        SoundId.TowerAttackMagic
    };

    private static readonly Dictionary<SoundId, string> PreservedClipGuids = new Dictionary<SoundId, string>
    {
        { SoundId.StageBGM, "64e66876e53f24748bdb30b406ea4ae4" },
        { SoundId.EndingBGM, "083a83117603af14e91ecde2cca99077" },
        { SoundId.TowerAttackArrow, "cff8cee257ecbdb4f940e0dbd7983dd6" },
        { SoundId.TowerAttackMagic, "1ff407128d69f1f418969a9b2038d7e0" }
    };

    [MenuItem("Tools/Tower of Guardians/Audio/Configure Existing Sound Library")]
    public static void ConfigureProject()
    {
        ConfigureCatalog();
        foreach (string scenePath in ScenePaths)
        {
            ConfigureScene(scenePath);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        ValidateProject();
        Debug.Log("AUDIO_INTEGRATION_SETUP_COMPLETE");
    }

    public static void RunBatch()
    {
        ConfigureProject();
        string firstSignature = CaptureConfiguredAssetsSignature();
        ConfigureProject();
        string secondSignature = CaptureConfiguredAssetsSignature();
        Require(firstSignature == secondSignature, "Audio setup builder changed configured assets on its second consecutive run.");
        Debug.Log("AUDIO_INTEGRATION_BUILDER_IDEMPOTENCE_PASSED");
    }

    public static void ConfigureSceneAudio(string scenePath)
    {
        ConfigureCatalog();
        ConfigureScene(scenePath);
        AssetDatabase.SaveAssets();
    }

    [MenuItem("Tools/Tower of Guardians/Audio/Validate Audio Integration")]
    public static void ValidateProject()
    {
        ValidateCatalog();
        foreach (string scenePath in ScenePaths)
        {
            ValidateScene(scenePath);
        }

        Debug.Log("AUDIO_INTEGRATION_STATIC_VALIDATION_PASSED");
        Debug.Log("COMPLETE_UI_SFX_EDITOR_VALIDATION_PASSED");
    }

    public static string GetExpectedPath(SoundId id)
    {
        return ClipPaths[id];
    }

    public static bool ShouldHaveClip(SoundId id)
    {
        return string.IsNullOrEmpty(ClipPaths[id]) == false;
    }

    public static bool IsCompleteUiSfxTarget(SoundId id)
    {
        return id != SoundId.StageBGM &&
               id != SoundId.VictoryMusic &&
               id != SoundId.DefeatMusic &&
               id != SoundId.EndingBGM &&
               id != SoundId.TowerAttackArrow &&
               id != SoundId.TowerAttackMagic;
    }

    public static SoundGroup GetExpectedGroup(SoundId id)
    {
        return GetGroup(id);
    }

    public static bool ShouldLoop(SoundId id)
    {
        return id == SoundId.StageBGM || id == SoundId.EndingBGM;
    }

    private static void ConfigureCatalog()
    {
        SoundCatalog catalog = AssetDatabase.LoadAssetAtPath<SoundCatalog>(CatalogPath);
        Require(catalog != null, $"Missing sound catalog: {CatalogPath}");
        SerializedObject serialized = new SerializedObject(catalog);
        SerializedProperty entries = serialized.FindProperty("entries");
        Dictionary<SoundId, SerializedProperty> lookup = BuildEntryLookup(entries);

        foreach (SoundId id in Enum.GetValues(typeof(SoundId)))
        {
            SerializedProperty entry = lookup[id];
            if (PreservedClipIds.Contains(id) == false)
            {
                string path = ClipPaths[id];
                AudioClip clip = string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                Require(string.IsNullOrEmpty(path) || clip != null, $"Missing AudioClip: {path}");
                entry.FindPropertyRelative("audioClip").objectReferenceValue = clip;
            }

            ApplyTuning(entry, id);
        }

        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(catalog);
    }

    private static void ApplyTuning(SerializedProperty entry, SoundId id)
    {
        SoundGroup group = GetGroup(id);
        bool world = group == SoundGroup.WorldSFX;
        entry.FindPropertyRelative("group").enumValueIndex = (int)group;
        entry.FindPropertyRelative("volume").floatValue = GetVolume(id);
        entry.FindPropertyRelative("pitch").floatValue = 1f;
        entry.FindPropertyRelative("minimumPitch").floatValue = world ? 0.97f : 1f;
        entry.FindPropertyRelative("maximumPitch").floatValue = world ? 1.03f : 1f;
        entry.FindPropertyRelative("loop").boolValue = ShouldLoop(id);
        entry.FindPropertyRelative("spatialBlend").floatValue = world ? GetSpatialBlend(id) : 0f;
        entry.FindPropertyRelative("minimumDistance").floatValue = world ? 4f : 1f;
        entry.FindPropertyRelative("maximumDistance").floatValue = world ? 42f : 20f;
        entry.FindPropertyRelative("minimumPlayInterval").floatValue = GetMinimumInterval(id);
        entry.FindPropertyRelative("maximumSimultaneousCount").intValue = GetMaximumCount(id);
    }

    private static SoundGroup GetGroup(SoundId id)
    {
        if (id <= SoundId.DefeatMusic || id == SoundId.EndingBGM) return SoundGroup.BGM;
        if (id == SoundId.Water || id == SoundId.Wind) return SoundGroup.Environment;
        if (id == SoundId.WaveReady || id == SoundId.WaveStart || id == SoundId.WaveClear ||
            id == SoundId.LastWaveWarning || id == SoundId.EnemyReachBase ||
            id == SoundId.BossIntroStart || id == SoundId.BossIntroEnd) return SoundGroup.Important;
        if (id == SoundId.TowerPlace || id == SoundId.TowerAttackArrow || id == SoundId.TowerAttackMagic ||
            id == SoundId.TowerAttackCannon || id == SoundId.EnemySpawn || id == SoundId.EnemyHit ||
            id == SoundId.EnemyDeath || id == SoundId.SkillUse) return SoundGroup.WorldSFX;
        return SoundGroup.UI;
    }

    private static float GetVolume(SoundId id)
    {
        switch (id)
        {
            case SoundId.StageBGM: return 0.67f;
            case SoundId.EndingBGM: return 0.7f;
            case SoundId.VictoryMusic:
            case SoundId.DefeatMusic: return 0.85f;
            case SoundId.UIHover:
            case SoundId.TowerDeselect: return 0.45f;
            case SoundId.EnemyHit:
            case SoundId.EnemySpawn: return 0.38f;
            case SoundId.Water: return 0.42f;
            case SoundId.TowerAttackArrow:
            case SoundId.TowerAttackMagic:
            case SoundId.EnemyDeath:
            case SoundId.GoldGain:
            case SoundId.GoldSpend: return 0.48f;
            case SoundId.TowerAttackCannon:
            case SoundId.EnemyReachBase:
            case SoundId.Pause:
            case SoundId.Resume: return 0.58f;
            case SoundId.WaveReady:
            case SoundId.BossIntroStart:
            case SoundId.BossIntroEnd: return 0.66f;
            case SoundId.WaveStart: return 0.7f;
            case SoundId.WaveClear: return 0.68f;
            case SoundId.LastWaveWarning: return 0.58f;
            default: return 0.52f;
        }
    }

    private static float GetSpatialBlend(SoundId id)
    {
        if (id == SoundId.EnemySpawn) return 0.58f;
        if (id == SoundId.TowerPlace) return 0.65f;
        if (id == SoundId.SkillUse || id == SoundId.TowerAttackCannon) return 0.78f;
        return 0.7f;
    }

    private static float GetMinimumInterval(SoundId id)
    {
        switch (id)
        {
            case SoundId.StageBGM:
            case SoundId.VictoryMusic:
            case SoundId.DefeatMusic:
            case SoundId.EndingBGM:
            case SoundId.Water:
            case SoundId.Wind: return 0f;
            case SoundId.UIClick: return 0.04f;
            case SoundId.UIHover:
            case SoundId.UICancel:
            case SoundId.TowerSelect:
            case SoundId.TowerDeselect:
            case SoundId.GoldGain:
            case SoundId.GoldSpend:
            case SoundId.GameSpeedChanged:
            case SoundId.SkillSelect: return 0.08f;
            case SoundId.TowerAttackArrow:
            case SoundId.EnemyHit: return 0.07f;
            case SoundId.TowerAttackMagic: return 0.09f;
            case SoundId.TowerPlace:
            case SoundId.TowerUpgrade:
            case SoundId.TowerSell: return 0.1f;
            case SoundId.EnemyDeath: return 0.11f;
            case SoundId.EnemySpawn:
            case SoundId.UIError:
            case SoundId.InvalidTowerPlacement:
            case SoundId.Pause:
            case SoundId.Resume: return 0.12f;
            case SoundId.SkillUse: return 0.13f;
            case SoundId.SkillUnavailable: return 0.14f;
            case SoundId.TowerAttackCannon: return 0.16f;
            case SoundId.WaveReady:
            case SoundId.WaveStart: return 0.25f;
            case SoundId.WaveClear:
            case SoundId.EnemyReachBase:
            case SoundId.BossIntroEnd: return 0.3f;
            case SoundId.LastWaveWarning: return 0.35f;
            case SoundId.BossIntroStart: return 0.4f;
            default: return 0.1f;
        }
    }

    private static int GetMaximumCount(SoundId id)
    {
        switch (id)
        {
            case SoundId.UIClick:
            case SoundId.GoldGain:
            case SoundId.GoldSpend:
            case SoundId.TowerPlace:
            case SoundId.TowerAttackCannon: return 2;
            case SoundId.TowerAttackArrow:
            case SoundId.TowerAttackMagic:
            case SoundId.EnemySpawn:
            case SoundId.EnemyDeath:
            case SoundId.SkillUse: return 3;
            case SoundId.EnemyHit: return 4;
            default: return 1;
        }
    }

    private static void ConfigureScene(string scenePath)
    {
        Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        GameAudioService audioService = EnsureSingleAudioService(scene);
        WireAudioServiceReferences(scene, audioService);

        if (scenePath.EndsWith("MainMenu.unity", StringComparison.Ordinal))
        {
            AddButtonSounds(scene, audioService, "StartButton");
            AddButtonSounds(scene, audioService, "SettingsButton");
            AddButtonSounds(scene, audioService, "CreditsButton");
            AddButtonSounds(scene, audioService, "ApplyButton");
            AddButtonSounds(scene, audioService, "CancelButton");
            AddButtonSounds(scene, audioService, "DefaultsButton");
            AddButtonSounds(scene, audioService, "CloseButton");
            AddButtonSounds(scene, audioService, "RebindButton");
            AddButtonSounds(scene, audioService, "ResetButton");
        }
        else if (scenePath.EndsWith("StageSelectScene.unity", StringComparison.Ordinal))
        {
            AddButtonSounds(scene, audioService, "BackButton");
            AddButtonSounds(scene, audioService, "FirstStageButton");
            AddButtonSounds(scene, audioService, "SecondStageButton");
        }
        else if (scenePath.EndsWith("TutorialStage.unity", StringComparison.Ordinal))
        {
            AddButtonSounds(scene, audioService, "ContinueButton");
            AddButtonSounds(scene, audioService, "StartGameButton");
            AddButtonSounds(scene, audioService, "StageSelectButton");
        }
        else if (scenePath.EndsWith("Ending.unity", StringComparison.Ordinal))
        {
            AddButtonSounds(scene, audioService, "MainMenuButton");
        }

        EditorSceneManager.MarkSceneDirty(scene);
        Require(EditorSceneManager.SaveScene(scene, scenePath), $"Failed to save scene: {scenePath}");
    }

    private static GameAudioService EnsureSingleAudioService(Scene scene)
    {
        GameAudioService[] services = FindAllInScene<GameAudioService>(scene);
        Require(services.Length <= 1, $"{scene.path} contains {services.Length} GameAudioService components.");
        if (services.Length == 1) return services[0];

        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AudioPrefabPath);
        Require(prefab != null, $"Missing audio prefab: {AudioPrefabPath}");
        GameObject instance = PrefabUtility.InstantiatePrefab(prefab, scene) as GameObject;
        Require(instance != null, $"Could not instantiate GameAudioService in {scene.path}.");
        instance.name = "GameAudioService";
        return instance.GetComponent<GameAudioService>();
    }

    private static void WireAudioServiceReferences(Scene scene, GameAudioService audioService)
    {
        foreach (MonoBehaviour behaviour in FindAllInScene<MonoBehaviour>(scene))
        {
            if (behaviour == null) continue;
            SerializedObject serialized = new SerializedObject(behaviour);
            SerializedProperty property = serialized.FindProperty("audioService");
            if (property == null || property.propertyType != SerializedPropertyType.ObjectReference ||
                property.objectReferenceValue == audioService) continue;
            property.objectReferenceValue = audioService;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(behaviour);
        }
    }

    private static void AddButtonSounds(Scene scene, GameAudioService audioService, string objectName)
    {
        Button[] buttons = FindAllInScene<Button>(scene).Where(value => value.name == objectName).ToArray();
        Require(buttons.Length > 0, $"{scene.path} is missing expected button '{objectName}'.");
        foreach (Button button in buttons)
        {
            UIButtonSound sound = button.GetComponent<UIButtonSound>() ?? button.gameObject.AddComponent<UIButtonSound>();
            SerializedObject serialized = new SerializedObject(sound);
            serialized.FindProperty("audioService").objectReferenceValue = audioService;
            serialized.FindProperty("button").objectReferenceValue = button;
            serialized.FindProperty("hoverSound").enumValueIndex = (int)SoundId.UIHover;
            serialized.FindProperty("clickSound").enumValueIndex = (int)SoundId.UIClick;
            serialized.FindProperty("cancelSound").enumValueIndex = (int)SoundId.UICancel;
            serialized.FindProperty("errorSound").enumValueIndex = (int)SoundId.UIError;
            serialized.FindProperty("playHoverWhenNotInteractable").boolValue = false;
            serialized.FindProperty("playClickWhenNotInteractable").boolValue = false;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(sound);
        }
    }

    private static void ValidateCatalog()
    {
        SoundCatalog catalog = AssetDatabase.LoadAssetAtPath<SoundCatalog>(CatalogPath);
        Require(catalog != null, $"Missing sound catalog: {CatalogPath}");
        SoundId[] values = (SoundId[])Enum.GetValues(typeof(SoundId));
        Require(catalog.Entries.Count == values.Length, $"Catalog has {catalog.Entries.Count} entries for {values.Length} SoundIds.");

        foreach (SoundId id in values)
        {
            SoundEntry[] matches = catalog.Entries.Where(value => value != null && value.SoundId == id).ToArray();
            Require(matches.Length == 1, $"{id} appears {matches.Length} times in the catalog.");
            SoundEntry entry = matches[0];
            if (ShouldHaveClip(id))
            {
                Require(entry.AudioClip != null, $"{id} has no AudioClip.");
                string clipPath = AssetDatabase.GetAssetPath(entry.AudioClip);
                Require(clipPath == ClipPaths[id], $"{id} uses an unexpected AudioClip path: {clipPath}");
                if (IsCompleteUiSfxTarget(id))
                {
                    Require(clipPath.StartsWith(CompleteUiSfxRoot, StringComparison.Ordinal),
                        $"{id} must use an AudioClip below {CompleteUiSfxRoot}");
                }

                if (PreservedClipGuids.TryGetValue(id, out string expectedGuid))
                {
                    Require(AssetDatabase.AssetPathToGUID(clipPath) == expectedGuid,
                        $"{id} changed from its preserved AudioClip GUID {expectedGuid}.");
                }

                Require(entry.AudioClip.length > 0f, $"{id} clip has zero duration.");
                Require(entry.AudioClip.loadState != AudioDataLoadState.Failed, $"{id} AudioClip failed to load.");
            }
            else
            {
                Require(entry.AudioClip == null, $"{id} should remain empty until a semantically verified clip exists.");
            }

            Require(entry.Group == GetGroup(id), $"{id} has an unexpected SoundGroup.");
            Require(entry.Loop == ShouldLoop(id),
                $"{id} has an unexpected loop setting.");
        }

        Require(catalog.TryGetEntry(SoundId.StageBGM, out SoundEntry stageBgm) &&
                Mathf.Approximately(stageBgm.Volume, 0.67f) && stageBgm.Loop,
            "StageBGM volume or loop changed from the pre-work baseline.");
        Require(catalog.TryGetEntry(SoundId.EndingBGM, out SoundEntry endingBgm) &&
                Mathf.Approximately(endingBgm.Volume, 0.7f) && endingBgm.Loop,
            "EndingBGM volume or loop changed from the pre-work baseline.");
        Require(catalog.TryGetEntry(SoundId.VictoryMusic, out SoundEntry victory) && victory.AudioClip == null,
            "VictoryMusic must remain empty.");
        Require(catalog.TryGetEntry(SoundId.DefeatMusic, out SoundEntry defeat) && defeat.AudioClip == null,
            "DefeatMusic must remain empty.");
    }

    private static string CaptureConfiguredAssetsSignature()
    {
        List<string> paths = new List<string> { CatalogPath };
        paths.AddRange(ScenePaths);
        StringBuilder signature = new StringBuilder();
        using (SHA256 hash = SHA256.Create())
        {
            foreach (string path in paths)
            {
                byte[] bytes = File.ReadAllBytes(path);
                signature.Append(path)
                    .Append(':')
                    .Append(Convert.ToBase64String(hash.ComputeHash(bytes)))
                    .AppendLine();
            }
        }

        return signature.ToString();
    }

    private static void ValidateScene(string scenePath)
    {
        Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        GameAudioService[] services = FindAllInScene<GameAudioService>(scene);
        Require(services.Length == 1, $"{scenePath} must contain exactly one GameAudioService; found {services.Length}.");
        int missingScripts = scene.GetRootGameObjects().Sum(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount);
        Require(missingScripts == 0, $"{scenePath} contains {missingScripts} missing scripts.");

        foreach (UIButtonSound sound in FindAllInScene<UIButtonSound>(scene))
        {
            SerializedObject serialized = new SerializedObject(sound);
            Require(serialized.FindProperty("audioService").objectReferenceValue == services[0],
                $"{scenePath}/{sound.name} UIButtonSound has the wrong service.");
            Require(serialized.FindProperty("button").objectReferenceValue == sound.GetComponent<Button>(),
                $"{scenePath}/{sound.name} UIButtonSound has the wrong Button.");
            Require(serialized.FindProperty("clickSound").enumValueIndex == (int)SoundId.UIClick,
                $"{scenePath}/{sound.name} UIButtonSound must use the standard UI click sound.");
        }

        foreach (MonoBehaviour behaviour in FindAllInScene<MonoBehaviour>(scene))
        {
            if (behaviour == null) continue;
            SerializedProperty property = new SerializedObject(behaviour).FindProperty("audioService");
            if (property != null && property.propertyType == SerializedPropertyType.ObjectReference)
            {
                Require(property.objectReferenceValue == services[0],
                    $"{scenePath}/{behaviour.name}.{behaviour.GetType().Name}.audioService is not wired.");
            }
        }
    }

    private static Dictionary<SoundId, SerializedProperty> BuildEntryLookup(SerializedProperty entries)
    {
        SoundId[] values = (SoundId[])Enum.GetValues(typeof(SoundId));
        Require(entries != null && entries.arraySize == values.Length,
            $"Catalog has {entries?.arraySize ?? -1} serialized entries for {values.Length} SoundIds.");
        Dictionary<SoundId, SerializedProperty> result = new Dictionary<SoundId, SerializedProperty>();
        for (int i = 0; i < entries.arraySize; i++)
        {
            SerializedProperty entry = entries.GetArrayElementAtIndex(i);
            SoundId id = (SoundId)entry.FindPropertyRelative("soundId").enumValueIndex;
            Require(result.ContainsKey(id) == false, $"Duplicate catalog entry: {id}");
            result.Add(id, entry);
        }

        foreach (SoundId id in values) Require(result.ContainsKey(id), $"Missing catalog entry: {id}");
        return result;
    }

    private static T[] FindAllInScene<T>(Scene scene) where T : Component
    {
        return scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).ToArray();
    }

    private static void Require(bool condition, string message)
    {
        if (condition == false) throw new InvalidOperationException(message);
    }
}
#endif
