using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using _02_Scripts._01_Datas;
using _02_Scripts._05_Enemy;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

[InitializeOnLoad]
public static class NewEnemyRosterPlayModeVerifier
{
    private const string PendingKey = "NewEnemyRosterPlayModeVerifier.Pending";
    private const string ResultKey = "NewEnemyRosterPlayModeVerifier.Result";
    private const string HealthBarOnlyKey = "NewEnemyRosterPlayModeVerifier.HealthBarOnly";
    private const string HealthBarPrefabPath = "Assets/05_Prefabs/EnemyHPSlider.prefab";

    private static readonly string[] StageScenePaths =
    {
        "Assets/01_Scenes/FirstStage.unity",
        "Assets/01_Scenes/TutorialStage.unity"
    };

    static NewEnemyRosterPlayModeVerifier()
    {
        EditorApplication.playModeStateChanged -= HandlePlayModeStateChanged;
        EditorApplication.playModeStateChanged += HandlePlayModeStateChanged;

        if (SessionState.GetBool(PendingKey, false) == false)
        {
            return;
        }

        int result = SessionState.GetInt(ResultKey, -1);
        if (EditorApplication.isPlaying)
        {
            EditorApplication.delayCall += Begin;
        }
        else if (result >= 0)
        {
            EditorApplication.delayCall += () => EditorApplication.Exit(result);
        }
    }

    [MenuItem("Tools/Tower of Guardians/Verify New Enemy Roster Play Mode")]
    public static void RunMenu()
    {
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo() == false)
        {
            return;
        }
        SessionState.SetBool(HealthBarOnlyKey, false);
        BeginRun();
    }

    public static void RunBatch()
    {
        SessionState.SetBool(HealthBarOnlyKey, false);
        BeginRun();
    }

    public static void RunHealthBarBatch()
    {
        SessionState.SetBool(HealthBarOnlyKey, true);
        BeginRun();
    }

    private static void BeginRun()
    {
        try
        {
            VerifySavedHealthBarConfiguration();
        }
        catch (Exception exception)
        {
            Debug.LogError("Enemy health-bar static verification failed: " + exception);
            SessionState.SetBool(PendingKey, false);
            SessionState.SetInt(ResultKey, 1);
            EditorApplication.delayCall += () => EditorApplication.Exit(1);
            return;
        }

        SessionState.SetBool(PendingKey, true);
        SessionState.SetInt(ResultKey, -1);
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        EditorApplication.EnterPlaymode();
    }

    private static void VerifySavedHealthBarConfiguration()
    {
        GameObject healthBarPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(HealthBarPrefabPath);
        RequireStatic(healthBarPrefab != null, "EnemyHPSlider prefab is missing.");
        SliderPositionAutoSetter prefabSetter = healthBarPrefab.GetComponent<SliderPositionAutoSetter>();
        RequireStatic(prefabSetter != null, "EnemyHPSlider is missing SliderPositionAutoSetter.");
        RequireStatic(Mathf.Approximately(prefabSetter.SpriteBoundsScreenGap, 10f),
            "EnemyHPSlider sprite-bounds screen gap is not 10px.");

        string[] dataGuids = AssetDatabase.FindAssets("t:EnemyData", new[] { "Assets/08_SO/Enemy" });
        RequireStatic(dataGuids.Length == 15,
            $"Expected 15 EnemyData assets but found {dataGuids.Length}.");
        for (int i = 0; i < dataGuids.Length; i++)
        {
            string dataPath = AssetDatabase.GUIDToAssetPath(dataGuids[i]);
            EnemyData data = AssetDatabase.LoadAssetAtPath<EnemyData>(dataPath);
            RequireStatic(data != null && data.EnemyPrefab != null,
                $"EnemyData or prefab is missing: {dataPath}");
            RequireStatic(data.EnemyPrefab.GetComponent<Enemy>() != null &&
                          data.EnemyPrefab.GetComponent<SpriteRenderer>() != null,
                $"Enemy prefab does not expose a root Enemy + SpriteRenderer contract: {dataPath}");
        }

        for (int i = 0; i < StageScenePaths.Length; i++)
        {
            string scenePath = StageScenePaths[i];
            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            EnemySpawner[] spawners = Object.FindObjectsByType<EnemySpawner>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);
            RequireStatic(spawners.Length == 1, $"{scenePath} must contain exactly one EnemySpawner.");

            SerializedObject serializedSpawner = new SerializedObject(spawners[0]);
            GameObject savedPrefab = serializedSpawner.FindProperty("hpSliderPrefab").objectReferenceValue as GameObject;
            Transform canvasRoot = serializedSpawner.FindProperty("canvasTransform").objectReferenceValue as Transform;
            Camera worldCamera = serializedSpawner.FindProperty("worldCamera").objectReferenceValue as Camera;
            RequireStatic(savedPrefab == healthBarPrefab, $"{scenePath} EnemySpawner has the wrong HP slider prefab.");
            Canvas savedCanvas = canvasRoot != null ? canvasRoot.GetComponentInParent<Canvas>() : null;
            RequireStatic(savedCanvas != null && savedCanvas.renderMode == RenderMode.ScreenSpaceOverlay,
                $"{scenePath} EnemySpawner canvasTransform is missing or is not under a Canvas.");
            RequireStatic(worldCamera != null, $"{scenePath} EnemySpawner worldCamera is missing.");
            RequireStatic(FindSceneObject("BossIntroRoot") != null && FindSceneObject("BossHealthBarRoot") != null,
                $"{scenePath} boss intro UI roots are missing.");
        }

        Debug.Log(
            "ENEMY_HEALTH_BAR_STATIC_VERIFICATION_PASSED: 15 EnemyData/prefab root renderers, EnemyHPSlider, " +
            "and FirstStage/TutorialStage EnemySpawner + Canvas + Camera connections are valid.");
    }

    private static GameObject FindSceneObject(string objectName)
    {
        Transform[] transforms = Object.FindObjectsByType<Transform>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None);
        for (int i = 0; i < transforms.Length; i++)
        {
            if (transforms[i].name == objectName)
            {
                return transforms[i].gameObject;
            }
        }

        return null;
    }

    private static void RequireStatic(bool condition, string message)
    {
        if (condition == false)
        {
            throw new InvalidOperationException(message);
        }
    }

    private static void HandlePlayModeStateChanged(PlayModeStateChange state)
    {
        if (SessionState.GetBool(PendingKey, false) == false)
        {
            return;
        }

        if (state == PlayModeStateChange.EnteredPlayMode)
        {
            EditorApplication.delayCall += Begin;
        }
        else if (state == PlayModeStateChange.EnteredEditMode)
        {
            int result = SessionState.GetInt(ResultKey, 1);
            SessionState.SetBool(PendingKey, false);
            EditorApplication.delayCall += () => EditorApplication.Exit(result);
        }
    }

    private static void Begin()
    {
        if (EditorApplication.isPlaying == false || Object.FindFirstObjectByType<NewEnemyRosterRuntimeVerifier>() != null)
        {
            return;
        }

        new GameObject("New Enemy Roster Runtime Verifier").AddComponent<NewEnemyRosterRuntimeVerifier>();
    }

    public static void Complete(bool success)
    {
        SessionState.SetInt(ResultKey, success ? 0 : 1);
        EditorApplication.ExitPlaymode();
    }

    public static bool IsHealthBarOnlyRun => SessionState.GetBool(HealthBarOnlyKey, false);
}

public sealed class NewEnemyRosterRuntimeVerifier : MonoBehaviour
{
    private const int MultiAttackCount = 20;
    private const int FixedRandomSeed = 20260621;
    private const float VerificationTimeScale = 12f;

    private static readonly VerificationSpec[] Specs =
    {
        new VerificationSpec("Wolf", "Assets/08_SO/Enemy/Wolf Enemy Data.asset", false, 1, true),
        new VerificationSpec("Goblin", "Assets/08_SO/Enemy/Goblin Enemy Data.asset", false, 1, true),
        new VerificationSpec("Mouse", "Assets/08_SO/Enemy/Mouse Enemy Data.asset", false, 1, true),
        new VerificationSpec("Cavalryman", "Assets/08_SO/Enemy/Cavalryman Enemy Data.asset", false, 1, true),
        new VerificationSpec("Wizard", "Assets/08_SO/Enemy/Wizard Boss Enemy Data.asset", true, 1, true),
        new VerificationSpec("Bee", "Assets/08_SO/Enemy/Bee Support Enemy Data.asset", false, 0, false),
        new VerificationSpec("Anubis", "Assets/08_SO/Enemy/Anubis Enemy Data.asset", true, 4, true),
        new VerificationSpec("Manticore", "Assets/08_SO/Enemy/Manticore Enemy Data.asset", true, 4, true),
        new VerificationSpec("RevivedStatue", "Assets/08_SO/Enemy/Revived Statue Enemy Data.asset", true, 4, true),
        new VerificationSpec("Snowy", "Assets/08_SO/Enemy/Snowy Enemy Data.asset", false, 1, true),
        new VerificationSpec("Elkman", "Assets/08_SO/Enemy/Elkman Enemy Data.asset", true, 1, true),
        new VerificationSpec("FrostGolem", "Assets/08_SO/Enemy/Frost Golem Enemy Data.asset", false, 1, true),
        new VerificationSpec("SpikedSlime", "Assets/08_SO/Enemy/Spiked Slime Enemy Data.asset", false, 1, true),
        new VerificationSpec("Northern", "Assets/08_SO/Enemy/Northern Enemy Data.asset", false, 1, true),
        new VerificationSpec("Northerner", "Assets/08_SO/Enemy/Northerner Enemy Data.asset", true, 1, true)
    };

    private readonly List<string> capturedErrors = new List<string>();
    private readonly Dictionary<string, HashSet<int>> selectedVariants = new Dictionary<string, HashSet<int>>();
    private PoolManager poolManager;
    private EnemySpawner enemySpawner;
    private TowerSpawner towerSpawner;
    private GameTimeController gameTimeController;
    private PlayerHP playerHp;
    private Transform[] path;
    private Camera worldCamera;
    private RectTransform healthBarRoot;
    private GameObject healthBarPrefab;
    private HealthBarViewer currentHealthBar;
    private GameObject currentRangedProjectilePrefab;
    private int currentRangedLaunchCount;
    private float previousTimeScale;
    private bool rendererFallbackVerified;
    private bool healthBarOnlyRun;

    private void Start()
    {
        previousTimeScale = Time.timeScale;
        healthBarOnlyRun = NewEnemyRosterPlayModeVerifier.IsHealthBarOnlyRun;
        Time.timeScale = VerificationTimeScale;
        Application.logMessageReceived += CaptureLog;
        WizardProjectile.Launched += HandleProjectileLaunched;
        StartCoroutine(DriveGuarded(RunVerification()));
    }

    private IEnumerator DriveGuarded(IEnumerator root)
    {
        Stack<IEnumerator> stack = new Stack<IEnumerator>();
        stack.Push(root);
        while (stack.Count > 0)
        {
            IEnumerator current = stack.Peek();
            bool moved;
            object yielded = null;
            try
            {
                moved = current.MoveNext();
                if (moved)
                {
                    yielded = current.Current;
                }
            }
            catch (Exception exception)
            {
                Finish(false, exception);
                yield break;
            }

            if (moved == false)
            {
                stack.Pop();
                continue;
            }

            if (yielded is IEnumerator nested)
            {
                stack.Push(nested);
                continue;
            }

            yield return yielded;
        }

        Finish(true, null);
    }

    private IEnumerator RunVerification()
    {
        CreateRuntimeWorld();
        yield return null;

        float playerHpAtStart = playerHp.CurrentHp;
        for (int i = 0; i < Specs.Length; i++)
        {
            VerificationSpec spec = Specs[i];
            EnemyData data = AssetDatabase.LoadAssetAtPath<EnemyData>(spec.DataPath);
            Require(data != null && data.EnemyPrefab != null, $"{spec.Name} EnemyData or prefab is missing.");
            Require(data.UsesRangedSoldierAttack == spec.IsRanged,
                $"{spec.Name} ranged classification changed before Play Mode verification.");

            Enemy enemy = SpawnFromPool(data);
            yield return WaitForRun(enemy, 3f, $"{spec.Name} did not initialize in Run.");
            yield return VerifyHealthBarTracking(spec, enemy);
            yield return VerifyAnimationSpriteFrames(spec, enemy);

            if (healthBarOnlyRun && spec.SupportsSoldierCombat)
            {
                yield return VerifyRepeatedCombat(spec, data, enemy, 1);
            }
            else if (spec.SupportsSoldierCombat && spec.AttackVariantCount > 1)
            {
                yield return VerifyRepeatedCombat(spec, data, enemy, MultiAttackCount);
            }
            else if (spec.SupportsSoldierCombat)
            {
                yield return VerifyRepeatedCombat(spec, data, enemy, 1);
            }

            Require(Mathf.Approximately(playerHp.CurrentHp, playerHpAtStart),
                $"{spec.Name} soldier combat changed PlayerHP.");

            Enemy pooledEnemy = enemy;
            yield return KillAndWaitForPool(enemy, spec.Name, false);
            yield return AssertHealthBarRemoved(spec.Name + " pool return");
            Enemy reusedEnemy = SpawnFromPool(data);
            Require(ReferenceEquals(pooledEnemy, reusedEnemy),
                $"{spec.Name} was not reused from PoolManager.");
            yield return WaitForRun(reusedEnemy, 3f, $"{spec.Name} pooled reuse did not reset to Run.");
            yield return null;
            AssertHealthBarPlacement(reusedEnemy, spec.Name + " pooled reuse");
            Require(CountActiveHealthBars() == 1,
                $"{spec.Name} pooled reuse created duplicate health bars.");
            AssertSpawnReset(reusedEnemy, spec);

            if (healthBarOnlyRun == false && spec.IsRanged)
            {
                yield return VerifyReusedSoldierRejectsOldProjectile(spec, data, reusedEnemy);
                Require(Mathf.Approximately(playerHp.CurrentHp, playerHpAtStart),
                    $"{spec.Name} stale projectile test changed PlayerHP.");
            }

            if (healthBarOnlyRun == false && spec.AttackVariantCount > 1 && spec.Name == "Anubis")
            {
                yield return VerifyDeathInterruptsAttack(spec, reusedEnemy);
            }
            else
            {
                yield return KillAndWaitForPool(reusedEnemy, spec.Name + " reused instance", false);
            }

            yield return AssertHealthBarRemoved(spec.Name + " reused pool return");
        }

        if (healthBarOnlyRun == false)
        {
            yield return VerifyNewBossContracts();
        }

        yield return VerifySoldierTransformOffsetMode();

        Require(capturedErrors.Count == 0,
            "Console errors occurred during verification: " + string.Join(" | ", capturedErrors));
    }

    private void CreateRuntimeWorld()
    {
        GameObject cameraObject = new GameObject("Verification World Camera", typeof(Camera));
        cameraObject.tag = "MainCamera";
        worldCamera = cameraObject.GetComponent<Camera>();
        worldCamera.orthographic = true;
        worldCamera.orthographicSize = 5f;
        cameraObject.transform.position = new Vector3(0f, 0f, -10f);

        GameObject canvasObject = new GameObject(
            "Verification Canvas",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        healthBarRoot = new GameObject("EnemyHpSliderRoot", typeof(RectTransform)).GetComponent<RectTransform>();
        healthBarRoot.SetParent(canvasObject.transform, false);
        healthBarRoot.anchorMin = Vector2.zero;
        healthBarRoot.anchorMax = Vector2.one;
        healthBarRoot.offsetMin = Vector2.zero;
        healthBarRoot.offsetMax = Vector2.zero;
        healthBarPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/05_Prefabs/EnemyHPSlider.prefab");
        Require(healthBarPrefab != null, "EnemyHPSlider prefab could not be loaded for Play Mode verification.");

        GameObject playerObject = new GameObject("Verification PlayerHP");
        playerObject.SetActive(false);
        Image redImage = new GameObject("Verification Damage Image", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image))
            .GetComponent<Image>();
        redImage.transform.SetParent(playerObject.transform, false);
        playerHp = playerObject.AddComponent<PlayerHP>();
        SerializedObject playerObjectData = new SerializedObject(playerHp);
        playerObjectData.FindProperty("imageScreenRed").objectReferenceValue = redImage;
        playerObjectData.ApplyModifiedPropertiesWithoutUndo();
        playerObject.SetActive(true);

        GameObject start = new GameObject("Verification Path Start");
        GameObject end = new GameObject("Verification Path End");
        start.transform.position = Vector3.zero;
        end.transform.position = new Vector3(100f, 0f, 0f);
        path = new[] { start.transform, end.transform };

        GameObject services = new GameObject("Verification Enemy Services");
        services.SetActive(false);
        poolManager = services.AddComponent<PoolManager>();
        towerSpawner = services.AddComponent<TowerSpawner>();
        gameTimeController = services.AddComponent<GameTimeController>();
        enemySpawner = services.AddComponent<EnemySpawner>();
        SerializedObject timeObject = new SerializedObject(gameTimeController);
        SerializedProperty speedMultipliers = timeObject.FindProperty("speedMultipliers");
        speedMultipliers.arraySize = 1;
        speedMultipliers.GetArrayElementAtIndex(0).floatValue = VerificationTimeScale;
        timeObject.FindProperty("defaultSpeedIndex").intValue = 0;
        timeObject.ApplyModifiedPropertiesWithoutUndo();
        SerializedObject spawnerObject = new SerializedObject(enemySpawner);
        spawnerObject.FindProperty("hpSliderPrefab").objectReferenceValue = healthBarPrefab;
        spawnerObject.FindProperty("canvasTransform").objectReferenceValue = healthBarRoot;
        spawnerObject.FindProperty("worldCamera").objectReferenceValue = worldCamera;
        spawnerObject.FindProperty("poolManager").objectReferenceValue = poolManager;
        spawnerObject.FindProperty("playerHp").objectReferenceValue = playerHp;
        spawnerObject.FindProperty("towerSpawner").objectReferenceValue = towerSpawner;
        spawnerObject.FindProperty("gameTimeController").objectReferenceValue = gameTimeController;
        SerializedProperty wayPoints = spawnerObject.FindProperty("wayPoints");
        wayPoints.arraySize = path.Length;
        for (int i = 0; i < path.Length; i++)
        {
            wayPoints.GetArrayElementAtIndex(i).objectReferenceValue = path[i];
        }
        spawnerObject.ApplyModifiedPropertiesWithoutUndo();
        services.SetActive(true);
    }

    private IEnumerator VerifyHealthBarTracking(VerificationSpec spec, Enemy enemy)
    {
        yield return null;
        yield return null;
        AssertHealthBarPlacement(enemy, spec.Name + " Run");

        HealthBarViewer previousViewer = currentHealthBar;
        currentHealthBar = enemySpawner.HealthBars.SpawnForSpriteBounds(
            enemy.Health,
            enemy.transform,
            enemy.RootSpriteRenderer);
        Require(currentHealthBar != null, $"{spec.Name} replacement health bar was not created.");
        Require(previousViewer == null || previousViewer.gameObject.activeSelf == false,
            $"{spec.Name} retained its previous health bar when a replacement was spawned.");
        yield return null;
        Require(CountActiveHealthBars() == 1,
            $"{spec.Name} has duplicate active health bars.");
        AssertHealthBarPlacement(enemy, spec.Name + " replacement");

        Vector3 originalPosition = enemy.transform.position;
        Vector3 originalScale = enemy.transform.localScale;
        bool originalFlipX = enemy.RootSpriteRenderer.flipX;
        bool originalRendererEnabled = enemy.RootSpriteRenderer.enabled;
        Vector3 originalCameraPosition = worldCamera.transform.position;
        float originalOrthographicSize = worldCamera.orthographicSize;
        try
        {
            enemy.transform.position = originalPosition + new Vector3(1.25f, 0.4f, 0f);
            yield return null;
            AssertHealthBarPlacement(enemy, spec.Name + " movement");

            enemy.RootSpriteRenderer.flipX = originalFlipX == false;
            yield return null;
            AssertHealthBarPlacement(enemy, spec.Name + " FlipX");

            enemy.transform.localScale = new Vector3(1.6f, 0.8f, 1f);
            yield return null;
            AssertHealthBarPlacement(enemy, spec.Name + " scale change");

            worldCamera.transform.position = originalCameraPosition + new Vector3(0.6f, 0.3f, 0f);
            worldCamera.orthographicSize = originalOrthographicSize * 1.4f;
            yield return null;
            AssertHealthBarPlacement(enemy, spec.Name + " camera pan/zoom");

            for (int i = 0; i < 3; i++)
            {
                yield return null;
                AssertHealthBarPlacement(enemy, spec.Name + " Run animation frame " + i);
            }

            if (rendererFallbackVerified == false)
            {
                enemy.RootSpriteRenderer.enabled = false;
                yield return null;
                Require(currentHealthBar != null && currentHealthBar.gameObject.activeInHierarchy,
                    spec.Name + " disabled-renderer fallback destroyed the health bar.");
                Vector3 expectedFallback = worldCamera.WorldToScreenPoint(enemy.transform.position) +
                                           new Vector3(0f, 40f, 0f);
                Require(Vector2.Distance(currentHealthBar.transform.position, expectedFallback) <= 1.5f,
                    spec.Name + " disabled-renderer fallback did not use the existing Transform offset.");
                enemy.RootSpriteRenderer.enabled = true;
                rendererFallbackVerified = true;
                yield return null;
                AssertHealthBarPlacement(enemy, spec.Name + " renderer fallback recovery");
            }
        }
        finally
        {
            enemy.transform.position = originalPosition;
            enemy.transform.localScale = originalScale;
            enemy.RootSpriteRenderer.flipX = originalFlipX;
            enemy.RootSpriteRenderer.enabled = originalRendererEnabled;
            worldCamera.transform.position = originalCameraPosition;
            worldCamera.orthographicSize = originalOrthographicSize;
        }

        yield return null;
        AssertHealthBarPlacement(enemy, spec.Name + " restored Run");
    }

    private IEnumerator VerifyAnimationSpriteFrames(VerificationSpec spec, Enemy enemy)
    {
        Animator animator = enemy.GetComponent<Animator>();
        SpriteRenderer renderer = enemy.RootSpriteRenderer;
        Require(animator != null && animator.runtimeAnimatorController != null && renderer != null,
            $"{spec.Name} animation-frame verification is missing Animator or SpriteRenderer.");

        Sprite originalSprite = renderer.sprite;
        bool animatorWasEnabled = animator.enabled;
        bool verifiedRun = false;
        bool verifiedAttack = false;
        bool verifiedDeath = false;
        animator.enabled = false;
        try
        {
            AnimationClip[] clips = animator.runtimeAnimatorController.animationClips;
            for (int i = 0; i < clips.Length; i++)
            {
                AnimationClip clip = clips[i];
                bool isRun = clip.name.IndexOf("Run", StringComparison.OrdinalIgnoreCase) >= 0;
                bool isAttack = clip.name.IndexOf("Attack", StringComparison.OrdinalIgnoreCase) >= 0;
                bool isDeath = clip.name.IndexOf("Death", StringComparison.OrdinalIgnoreCase) >= 0;
                if (isRun == false && isAttack == false && isDeath == false)
                {
                    continue;
                }

                List<Sprite> frames = GetSpriteFrames(clip);
                Require(frames.Count > 0, $"{spec.Name} {clip.name} has no SpriteRenderer frames.");
                for (int frameIndex = 0; frameIndex < frames.Count; frameIndex++)
                {
                    renderer.sprite = frames[frameIndex];
                    yield return null;
                    AssertHealthBarPlacement(
                        enemy,
                        $"{spec.Name} {clip.name} sprite frame {frameIndex}");
                }

                verifiedRun |= isRun;
                verifiedAttack |= isAttack;
                verifiedDeath |= isDeath;
            }

            Require(verifiedRun && verifiedDeath,
                $"{spec.Name} did not provide both Run and Death sprite frames.");
            if (spec.SupportsSoldierCombat)
            {
                Require(verifiedAttack, $"{spec.Name} did not provide Attack sprite frames.");
            }
        }
        finally
        {
            renderer.sprite = originalSprite;
            animator.enabled = animatorWasEnabled;
            enemy.GetComponent<EnemyAnimation>()?.ResetForSpawn();
        }

        yield return null;
        AssertHealthBarPlacement(enemy, spec.Name + " restored after sprite-frame sweep");
    }

    private static List<Sprite> GetSpriteFrames(AnimationClip clip)
    {
        List<Sprite> sprites = new List<Sprite>();
        EditorCurveBinding[] bindings = AnimationUtility.GetObjectReferenceCurveBindings(clip);
        for (int i = 0; i < bindings.Length; i++)
        {
            if (bindings[i].type != typeof(SpriteRenderer) || bindings[i].propertyName != "m_Sprite")
            {
                continue;
            }

            ObjectReferenceKeyframe[] frames = AnimationUtility.GetObjectReferenceCurve(clip, bindings[i]);
            for (int j = 0; j < frames.Length; j++)
            {
                if (frames[j].value is Sprite sprite)
                {
                    sprites.Add(sprite);
                }
            }
        }

        return sprites;
    }

    private void AssertHealthBarPlacement(Enemy enemy, string label)
    {
        Require(enemy != null && enemy.RootSpriteRenderer != null,
            $"{label} has no root SpriteRenderer.");
        Require(currentHealthBar != null && currentHealthBar.gameObject.activeInHierarchy,
            $"{label} health bar is missing or inactive.");

        SliderPositionAutoSetter setter = currentHealthBar.GetComponent<SliderPositionAutoSetter>();
        RectTransform barRect = currentHealthBar.transform as RectTransform;
        Require(setter != null && barRect != null, $"{label} health bar components are incomplete.");
        Require(setter.IsFollowingSpriteBounds && setter.TargetSpriteRenderer == enemy.RootSpriteRenderer,
            $"{label} is not following the Enemy root SpriteRenderer bounds contract.");
        setter.RefreshPosition();
        Canvas.ForceUpdateCanvases();

        Bounds bounds = enemy.RootSpriteRenderer.bounds;
        Vector3 spriteTop = worldCamera.WorldToScreenPoint(
            new Vector3(bounds.center.x, bounds.max.y, bounds.center.z));
        Vector3[] corners = new Vector3[4];
        barRect.GetWorldCorners(corners);
        Vector2 bottomLeft = RectTransformUtility.WorldToScreenPoint(null, corners[0]);
        Vector2 bottomRight = RectTransformUtility.WorldToScreenPoint(null, corners[3]);
        Vector2 topRight = RectTransformUtility.WorldToScreenPoint(null, corners[2]);
        Vector2 bottomCenter = (bottomLeft + bottomRight) * 0.5f;
        Vector2 barCenter = (bottomLeft + topRight) * 0.5f;
        float expectedBottomY = spriteTop.y + setter.SpriteBoundsScreenGap;

        Require(Mathf.Abs(barCenter.x - spriteTop.x) <= 1.5f,
            $"{label} horizontal center is {barCenter.x:F2}px, expected {spriteTop.x:F2}px.");
        Require(bottomCenter.y >= spriteTop.y + setter.SpriteBoundsScreenGap - 1f,
            $"{label} health bar bottom overlaps the sprite top: bottom={bottomCenter.y:F2}, top={spriteTop.y:F2}.");
        Require(Mathf.Abs(bottomCenter.y - expectedBottomY) <= 1.5f,
            $"{label} screen gap is {bottomCenter.y - spriteTop.y:F2}px, expected {setter.SpriteBoundsScreenGap:F2}px.");
    }

    private IEnumerator AssertHealthBarRemoved(string label)
    {
        yield return null;
        yield return null;
        Require(CountActiveHealthBars() == 0, $"{label} left an active health bar behind.");
        Require(healthBarRoot.GetComponentsInChildren<HealthBarViewer>(true).Length == 0,
            $"{label} left a destroyed/inactive health bar object under the Canvas.");
        currentHealthBar = null;
    }

    private int CountActiveHealthBars()
    {
        return healthBarRoot.GetComponentsInChildren<HealthBarViewer>(false).Length;
    }

    private IEnumerator VerifyNewBossContracts()
    {
        EnemyData revived = AssetDatabase.LoadAssetAtPath<EnemyData>(
            "Assets/08_SO/Enemy/Revived Statue Enemy Data.asset");
        EnemyData frost = AssetDatabase.LoadAssetAtPath<EnemyData>(
            "Assets/08_SO/Enemy/Frost Golem Enemy Data.asset");
        Require(revived != null && frost != null, "New boss EnemyData assets are missing.");

        EnemyData[] bosses = { revived, frost };
        for (int i = 0; i < bosses.Length; i++)
        {
            EnemyData data = bosses[i];
            Require(data.BossIntroData != null && data.BossIntroData.HasValidBossId,
                $"{data.name} has no valid BossIntroData.");
            Require(data.TowerDestructionAbility != null && data.TowerDestructionAbility.AttackRange > 0f,
                $"{data.name} has no usable tower-destruction profile.");
            Require(data.EnemyPrefab.GetComponents<BossTowerDestructionAbility>().Length == 1,
                $"{data.name} prefab does not contain exactly one shared tower-destruction component.");

            yield return VerifyBossIntroAndMovement(data);
            yield return VerifyBossAbilityGuardsAndReuse(data);
            yield return VerifyBossBaseArrival(data);
        }
    }

    private IEnumerator VerifyBossIntroAndMovement(EnemyData data)
    {
        BossIntroSpawnCoordinator coordinator = CreateBossIntroRig(out BossIntroDirector director);
        Transform introStart = new GameObject(data.name + " Intro Path Start").transform;
        Transform introEnd = new GameObject(data.name + " Intro Path End").transform;
        introStart.position = new Vector3(0f, -8f, 0f);
        introEnd.position = introStart.position + Vector3.right * 100f;

        Enemy enemy = SpawnBoss(data, new[] { introStart, introEnd }, true, false);
        Vector3 pausedPosition = enemy.transform.position;
        RosterVerifierTower tower = CreateTowerTarget(
            data.name + " Intro Guard Tower",
            pausedPosition + Vector3.right * Mathf.Min(6f, data.TowerDestructionAbility.AttackRange));

        Require(coordinator.HandleSpawnedBoss(
                new BossIntroRequest(data.BossIntroData, enemy.gameObject), enemy),
            $"{data.name} boss intro did not start through BossIntroSpawnCoordinator.");
        Require(director.IsPlaying && enemy.IsPausedForIntro && gameTimeController.IsPaused,
            $"{data.name} intro did not pause the boss and game time.");

        yield return new WaitForSecondsRealtime(0.75f);
        Require(director.IsPlaying && enemy.IsPausedForIntro,
            $"{data.name} intro ended before its configured duration.");
        Require(Vector3.Distance(enemy.transform.position, pausedPosition) <= 0.001f,
            $"{data.name} moved during its boss intro.");
        Require(tower.DestroyCount == 0,
            $"{data.name} destroyed a tower during its boss intro.");

        float introDeadline = Time.realtimeSinceStartup + 8f;
        while (director.IsPlaying)
        {
            Require(Time.realtimeSinceStartup < introDeadline,
                $"{data.name} boss intro did not finish.");
            yield return null;
        }

        Require(enemy.IsPausedForIntro == false && gameTimeController.IsPaused == false,
            $"{data.name} did not resume after its boss intro.");
        Vector3 resumedPosition = enemy.transform.position;
        yield return new WaitForSecondsRealtime(0.25f);
        Require(enemy.transform.position.x > resumedPosition.x,
            $"{data.name} movement did not resume after its boss intro.");

        float towerDeadline = Time.realtimeSinceStartup + 3f;
        while (tower.DestroyCount == 0)
        {
            Require(Time.realtimeSinceStartup < towerDeadline,
                $"{data.name} did not use the shared tower-destruction ability after its intro.");
            yield return null;
        }
        Require(tower.DestroyCount == 1,
            $"{data.name} destroyed the same tower more than once.");

        yield return KillAndWaitForPool(enemy, data.name + " intro instance", false);
        Object.Destroy(coordinator.gameObject);
        Object.Destroy(tower.gameObject);
        Object.Destroy(introStart.gameObject);
        Object.Destroy(introEnd.gameObject);
        yield return null;
    }

    private IEnumerator VerifyBossAbilityGuardsAndReuse(EnemyData data)
    {
        Enemy enemy = SpawnBoss(data, path, false, true);
        RosterVerifierTower tower = CreateTowerTarget(
            data.name + " Guard Tower",
            enemy.transform.position + Vector3.right * Mathf.Min(6f, data.TowerDestructionAbility.AttackRange));

        Require(gameTimeController.RequestPause(this),
            $"{data.name} pause guard could not request a pause.");
        yield return new WaitForSecondsRealtime(0.8f);
        Require(tower.DestroyCount == 0,
            $"{data.name} destroyed a tower while the game was paused.");
        Require(gameTimeController.ReleasePause(this),
            $"{data.name} pause guard could not release its pause.");

        RosterVerifierSoldierBlocker blocker = CreateSoldierBlocker(
            data.name + " Ability Guard Soldier",
            enemy.transform.position + Vector3.right * 0.25f);
        Require(enemy.TryReserveForBarracks(blocker) && enemy.TryBlockForBarracks(blocker),
            $"{data.name} could not enter Barracks blocking for ability verification.");
        yield return new WaitForSecondsRealtime(0.8f);
        Require(tower.DestroyCount == 0,
            $"{data.name} destroyed a tower while blocked by a Barracks soldier.");

        Enemy pooledEnemy = enemy;
        enemy.Health.TakeDamage(100000f);
        float deathDeadline = Time.realtimeSinceStartup + 5f;
        while (enemy.gameObject.activeInHierarchy)
        {
            Require(Time.realtimeSinceStartup < deathDeadline,
                $"{data.name} did not return to the pool after dying during ability verification.");
            Require(tower.DestroyCount == 0,
                $"{data.name} destroyed a tower while dead or dying.");
            yield return null;
        }

        Object.Destroy(blocker.gameObject);
        Enemy reusedEnemy = SpawnBoss(data, path, false, true);
        Require(ReferenceEquals(pooledEnemy, reusedEnemy),
            $"{data.name} ability owner was not reused from PoolManager.");
        Require(reusedEnemy.IsBlockedByBarracks == false && reusedEnemy.IsPausedForIntro == false,
            $"{data.name} retained blocked or intro state after pool reuse.");

        float reuseDeadline = Time.realtimeSinceStartup + 3f;
        while (tower.DestroyCount == 0)
        {
            Require(Time.realtimeSinceStartup < reuseDeadline,
                $"{data.name} shared ability did not restart after pool reuse.");
            yield return null;
        }
        Require(tower.DestroyCount == 1,
            $"{data.name} pooled ability destroyed the same tower more than once.");

        yield return KillAndWaitForPool(reusedEnemy, data.name + " reused ability instance", false);
        Object.Destroy(tower.gameObject);
        yield return null;
    }

    private IEnumerator VerifyBossBaseArrival(EnemyData data)
    {
        Transform baseStart = new GameObject(data.name + " Base Path Start").transform;
        Transform baseEnd = new GameObject(data.name + " Base Path End").transform;
        baseStart.position = new Vector3(0f, -12f, 0f);
        baseEnd.position = baseStart.position + Vector3.right * 15f;

        float hpBefore = playerHp.CurrentHp;
        int reachCount = 0;
        Enemy trackedEnemy = null;
        Action<Enemy> handler = reached =>
        {
            if (ReferenceEquals(reached, trackedEnemy))
            {
                reachCount++;
            }
        };
        enemySpawner.EnemyReachedBase += handler;
        try
        {
            trackedEnemy = SpawnBoss(data, new[] { baseStart, baseEnd }, false, false);
            yield return new WaitForSecondsRealtime(0.2f);
            Require(Mathf.Approximately(playerHp.CurrentHp, hpBefore),
                $"{data.name} damaged PlayerHP before reaching the final WayPoint.");

            float arrivalDeadline = Time.realtimeSinceStartup + 6f;
            while (trackedEnemy.gameObject.activeInHierarchy)
            {
                Require(Time.realtimeSinceStartup < arrivalDeadline,
                    $"{data.name} did not complete its base interaction and return to the pool.");
                yield return null;
            }

            Require(reachCount == 1,
                $"{data.name} applied its base-arrival path {reachCount} times instead of once.");
            Require(Mathf.Approximately(playerHp.CurrentHp, hpBefore - data.DamageToPlayer),
                $"{data.name} did not apply exactly its configured Player damage once.");

            Enemy reusedAfterArrival = SpawnBoss(data, path, false, true);
            Require(ReferenceEquals(trackedEnemy, reusedAfterArrival),
                $"{data.name} was not returned through CompleteEnemyBaseInteraction/PoolManager.");
            yield return KillAndWaitForPool(reusedAfterArrival, data.name + " post-arrival reuse", false);
        }
        finally
        {
            enemySpawner.EnemyReachedBase -= handler;
            Object.Destroy(baseStart.gameObject);
            Object.Destroy(baseEnd.gameObject);
        }
    }

    private Enemy SpawnBoss(EnemyData data, Transform[] bossPath, bool startPausedForIntro, bool stopMovement)
    {
        GameObject instance = poolManager.Get(data.MonsterType, data.EnemyPrefab);
        Require(instance != null, $"PoolManager could not spawn boss {data.name}.");
        Enemy enemy = instance.GetComponent<Enemy>();
        Require(enemy != null, $"{data.name} prefab is missing Enemy.");
        enemy.Setup(enemySpawner, bossPath, data, null, startPausedForIntro);
        if (stopMovement)
        {
            StopEnemyMovement(enemy);
            enemy.transform.position = Vector3.zero;
        }
        return enemy;
    }

    private BossIntroSpawnCoordinator CreateBossIntroRig(out BossIntroDirector director)
    {
        GameObject viewObject = new GameObject(
            "Boss Intro Verification Rig",
            typeof(RectTransform),
            typeof(CanvasGroup));
        viewObject.SetActive(false);
        BossIntroView view = viewObject.AddComponent<BossIntroView>();
        RectTransform comicBackground = new GameObject("Comic Background", typeof(RectTransform))
            .GetComponent<RectTransform>();
        RectTransform diagonalBanner = new GameObject("Diagonal Banner", typeof(RectTransform))
            .GetComponent<RectTransform>();
        comicBackground.SetParent(viewObject.transform, false);
        diagonalBanner.SetParent(viewObject.transform, false);

        SerializedObject viewData = new SerializedObject(view);
        viewData.FindProperty("rootCanvasGroup").objectReferenceValue = viewObject.GetComponent<CanvasGroup>();
        viewData.FindProperty("comicBackground").objectReferenceValue = comicBackground;
        viewData.FindProperty("diagonalBanner").objectReferenceValue = diagonalBanner;
        viewData.ApplyModifiedPropertiesWithoutUndo();

        director = viewObject.AddComponent<BossIntroDirector>();
        SerializedObject directorData = new SerializedObject(director);
        directorData.FindProperty("bossIntroView").objectReferenceValue = view;
        string[] zeroDurations =
        {
            "overlayFadeDuration", "backgroundInDuration", "impactFlashDuration", "bannerInDuration",
            "textPopDuration", "bossImageInDuration", "healthBarInDuration", "outroFadeDuration",
            "cameraShakeDuration"
        };
        for (int i = 0; i < zeroDurations.Length; i++)
        {
            directorData.FindProperty(zeroDurations[i]).floatValue = 0f;
        }
        directorData.ApplyModifiedPropertiesWithoutUndo();

        StageBossIntroTracker tracker = viewObject.AddComponent<StageBossIntroTracker>();
        BossIntroSpawnCoordinator coordinator = viewObject.AddComponent<BossIntroSpawnCoordinator>();
        SerializedObject coordinatorData = new SerializedObject(coordinator);
        coordinatorData.FindProperty("stageBossIntroTracker").objectReferenceValue = tracker;
        coordinatorData.FindProperty("bossIntroDirector").objectReferenceValue = director;
        coordinatorData.FindProperty("gameTimeController").objectReferenceValue = gameTimeController;
        coordinatorData.ApplyModifiedPropertiesWithoutUndo();
        viewObject.SetActive(true);
        return coordinator;
    }

    private RosterVerifierTower CreateTowerTarget(string objectName, Vector3 position)
    {
        GameObject target = new GameObject(objectName);
        target.transform.position = position;
        RosterVerifierTower tower = target.AddComponent<RosterVerifierTower>();
        tower.Initialize(towerSpawner);
        return tower;
    }

    private IEnumerator VerifySoldierTransformOffsetMode()
    {
        RosterVerifierSoldierBlocker soldier = CreateSoldierBlocker(
            "Health Bar Soldier Regression",
            new Vector3(-1f, -0.5f, 0f));
        HealthBarPresenter presenter = soldier.gameObject.AddComponent<HealthBarPresenter>();
        presenter.Show(soldier.Health, enemySpawner.HealthBars, soldier.transform);
        yield return null;

        HealthBarViewer[] viewers = healthBarRoot.GetComponentsInChildren<HealthBarViewer>(false);
        Require(viewers.Length == 1, "Soldier Transform-offset mode did not create exactly one health bar.");
        currentHealthBar = viewers[0];
        SliderPositionAutoSetter setter = currentHealthBar.GetComponent<SliderPositionAutoSetter>();
        Require(setter != null && setter.IsFollowingSpriteBounds == false,
            "Soldier health bar was changed to SpriteRenderer-bounds mode.");

        Vector3 expectedPosition = worldCamera.WorldToScreenPoint(soldier.transform.position) +
                                   new Vector3(0f, 40f, 0f);
        Require(Vector2.Distance(currentHealthBar.transform.position, expectedPosition) <= 1.5f,
            "Soldier health bar no longer uses its existing Transform + screenOffset position.");

        soldier.transform.position += new Vector3(0.75f, 0.3f, 0f);
        yield return null;
        expectedPosition = worldCamera.WorldToScreenPoint(soldier.transform.position) + new Vector3(0f, 40f, 0f);
        Require(Vector2.Distance(currentHealthBar.transform.position, expectedPosition) <= 1.5f,
            "Soldier health bar did not follow movement in Transform-offset mode.");

        presenter.Hide();
        Object.Destroy(soldier.gameObject);
        yield return AssertHealthBarRemoved("Soldier presenter Hide");
    }

    private IEnumerator VerifyRepeatedCombat(
        VerificationSpec spec,
        EnemyData data,
        Enemy enemy,
        int attackCount)
    {
        RosterVerifierSoldierBlocker blocker = CreateSoldierBlocker(
            spec.Name + " Soldier Target",
            enemy.transform.position + Vector3.right * 0.25f);
        EnemyAnimation animation = enemy.GetComponent<EnemyAnimation>();
        Animator animator = enemy.GetComponent<Animator>();
        Require(animation != null && animator != null, $"{spec.Name} is missing animation components.");

        List<int> selections = new List<int>();
        int selectionStateViolations = 0;
        Action<int> selectionHandler = variant =>
        {
            selections.Add(variant);
            if (animator.GetCurrentAnimatorStateInfo(0).IsName(EnemyAnimation.DefaultStateName) == false)
            {
                selectionStateViolations++;
            }
        };

        Random.State previousRandomState = Random.state;
        if (spec.AttackVariantCount > 1)
        {
            Random.InitState(FixedRandomSeed);
        }

        animation.AttackVariantSelected += selectionHandler;
        currentRangedProjectilePrefab = spec.IsRanged ? data.RangedProjectilePrefab : null;
        currentRangedLaunchCount = 0;
        bool observedAttackFrame = false;
        try
        {
            Require(enemy.TryReserveForBarracks(blocker), $"{spec.Name} could not reserve a soldier blocker.");
            Require(enemy.TryBlockForBarracks(blocker), $"{spec.Name} could not enter soldier combat.");

            float deadline = Time.realtimeSinceStartup + 45f;
            while ((spec.IsRanged ? currentRangedLaunchCount : blocker.HitCount) < attackCount)
            {
                Require(Time.realtimeSinceStartup < deadline,
                    $"{spec.Name} did not complete {attackCount} combat attacks before timeout. " +
                    $"selected={selections.Count}, hits={blocker.HitCount}, projectiles={currentRangedLaunchCount}");
                AnimatorStateInfo currentState = animator.GetCurrentAnimatorStateInfo(0);
                if (observedAttackFrame == false &&
                    currentState.IsName(EnemyAnimation.DefaultStateName) == false &&
                    currentState.IsName(EnemyAnimation.DeathStateName) == false)
                {
                    observedAttackFrame = true;
                    AssertHealthBarPlacement(enemy, spec.Name + " Attack animation frame");
                }
                yield return null;
            }

            enemy.ReleaseBarracksBlock(blocker);
            yield return WaitForRun(enemy, 3f, $"{spec.Name} did not return to Run after Attack.");
            yield return new WaitForSeconds(0.2f);

            Require(selections.Count == attackCount,
                $"{spec.Name} selected {selections.Count} attacks for {attackCount} combat executions.");
            Require(selectionStateViolations == 0,
                $"{spec.Name} selected a new variant before the previous Attack returned to Run.");
            Require(observedAttackFrame, $"{spec.Name} Attack animation frame was not observed.");
            if (spec.IsRanged)
            {
                Require(currentRangedLaunchCount == attackCount,
                    $"{spec.Name} launched {currentRangedLaunchCount} projectiles for {attackCount} attacks.");
                Require(blocker.HitCount <= attackCount,
                    $"{spec.Name} applied duplicate projectile damage during one or more attacks.");
            }
            else
            {
                Require(blocker.HitCount == attackCount,
                    $"{spec.Name} applied {blocker.HitCount} melee hits for {attackCount} attacks.");
            }

            HashSet<int> distinct = new HashSet<int>(selections);
            selectedVariants[spec.Name] = distinct;
            if (spec.AttackVariantCount > 1 && attackCount >= MultiAttackCount)
            {
                Require(distinct.Count == spec.AttackVariantCount,
                    $"{spec.Name} fixed-seed 20-attack run selected {distinct.Count}/{spec.AttackVariantCount} variants.");
            }
            else if (spec.AttackVariantCount > 1)
            {
                Require(distinct.Count == 1 && selections[0] >= 0 && selections[0] < spec.AttackVariantCount,
                    $"{spec.Name} single Attack selected an invalid variant.");
            }
            else
            {
                Require(distinct.SetEquals(new[] { 0 }), $"{spec.Name} single Attack selected an unexpected variant.");
            }
        }
        finally
        {
            animation.AttackVariantSelected -= selectionHandler;
            Random.state = previousRandomState;
            currentRangedProjectilePrefab = null;
            Object.Destroy(blocker.gameObject);
        }
    }

    private IEnumerator VerifyReusedSoldierRejectsOldProjectile(
        VerificationSpec spec,
        EnemyData data,
        Enemy enemy)
    {
        RosterVerifierSoldierBlocker blocker = CreateSoldierBlocker(
            spec.Name + " Reused Soldier Target",
            enemy.transform.position + Vector3.right * 3f);
        currentRangedProjectilePrefab = data.RangedProjectilePrefab;
        currentRangedLaunchCount = 0;

        Require(enemy.TryReserveForBarracks(blocker),
            $"{spec.Name} could not reserve the reused-soldier target.");
        Require(enemy.TryBlockForBarracks(blocker),
            $"{spec.Name} could not start the reused-soldier projectile test.");

        float deadline = Time.realtimeSinceStartup + 4f;
        while (currentRangedLaunchCount < 1)
        {
            Require(Time.realtimeSinceStartup < deadline,
                $"{spec.Name} did not launch a projectile for the reused-soldier test.");
            yield return null;
        }

        int oldLifeVersion = blocker.Health.LifeVersion;
        blocker.ReuseLife();
        Require(blocker.Health.LifeVersion != oldLifeVersion,
            $"{spec.Name} reused soldier did not advance its life version.");
        float reusedHealth = blocker.Health.CurrentHealth;
        yield return new WaitForSeconds(1f);
        Require(Mathf.Approximately(blocker.Health.CurrentHealth, reusedHealth),
            $"{spec.Name} projectile from an old soldier life damaged the reused soldier.");
        Require(currentRangedLaunchCount == 1,
            $"{spec.Name} launched extra projectiles after the target life changed.");

        enemy.ReleaseBarracksBlock(blocker);
        yield return WaitForRun(enemy, 3f, $"{spec.Name} did not return to Run after stale projectile cancellation.");
        currentRangedProjectilePrefab = null;
        Object.Destroy(blocker.gameObject);
    }

    private IEnumerator VerifyDeathInterruptsAttack(VerificationSpec spec, Enemy enemy)
    {
        RosterVerifierSoldierBlocker blocker = CreateSoldierBlocker(
            spec.Name + " Death Interrupt Soldier",
            enemy.transform.position + Vector3.right * 0.25f);
        EnemyAnimation animation = enemy.GetComponent<EnemyAnimation>();
        Animator animator = enemy.GetComponent<Animator>();
        int selections = 0;
        Action<int> handler = _ => selections++;
        animation.AttackVariantSelected += handler;
        try
        {
            Require(enemy.TryReserveForBarracks(blocker),
                $"{spec.Name} could not reserve a blocker for death interruption.");
            Require(enemy.TryBlockForBarracks(blocker),
                $"{spec.Name} could not begin an attack before death interruption.");
            Require(selections == 1, $"{spec.Name} did not select exactly one attack before death.");

            enemy.Health.TakeDamage(100000f);
            Require(enemy.State == EnemyState.Dying, $"{spec.Name} did not enter Dying during Attack.");

            bool enteredDeath = false;
            float deadline = Time.realtimeSinceStartup + 5f;
            while (enemy.gameObject.activeInHierarchy)
            {
                Require(Time.realtimeSinceStartup < deadline,
                    $"{spec.Name} did not finish Death after attack interruption.");
                AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
                if (state.IsName(EnemyAnimation.DeathStateName))
                {
                    enteredDeath = true;
                }
                if (enteredDeath)
                {
                    Require(state.IsName(EnemyAnimation.DefaultStateName) == false,
                        $"{spec.Name} returned to Run during Death.");
                }
                yield return null;
            }

            Require(enteredDeath, $"{spec.Name} never entered the Death state.");
            Require(selections == 1, $"{spec.Name} selected another Attack after Death began.");
        }
        finally
        {
            animation.AttackVariantSelected -= handler;
            Object.Destroy(blocker.gameObject);
        }
    }

    private IEnumerator KillAndWaitForPool(Enemy enemy, string label, bool attackWasInProgress)
    {
        enemy.Health.TakeDamage(100000f);
        Require(enemy.State == EnemyState.Dying, $"{label} did not enter Dying.");

        Animator animator = enemy.GetComponent<Animator>();
        bool enteredDeath = false;
        float deadline = Time.realtimeSinceStartup + 5f;
        while (enemy.gameObject.activeInHierarchy)
        {
            Require(Time.realtimeSinceStartup < deadline, $"{label} did not return to the pool after Death.");
            if (animator.GetCurrentAnimatorStateInfo(0).IsName(EnemyAnimation.DeathStateName))
            {
                enteredDeath = true;
            }
            if (attackWasInProgress && enteredDeath)
            {
                Require(animator.GetCurrentAnimatorStateInfo(0).IsName(EnemyAnimation.DefaultStateName) == false,
                    $"{label} returned to Run during Death.");
            }
            yield return null;
        }

        Require(enteredDeath, $"{label} never played Death before pooling.");
    }

    private Enemy SpawnFromPool(EnemyData data)
    {
        GameObject instance = poolManager.Get(data.MonsterType, data.EnemyPrefab);
        Require(instance != null, $"PoolManager could not spawn {data.name}.");
        Enemy enemy = instance.GetComponent<Enemy>();
        Require(enemy != null, $"{data.name} prefab is missing Enemy.");
        enemy.Setup(enemySpawner, path, data, null);
        StopEnemyMovement(enemy);
        enemy.transform.position = Vector3.zero;
        currentHealthBar = enemySpawner.HealthBars.SpawnForSpriteBounds(
            enemy.Health,
            enemy.transform,
            enemy.RootSpriteRenderer);
        Require(currentHealthBar != null, $"{data.name} health bar could not be spawned.");
        return enemy;
    }

    private static void StopEnemyMovement(Enemy enemy)
    {
        MethodInfo stop = typeof(Enemy).GetMethod("StopMoveCoroutine", BindingFlags.Instance | BindingFlags.NonPublic);
        stop?.Invoke(enemy, null);
    }

    private static IEnumerator WaitForRun(Enemy enemy, float timeout, string failureMessage)
    {
        Animator animator = enemy.GetComponent<Animator>();
        float deadline = Time.realtimeSinceStartup + timeout;
        while (animator.GetCurrentAnimatorStateInfo(0).IsName(EnemyAnimation.DefaultStateName) == false)
        {
            Require(Time.realtimeSinceStartup < deadline, failureMessage);
            yield return null;
        }
    }

    private static void AssertSpawnReset(Enemy enemy, VerificationSpec spec)
    {
        Animator animator = enemy.GetComponent<Animator>();
        EnemyAnimation animation = enemy.GetComponent<EnemyAnimation>();
        Require(animator.GetBool(EnemyAnimation.DeathBoolName) == false,
            $"{spec.Name} pooled reuse retained IsDeath.");
        Require(animation.CurrentAttackVariant == 0,
            $"{spec.Name} pooled reuse retained AttackVariant {animation.CurrentAttackVariant}.");
        if (spec.AttackVariantCount > 1)
        {
            Require(animator.GetInteger(EnemyAnimation.AttackVariantParameterName) == 0,
                $"{spec.Name} Animator retained AttackVariant after pooling.");
        }
    }

    private static RosterVerifierSoldierBlocker CreateSoldierBlocker(string objectName, Vector3 position)
    {
        GameObject target = new GameObject(objectName, typeof(CircleCollider2D), typeof(SoldierHealth), typeof(RosterVerifierSoldierBlocker));
        target.transform.position = position;
        CircleCollider2D collider = target.GetComponent<CircleCollider2D>();
        collider.isTrigger = true;
        collider.radius = 0.15f;
        RosterVerifierSoldierBlocker blocker = target.GetComponent<RosterVerifierSoldierBlocker>();
        blocker.Initialize();
        return blocker;
    }

    private void HandleProjectileLaunched(WizardProjectile projectile)
    {
        if (projectile != null && projectile.SourcePrefab == currentRangedProjectilePrefab)
        {
            currentRangedLaunchCount++;
        }
    }

    private void CaptureLog(string condition, string stackTrace, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert ||
            condition.IndexOf("MissingReferenceException", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            capturedErrors.Add(condition);
        }
    }

    private void Finish(bool success, Exception exception)
    {
        Application.logMessageReceived -= CaptureLog;
        WizardProjectile.Launched -= HandleProjectileLaunched;
        Time.timeScale = previousTimeScale;

        if (success)
        {
            if (healthBarOnlyRun)
            {
                Debug.Log(
                    "ENEMY_HEALTH_BAR_PLAYMODE_VERIFICATION_PASSED: 15 EnemyData/prefabs passed " +
                    "SpriteRenderer-bounds placement in Run/Attack/Death, movement, FlipX, scale, camera pan/zoom, " +
                    "disabled-renderer fallback, pooled death/reuse duplicate-leak checks, and Soldier Transform-offset regression.");
                NewEnemyRosterPlayModeVerifier.Complete(true);
                return;
            }

            List<string> variantSummary = new List<string>();
            foreach (KeyValuePair<string, HashSet<int>> pair in selectedVariants)
            {
                List<int> values = new List<int>(pair.Value);
                values.Sort();
                variantSummary.Add(pair.Key + "=[" + string.Join(",", values) + "]");
            }
            Debug.Log(
                "NEW_ENEMY_ROSTER_PLAYMODE_VERIFICATION_PASSED: 15 pooled spawn/reuse Run resets, Attack-to-Run where supported, Death-to-pool, " +
                "SpriteRenderer-bounds health bars across Run/Attack/Death frames, movement, FlipX, camera pan/zoom, " +
                "pool reuse without duplicate/leaked bars, Soldier Transform-offset regression, ranged soldier attacks without PlayerHP damage, " +
                "stale soldier-life rejection, fixed-seed 20-attack variant coverage, one-hit/one-launch guards, and Death interruption passed. " +
                "Variants: " + string.Join("; ", variantSummary));
            Debug.Log(
                "NEW_ENEMY_BOSS_PLAYMODE_VERIFICATION_PASSED: Revived Statue and Frost Golem intros paused ability/movement and resumed, " +
                "Barracks/pause/death guards held, in-range tower destruction restarted after pool reuse, " +
                "ranged/melee soldier attacks stayed distinct, and final-WayPoint Player damage occurred exactly once before pool return.");
        }
        else
        {
            Debug.LogError("New enemy roster Play Mode verification failed: " + exception);
        }

        NewEnemyRosterPlayModeVerifier.Complete(success);
    }

    private static void Require(bool condition, string message)
    {
        if (condition == false)
        {
            throw new InvalidOperationException(message);
        }
    }

    private sealed class VerificationSpec
    {
        public VerificationSpec(
            string name,
            string dataPath,
            bool isRanged,
            int attackVariantCount,
            bool supportsSoldierCombat)
        {
            Name = name;
            DataPath = dataPath;
            IsRanged = isRanged;
            AttackVariantCount = attackVariantCount;
            SupportsSoldierCombat = supportsSoldierCombat;
        }

        public string Name { get; }
        public string DataPath { get; }
        public bool IsRanged { get; }
        public int AttackVariantCount { get; }
        public bool SupportsSoldierCombat { get; }
    }
}

public sealed class RosterVerifierSoldierBlocker : MonoBehaviour, IEnemyBlocker
{
    private SoldierHealth health;
    private float lastHealth;
    private bool suppressHealthTracking;

    public bool CanBlockEnemy => health != null && health.IsAlive;
    public Transform BlockerTransform => transform;
    public IDamageable DamageTarget => health;
    public SoldierHealth Health => health;
    public int HitCount { get; private set; }

    public void Initialize()
    {
        health = GetComponent<SoldierHealth>();
        health.HealthChanged -= HandleHealthChanged;
        health.HealthChanged += HandleHealthChanged;
        suppressHealthTracking = true;
        health.Initialize(null, CreateVerificationSoldierData());
        lastHealth = health.CurrentHealth;
        suppressHealthTracking = false;
        HitCount = 0;
    }

    public void ReuseLife()
    {
        suppressHealthTracking = true;
        health.MarkReturnedToPool();
        health.Initialize(null, CreateVerificationSoldierData());
        lastHealth = health.CurrentHealth;
        suppressHealthTracking = false;
    }

    public void OnBlockedEnemyReleased(Enemy enemy)
    {
    }

    private static SoldierData CreateVerificationSoldierData()
    {
        SoldierData data = new SoldierData();
        FieldInfo maxHealthField = typeof(SoldierData).GetField(
            "maxHealth",
            BindingFlags.Instance | BindingFlags.NonPublic);
        maxHealthField?.SetValue(data, 100000f);
        return data;
    }

    private void HandleHealthChanged()
    {
        if (health == null)
        {
            return;
        }

        if (suppressHealthTracking == false && health.CurrentHealth < lastHealth - 0.0001f)
        {
            HitCount++;
        }
        lastHealth = health.CurrentHealth;
    }

    private void OnDestroy()
    {
        if (health != null)
        {
            health.HealthChanged -= HandleHealthChanged;
        }
    }
}

public sealed class RosterVerifierTower : MonoBehaviour, ITowerDestructible
{
    private TowerSpawner registry;
    private bool destroyed;

    public Transform TowerTransform => transform;
    public GameObject TowerGameObject => gameObject;
    public bool IsValidDestructionTarget => destroyed == false && gameObject.activeInHierarchy;
    public int DestroyCount { get; private set; }

    public void Initialize(TowerSpawner towerRegistry)
    {
        registry = towerRegistry;
        registry?.RegisterActiveTower(this);
    }

    public bool DestroyWithoutRefund()
    {
        if (IsValidDestructionTarget == false)
        {
            return false;
        }

        destroyed = true;
        DestroyCount++;
        registry?.UnregisterActiveTower(this);
        gameObject.SetActive(false);
        return true;
    }

    private void OnDestroy()
    {
        registry?.UnregisterActiveTower(this);
    }
}
