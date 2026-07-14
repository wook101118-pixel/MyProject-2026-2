#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class MainMenuTowerImageRainPlayModeVerifier
{
    private const string RunningKey = "MainMenuTowerImageRainPlayModeVerifier.Running";
    private const string MainMenuScenePath = "Assets/01_Scenes/MainMenu.unity";
    private const double TimeoutSeconds = 25d;

    private static double verificationStartedAt;
    private static RectTransform trackedImage;
    private static float trackedStartY;
    private static bool observedDownwardMovement;
    private static bool observedTilt;

    static MainMenuTowerImageRainPlayModeVerifier()
    {
        EditorApplication.playModeStateChanged -= HandlePlayModeStateChanged;
        EditorApplication.playModeStateChanged += HandlePlayModeStateChanged;

        if (EditorApplication.isPlaying && SessionState.GetBool(RunningKey, false))
        {
            BeginPolling();
        }
    }

    [MenuItem("Tools/Tower of Guardians/Run Main Menu Tower Image Rain Verification %&t")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("Stop Play Mode before starting tower image rain verification.");
            return;
        }

        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != MainMenuScenePath)
        {
            Debug.LogWarning($"Open {MainMenuScenePath} before running tower image rain verification.");
            return;
        }

        SessionState.SetBool(RunningKey, true);
        EditorApplication.EnterPlaymode();
    }

    private static void HandlePlayModeStateChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(RunningKey, false))
        {
            BeginPolling();
        }
        else if (state == PlayModeStateChange.EnteredEditMode)
        {
            EditorApplication.update -= Poll;
        }
    }

    private static void BeginPolling()
    {
        verificationStartedAt = EditorApplication.timeSinceStartup;
        trackedImage = null;
        observedDownwardMovement = false;
        observedTilt = false;
        EditorApplication.update -= Poll;
        EditorApplication.update += Poll;
    }

    private static void Poll()
    {
        TowerImageSpawner spawner = UnityEngine.Object.FindFirstObjectByType<TowerImageSpawner>();
        if (spawner == null)
        {
            if (HasTimedOut())
            {
                Fail("TowerImageSpawner was not active in Play Mode.");
            }

            return;
        }

        ObserveVisuals();
        if (spawner.TotalSpawnedCount > 0 &&
            spawner.TotalReturnedCount > 0 &&
            spawner.ActiveCount > 0 &&
            spawner.PooledCount > 0 &&
            observedDownwardMovement &&
            observedTilt)
        {
            Debug.Log(
                $"MAIN_MENU_TOWER_IMAGE_RAIN_PLAYMODE_VERIFICATION_PASSED: " +
                $"spawned={spawner.TotalSpawnedCount}, returned={spawner.TotalReturnedCount}, " +
                $"active={spawner.ActiveCount}, pooled={spawner.PooledCount}; downward motion and random tilt observed.");
            Finish();
            return;
        }

        if (HasTimedOut())
        {
            Fail(
                $"Timed out: spawned={spawner.TotalSpawnedCount}, returned={spawner.TotalReturnedCount}, " +
                $"active={spawner.ActiveCount}, pooled={spawner.PooledCount}, " +
                $"moved={observedDownwardMovement}, tilted={observedTilt}.");
        }
    }

    private static void ObserveVisuals()
    {
        GameObject layerObject = GameObject.Find("TowerImageVisualLayer");
        if (layerObject == null)
        {
            return;
        }

        RectTransform layer = layerObject.GetComponent<RectTransform>();
        for (int i = 0; i < layer.childCount; i++)
        {
            RectTransform candidate = layer.GetChild(i) as RectTransform;
            if (candidate == null || candidate.gameObject.activeInHierarchy == false)
            {
                continue;
            }

            if (Mathf.Abs(Mathf.DeltaAngle(0f, candidate.localEulerAngles.z)) > 0.1f)
            {
                observedTilt = true;
            }

            if (trackedImage == null || trackedImage.gameObject.activeInHierarchy == false)
            {
                trackedImage = candidate;
                trackedStartY = candidate.anchoredPosition.y;
            }
            else if (trackedImage == candidate && candidate.anchoredPosition.y < trackedStartY - 5f)
            {
                observedDownwardMovement = true;
            }
        }
    }

    private static bool HasTimedOut()
    {
        return EditorApplication.timeSinceStartup - verificationStartedAt >= TimeoutSeconds;
    }

    private static void Fail(string message)
    {
        Debug.LogError($"MAIN_MENU_TOWER_IMAGE_RAIN_PLAYMODE_VERIFICATION_FAILED: {message}");
        Finish();
    }

    private static void Finish()
    {
        EditorApplication.update -= Poll;
        SessionState.SetBool(RunningKey, false);
        EditorApplication.ExitPlaymode();
    }
}
#endif
