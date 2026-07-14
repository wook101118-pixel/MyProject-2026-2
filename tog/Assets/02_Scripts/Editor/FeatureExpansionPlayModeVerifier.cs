#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using _02_Scripts._03_Manager;
using _02_Scripts._05_Enemy;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;
using Object = UnityEngine.Object;

[InitializeOnLoad]
public static class FeatureExpansionPlayModeVerifier
{
    private const string PendingKey = "FeatureExpansionPlayModeVerifier.Pending";
    private const string ResultKey = "FeatureExpansionPlayModeVerifier.Result";
    private const string ModeKey = "FeatureExpansionPlayModeVerifier.Mode";

    static FeatureExpansionPlayModeVerifier()
    {
        EditorApplication.playModeStateChanged -= HandleState;
        EditorApplication.playModeStateChanged += HandleState;
        if (SessionState.GetBool(PendingKey, false) && EditorApplication.isPlaying)
        {
            EditorApplication.delayCall += Begin;
        }
    }

    public static void RunMenuBatch() => Run(0, "Assets/01_Scenes/MainMenu.unity");
    public static void RunGameplayBatch() => Run(1, "Assets/01_Scenes/FirstStage.unity");

    private static void Run(int mode, string scenePath)
    {
        SessionState.SetBool(PendingKey, true);
        SessionState.SetInt(ResultKey, -1);
        SessionState.SetInt(ModeKey, mode);
        EditorSceneManager.OpenScene(scenePath);
        EditorApplication.EnterPlaymode();
    }

    private static void HandleState(PlayModeStateChange state)
    {
        if (SessionState.GetBool(PendingKey, false) == false) return;
        if (state == PlayModeStateChange.EnteredPlayMode) EditorApplication.delayCall += Begin;
        if (state == PlayModeStateChange.EnteredEditMode)
        {
            int result = SessionState.GetInt(ResultKey, 1);
            SessionState.SetBool(PendingKey, false);
            EditorApplication.delayCall += () => EditorApplication.Exit(result);
        }
    }

    private static void Begin()
    {
        if (Object.FindFirstObjectByType<FeatureExpansionVerificationRunner>() != null) return;
        GameObject go = new GameObject("Feature Expansion Verification Runner");
        Object.DontDestroyOnLoad(go);
        FeatureExpansionVerificationRunner runner = go.AddComponent<FeatureExpansionVerificationRunner>();
        runner.Begin(SessionState.GetInt(ModeKey, 0), Complete);
    }

    private static void Complete(int result)
    {
        SessionState.SetInt(ResultKey, result);
        EditorApplication.ExitPlaymode();
    }
}

public sealed class FeatureExpansionVerificationRunner : MonoBehaviour
{
    private Action<int> completion;

    public void Begin(int mode, Action<int> onComplete)
    {
        completion = onComplete;
        StartCoroutine(Run(mode));
    }

    private IEnumerator Run(int mode)
    {
        yield return null;
        IEnumerator test = mode == 0 ? VerifyMenuFlow() : VerifyGameplay();
        while (true)
        {
            object current;
            bool moved;
            try
            {
                moved = test.MoveNext();
                current = moved ? test.Current : null;
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                completion?.Invoke(1);
                yield break;
            }

            if (moved == false) break;
            yield return current;
        }

        Debug.Log(mode == 0
            ? "MENU_SETTINGS_PLAYMODE_VERIFICATION_PASSED"
            : "SKILLS_BOSS_ABILITY_PLAYMODE_VERIFICATION_PASSED");
        completion?.Invoke(0);
    }

    private IEnumerator VerifyMenuFlow()
    {
        Require(SceneManager.GetActiveScene().name == "MainMenu", "Menu verifier did not start in MainMenu.");
        Require(Object.FindFirstObjectByType<SettingsView>(FindObjectsInactive.Include) != null &&
                Object.FindFirstObjectByType<SettingsController>() != null,
            "MainMenu settings MVC references are missing.");
        MainMenuView mainMenuView = Object.FindFirstObjectByType<MainMenuView>();
        Button startButton = GetField<Button>(mainMenuView, "startButton");
        Button settingsButton = GetField<Button>(mainMenuView, "settingsButton");
        Button creditsButton = GetField<Button>(mainMenuView, "creditsButton");
        Require(startButton != null && settingsButton != null && creditsButton != null && creditsButton.interactable == false,
            "MainMenu does not contain the configured start/settings/disabled credits buttons.");
        Require(Array.Exists(Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None),
                text => text != null && text.text == "타워 오브 가디언즈"),
            "MainMenu Korean logo text is missing.");
        Require(Array.Exists(Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None),
                value => value.name == "QuitButton" || value.name == "CreditsPanel") == false,
            "Quit or credits feature objects still exist in MainMenu.");

        PlayerPrefsGameSettingsStore store = new PlayerPrefsGameSettingsStore();
        GameSettingsData original = store.Load(GameSettingsData.Default);
        GameSettingsData test = original;
        test.masterVolume = 0.61f;
        test.bgmVolume = 0.52f;
        test.resolutionWidth = 1280;
        test.resolutionHeight = 720;
        store.Save(test);
        GameSettingsData restored = store.Load(GameSettingsData.Default);
        Require(Mathf.Approximately(restored.masterVolume, 0.61f) && restored.resolutionWidth == 1280,
            "Settings store did not restore applied values.");
        store.Save(original);

        InputBindingSettingsController bindingController = Object.FindFirstObjectByType<InputBindingSettingsController>();
        InputActionAsset actions = GetField<InputActionAsset>(bindingController, "inputActions");
        InputAction towerSlot1 = actions?.FindAction("StageControls/TowerSlot1");
        Require(bindingController != null && towerSlot1 != null, "Input rebinding references are missing.");
        string originalBindings = actions.SaveBindingOverridesAsJson();
        string originalStoredBindings = PlayerPrefs.GetString(InputBindingSettingsController.PlayerPrefsKey, string.Empty);
        towerSlot1.ApplyBindingOverride(0, "<Keyboard>/9");
        bindingController.Save();
        actions.RemoveAllBindingOverrides();
        actions.LoadBindingOverridesFromJson(PlayerPrefs.GetString(InputBindingSettingsController.PlayerPrefsKey));
        Require(towerSlot1.bindings[0].effectivePath == "<Keyboard>/9", "Saved binding override was not restored to StageControls.");
        actions.RemoveAllBindingOverrides();
        if (string.IsNullOrEmpty(originalBindings) == false) actions.LoadBindingOverridesFromJson(originalBindings);
        PlayerPrefs.SetString(InputBindingSettingsController.PlayerPrefsKey, originalStoredBindings);
        PlayerPrefs.Save();

        CommonSettingsWindow menuSettings = Object.FindFirstObjectByType<CommonSettingsWindow>();
        settingsButton.onClick.Invoke();
        yield return null;
        Require(menuSettings != null && menuSettings.IsOpen, "MainMenu settings button did not open the common settings window.");
        menuSettings.CloseCurrentPanel();
        yield return null;

        startButton.onClick.Invoke();
        yield return WaitForScene("StageSelectScene", 5f);
        StageSelectController stageController = Object.FindFirstObjectByType<StageSelectController>();
        StageSelectionData data = GetField<StageSelectionData>(stageController, "stageSelectionData");
        Require(data != null && data.Count == 2 && data.Get(0).SceneName == "FirstStage" && data.Get(1).SceneName == "SecondStage",
            "StageSelectionData is not wired for both serialized stages.");

        SceneTransitionService transition = Object.FindFirstObjectByType<SceneTransitionService>();
        Require(transition != null && transition.TryLoadScene(data.Get(0).SceneName), "FirstStage load request failed.");
        yield return WaitForScene("FirstStage", 6f);
        yield return VerifyStageSettingsWindow("FirstStage");
        yield return SceneManager.LoadSceneAsync("MainMenu");
        yield return SceneManager.LoadSceneAsync("StageSelectScene");
        transition = Object.FindFirstObjectByType<SceneTransitionService>();
        Require(transition != null && transition.TryLoadScene(data.Get(1).SceneName), "SecondStage load request failed.");
        yield return WaitForScene("SecondStage", 6f);
        yield return VerifyStageSettingsWindow("SecondStage");
        yield return SceneManager.LoadSceneAsync("TutorialStage");
        yield return VerifyStageSettingsWindow("TutorialStage");
        yield return SceneManager.LoadSceneAsync("MainMenu");
        Require(SceneManager.GetActiveScene().name == "MainMenu", "Menu return flow did not finish in MainMenu.");
    }

    private IEnumerator VerifyStageSettingsWindow(string sceneName)
    {
        CommonSettingsWindow window = Object.FindFirstObjectByType<CommonSettingsWindow>();
        GameTimeController time = Object.FindFirstObjectByType<GameTimeController>();
        StageGameplayInputGate gate = Object.FindFirstObjectByType<StageGameplayInputGate>();
        Require(window != null && time != null && gate != null, $"{sceneName} settings/pause/input-gate references are incomplete.");
        Require(Array.Exists(Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None),
                button => button.name == "SettingsButton"), $"{sceneName} has no explicit settings button.");

        time.RequestPause(this);
        window.OpenSettings();
        yield return null;
        Require(time.IsPaused && Mathf.Approximately(Time.timeScale, 0f) && gate.BlocksWorldInput,
            $"{sceneName} did not pause time and block world input while settings were open.");
        window.CloseCurrentPanel();
        yield return null;
        Require(time.IsPaused && Mathf.Approximately(Time.timeScale, 0f),
            $"{sceneName} released another system's pause request.");
        time.ReleasePause(this);
        yield return null;
        Require(time.IsPaused
                ? Mathf.Approximately(Time.timeScale, 0f)
                : Mathf.Approximately(Time.timeScale, time.UserSpeed),
            $"{sceneName} did not preserve the remaining pause state or previous user speed.");
    }

    private IEnumerator VerifyGameplay()
    {
        SkillController skills = Object.FindFirstObjectByType<SkillController>();
        EnemySpawner enemySpawner = Object.FindFirstObjectByType<EnemySpawner>();
        TowerSpawner towerSpawner = Object.FindFirstObjectByType<TowerSpawner>();
        WaveManager waveManager = Object.FindFirstObjectByType<WaveManager>();
        TowerSelectionManager selection = Object.FindFirstObjectByType<TowerSelectionManager>();
        PlayerGold gold = Object.FindFirstObjectByType<PlayerGold>();
        Require(skills != null && enemySpawner != null && towerSpawner != null && waveManager != null && selection != null && gold != null,
            "FirstStage feature references are incomplete.");
        Require(skills.GetSkillAt(0)?.Cooldown == 45f && skills.GetSkillAt(1)?.Cooldown == 45f && skills.GetSkillAt(2)?.Cooldown == 15f,
            "Skill slot cooldown data is not 45/45/15.");
        ValidateSkillVisualAssets(skills.GetSkillAt(0), skills.GetSkillAt(1), skills.GetSkillAt(2));

        Vector3 center = new Vector3(1000f, 1000f, 0f);
        FeatureAreaTarget ground = CreateAreaTarget("Ground Enemy", center, DamageFaction.Enemy, 2);
        FeatureAreaTarget flying = CreateAreaTarget("Flying Enemy", center + Vector3.right, DamageFaction.Enemy, 1);
        FeatureAreaTarget outside = CreateAreaTarget("Outside Enemy", center + Vector3.right * 10f, DamageFaction.Enemy, 1);
        FeatureAreaTarget player = CreateAreaTarget("Player Faction", center, DamageFaction.Player, 1);
        Physics2D.SyncTransforms();

        SkillData lightning = skills.GetSkillAt(0);
        Require(ExecuteSkillPrefab(lightning, center, enemySpawner), "Lightning skill effect refused execution.");
        Require(ground.HitCount == 1 && flying.HitCount == 1 && outside.HitCount == 0 && player.HitCount == 0,
            "Lightning did not apply one Enemy-faction hit to ground/flying targets only.");

        ground.ResetHits();
        flying.ResetHits();
        SkillData meteor = skills.GetSkillAt(1);
        WizardTowerData wizardData = AssetDatabase.LoadAssetAtPath<WizardTowerData>(
            "Assets/08_SO/Tower/Wizard Tower Data.asset");
        GameObject spawnedMeteorImpactPrefab = null;
        Action<GameObject, GameObject> captureMeteorImpact = (prefab, instance) => spawnedMeteorImpactPrefab = prefab;
        ProjectileImpactVisualSpawner.VisualSpawned += captureMeteorImpact;
        Require(ExecuteSkillPrefab(meteor, center, enemySpawner), "Meteor skill effect refused execution.");
        Time.timeScale = 20f;
        float meteorDeadline = Time.realtimeSinceStartup + 3f;
        while (ground.HitCount == 0 && Time.realtimeSinceStartup < meteorDeadline) yield return null;
        ProjectileImpactVisualSpawner.VisualSpawned -= captureMeteorImpact;
        Require(ground.HitCount == 1 && flying.HitCount == 1 && outside.HitCount == 0 && player.HitCount == 0,
            "Meteor did not apply one delayed Enemy-faction hit to ground/flying targets only.");
        Require(wizardData != null && spawnedMeteorImpactPrefab == wizardData.ExplosionEffectPrefab,
            "Meteor impact did not spawn the Wizard ground-attack explosion prefab.");

        SoldierUnit[] soldiersBeforeSnapshot = Object.FindObjectsByType<SoldierUnit>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        HashSet<int> soldierIdsBefore = new HashSet<int>(Array.ConvertAll(soldiersBeforeSnapshot, soldier => soldier.GetInstanceID()));
        int soldiersBefore = soldiersBeforeSnapshot.Length;
        SkillData squad = skills.GetSkillAt(2);
        Require(ExecuteSkillPrefab(squad, center + Vector3.down * 20f, enemySpawner), "Soldier squad skill refused execution.");
        yield return null;
        SoldierUnit[] soldiersAfterSnapshot = Object.FindObjectsByType<SoldierUnit>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        int soldiersAfter = soldiersAfterSnapshot.Length;
        Require(soldiersAfter == soldiersBefore + 2, "Soldier skill did not spawn exactly two active soldiers.");
        SoldierUnit[] spawnedSoldiers = Array.FindAll(soldiersAfterSnapshot, soldier => soldierIdsBefore.Contains(soldier.GetInstanceID()) == false);
        Require(spawnedSoldiers.Length == 2, "Could not identify the two newly spawned temporary soldiers.");
        HashSet<string> spawnedControllers = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < spawnedSoldiers.Length; i++)
        {
            SoldierAnimationController animation = spawnedSoldiers[i].GetComponent<SoldierAnimationController>();
            Animator animator = GetField<Animator>(animation, "animator");
            Require(animator != null && animator.runtimeAnimatorController != null,
                "Temporary soldier has no runtime Animator Controller.");
            spawnedControllers.Add(animator.runtimeAnimatorController.name);
            spawnedSoldiers[i].enabled = false;
            animation.SetMoving(true);
            animator.Update(0.1f);
            Require(animator.GetBool("IsMoving") &&
                    (animator.GetCurrentAnimatorStateInfo(0).IsName("Run") ||
                     animator.IsInTransition(0) && animator.GetNextAnimatorStateInfo(0).IsName("Run")),
                "Temporary soldier movement animation did not enter Run.");
            animation.SetMoving(false);
            animator.Update(0.1f);
            animation.PlayAttack();
            animator.Update(0f);
            animator.Update(0.05f);
            Require(animator.GetCurrentAnimatorStateInfo(0).IsName("Attack") ||
                    animator.IsInTransition(0) && animator.GetNextAnimatorStateInfo(0).IsName("Attack"),
                "Temporary soldier attack animation did not enter Attack.");
            spawnedSoldiers[i].enabled = true;
        }
        Require(spawnedControllers.SetEquals(new[] { "Pickaxe Soldier Skill", "Axe Soldier Skill" }),
            "Temporary soldiers were not fixed to one Pickaxe and one Axe visual profile.");
        float lifetimeDeadline = Time.realtimeSinceStartup + 3f;
        while (Object.FindObjectsByType<SoldierUnit>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Length > soldiersBefore &&
               Time.realtimeSinceStartup < lifetimeDeadline) yield return null;
        Require(Object.FindObjectsByType<SoldierUnit>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Length == soldiersBefore,
            "Temporary soldiers remained active after their 30 second scaled lifetime.");

        Object.Destroy(ground.gameObject);
        Object.Destroy(flying.gameObject);
        Object.Destroy(outside.gameObject);
        Object.Destroy(player.gameObject);

        gold.CurrentGold = 5000;
        Tile tile = Array.Find(Object.FindObjectsByType<Tile>(FindObjectsSortMode.None), candidate => candidate != null && candidate.IsBuildTower == false);
        Require(tile != null && towerSpawner.TrySelectTowerData(0) && towerSpawner.TrySpawnTower(tile.transform),
            "Boss verification could not install a tower through TowerSpawner.");
        ITowerDestructible tower = towerSpawner.ActiveTowers.Count > 0 ? towerSpawner.ActiveTowers[0] : null;
        Require(tower != null, "Installed tower was not registered.");
        ISelectableTower selectable = ResolveSelectableTower(tower.TowerGameObject);
        if (selectable != null) selection.Select(selectable);
        int goldAfterBuild = gold.CurrentGold;

        MethodInfo setState = typeof(WaveManager).GetMethod("SetState", BindingFlags.Instance | BindingFlags.NonPublic);
        setState?.Invoke(waveManager, new object[] { WaveState.WaveRunning });
        EnemyData bossData = AssetDatabase.LoadAssetAtPath<EnemyData>("Assets/08_SO/Enemy/Wizard Boss Enemy Data.asset");
        Require(bossData != null && bossData.TowerDestructionAbility != null, "Wizard Boss ability data is missing.");
        GameObject bossObject = Object.Instantiate(bossData.EnemyPrefab);
        Enemy boss = bossObject.GetComponent<Enemy>();
        Transform start = new GameObject("Boss Verify Start").transform;
        Transform end = new GameObject("Boss Verify End").transform;
        start.position = tower.TowerTransform.position + Vector3.right;
        end.position = start.position + Vector3.right * 100f;
        boss.Setup(enemySpawner, new[] { start, end }, bossData, null, false);
        boss.Movement?.SetSpeedModifier(this, "FeatureVerifier", 0f);

        float bossDeadline = Time.realtimeSinceStartup + 4f;
        while (towerSpawner.ActiveTowers.Count > 0 && Time.realtimeSinceStartup < bossDeadline) yield return null;
        Require(towerSpawner.ActiveTowers.Count == 0 && tile.IsBuildTower == false,
            "Wizard Boss did not destroy the in-range registered tower and release its tile.");
        Require(gold.CurrentGold == goldAfterBuild, "Boss destruction incorrectly refunded tower gold.");
        Require(selection.HasSelection == false, "Boss destruction left the destroyed tower selected.");
        Object.Destroy(bossObject);
        Object.Destroy(start.gameObject);
        Object.Destroy(end.gameObject);
        Time.timeScale = 1f;
    }

    private static bool ExecuteSkillPrefab(SkillData data, Vector3 target, EnemySpawner spawner)
    {
        if (data == null || data.EffectPrefab == null) return false;
        GameObject effectObject = Object.Instantiate(data.EffectPrefab, target, Quaternion.identity);
        MonoBehaviour[] behaviours = effectObject.GetComponentsInChildren<MonoBehaviour>(true);
        SkillExecutionContext context = new SkillExecutionContext(data, target, target, spawner);
        for (int i = 0; i < behaviours.Length; i++)
        {
            if (behaviours[i] is ISkillEffect effect && effect.Execute(context)) return true;
        }
        return false;
    }

    private static void ValidateSkillVisualAssets(SkillData lightning, SkillData meteor, SkillData soldiers)
    {
        const string yellowThunderAsepritePath =
            "Assets/03_Assets/UI/Pixel Art Thunder VFX Pack - 8 Colors/Yellow/Thunder-Yellow.aseprite";
        Require(lightning?.EffectPrefab != null && meteor?.EffectPrefab != null && soldiers?.EffectPrefab != null,
            "One or more skill effect prefabs are missing.");

        Animator lightningAnimator = lightning.EffectPrefab.GetComponent<Animator>();
        AnimatorController lightningController = lightningAnimator?.runtimeAnimatorController as AnimatorController;
        AnimationClip lightningClip = lightningController?.animationClips.FirstOrDefault();
        ObjectReferenceKeyframe[] lightningFrames = lightningClip == null
            ? Array.Empty<ObjectReferenceKeyframe>()
            : AnimationUtility.GetObjectReferenceCurveBindings(lightningClip)
                .SelectMany(binding => AnimationUtility.GetObjectReferenceCurve(lightningClip, binding))
                .ToArray();
        Require(lightning.EffectPrefab.GetComponentInChildren<LineRenderer>(true) == null &&
                lightningController != null && lightningController.name == "Thunder-Yellow" &&
                AssetDatabase.GetAssetPath(lightningController) == yellowThunderAsepritePath &&
                lightningClip != null && lightningClip.name == "Thunder-Yellow_Clip" &&
                AssetDatabase.GetAssetPath(lightningClip) == yellowThunderAsepritePath &&
                lightningFrames.Length >= 13 &&
                lightningFrames.All(frame => frame.value is Sprite sprite &&
                    AssetDatabase.GetAssetPath(sprite) == yellowThunderAsepritePath),
            "Lightning skill is not using the Thunder-Yellow Animator animation exclusively.");

        BossTowerDestructionAbilityData bossAbility = AssetDatabase.LoadAssetAtPath<BossTowerDestructionAbilityData>(
            "Assets/08_SO/Enemy Abilities/Wizard Boss Tower Destruction.asset");
        SpriteSequenceAnimator bossSequence = bossAbility?.LightningVfxPrefab != null
            ? bossAbility.LightningVfxPrefab.GetComponent<SpriteSequenceAnimator>()
            : null;
        Require(bossSequence != null && bossAbility.LightningVfxPrefab.GetComponentInChildren<LineRenderer>(true) == null &&
                bossSequence.Frames.All(frame => AssetDatabase.GetAssetPath(frame).Contains("/Purple/PNG/")),
            "Boss lightning is not using the purple Thunder sprite sequence exclusively.");

        SpriteRenderer meteorRenderer = meteor.EffectPrefab.GetComponent<SpriteRenderer>();
        MeteorAreaDamageSkillEffect meteorEffect = meteor.EffectPrefab.GetComponent<MeteorAreaDamageSkillEffect>();
        GameObject impactPrefab = GetField<GameObject>(meteorEffect, "impactEffectPrefab");
        WizardTowerData wizardData = AssetDatabase.LoadAssetAtPath<WizardTowerData>(
            "Assets/08_SO/Tower/Wizard Tower Data.asset");
        Require(meteor.EffectPrefab.GetComponentInChildren<LineRenderer>(true) == null &&
                meteorRenderer != null && AssetDatabase.GetAssetPath(meteorRenderer.sprite).EndsWith("/50.png", StringComparison.Ordinal) &&
                wizardData != null && impactPrefab == wizardData.ExplosionEffectPrefab &&
                impactPrefab.GetComponent<WizardExplosionEffect>() != null,
            "Meteor does not use 50.png for falling and the Wizard ground-attack explosion for impact.");

        TemporarySoldierSquadSkillEffect soldierEffect = soldiers.EffectPrefab.GetComponent<TemporarySoldierSquadSkillEffect>();
        Require(soldierEffect != null && soldierEffect.VisualProfileCount == 2,
            "Soldier Squad does not contain exactly two serialized visual profiles.");
        ValidateSoldierProfile(soldierEffect.GetVisualProfile(0), "Pickaxe");
        ValidateSoldierProfile(soldierEffect.GetVisualProfile(1), "Axe");
    }

    private static void ValidateSoldierProfile(TemporarySoldierVisualProfile profile, string weapon)
    {
        Require(profile != null && profile.AnimatorController != null && profile.IdleSprite != null,
            $"{weapon} soldier visual profile is incomplete.");
        Require(AssetDatabase.GetAssetPath(profile.IdleSprite).Contains($"Pawn_Idle {weapon}.png"),
            $"{weapon} soldier idle sprite is incorrect.");
        AnimatorController controller = profile.AnimatorController as AnimatorController;
        Require(controller != null && controller.parameters.Any(parameter => parameter.name == "IsMoving" &&
                    parameter.type == AnimatorControllerParameterType.Bool) &&
                controller.parameters.Any(parameter => parameter.name == "Attack" &&
                    parameter.type == AnimatorControllerParameterType.Trigger),
            $"{weapon} controller does not implement the SoldierAnimationController parameter contract.");
        string[] clipPaths = controller.animationClips.Select(AssetDatabase.GetAssetPath).ToArray();
        Require(clipPaths.Any(path => path.Contains($"Pawn_Idle {weapon}_Black.anim")) &&
                clipPaths.Any(path => path.Contains($"Pawn_Run {weapon}_Black.anim")) &&
                clipPaths.Any(path => path.Contains($"Pawn_Interact {weapon}_Black.anim")),
            $"{weapon} controller does not use Idle, Run, and Interact {weapon} clips.");
    }

    private static FeatureAreaTarget CreateAreaTarget(string name, Vector3 position, DamageFaction faction, int colliders)
    {
        GameObject go = new GameObject(name);
        go.layer = 7;
        go.transform.position = position;
        FeatureAreaTarget target = go.AddComponent<FeatureAreaTarget>();
        target.FactionValue = faction;
        for (int i = 0; i < colliders; i++) go.AddComponent<CircleCollider2D>().isTrigger = true;
        return target;
    }

    private static ISelectableTower ResolveSelectableTower(GameObject towerObject)
    {
        if (towerObject == null) return null;
        MonoBehaviour[] behaviours = towerObject.GetComponents<MonoBehaviour>();
        for (int i = 0; i < behaviours.Length; i++)
        {
            if (behaviours[i] is ISelectableTower selectable) return selectable;
        }
        return null;
    }

    private static IEnumerator WaitForScene(string sceneName, float timeout)
    {
        float deadline = Time.realtimeSinceStartup + timeout;
        while (SceneManager.GetActiveScene().name != sceneName && Time.realtimeSinceStartup < deadline) yield return null;
        Require(SceneManager.GetActiveScene().name == sceneName, $"Timed out loading {sceneName}.");
    }

    private static T GetField<T>(object target, string name) where T : class
    {
        return target == null ? null : target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(target) as T;
    }

    private static void Require(bool condition, string message)
    {
        if (condition == false) throw new InvalidOperationException(message);
    }
}

public sealed class FeatureAreaTarget : MonoBehaviour, IAreaDamageTarget
{
    public int HitCount { get; private set; }
    public DamageFaction FactionValue { get; set; }
    public DamageFaction Faction => FactionValue;
    public bool IsAlive => true;
    public Transform DamageableTransform => transform;
    public void TakeDamage(float amount, DamageType damageType, GameObject source) => HitCount++;
    public void ResetHits() => HitCount = 0;
}
#endif
