using System;
using System.Collections.Generic;
using System.Reflection;
using _02_Scripts._05_Enemy;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

[InitializeOnLoad]
public static class WizardPlayModeVerifier
{
    private const string PendingKey = "WizardPlayModeVerifier.Pending";
    private const string ResultKey = "WizardPlayModeVerifier.Result";
    private const string ScenePath = "Assets/01_Scenes/FirstStage.unity";
    private const string WizardDataPath = "Assets/08_SO/Tower/Wizard Tower Data.asset";
    private const string ArcherDataPath = "Assets/08_SO/Tower/Archer Tower Data.asset";
    private const string EnemyDataPath = "Assets/08_SO/Enemy/Wizard Boss Enemy Data.asset";
    private const string ArcherProjectilePath = "Assets/05_Prefabs/Tower/Tower1/arrow.prefab";

    private static readonly List<Enemy> enemies = new List<Enemy>();
    private static readonly List<float> startingHealth = new List<float>();

    private static TowerSpawner towerSpawner;
    private static EnemySpawner enemySpawner;
    private static PlayerGold playerGold;
    private static TowerSelectionManager selectionManager;
    private static WizardTowerData wizardData;
    private static TowerData archerData;
    private static EnemyData enemyData;
    private static TowerWeapon weapon;
    private static TowerRuntimeState runtimeState;
    private static Tile buildTile;
    private static Transform[] path;
    private static VerifyPhase phase;
    private static double phaseStartedAt;
    private static double deadline;
    private static int currentLevel;
    private static int runtimeErrors;
    private static EnemyHp reservationTestHp;
    private static float archerStartHp;
    private static int expectedSellValue;
    private static int goldBeforeSell;
    private static bool running;

    static WizardPlayModeVerifier()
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
            EditorApplication.delayCall += BeginVerification;
        }
        else if (result >= 0)
        {
            EditorApplication.delayCall += () => EditorApplication.Exit(result);
        }
    }

    public static void RunBatch()
    {
        SessionState.SetBool(PendingKey, true);
        SessionState.SetInt(ResultKey, -1);
        EditorSceneManager.OpenScene(ScenePath);
        EditorApplication.EnterPlaymode();
    }

    private static void HandlePlayModeStateChanged(PlayModeStateChange state)
    {
        if (SessionState.GetBool(PendingKey, false) == false)
        {
            return;
        }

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
        if (running || EditorApplication.isPlaying == false)
        {
            return;
        }

        running = true;
        Application.logMessageReceived += CaptureRuntimeLog;

        try
        {
            towerSpawner = Object.FindFirstObjectByType<TowerSpawner>();
            enemySpawner = Object.FindFirstObjectByType<EnemySpawner>();
            playerGold = Object.FindFirstObjectByType<PlayerGold>();
            selectionManager = Object.FindFirstObjectByType<TowerSelectionManager>();
            wizardData = AssetDatabase.LoadAssetAtPath<WizardTowerData>(WizardDataPath);
            archerData = AssetDatabase.LoadAssetAtPath<TowerData>(ArcherDataPath);
            enemyData = AssetDatabase.LoadAssetAtPath<EnemyData>(EnemyDataPath);

            Require(towerSpawner != null && enemySpawner != null && playerGold != null &&
                    selectionManager != null && wizardData != null && archerData != null && enemyData != null,
                "FirstStage runtime references or verification data are missing.");

            FieldInfo enemyListField = typeof(EnemySpawner).GetField("enemyList", BindingFlags.Instance | BindingFlags.NonPublic);
            Require(enemyListField != null, "EnemySpawner.enemyList could not be accessed for isolated verification.");
            enemyListField.SetValue(enemySpawner, enemies);

            GameObject pathRoot = new GameObject("Wizard Verification Path");
            GameObject start = new GameObject("Start");
            GameObject end = new GameObject("End");
            start.transform.SetParent(pathRoot.transform);
            end.transform.SetParent(pathRoot.transform);
            end.transform.position = new Vector3(50f, 0f, 0f);
            path = new[] { start.transform, end.transform };

            Tile[] tiles = Object.FindObjectsByType<Tile>(FindObjectsSortMode.None);
            buildTile = Array.Find(tiles, tile => tile != null && tile.IsBuildTower == false);
            Require(buildTile != null, "No buildable FirstStage tile was found.");

            playerGold.CurrentGold = 2000;
            int goldBeforeBuild = playerGold.CurrentGold;
            Require(towerSpawner.TrySelectTowerData(2), "Wizard tower data index 2 could not be selected.");
            Require(towerSpawner.TrySpawnTower(buildTile.transform), "Wizard tower could not be installed.");
            Require(playerGold.CurrentGold == goldBeforeBuild - 100, "Wizard build did not deduct exactly 100 gold.");

            TowerWeapon[] weapons = Object.FindObjectsByType<TowerWeapon>(FindObjectsSortMode.None);
            weapon = Array.Find(weapons, candidate => candidate != null && candidate.TowerData == wizardData);
            Require(weapon != null, "Installed Wizard tower did not initialize TowerWeapon with Wizard data.");
            runtimeState = weapon.GetComponent<TowerRuntimeState>();
            Require(runtimeState != null, "Installed Wizard tower is missing TowerRuntimeState.");

            selectionManager.Select(weapon);
            Require(ReferenceEquals(selectionManager.SelectedTower, weapon),
                "Wizard tower could not use the existing selection flow.");
            selectionManager.ClearSelection();

            BeginLevelVerification(1);
            EditorApplication.update += Tick;
        }
        catch (Exception exception)
        {
            Fail(exception);
        }
    }

    private static void Tick()
    {
        try
        {
            if (EditorApplication.isPlaying == false)
            {
                return;
            }

            switch (phase)
            {
                case VerifyPhase.WaitForLevelImpact:
                    TickLevelImpact();
                    break;
                case VerifyPhase.WaitBeforeSlowRefresh:
                    if (Time.realtimeSinceStartupAsDouble - phaseStartedAt >= 0.5d)
                    {
                        RefreshSlow();
                    }
                    break;
                case VerifyPhase.WaitForRefreshedSlow:
                    if (Time.realtimeSinceStartupAsDouble - phaseStartedAt >= 0.7d)
                    {
                        VerifySlowStillActive();
                    }
                    break;
                case VerifyPhase.WaitForSlowRecovery:
                    if (Time.realtimeSinceStartupAsDouble - phaseStartedAt >= 0.45d)
                    {
                        VerifySlowRecoveryAndLifecycle();
                    }
                    break;
                case VerifyPhase.WaitForReservationDestroy:
                    VerifyDestroyedProjectileReservation();
                    break;
                case VerifyPhase.WaitForArcherImpact:
                    TickArcherImpact();
                    break;
            }

            if (deadline > 0d && Time.realtimeSinceStartupAsDouble > deadline)
            {
                throw new InvalidOperationException($"Play Mode verification timed out in phase {phase}.");
            }
        }
        catch (Exception exception)
        {
            Fail(exception);
        }
    }

    private static void BeginLevelVerification(int level)
    {
        weapon.CancelAttacks();
        ClearEnemies();

        while (runtimeState.CurrentLevel < level)
        {
            int cost = runtimeState.NextUpgradeCost;
            int goldBeforeUpgrade = playerGold.CurrentGold;
            Require(runtimeState.TryUpgrade(), $"Wizard level {runtimeState.CurrentLevel + 1} upgrade failed.");
            Require(playerGold.CurrentGold == goldBeforeUpgrade - cost, "Wizard upgrade cost was not deducted correctly.");
        }

        currentLevel = level;
        WizardLevelData levelData = wizardData.GetWizardLevelData(level);
        int enemyCount = levelData.MaxTargets + 3;
        Vector3 center = weapon.transform.position + Vector3.right;

        for (int i = 0; i < enemyCount; i++)
        {
            float y;
            if (i == 0)
            {
                y = 0f;
            }
            else if (i == enemyCount - 1)
            {
                y = levelData.ExplosionRadius + 0.3f;
            }
            else
            {
                y = levelData.ExplosionRadius * 0.9f * i / (enemyCount - 2);
            }

            Enemy enemy = CreateEnemy(center + Vector3.up * y);
            enemies.Add(enemy);
            startingHealth.Add(enemy.Health.CurrentHp);
        }

        enemies.Add(enemies[0]);
        startingHealth.Add(startingHealth[0]);

        weapon.enabled = false;
        weapon.enabled = true;
        phase = VerifyPhase.WaitForLevelImpact;
        phaseStartedAt = Time.realtimeSinceStartupAsDouble;
        deadline = phaseStartedAt + 5d;
    }

    private static Enemy CreateEnemy(Vector3 position)
    {
        GameObject enemyObject = Object.Instantiate(enemyData.EnemyPrefab);
        Enemy enemy = enemyObject.GetComponent<Enemy>();
        Require(enemy != null, "Verification enemy prefab is missing Enemy.");
        enemy.Setup(enemySpawner, path, enemyData, null);
        enemy.Health.Setup(1000f, null);

        MethodInfo stopMove = typeof(Enemy).GetMethod("StopMoveCoroutine", BindingFlags.Instance | BindingFlags.NonPublic);
        stopMove?.Invoke(enemy, null);
        enemy.transform.position = position;
        return enemy;
    }

    private static void TickLevelImpact()
    {
        int maxTargets = wizardData.GetWizardLevelData(currentLevel).MaxTargets;
        int uniqueCount = enemies.Count - 1;
        int damagedCount = 0;
        int expectedDamage = wizardData.GetLevelData(currentLevel).AttackDamage;

        for (int i = 0; i < uniqueCount; i++)
        {
            if (enemies[i].Health.CurrentHp < startingHealth[i] - 0.01f)
            {
                damagedCount++;
            }
        }

        if (damagedCount == 0)
        {
            return;
        }

        weapon.CancelAttacks();
        Require(damagedCount == maxTargets, $"Wizard level {currentLevel} damaged {damagedCount}, expected {maxTargets}.");

        for (int i = 0; i < uniqueCount; i++)
        {
            float damageTaken = startingHealth[i] - enemies[i].Health.CurrentHp;
            bool shouldBeDamaged = i < maxTargets;
            if (shouldBeDamaged)
            {
                Require(Mathf.Approximately(damageTaken, expectedDamage),
                    $"Wizard level {currentLevel} did not apply equal {expectedDamage} damage to target {i}.");
            }
            else
            {
                Require(Mathf.Approximately(damageTaken, 0f),
                    $"Wizard level {currentLevel} damaged a farther or out-of-radius target {i}.");
            }
        }

        Require(enemies[0].Health.CurrentHp == startingHealth[0] - expectedDamage,
            "Duplicate primary Enemy entry received duplicate damage.");

        if (currentLevel < 3)
        {
            BeginLevelVerification(currentLevel + 1);
            return;
        }

        for (int i = 0; i < maxTargets; i++)
        {
            Require(Mathf.Approximately(enemies[i].Movement.Movespeed, enemies[i].Movement.BaseMoveSpeed * 0.8f),
                "Level 3 slow was not 20 percent on an actually damaged target.");
        }

        Require(Mathf.Approximately(enemies[maxTargets].Movement.Movespeed, enemies[maxTargets].Movement.BaseMoveSpeed),
            "Level 3 slow affected an undamaged target.");

        phase = VerifyPhase.WaitBeforeSlowRefresh;
        phaseStartedAt = Time.realtimeSinceStartupAsDouble;
        deadline = phaseStartedAt + 2d;
    }

    private static void RefreshSlow()
    {
        EnemyTimedSlowController slow = enemies[0].GetComponent<EnemyTimedSlowController>();
        Require(slow != null, "Damaged enemy is missing EnemyTimedSlowController.");
        slow.ApplySlow(0.8f, 1f);
        Require(Mathf.Approximately(enemies[0].Movement.Movespeed, enemies[0].Movement.BaseMoveSpeed * 0.8f),
            "Repeated Wizard slow stacked or changed its multiplier.");
        phase = VerifyPhase.WaitForRefreshedSlow;
        phaseStartedAt = Time.realtimeSinceStartupAsDouble;
        deadline = phaseStartedAt + 2d;
    }

    private static void VerifySlowStillActive()
    {
        Require(Mathf.Approximately(enemies[0].Movement.Movespeed, enemies[0].Movement.BaseMoveSpeed * 0.8f),
            "Repeated Wizard slow did not refresh its duration.");
        phase = VerifyPhase.WaitForSlowRecovery;
        phaseStartedAt = Time.realtimeSinceStartupAsDouble;
        deadline = phaseStartedAt + 2d;
    }

    private static void VerifySlowRecoveryAndLifecycle()
    {
        Enemy enemy = enemies[0];
        Require(Mathf.Approximately(enemy.Movement.Movespeed, enemy.Movement.BaseMoveSpeed),
            "Wizard slow did not recover after the refreshed duration.");

        EnemyTimedSlowController slow = enemy.GetComponent<EnemyTimedSlowController>();
        slow.ApplySlow(0.8f, 1f);
        enemy.gameObject.SetActive(false);
        Require(Mathf.Approximately(enemy.Movement.Movespeed, enemy.Movement.BaseMoveSpeed),
            "Wizard slow remained after enemy disable/pool return.");
        enemy.gameObject.SetActive(true);
        slow.ApplySlow(0.8f, 1f);
        enemy.Health.Setup(1000f, null);
        Require(Mathf.Approximately(enemy.Movement.Movespeed, enemy.Movement.BaseMoveSpeed),
            "Wizard slow remained after a new EnemyHp life version.");

        BeginReservationDestroyVerification(enemy);
    }

    private static void BeginReservationDestroyVerification(Enemy enemy)
    {
        enemy.Health.Setup(1000f, null);
        Require(enemy.Health.TryReserveDamage(15f), "Could not reserve Wizard projectile damage for destruction test.");
        reservationTestHp = enemy.Health;

        GameObject projectileObject = Object.Instantiate(wizardData.ProjectilePrefab, weapon.transform.position, Quaternion.identity);
        ITowerProjectile projectile = projectileObject.GetComponent<WizardTowerProjectile>();
        ProjectileLaunchContext context = new ProjectileLaunchContext(
            enemy.transform, enemy, enemy.Health, 15, wizardData, 1, enemies);
        Require(projectile != null && projectile.Initialize(context), "Wizard projectile contract initialization failed.");
        Object.Destroy(projectileObject);

        phase = VerifyPhase.WaitForReservationDestroy;
        phaseStartedAt = Time.realtimeSinceStartupAsDouble;
        deadline = phaseStartedAt + 2d;
    }

    private static void VerifyDestroyedProjectileReservation()
    {
        if (Time.realtimeSinceStartupAsDouble - phaseStartedAt < 0.1d)
        {
            return;
        }

        Require(Mathf.Approximately(reservationTestHp.ReservedDamage, 0f),
            "Destroyed Wizard projectile left reserved damage.");

        Enemy enemy = enemies[0];
        enemy.Health.Setup(1000f, null);
        Require(enemy.Health.TryReserveDamage(15f), "Could not reserve damage for life reuse test.");
        GameObject wizardProjectileObject = Object.Instantiate(wizardData.ProjectilePrefab, weapon.transform.position, Quaternion.identity);
        ITowerProjectile wizardProjectile = wizardProjectileObject.GetComponent<WizardTowerProjectile>();
        Require(wizardProjectile.Initialize(new ProjectileLaunchContext(
            enemy.transform, enemy, enemy.Health, 15, wizardData, 1, enemies)),
            "Wizard projectile could not initialize for life reuse test.");
        enemy.Health.Setup(1000f, null);
        Require(Mathf.Approximately(enemy.Health.ReservedDamage, 0f),
            "Enemy life reuse did not clear reserved damage.");

        GameObject archerProjectilePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ArcherProjectilePath);
        Require(archerProjectilePrefab != null, "Archer projectile prefab is missing.");
        enemy.Health.Setup(1000f, null);
        int archerDamage = archerData.GetLevelData(1).AttackDamage;
        Require(enemy.Health.TryReserveDamage(archerDamage), "Could not reserve Archer damage.");
        archerStartHp = enemy.Health.CurrentHp;
        GameObject archerProjectileObject = Object.Instantiate(
            archerProjectilePrefab,
            enemy.transform.position + Vector3.left * 0.02f,
            Quaternion.identity);
        ITowerProjectile archerProjectile = archerProjectileObject.GetComponent<Projectile>();
        Require(archerProjectile != null && archerProjectile.Initialize(new ProjectileLaunchContext(
            enemy.transform, enemy, enemy.Health, archerDamage, archerData, 1, enemies)),
            "Existing Archer projectile did not satisfy ITowerProjectile.");

        phase = VerifyPhase.WaitForArcherImpact;
        phaseStartedAt = Time.realtimeSinceStartupAsDouble;
        deadline = phaseStartedAt + 2d;
    }

    private static void TickArcherImpact()
    {
        EnemyHp hp = enemies[0].Health;
        if (Mathf.Approximately(hp.CurrentHp, archerStartHp))
        {
            return;
        }

        Require(Mathf.Approximately(hp.CurrentHp, archerStartHp - archerData.GetLevelData(1).AttackDamage),
            "Existing Archer projectile damage changed.");
        Require(Mathf.Approximately(hp.ReservedDamage, 0f),
            "Existing Archer projectile left reserved damage.");

        expectedSellValue = runtimeState.CurrentSellValue;
        goldBeforeSell = playerGold.CurrentGold;
        selectionManager.Select(weapon);
        Require(weapon.Sell(), "Wizard tower sale failed.");
        Require(playerGold.CurrentGold == goldBeforeSell + expectedSellValue, "Wizard sale refund was incorrect.");
        Require(buildTile.IsBuildTower == false, "Wizard sale did not release the build tile.");
        selectionManager.ClearSelection();
        Require(runtimeErrors == 0, "NullReferenceException or MissingReferenceException occurred during verification.");

        Complete(true);
    }

    private static void CaptureRuntimeLog(string condition, string stackTrace, LogType type)
    {
        if (condition.Contains("NullReferenceException", StringComparison.Ordinal) ||
            condition.Contains("MissingReferenceException", StringComparison.Ordinal))
        {
            runtimeErrors++;
        }
    }

    private static void ClearEnemies()
    {
        HashSet<Enemy> unique = new HashSet<Enemy>(enemies);
        foreach (Enemy enemy in unique)
        {
            if (enemy != null)
            {
                Object.Destroy(enemy.gameObject);
            }
        }

        enemies.Clear();
        startingHealth.Clear();
    }

    private static void Require(bool condition, string message)
    {
        if (condition == false)
        {
            throw new InvalidOperationException(message);
        }
    }

    private static void Fail(Exception exception)
    {
        Debug.LogError($"Wizard Play Mode verification failed: {exception}");
        Complete(false);
    }

    private static void Complete(bool success)
    {
        EditorApplication.update -= Tick;
        Application.logMessageReceived -= CaptureRuntimeLog;
        deadline = 0d;
        running = false;

        if (success)
        {
            Debug.Log(
                "Wizard Play Mode verification passed: install/cost, selection, levels 1-3 target caps, " +
                "equal damage, radius/nearest filtering, duplicate safety, 20% slow refresh/recovery/lifecycle cleanup, " +
                "projectile reservations, Archer projectile regression, upgrades, and sale/refund.");
        }

        SessionState.SetInt(ResultKey, success ? 0 : 1);
        EditorApplication.ExitPlaymode();
    }

    private enum VerifyPhase
    {
        WaitForLevelImpact,
        WaitBeforeSlowRefresh,
        WaitForRefreshedSlow,
        WaitForSlowRecovery,
        WaitForReservationDestroy,
        WaitForArcherImpact
    }
}
