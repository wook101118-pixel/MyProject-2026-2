#if UNITY_EDITOR
using System;
using System.Linq;
using _02_Scripts._01_Datas;
using _02_Scripts._03_Manager;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

[InitializeOnLoad]
public static class AudioIntegrationPlayModeVerifier
{
    private const string PendingKey = "AudioIntegrationPlayModeVerifier.Pending";
    private const string ResultKey = "AudioIntegrationPlayModeVerifier.Result";
    private const string SceneKey = "AudioIntegrationPlayModeVerifier.Scene";
    private const string CatalogPath = "Assets/08_SO/Audio/Default Sound Catalog.asset";

    private static double finishAt;
    private static int runtimeErrors;
    private static bool running;
    private static GameAudioService audioService;
    private static AudioSource fadeInBgmSource;
    private static float fadeInBgmStartVolume;

    static AudioIntegrationPlayModeVerifier()
    {
        EditorApplication.playModeStateChanged -= HandlePlayModeStateChanged;
        EditorApplication.playModeStateChanged += HandlePlayModeStateChanged;

        if (SessionState.GetBool(PendingKey, false) == false) return;
        int result = SessionState.GetInt(ResultKey, -1);
        if (EditorApplication.isPlaying) EditorApplication.delayCall += BeginVerification;
        else if (result >= 0) EditorApplication.delayCall += () => EditorApplication.Exit(result);
    }

    public static void RunMainMenuBatch()
    {
        Start("Assets/01_Scenes/MainMenu.unity");
    }

    public static void RunFirstStageBatch()
    {
        Start("Assets/01_Scenes/FirstStage.unity");
    }

    public static void RunTutorialStageBatch()
    {
        Start("Assets/01_Scenes/TutorialStage.unity");
    }

    private static void Start(string scenePath)
    {
        SessionState.SetBool(PendingKey, true);
        SessionState.SetInt(ResultKey, -1);
        SessionState.SetString(SceneKey, scenePath);
        EditorSceneManager.OpenScene(scenePath);
        EditorApplication.EnterPlaymode();
    }

    private static void HandlePlayModeStateChanged(PlayModeStateChange state)
    {
        if (SessionState.GetBool(PendingKey, false) == false) return;
        if (state == PlayModeStateChange.EnteredPlayMode)
        {
            EditorApplication.delayCall += BeginVerification;
        }
        else if (state == PlayModeStateChange.EnteredEditMode)
        {
            int result = SessionState.GetInt(ResultKey, 1);
            SessionState.SetBool(PendingKey, false);
            EditorApplication.delayCall += () => EditorApplication.Exit(result);
        }
    }

    private static void BeginVerification()
    {
        if (running || EditorApplication.isPlaying == false) return;
        running = true;
        runtimeErrors = 0;
        Application.logMessageReceived += CaptureRuntimeLog;

        try
        {
            string scenePath = SessionState.GetString(SceneKey, string.Empty);
            GameAudioService[] services = Object.FindObjectsByType<GameAudioService>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);
            Require(services.Length == 1, $"{scenePath} has {services.Length} GameAudioService components in Play Mode.");
            audioService = services[0];
            VerifyCatalogPlayback(scenePath);
            VerifyVolumeControls();
            VerifySceneInteractions(scenePath);
            VerifyBgmFadeFromZero();
            finishAt = Time.realtimeSinceStartupAsDouble + 1.2d;
            EditorApplication.update += FinishWhenReady;
        }
        catch (Exception exception)
        {
            Fail(exception);
        }
    }

    private static void VerifyCatalogPlayback(string scenePath)
    {
        SoundCatalog catalog = AssetDatabase.LoadAssetAtPath<SoundCatalog>(CatalogPath);
        Require(catalog != null, "Default Sound Catalog could not be loaded in Play Mode.");
        foreach (SoundId id in Enum.GetValues(typeof(SoundId)))
        {
            Require(catalog.Entries.Count(value => value != null && value.SoundId == id) == 1,
                $"Runtime catalog must contain exactly one {id} entry.");
            Require(catalog.TryGetEntry(id, out SoundEntry entry), $"Missing runtime catalog entry: {id}");
            if (AudioIntegrationSetupBuilder.ShouldHaveClip(id))
            {
                Require(entry.AudioClip != null && entry.AudioClip.length > 0f &&
                        entry.AudioClip.loadState != AudioDataLoadState.Failed,
                    $"{id} AudioClip failed to load.");
                Require(AssetDatabase.GetAssetPath(entry.AudioClip) == AudioIntegrationSetupBuilder.GetExpectedPath(id),
                    $"{id} runtime path differs from the builder mapping.");
            }

            Require(entry.Group == AudioIntegrationSetupBuilder.GetExpectedGroup(id),
                $"{id} has group {entry.Group}, expected {AudioIntegrationSetupBuilder.GetExpectedGroup(id)}.");
            Require(entry.Loop == AudioIntegrationSetupBuilder.ShouldLoop(id),
                $"{id} has an unexpected runtime loop setting.");
        }

        Require(catalog.TryGetEntry(SoundId.StageBGM, out SoundEntry stageBgm) &&
                Mathf.Approximately(stageBgm.Volume, 0.67f) && stageBgm.Loop,
            "StageBGM baseline changed in Play Mode.");
        Require(catalog.TryGetEntry(SoundId.EndingBGM, out SoundEntry endingBgm) &&
                Mathf.Approximately(endingBgm.Volume, 0.7f) && endingBgm.Loop,
            "EndingBGM baseline changed in Play Mode.");
        Require(catalog.TryGetEntry(SoundId.VictoryMusic, out SoundEntry victory) && victory.AudioClip == null,
            "VictoryMusic must remain empty in Play Mode.");
        Require(catalog.TryGetEntry(SoundId.DefeatMusic, out SoundEntry defeat) && defeat.AudioClip == null,
            "DefeatMusic must remain empty in Play Mode.");

        audioService.PlayBGM(SoundId.StageBGM, 0f);
        int worldIndex = 0;
        foreach (SoundId id in Enum.GetValues(typeof(SoundId)))
        {
            if (AudioIntegrationSetupBuilder.ShouldHaveClip(id) == false ||
                id == SoundId.StageBGM || id == SoundId.EndingBGM)
            {
                continue;
            }

            Require(catalog.TryGetEntry(id, out SoundEntry entry), $"Missing playback entry: {id}");
            switch (entry.Group)
            {
                case SoundGroup.UI:
                    audioService.PlayUI(id);
                    break;
                case SoundGroup.WorldSFX:
                    audioService.PlayWorld(id, new Vector3(worldIndex++ * 0.1f, 0f, 0f));
                    break;
                case SoundGroup.Important:
                    audioService.PlayImportant(id);
                    break;
                case SoundGroup.Environment:
                    audioService.PlayEnvironment(id);
                    break;
                default:
                    throw new InvalidOperationException($"{id} cannot be exercised through group {entry.Group}.");
            }
        }

        Require(Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Any(source => source.clip != null && source.isPlaying),
            $"{scenePath} did not start any AudioSource playback.");

        SoundEntry hitEntry;
        Require(catalog.TryGetEntry(SoundId.EnemyHit, out hitEntry), "EnemyHit entry is missing.");
        for (int i = 0; i < 20; i++) audioService.PlayWorld(SoundId.EnemyHit, Vector3.zero);
        int simultaneousHits = Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Count(source => source.isPlaying && source.clip == hitEntry.AudioClip);
        Require(simultaneousHits <= hitEntry.MaximumSimultaneousCount,
            $"EnemyHit exceeded its simultaneous limit: {simultaneousHits}/{hitEntry.MaximumSimultaneousCount}.");
    }

    private static void VerifyVolumeControls()
    {
        GameAudioVolumeController volume = Object.FindFirstObjectByType<GameAudioVolumeController>(FindObjectsInactive.Include);
        Require(volume != null, "GameAudioVolumeController is missing in Play Mode.");
        audioService.SetMasterVolume(0.8f);
        audioService.SetBGMVolume(0.6f);
        audioService.SetSFXVolume(0.5f);
        audioService.SetUIVolume(0.4f);
        audioService.SetEnvironmentVolume(0.3f);
        Require(Approximately(volume.MasterVolume, 0.8f), "Master volume did not update.");
        Require(Approximately(volume.BgmMultiplier, 0.48f), "BGM volume multiplier did not update.");
        Require(Approximately(volume.SfxMultiplier, 0.4f), "SFX volume multiplier did not update.");
        Require(Approximately(volume.UiMultiplier, 0.32f), "UI volume multiplier did not update.");
        Require(Approximately(volume.EnvironmentMultiplier, 0.24f), "Environment volume multiplier did not update.");
        audioService.SetMasterVolume(1f);
        audioService.SetBGMVolume(1f);
        audioService.SetSFXVolume(1f);
        audioService.SetUIVolume(1f);
        audioService.SetEnvironmentVolume(1f);
    }

    private static void VerifyBgmFadeFromZero()
    {
        BgmAudioPlayer bgmPlayer = Object.FindFirstObjectByType<BgmAudioPlayer>(FindObjectsInactive.Include);
        Require(bgmPlayer != null, "BgmAudioPlayer is missing in Play Mode.");
        AudioSource bgmSource = bgmPlayer.GetComponent<AudioSource>();
        Require(bgmSource != null, "BgmAudioPlayer has no co-located AudioSource.");

        // Stop, then start a long fade while nothing is playing: it must begin from silence
        // instead of jumping straight to the catalog/controller target volume.
        audioService.StopBGM(0f);
        audioService.PlayBGM(SoundId.StageBGM, 5f);
        Require(bgmSource.isPlaying, "Faded BGM playback did not start.");
        Require(bgmSource.volume <= 0.05f,
            $"BGM fade-in must begin near volume 0, was {bgmSource.volume:F3}.");

        fadeInBgmSource = bgmSource;
        fadeInBgmStartVolume = bgmSource.volume;
    }

    private static void VerifySceneInteractions(string scenePath)
    {
        UIButtonSound[] buttonSounds = Object.FindObjectsByType<UIButtonSound>(
            FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (scenePath.EndsWith("MainMenu.unity", StringComparison.Ordinal))
        {
            Require(buttonSounds.Length >= 9, $"MainMenu has only {buttonSounds.Length} explicit UIButtonSound components.");
            ExerciseButtonSound(buttonSounds.First());
            return;
        }

        CommonSettingsWindow settings = Object.FindFirstObjectByType<CommonSettingsWindow>(FindObjectsInactive.Include);
        GameTimeController time = Object.FindFirstObjectByType<GameTimeController>(FindObjectsInactive.Include);
        Require(settings != null && time != null, $"{scenePath} is missing gameplay settings/time wiring.");
        bool settingsWasActive = settings.gameObject.activeSelf;
        if (settingsWasActive == false)
        {
            settings.gameObject.SetActive(true);
        }

        try
        {
            bool wasPausedBeforeSettings = time.IsPaused;
            settings.OpenSettings();
            Require(settings.IsOpen && time.IsPaused && Approximately(Time.timeScale, 0f),
                $"{scenePath} settings did not pause gameplay.");
            settings.CloseCurrentPanel();
            Require(settings.IsOpen == false && time.IsPaused == wasPausedBeforeSettings,
                $"{scenePath} settings did not preserve the pre-existing pause state.");
        }
        finally
        {
            if (settingsWasActive == false)
            {
                settings.gameObject.SetActive(false);
            }
        }

        GameSpeedUIController speed = Object.FindFirstObjectByType<GameSpeedUIController>(FindObjectsInactive.Include);
        Require(speed != null, $"{scenePath} is missing GameSpeedUIController.");
        float previousSpeed = time.UserSpeed;
        speed.CycleSpeed();
        Require(Approximately(previousSpeed, time.UserSpeed) == false, $"{scenePath} speed cycle did not run.");

        SkillController skills = Object.FindFirstObjectByType<SkillController>(FindObjectsInactive.Include);
        Require(skills != null, $"{scenePath} is missing SkillController.");
        skills.SelectSlot(0);

        TowerPurchaseSelectionController purchase =
            Object.FindFirstObjectByType<TowerPurchaseSelectionController>(FindObjectsInactive.Include);
        if (purchase != null)
        {
            purchase.TrySelectTower(0);
        }

        WaveManager waveManager = Object.FindFirstObjectByType<WaveManager>(FindObjectsInactive.Include);
        Require(waveManager != null && waveManager.TryStartNextWave(),
            $"{scenePath} could not start its first wave through WaveManager.");

        if (scenePath.EndsWith("FirstStage.unity", StringComparison.Ordinal))
        {
            VerifyBossIntroAudioPath();
        }

        if (scenePath.EndsWith("TutorialStage.unity", StringComparison.Ordinal))
        {
            Require(buttonSounds.Length >= 3,
                $"TutorialStage has only {buttonSounds.Length} explicit tutorial UIButtonSound components.");
            ExerciseButtonSound(buttonSounds.First());
        }
    }

    private static void ExerciseButtonSound(UIButtonSound sound)
    {
        sound.OnPointerEnter(null);
        PointerEventData click = new PointerEventData(EventSystem.current)
        {
            button = PointerEventData.InputButton.Left
        };
        Button button = sound.GetComponent<Button>();
        bool originalInteractable = button == null || button.interactable;
        if (button != null) button.interactable = true;
        sound.OnPointerDown(click);
        if (button != null) button.interactable = false;
        sound.OnPointerClick(click);
        if (button != null) button.interactable = originalInteractable;
    }

    private static void VerifyBossIntroAudioPath()
    {
        BossIntroSpawnCoordinator coordinator =
            Object.FindFirstObjectByType<BossIntroSpawnCoordinator>(FindObjectsInactive.Include);
        BossIntroDirector director =
            Object.FindFirstObjectByType<BossIntroDirector>(FindObjectsInactive.Include);
        StageBossIntroTracker tracker =
            Object.FindFirstObjectByType<StageBossIntroTracker>(FindObjectsInactive.Include);
        BossIntroData data = AssetDatabase.LoadAssetAtPath<BossIntroData>(
            "Assets/08_SO/BossIntro/wizart Boss Intro Data.asset");
        Require(coordinator != null && director != null && tracker != null && data != null,
            "FirstStage boss-intro audio path is incomplete.");

        tracker.ResetStageHistory();
        GameObject dummy = new GameObject("Audio Verifier Boss");
        AudioIntegrationBossIntroControllable controllable =
            dummy.AddComponent<AudioIntegrationBossIntroControllable>();
        Require(coordinator.HandleSpawnedBoss(new BossIntroRequest(data, dummy), controllable),
            "Boss intro did not start through BossIntroSpawnCoordinator.");
        Require(director.IsPlaying && controllable.IsPaused,
            "Boss intro did not enter its paused presentation state.");
        director.CancelActiveIntro(true);
        Require(director.IsPlaying == false && controllable.IsPaused == false,
            "Boss intro skip did not invoke the end path.");
        Object.Destroy(dummy);
    }

    private static void FinishWhenReady()
    {
        if (Time.realtimeSinceStartupAsDouble < finishAt) return;
        try
        {
            SoundCatalog catalog = AssetDatabase.LoadAssetAtPath<SoundCatalog>(CatalogPath);
            Require(catalog != null, "Environment replay catalog is missing.");
            Require(catalog.TryGetEntry(SoundId.Water, out SoundEntry water),
                "Water replay entry is missing.");
            Require(catalog.TryGetEntry(SoundId.Wind, out SoundEntry wind),
                "Wind replay entry is missing.");
            audioService.PlayEnvironment(SoundId.Water);
            audioService.PlayEnvironment(SoundId.Wind);
            Require(Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                    .Any(source => source.isPlaying && (source.clip == water.AudioClip || source.clip == wind.AudioClip)),
                "Water/Wind one-shot environment clips could not be replayed after completion.");
            audioService.StopEnvironment(SoundId.Water);
            audioService.StopEnvironment(SoundId.Wind);

            // The fade-in started ~1.2s ago against a 5s fade: the BGM must have ramped up
            // above its near-zero starting volume (proving the fade animates, not snaps).
            if (fadeInBgmSource != null)
            {
                Require(fadeInBgmSource.isPlaying, "Faded-in BGM stopped before reaching its target.");
                Require(fadeInBgmSource.volume > fadeInBgmStartVolume + 0.02f,
                    $"BGM volume did not ramp up during the fade-in (still {fadeInBgmSource.volume:F3}).");
            }

            Require(runtimeErrors == 0, $"Play Mode emitted {runtimeErrors} error/exception/assert logs.");
            string sceneName = System.IO.Path.GetFileNameWithoutExtension(SessionState.GetString(SceneKey, string.Empty));
            Debug.Log($"AUDIO_INTEGRATION_{sceneName.ToUpperInvariant()}_PLAYMODE_PASSED");
            Debug.Log("COMPLETE_UI_SFX_PLAYMODE_VERIFICATION_PASSED");
            Complete(0);
        }
        catch (Exception exception)
        {
            Fail(exception);
        }
    }

    private static void CaptureRuntimeLog(string condition, string stackTrace, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) runtimeErrors++;
    }

    private static bool Approximately(float left, float right)
    {
        return Mathf.Abs(left - right) <= 0.001f;
    }

    private static void Complete(int result)
    {
        EditorApplication.update -= FinishWhenReady;
        Application.logMessageReceived -= CaptureRuntimeLog;
        SessionState.SetInt(ResultKey, result);
        running = false;
        EditorApplication.ExitPlaymode();
    }

    private static void Fail(Exception exception)
    {
        Debug.LogException(exception);
        Complete(1);
    }

    private static void Require(bool condition, string message)
    {
        if (condition == false) throw new InvalidOperationException(message);
    }
}

public sealed class AudioIntegrationBossIntroControllable : MonoBehaviour, IBossIntroControllable
{
    public bool IsPaused { get; private set; }

    public void PauseForIntro()
    {
        IsPaused = true;
    }

    public void ResumeAfterIntro()
    {
        IsPaused = false;
    }
}
#endif
