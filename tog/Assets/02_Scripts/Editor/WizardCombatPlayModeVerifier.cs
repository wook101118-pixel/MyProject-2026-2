using System;
using System.Collections.Generic;
using System.Reflection;
using _02_Scripts._05_Enemy;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

[InitializeOnLoad]
public static class WizardCombatPlayModeVerifier
{
    private const string PendingKey = "WizardCombatPlayModeVerifier.Pending";
    private const string ResultKey = "WizardCombatPlayModeVerifier.Result";
    private const string ScenePath = "Assets/01_Scenes/FirstStage.unity";
    private const string WizardDataPath = "Assets/08_SO/Tower/Wizard Tower Data.asset";
    private const string BossDataPath = "Assets/08_SO/Enemy/Wizard Boss Enemy Data.asset";
    private const string FlyingDataPath = "Assets/08_SO/Enemy/Bee Support Enemy Data.asset";
    private const string WolfDataPath = "Assets/08_SO/Enemy/Wolf Enemy Data.asset";
    private const string BarracksDataPath = "Assets/08_SO/Tower/Barracks Tower Data.asset";

    private static readonly List<Enemy> testEnemies = new List<Enemy>();
    private static EnemySpawner enemySpawner;
    private static TowerSpawner towerSpawner;
    private static PlayerGold playerGold;
    private static PlayerHP playerHp;
    private static TowerSelectionManager selectionManager;
    private static TowerDataPanelViewer panelViewer;
    private static WizardTowerData wizardData;
    private static EnemyData bossData;
    private static EnemyData flyingData;
    private static EnemyData wolfData;
    private static BarracksTowerData barracksData;
    private static Enemy boss;
    private static Enemy blockedBoss;
    private static Enemy meleeEnemy;
    private static TowerWeapon weapon;
    private static TowerRuntimeState runtimeState;
    private static WizardTowerAttackModeController modeController;
    private static Tile wizardTile;
    private static Transform[] path;
    private static Vector3 bossBaseDamagePosition;
    private static float playerStartHp;
    private static int bossDamageEvents;
    private static int blockedBossDamageEvents;
    private static int impactVisualCount;
    private static int phaseVisualBaseline;
    private static float phaseStarted;
    private static float deadline;
    private static Enemy groundTarget;
    private static Enemy airTarget;
    private static Enemy snapshotPrimary;
    private static Enemy snapshotSecondary;
    private static WizardCombatVerifierBlocker meleeBlocker;
    private static WizardCombatVerifierSoldierOwner rangedSoldierOwner;
    private static SoldierSpawnController rangedSoldierPool;
    private static SoldierUnit rangedSoldier;
    private static SoldierHealth rangedSoldierHealth;
    private static SoldierHealth meleeSoldierHealth;
    private static WizardCombatVerifierAreaTarget nearSoldierTarget;
    private static WizardCombatVerifierAreaTarget outsideSoldierTarget;
    private static float rangedSoldierStartHp;
    private static float meleeSoldierStartHp;
    private static float playerHpBeforeSoldierAttack;
    private static float blockedBossReleasePositionX;
    private static int soldierImpactVisualBaseline;
    private static int rangedSoldierLifeVersionBeforeDeath;
    private static bool rangedSoldierReused;
    private static float groundStartHp;
    private static float airStartHp;
    private static float snapshotPrimaryStartHp;
    private static float snapshotSecondaryStartHp;
    private static bool running;
    private static VerifyPhase phase;

    static WizardCombatPlayModeVerifier()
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
        if (running || EditorApplication.isPlaying == false)
        {
            return;
        }

        running = true;
        try
        {
            enemySpawner = Object.FindFirstObjectByType<EnemySpawner>();
            towerSpawner = Object.FindFirstObjectByType<TowerSpawner>();
            playerGold = Object.FindFirstObjectByType<PlayerGold>();
            playerHp = Object.FindFirstObjectByType<PlayerHP>();
            selectionManager = Object.FindFirstObjectByType<TowerSelectionManager>();
            panelViewer = Object.FindFirstObjectByType<TowerDataPanelViewer>(FindObjectsInactive.Include);
            wizardData = AssetDatabase.LoadAssetAtPath<WizardTowerData>(WizardDataPath);
            bossData = AssetDatabase.LoadAssetAtPath<EnemyData>(BossDataPath);
            flyingData = AssetDatabase.LoadAssetAtPath<EnemyData>(FlyingDataPath);
            wolfData = AssetDatabase.LoadAssetAtPath<EnemyData>(WolfDataPath);
            barracksData = AssetDatabase.LoadAssetAtPath<BarracksTowerData>(BarracksDataPath);

            Require(enemySpawner != null && towerSpawner != null && playerGold != null && playerHp != null &&
                    selectionManager != null && panelViewer != null && wizardData != null && bossData != null &&
                    flyingData != null && wolfData != null && barracksData != null,
                "FirstStage Wizard combat references are incomplete.");
            Require(bossData.UsesRangedSoldierAttack && wolfData.UsesRangedSoldierAttack == false,
                "EnemyData ranged-soldier attack flags are not configured as expected.");
            Require(barracksData.GetBarracksLevelData(1)?.SoldierData != null,
                "Barracks level 1 SoldierData is missing.");
            Require(bossData.TowerDestructionAbility != null &&
                    bossData.TowerDestructionAbility.AbilityEnabled &&
                    bossData.EnemyPrefab != null &&
                    bossData.EnemyPrefab.GetComponent<BossTowerDestructionAbility>() != null,
                "Wizard Boss tower-destruction profile or prefab ability component is missing.");

            FieldInfo listField = typeof(EnemySpawner).GetField("enemyList", BindingFlags.Instance | BindingFlags.NonPublic);
            Require(listField != null, "EnemySpawner.enemyList could not be replaced for verification.");
            listField.SetValue(enemySpawner, testEnemies);

            GameObject pathRoot = new GameObject("Wizard Combat Verification Path");
            GameObject start = new GameObject("Start");
            GameObject end = new GameObject("Base");
            start.transform.SetParent(pathRoot.transform);
            end.transform.SetParent(pathRoot.transform);
            start.transform.position = new Vector3(8f, 20f, 0f);
            end.transform.position = new Vector3(0f, 20f, 0f);
            path = new[] { start.transform, end.transform };

            playerStartHp = playerHp.CurrentHp;
            enemySpawner.EnemyReachedBase += HandleBaseDamage;
            ProjectileImpactVisualSpawner.VisualSpawned += HandleImpactVisual;

            boss = CreateEnemy(bossData, start.transform.position, false);
            phase = VerifyPhase.WaitForBossBaseArrival;
            SetDeadline(8f);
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
            switch (phase)
            {
                case VerifyPhase.WaitForBossBaseArrival:
                    TickBossBaseArrival();
                    break;
                case VerifyPhase.WaitForRangedSoldierHit:
                    TickRangedSoldierHit();
                    break;
                case VerifyPhase.WaitForReusedSoldierProjectile:
                    TickReusedSoldierProjectile();
                    break;
                case VerifyPhase.VerifyBlockReleaseResume:
                    TickBlockReleaseResume();
                    break;
                case VerifyPhase.WaitForMeleeSoldierHit:
                    TickMeleeSoldierHit();
                    break;
                case VerifyPhase.WaitForGroundImpact:
                    TickGroundImpact();
                    break;
                case VerifyPhase.VerifyGroundIgnoresAir:
                    TickGroundIgnoresAir();
                    break;
                case VerifyPhase.WaitForAirImpact:
                    TickAirImpact();
                    break;
                case VerifyPhase.WaitForSnapshotImpact:
                    TickSnapshotImpact();
                    break;
            }

            if (deadline > 0f && Time.realtimeSinceStartup > deadline)
            {
                throw new InvalidOperationException($"Wizard combat verification timed out in phase {phase}.");
            }
        }
        catch (Exception exception)
        {
            Fail(exception);
        }
    }

    private static void TickBossBaseArrival()
    {
        if (bossDamageEvents == 0)
        {
            Require(Mathf.Approximately(playerHp.CurrentHp, playerStartHp),
                "Wizard Boss damaged PlayerHP before reaching the final WayPoint.");
            Require(CountActiveWizardProjectiles() == 0,
                "Wizard Boss fired a projectile while moving toward the final WayPoint.");
            return;
        }

        if (boss.gameObject.activeInHierarchy)
        {
            return;
        }

        LineRenderer line = boss.GetComponentInChildren<LineRenderer>(true);
        Require(bossDamageEvents == 1,
            "Wizard Boss applied Player base damage more than once at the final WayPoint.");
        Require(Mathf.Approximately(playerHp.CurrentHp, playerStartHp - bossData.DamageToPlayer),
            "Wizard Boss final-WayPoint Player damage did not use EnemyData.DamageToPlayer exactly once.");
        Require(Vector3.Distance(bossBaseDamagePosition, path[1].position) <= 0.05f,
            "Wizard Boss damaged PlayerHP before reaching the final WayPoint.");
        Require(boss.gameObject.activeInHierarchy == false && testEnemies.Contains(boss) == false,
            "Wizard Boss was not returned through EnemySpawner and the existing PoolManager flow.");
        Require(line == null || line.enabled == false,
            "Wizard Boss range indicator stayed visible after base interaction pool return.");
        Require(CountActiveWizardProjectiles() == 0,
            "Wizard Boss left a Player-targeted projectile after reaching the base.");
        BeginRangedSoldierVerification();
    }

    private static void BeginRangedSoldierVerification()
    {
        Vector3 bossPosition = path[1].position + Vector3.right * 3f;
        Vector3 soldierPosition = path[1].position + Vector3.right;
        blockedBoss = ReusePooledEnemy(boss, bossData, bossPosition, true);
        boss = null;
        rangedSoldier = CreatePooledSoldier("Ranged Soldier Pool", soldierPosition, out rangedSoldierHealth);
        rangedSoldierStartHp = rangedSoldierHealth.CurrentHealth;
        playerHpBeforeSoldierAttack = playerHp.CurrentHp;
        soldierImpactVisualBaseline = impactVisualCount;
        nearSoldierTarget = CreateAreaTarget(
            "Near Soldier Area Target",
            soldierPosition + Vector3.up * Mathf.Min(0.25f, bossData.RangedExplosionRadius * 0.5f));
        outsideSoldierTarget = CreateAreaTarget(
            "Outside Soldier Area Target",
            soldierPosition + Vector3.up * (bossData.RangedExplosionRadius + 0.5f));

        SoldierBlockController blockController = rangedSoldier.GetComponent<SoldierBlockController>();
        Require(blockController != null && blockController.TryReserve(blockedBoss) && blockController.TryBlockReserved(),
            "Wizard Boss could not enter the shared Barracks blocked state.");

        phase = VerifyPhase.WaitForRangedSoldierHit;
        SetDeadline(3f);
    }

    private static void TickRangedSoldierHit()
    {
        if (rangedSoldierHealth.CurrentHealth >= rangedSoldierStartHp - 0.01f)
        {
            return;
        }

        SoldierData soldierData = barracksData.GetBarracksLevelData(1).SoldierData;
        float expectedDamage = bossData.SoldierAttackDamage * (1f - soldierData.Armor);
        Require(Mathf.Approximately(rangedSoldierHealth.CurrentHealth, rangedSoldierStartHp - expectedDamage),
            "Wizard Boss projectile did not damage its primary soldier exactly once.");
        Require(nearSoldierTarget.HitCount == 1 &&
                Mathf.Approximately(nearSoldierTarget.TotalDamage, bossData.SoldierAttackDamage),
            "Wizard Boss projectile did not preserve one splash hit on the nearby Player-faction target.");
        Require(outsideSoldierTarget.HitCount == 0,
            "Wizard Boss projectile damaged a Player-faction target outside the configured explosion radius.");
        Require(Mathf.Approximately(playerHp.CurrentHp, playerHpBeforeSoldierAttack) && blockedBossDamageEvents == 0,
            "Wizard Boss soldier projectile incorrectly damaged PlayerHP or called ApplyBaseAttackDamage.");
        Require(impactVisualCount == soldierImpactVisualBaseline + 1,
            "Wizard Boss soldier projectile did not spawn exactly one configured impact VFX.");

        phase = VerifyPhase.WaitForReusedSoldierProjectile;
        SetDeadline(3f);
    }

    private static void TickReusedSoldierProjectile()
    {
        if (CountActiveWizardProjectiles() == 0)
        {
            return;
        }

        rangedSoldierLifeVersionBeforeDeath = rangedSoldierHealth.LifeVersion;
        blockedBossReleasePositionX = blockedBoss.transform.position.x;
        rangedSoldierHealth.TakeDamage(
            rangedSoldierHealth.MaxHealth * 10f,
            DamageType.Physical,
            blockedBoss.gameObject);
        Require(blockedBoss.IsBlockedByBarracks == false,
            "Soldier death did not release the shared Barracks block immediately.");
        rangedSoldierReused = false;
        phase = VerifyPhase.VerifyBlockReleaseResume;
        SetDeadline(2f);
    }

    private static void TickBlockReleaseResume()
    {
        if (rangedSoldierReused == false)
        {
            if (rangedSoldier.gameObject.activeInHierarchy)
            {
                return;
            }

            SoldierUnit reused = rangedSoldierPool.Spawn(
                rangedSoldierOwner,
                0,
                barracksData.GetBarracksLevelData(1),
                enemySpawner,
                rangedSoldier.transform.position + Vector3.up * 0.5f);
            Require(ReferenceEquals(reused, rangedSoldier),
                "SoldierSpawnController did not reuse the pooled soldier instance.");
            rangedSoldier = reused;
            rangedSoldierHealth = reused.GetComponent<SoldierHealth>();
            Require(rangedSoldierHealth.LifeVersion != rangedSoldierLifeVersionBeforeDeath,
                "Pooled SoldierHealth did not advance its life version before reuse.");
            rangedSoldierReused = true;
            phaseStarted = Time.realtimeSinceStartup;
            return;
        }

        if (Time.realtimeSinceStartup - phaseStarted < 0.65f)
        {
            return;
        }

        Require(Mathf.Approximately(
                rangedSoldierHealth.CurrentHealth,
                barracksData.GetBarracksLevelData(1).SoldierData.MaxHealth),
            "A projectile from the previous soldier life damaged the reused soldier instance.");
        Require(blockedBoss.IsBlockedByBarracks == false && blockedBoss.State == EnemyState.Moving,
            "Wizard Boss did not leave ranged attack state after Barracks block release.");
        Require(blockedBoss.transform.position.x < blockedBossReleasePositionX - 0.05f,
            "Wizard Boss did not resume movement after Barracks block release.");
        Require(CountActiveWizardProjectiles() == 0,
            "Wizard Boss kept an in-flight projectile after target life invalidation and block release.");
        VerifyPooledWizardProjectileReset();
        rangedSoldier.ForceDespawn(SoldierDespawnReason.SceneCleanup);
        blockedBoss.gameObject.SetActive(false);
        BeginMeleeMonsterVerification();
    }

    private static void BeginMeleeMonsterVerification()
    {
        Vector3 position = path[1].position + Vector3.right * 2f;
        meleeEnemy = CreateEnemy(wolfData, position, true);
        meleeBlocker = CreateSoldierBlocker("Melee Soldier Target", position, out meleeSoldierHealth);
        meleeSoldierStartHp = meleeSoldierHealth.CurrentHealth;
        phaseVisualBaseline = impactVisualCount;
        Require(meleeEnemy.TryReserveForBarracks(meleeBlocker) && meleeEnemy.TryBlockForBarracks(meleeBlocker),
            "Normal melee enemy could not enter the shared Barracks blocked state.");
        phase = VerifyPhase.WaitForMeleeSoldierHit;
        SetDeadline(2f);
    }

    private static void TickMeleeSoldierHit()
    {
        if (meleeSoldierHealth.CurrentHealth >= meleeSoldierStartHp - 0.01f)
        {
            return;
        }

        SoldierData soldierData = barracksData.GetBarracksLevelData(1).SoldierData;
        float expectedDamage = wolfData.SoldierAttackDamage * (1f - soldierData.Armor);
        Require(Mathf.Approximately(meleeSoldierHealth.CurrentHealth, meleeSoldierStartHp - expectedDamage),
            "Normal enemy no longer applies its existing melee soldier damage exactly once.");
        Require(CountActiveWizardProjectiles() == 0 && impactVisualCount == phaseVisualBaseline,
            "Normal melee enemy incorrectly used the ranged Wizard projectile flow.");
        meleeEnemy.ReleaseBarracksBlock(meleeBlocker);
        meleeEnemy.gameObject.SetActive(false);
        BeginTowerGroundVerification();
    }

    private static void BeginTowerGroundVerification()
    {
        playerGold.CurrentGold = 5000;
        Tile[] tiles = Object.FindObjectsByType<Tile>(FindObjectsSortMode.None);
        wizardTile = Array.Find(tiles, tile => tile != null && tile.IsBuildTower == false);
        Require(wizardTile != null, "No free FirstStage build tile was found for Wizard mode verification.");
        Require(towerSpawner.TrySelectTowerData(2) && towerSpawner.TrySpawnTower(wizardTile.transform),
            "Wizard tower could not be installed through FirstStage TowerSpawner.");

        TowerWeapon[] weapons = Object.FindObjectsByType<TowerWeapon>(FindObjectsSortMode.None);
        weapon = Array.Find(weapons, candidate => candidate != null && candidate.TowerData == wizardData);
        Require(weapon != null, "Installed Wizard tower is missing TowerWeapon.");
        runtimeState = weapon.GetComponent<TowerRuntimeState>();
        modeController = weapon.GetComponent<WizardTowerAttackModeController>();
        Require(runtimeState != null && modeController != null && modeController.AttackMode == TowerAttackMode.Ground,
            "Wizard tower did not start in independent Ground mode.");

        ClearTargetEnemies();
        Vector3 center = weapon.transform.position + Vector3.right;
        groundTarget = CreateEnemy(bossData, center, true);
        airTarget = CreateEnemy(flyingData, center + Vector3.up * 0.05f, true);
        groundStartHp = groundTarget.Health.CurrentHp;
        airStartHp = airTarget.Health.CurrentHp;
        phaseVisualBaseline = impactVisualCount;
        weapon.enabled = false;
        weapon.enabled = true;
        phase = VerifyPhase.WaitForGroundImpact;
        SetDeadline(5f);
    }

    private static void TickGroundImpact()
    {
        if (groundTarget.Health.CurrentHp >= groundStartHp - 0.01f)
        {
            return;
        }

        weapon.CancelAttacks();
        float configuredGroundDamage = wizardData.GetAttackProfile(1, TowerAttackMode.Ground).Damage;
        Require(Mathf.Approximately(groundTarget.Health.CurrentHp, groundStartHp - configuredGroundDamage),
            "Ground mode level 1 damage changed.");
        Require(Mathf.Approximately(airTarget.Health.CurrentHp, airStartHp),
            "Ground mode explosion damaged a flying enemy.");
        Require(impactVisualCount == phaseVisualBaseline + 1, "Ground mode did not create exactly one explosion VFX.");

        Object.Destroy(groundTarget.gameObject);
        testEnemies.Remove(groundTarget);
        phaseVisualBaseline = impactVisualCount;
        airStartHp = airTarget.Health.CurrentHp;
        weapon.enabled = false;
        weapon.enabled = true;
        phase = VerifyPhase.VerifyGroundIgnoresAir;
        phaseStarted = Time.realtimeSinceStartup;
        SetDeadline(2f);
    }

    private static void TickGroundIgnoresAir()
    {
        if (Time.realtimeSinceStartup - phaseStarted < 1.35f)
        {
            return;
        }

        Require(Mathf.Approximately(airTarget.Health.CurrentHp, airStartHp),
            "Ground mode attacked when only a flying enemy existed.");
        Require(Mathf.Approximately(airTarget.Health.ReservedDamage, 0f),
            "Ground mode left reserved damage on a flying enemy.");

        modeController.ToggleAttackMode();
        Require(modeController.AttackMode == TowerAttackMode.GroundAndAir && weapon.AttackDamage == 9 &&
                Mathf.Approximately(weapon.AttackRate, 1.26f),
            "GroundAndAir level 1 effective Damage/Rate is not 9/1.26.");
        phase = VerifyPhase.WaitForAirImpact;
        SetDeadline(4f);
    }

    private static void TickAirImpact()
    {
        if (airTarget.Health.CurrentHp >= airStartHp - 0.01f)
        {
            return;
        }

        weapon.CancelAttacks();
        Require(Mathf.Approximately(airTarget.Health.CurrentHp, airStartHp - 9f),
            "GroundAndAir mode did not apply exactly one level 1 single-target hit.");
        Require(impactVisualCount == phaseVisualBaseline,
            "GroundAndAir mode incorrectly spawned an explosion VFX.");

        int upgradeCost = runtimeState.NextUpgradeCost;
        int goldBefore = playerGold.CurrentGold;
        Require(runtimeState.TryUpgrade(), "Wizard upgrade failed during mode verification.");
        Require(modeController.AttackMode == TowerAttackMode.GroundAndAir,
            "Wizard attack mode reset during upgrade.");
        Require(weapon.AttackDamage == 18 && Mathf.Approximately(weapon.AttackRate, 1.19f) &&
                playerGold.CurrentGold == goldBefore - upgradeCost,
            "GroundAndAir level 2 stats or upgrade cost are incorrect.");

        BeginSnapshotVerification();
    }

    private static void BeginSnapshotVerification()
    {
        weapon.enabled = false;
        ClearTargetEnemies();
        modeController.ToggleAttackMode();
        Require(modeController.AttackMode == TowerAttackMode.Ground, "Could not return Wizard to Ground mode.");

        TowerAttackProfile snapshot = wizardData.GetAttackProfile(2, TowerAttackMode.Ground);
        Vector3 center = weapon.transform.position + Vector3.right * 2f;
        snapshotPrimary = CreateEnemy(bossData, center, true);
        snapshotSecondary = CreateEnemy(bossData, center + Vector3.up * 0.2f, true);
        snapshotPrimaryStartHp = snapshotPrimary.Health.CurrentHp;
        snapshotSecondaryStartHp = snapshotSecondary.Health.CurrentHp;
        Require(snapshotPrimary.Health.TryReserveDamage(snapshot.Damage), "Could not reserve snapshot projectile damage.");

        GameObject projectileObject = Object.Instantiate(
            wizardData.ProjectilePrefab,
            center + Vector3.left * 1.5f,
            Quaternion.identity);
        ITowerProjectile projectile = projectileObject.GetComponent<WizardTowerProjectile>();
        Require(projectile != null && projectile.Initialize(new ProjectileLaunchContext(
                snapshotPrimary.transform,
                snapshotPrimary,
                snapshotPrimary.Health,
                snapshot.Damage,
                wizardData,
                2,
                testEnemies,
                snapshot)),
            "Snapshot Wizard projectile could not initialize.");

        modeController.ToggleAttackMode();
        Require(modeController.AttackMode == TowerAttackMode.GroundAndAir,
            "Wizard mode did not change while snapshot projectile was in flight.");
        phase = VerifyPhase.WaitForSnapshotImpact;
        SetDeadline(3f);
    }

    private static void TickSnapshotImpact()
    {
        if (snapshotPrimary.Health.CurrentHp >= snapshotPrimaryStartHp - 0.01f)
        {
            return;
        }

        int configuredSnapshotDamage = wizardData.GetAttackProfile(2, TowerAttackMode.Ground).Damage;
        Require(Mathf.Approximately(snapshotPrimary.Health.CurrentHp, snapshotPrimaryStartHp - configuredSnapshotDamage) &&
                Mathf.Approximately(snapshotSecondary.Health.CurrentHp, snapshotSecondaryStartHp - configuredSnapshotDamage),
            "In-flight projectile did not preserve its Ground area-damage snapshot after mode change.");
        Require(Mathf.Approximately(snapshotPrimary.Health.ReservedDamage, 0f),
            "Snapshot projectile left reserved damage.");
        VerifyTowerInfoPanelAndSale();
    }

    private static void VerifyTowerInfoPanelAndSale()
    {
        weapon.enabled = true;
        selectionManager.Select(weapon);
        SerializedObject panelObject = new SerializedObject(panelViewer);
        Button modeButton = panelObject.FindProperty("attackModeButton").objectReferenceValue as Button;
        TextMeshProUGUI modeText = panelObject.FindProperty("attackModeButtonText").objectReferenceValue as TextMeshProUGUI;
        TextMeshProUGUI towerNameText = panelObject.FindProperty("towerNameText").objectReferenceValue as TextMeshProUGUI;
        Require(modeButton != null && modeText != null && modeButton.gameObject.activeSelf &&
                modeText.text == "공중+지상 공격",
            "TowerInfoPanel did not show the Wizard mode button and current label.");
        Require(towerNameText != null && towerNameText.text == "마법사타워",
            "TowerInfoPanel did not render the Wizard Korean name.");

        int expectedRefund = runtimeState.CurrentSellValue;
        int goldBeforeSell = playerGold.CurrentGold;
        Require(weapon.Sell(), "Wizard sale failed after mode switching/upgrading.");
        Require(playerGold.CurrentGold == goldBeforeSell + expectedRefund && wizardTile.IsBuildTower == false,
            "Wizard sale refund or tile release regressed.");
        selectionManager.ClearSelection();
        Require(modeButton.gameObject.activeSelf == false,
            "TowerInfoPanel mode button stayed visible without a Wizard selection.");

        VerifyNonWizardModeButtonHidden(modeButton);

        Complete(true);
    }

    private static void VerifyNonWizardModeButtonHidden(Button modeButton)
    {
        playerGold.CurrentGold = 5000;

        Tile archerTile = Array.Find(
            Object.FindObjectsByType<Tile>(FindObjectsSortMode.None),
            tile => tile != null && tile.IsBuildTower == false);
        Require(archerTile != null && towerSpawner.TrySelectTowerData(0) && towerSpawner.TrySpawnTower(archerTile.transform),
            "Archer could not be installed for TowerInfoPanel regression verification.");

        TowerData archerData = towerSpawner.GetAvailableTowerData(0);
        TowerWeapon archer = Array.Find(
            Object.FindObjectsByType<TowerWeapon>(FindObjectsSortMode.None),
            candidate => candidate != null && candidate.TowerData == archerData);
        Require(archer != null, "Installed Archer is missing TowerWeapon.");
        selectionManager.Select(archer);
        Require(modeButton.gameObject.activeSelf == false,
            "TowerInfoPanel mode button was visible for Archer.");

        VerifyArcherOrbitBowAndPanel(archer, archerData);
        selectionManager.ClearSelection();
        archer.Sell();

        Tile barracksTile = Array.Find(
            Object.FindObjectsByType<Tile>(FindObjectsSortMode.None),
            tile => tile != null && tile.IsBuildTower == false);
        Require(barracksTile != null && towerSpawner.TrySelectTowerData(1) && towerSpawner.TrySpawnTower(barracksTile.transform),
            "Barracks could not be installed for TowerInfoPanel regression verification.");

        BarracksTower barracks = Object.FindFirstObjectByType<BarracksTower>();
        Require(barracks != null, "Installed Barracks is missing BarracksTower.");
        selectionManager.Select(barracks);
        Require(modeButton.gameObject.activeSelf == false,
            "TowerInfoPanel mode button was visible for Barracks.");
        SerializedObject panelObject = new SerializedObject(panelViewer);
        TextMeshProUGUI barracksNameText = panelObject.FindProperty("towerNameText").objectReferenceValue as TextMeshProUGUI;
        Require(barracks.TowerName == "병영타워" && barracksNameText != null && barracksNameText.text == "병영타워",
            "TowerInfoPanel did not render the Barracks Korean name.");
        selectionManager.ClearSelection();
        barracks.Sell();
    }

    private static void VerifyArcherOrbitBowAndPanel(TowerWeapon archer, TowerData archerData)
    {
        Require(archer.TowerName == "궁수타워", "Archer TowerInfoPanel name is not Korean.");

        SerializedObject panelObject = new SerializedObject(panelViewer);
        TextMeshProUGUI nameText = panelObject.FindProperty("towerNameText").objectReferenceValue as TextMeshProUGUI;
        TextMeshProUGUI damageText = panelObject.FindProperty("damageText").objectReferenceValue as TextMeshProUGUI;
        TextMeshProUGUI rateText = panelObject.FindProperty("rateText").objectReferenceValue as TextMeshProUGUI;
        TextMeshProUGUI rangeText = panelObject.FindProperty("rangeText").objectReferenceValue as TextMeshProUGUI;
        TextMeshProUGUI levelText = panelObject.FindProperty("levelText").objectReferenceValue as TextMeshProUGUI;
        TowerPanelVisualPresenter panelPresenter = panelObject.FindProperty("towerVisualPresenter").objectReferenceValue as TowerPanelVisualPresenter;

        Require(nameText != null && nameText.text == "궁수타워", "TowerInfoPanel did not render the Archer Korean name.");
        Require(damageText != null && damageText.text == $"데미지 : {archer.DamageDisplay}", "Archer damage label is not Korean.");
        Require(rateText != null && rateText.text == $"공격주기 : {archer.RateDisplay}", "Archer rate label is not Korean.");
        Require(rangeText != null && rangeText.text == $"공격범위 : {archer.RangeDisplay}", "Archer range label is not Korean.");
        Require(levelText != null && levelText.text == $"레벨 : {archer.Level}", "Archer level label is not Korean.");
        TowerPanelVisual levelOnePanelVisual = archerData.GetLevelData(1).PanelVisual;
        Sprite unifiedArcherSprite = archerData.GetLevelData(1).WorldSprite;
        Require(panelPresenter != null && panelPresenter.PrimaryImage.enabled &&
                panelPresenter.PrimaryImage.sprite == levelOnePanelVisual.PrimarySprite &&
                panelPresenter.OverlayImage != null && panelPresenter.OverlayImage.enabled == false &&
                panelPresenter.OverlayImage.sprite == null && levelOnePanelVisual.HasOverlay == false,
            "TowerInfoPanel did not render the unified Archer sprite without the legacy bow overlay.");

        TowerBuildButton[] buildButtons = Object.FindObjectsByType<TowerBuildButton>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        TowerPanelVisualPresenter buildPresenter = null;
        for (int i = 0; i < buildButtons.Length; i++)
        {
            SerializedObject buttonObject = new SerializedObject(buildButtons[i]);
            if (buttonObject.FindProperty("towerDataIndex").intValue == 0)
            {
                buildPresenter = buttonObject.FindProperty("visualPresenter").objectReferenceValue as TowerPanelVisualPresenter;
                break;
            }
        }

        Require(buildPresenter != null && buildPresenter.PrimaryImage.enabled &&
                buildPresenter.PrimaryImage.sprite == levelOnePanelVisual.PrimarySprite &&
                buildPresenter.OverlayImage != null && buildPresenter.OverlayImage.enabled == false &&
                buildPresenter.OverlayImage.sprite == null,
            "SelectTowerPanel Archer button did not render the unified sprite without the legacy bow overlay.");

        archer.CancelAttacks();
        BowOrbitAim aim = archer.GetComponent<BowOrbitAim>();
        TowerLevelVisual levelVisual = archer.GetComponent<TowerLevelVisual>();
        TowerAttackPoint attackPoint = archer.GetComponentInChildren<TowerAttackPoint>(true);
        Require(aim != null && aim.OrbitCenter != null && aim.Bow != null &&
                attackPoint != null && attackPoint.ProjectileSpawnPoint != null,
            "Archer bow orbit or ProjectileSpawnPoint wiring is incomplete.");
        Require(levelVisual != null && levelVisual.TargetRenderer != null &&
                levelVisual.TargetRenderer.sprite == unifiedArcherSprite &&
                aim.CharacterRenderer != null && aim.CharacterRenderer.enabled == false &&
                aim.BowRenderer != null && aim.BowRenderer.enabled == false,
            "Archer world visual did not use the unified sprite or legacy renderers remained visible.");

        FieldInfo currentAngleField = typeof(BowOrbitAim).GetField(
            "currentAngle",
            BindingFlags.Instance | BindingFlags.NonPublic);
        Require(currentAngleField != null, "BowOrbitAim.currentAngle could not be accessed for pose verification.");
        Vector3[] directions = { Vector3.right, Vector3.left, Vector3.up, Vector3.down };
        GameObject targetObject = new GameObject("Archer Aim Verification Target");
        for (int i = 0; i < directions.Length; i++)
        {
            targetObject.transform.position = aim.OrbitCenter.position + directions[i] * 2f;
            aim.SetTarget(targetObject.transform);
            Vector2 expectedDirection = targetObject.transform.position - aim.OrbitCenter.position;
            float targetAngle = Mathf.Atan2(expectedDirection.y, expectedDirection.x) * Mathf.Rad2Deg;
            currentAngleField.SetValue(aim, targetAngle);
            aim.RefreshVisualState();
            Require(Vector2.Angle(expectedDirection, aim.BowFiringDirection) <= 0.5f &&
                    aim.OrbitDistance > 0.1f,
                "Archer bow did not remain on its target-facing orbit while aiming.");
        }

        Object.Destroy(targetObject);
        aim.ClearTarget();
        Require(Vector3.Distance(attackPoint.ProjectileSpawnPoint.position, archer.transform.position) > 0.1f,
            "Archer ProjectileSpawnPoint still resolves to the tower center.");

        Require(archer.TryUpgrade(), "Archer upgrade failed during orbit-bow regression verification.");
        selectionManager.RefreshSelectedTower();
        Require(archer.Level == 2 &&
                aim.Bow != null && aim.ProjectileSpawnPoint == attackPoint.ProjectileSpawnPoint &&
                archerData.GetLevelData(2).WorldSprite == unifiedArcherSprite &&
                archerData.GetLevelData(2).PanelSprite == unifiedArcherSprite &&
                archerData.GetLevelData(2).PanelVisual.HasOverlay == false &&
                levelVisual.TargetRenderer.sprite == unifiedArcherSprite &&
                panelPresenter.PrimaryImage.sprite == unifiedArcherSprite &&
                panelPresenter.OverlayImage.enabled == false,
            "Archer level 2 upgrade lost its unified visual or bow orbit connection.");

        Require(archer.TryUpgrade(), "Archer max-level upgrade failed during Korean UI verification.");
        selectionManager.RefreshSelectedTower();
        Require(archerData.GetLevelData(3).WorldSprite == unifiedArcherSprite &&
                archerData.GetLevelData(3).PanelSprite == unifiedArcherSprite &&
                archerData.GetLevelData(3).PanelVisual.HasOverlay == false &&
                levelVisual.TargetRenderer.sprite == unifiedArcherSprite &&
                panelPresenter.PrimaryImage.sprite == unifiedArcherSprite &&
                panelPresenter.OverlayImage.enabled == false,
            "Archer level 3 upgrade did not preserve the unified visual.");
        TextMeshProUGUI upgradeCommand = panelObject.FindProperty("upgradeButtonText").objectReferenceValue as TextMeshProUGUI;
        TextMeshProUGUI upgradeCost = panelObject.FindProperty("upgradeCostText").objectReferenceValue as TextMeshProUGUI;
        TextMeshProUGUI sellText = panelObject.FindProperty("sellButtonText").objectReferenceValue as TextMeshProUGUI;
        Require(archer.IsMaxLevel && upgradeCommand != null && upgradeCommand.text == "최대 레벨" &&
                upgradeCost != null && string.IsNullOrEmpty(upgradeCost.text) &&
                sellText != null && sellText.text.StartsWith("팔기", StringComparison.Ordinal),
            "TowerInfoPanel max-level or sell text is not naturally localized in Korean.");

        Enemy launchTarget = CreateEnemy(bossData, aim.OrbitCenter.position + Vector3.right, true);
        Vector3 reportedSpawnPosition = Vector3.positiveInfinity;
        Action<Vector3> captureSpawn = position => reportedSpawnPosition = position;
        archer.AttackSucceeded += captureSpawn;
        typeof(TowerWeapon).GetField("attackTarget", BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(archer, launchTarget.transform);
        typeof(TowerWeapon).GetField("attackTargetEnemy", BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(archer, launchTarget);
        typeof(TowerWeapon).GetField("attackTargetHp", BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(archer, launchTarget.Health);
        MethodInfo trySpawnProjectile = typeof(TowerWeapon).GetMethod("TrySpawnProjectile", BindingFlags.Instance | BindingFlags.NonPublic);
        Require(trySpawnProjectile != null && (bool)trySpawnProjectile.Invoke(archer, null),
            "Archer could not launch a regression-test arrow.");
        archer.AttackSucceeded -= captureSpawn;
        Require(Vector3.Distance(reportedSpawnPosition, attackPoint.ProjectileSpawnPoint.position) <= 0.001f,
            "Archer arrow was not launched from the serialized bow-tip ProjectileSpawnPoint.");
    }

    private static WizardCombatVerifierAreaTarget CreateAreaTarget(string objectName, Vector3 position)
    {
        GameObject targetObject = new GameObject(objectName, typeof(CircleCollider2D), typeof(WizardCombatVerifierAreaTarget));
        targetObject.layer = 0;
        targetObject.transform.position = position;
        CircleCollider2D collider = targetObject.GetComponent<CircleCollider2D>();
        collider.isTrigger = true;
        collider.radius = 0.15f;
        return targetObject.GetComponent<WizardCombatVerifierAreaTarget>();
    }

    private static WizardCombatVerifierBlocker CreateSoldierBlocker(
        string objectName,
        Vector3 position,
        out SoldierHealth health)
    {
        GameObject targetObject = new GameObject(
            objectName,
            typeof(CircleCollider2D),
            typeof(SoldierHealth),
            typeof(WizardCombatVerifierBlocker));
        targetObject.layer = 0;
        targetObject.transform.position = position;
        CircleCollider2D collider = targetObject.GetComponent<CircleCollider2D>();
        collider.isTrigger = true;
        collider.radius = 0.15f;

        health = targetObject.GetComponent<SoldierHealth>();
        health.Initialize(null, barracksData.GetBarracksLevelData(1).SoldierData);
        WizardCombatVerifierBlocker blocker = targetObject.GetComponent<WizardCombatVerifierBlocker>();
        blocker.Configure(health);
        return blocker;
    }

    private static SoldierUnit CreatePooledSoldier(
        string objectName,
        Vector3 position,
        out SoldierHealth health)
    {
        GameObject poolObject = new GameObject(
            objectName,
            typeof(SoldierSpawnController),
            typeof(WizardCombatVerifierSoldierOwner));
        rangedSoldierPool = poolObject.GetComponent<SoldierSpawnController>();
        rangedSoldierOwner = poolObject.GetComponent<WizardCombatVerifierSoldierOwner>();
        rangedSoldierOwner.Configure(rangedSoldierPool, position);

        SoldierUnit soldier = rangedSoldierPool.Spawn(
            rangedSoldierOwner,
            0,
            barracksData.GetBarracksLevelData(1),
            enemySpawner,
            position);
        Require(soldier != null, "Barracks SoldierSpawnController could not spawn its real soldier prefab.");
        health = soldier.GetComponent<SoldierHealth>();
        Require(health != null, "Spawned Barracks soldier is missing SoldierHealth.");
        return soldier;
    }

    private static int CountActiveWizardProjectiles()
    {
        WizardProjectile[] projectiles = Resources.FindObjectsOfTypeAll<WizardProjectile>();
        int activeCount = 0;
        for (int i = 0; i < projectiles.Length; i++)
        {
            if (projectiles[i] != null &&
                projectiles[i].gameObject.scene.IsValid() &&
                projectiles[i].gameObject.activeInHierarchy)
            {
                activeCount++;
            }
        }

        return activeCount;
    }

    private static void VerifyPooledWizardProjectileReset()
    {
        WizardProjectile[] projectiles = Resources.FindObjectsOfTypeAll<WizardProjectile>();
        int pooledCount = 0;
        for (int i = 0; i < projectiles.Length; i++)
        {
            if (projectiles[i] == null ||
                projectiles[i].gameObject.scene.IsValid() == false ||
                projectiles[i].gameObject.activeInHierarchy)
            {
                continue;
            }

            pooledCount++;
            TrailRenderer trail = projectiles[i].GetComponent<TrailRenderer>();
            Require(trail == null || trail.enabled == false,
                "Pooled Wizard projectile kept a stale trail after reuse.");
        }

        Require(pooledCount == 1,
            $"Wizard projectile pool contains {pooledCount} inactive instances after reuse, expected 1.");
    }

    private static Enemy CreateEnemy(EnemyData data, Vector3 position, bool stopMovement)
    {
        GameObject instance = Object.Instantiate(data.EnemyPrefab);
        Enemy enemy = instance.GetComponent<Enemy>();
        Require(enemy != null, $"{data.name} prefab is missing Enemy.");
        enemy.Setup(enemySpawner, path, data, null);
        enemy.Health.Setup(1000f, null);
        enemy.transform.position = position;
        if (stopMovement)
        {
            MethodInfo stop = typeof(Enemy).GetMethod("StopMoveCoroutine", BindingFlags.Instance | BindingFlags.NonPublic);
            stop?.Invoke(enemy, null);
        }

        testEnemies.Add(enemy);
        return enemy;
    }

    private static Enemy ReusePooledEnemy(
        Enemy expectedPooledEnemy,
        EnemyData data,
        Vector3 position,
        bool stopMovement)
    {
        FieldInfo poolField = typeof(EnemySpawner).GetField("poolManager", BindingFlags.Instance | BindingFlags.NonPublic);
        PoolManager poolManager = poolField?.GetValue(enemySpawner) as PoolManager;
        Require(poolManager != null, "FirstStage EnemySpawner is missing its serialized PoolManager.");

        GameObject instance = poolManager.Get(data.MonsterType, data.EnemyPrefab);
        Require(expectedPooledEnemy != null && ReferenceEquals(instance, expectedPooledEnemy.gameObject),
            "Wizard Boss was not reused from the existing PoolManager queue.");
        Enemy enemy = instance.GetComponent<Enemy>();
        enemy.Setup(enemySpawner, path, data, null);
        enemy.Health.Setup(1000f, null);
        enemy.transform.position = position;
        if (stopMovement)
        {
            MethodInfo stop = typeof(Enemy).GetMethod("StopMoveCoroutine", BindingFlags.Instance | BindingFlags.NonPublic);
            stop?.Invoke(enemy, null);
        }

        testEnemies.Add(enemy);
        return enemy;
    }

    private static void HandleBaseDamage(Enemy enemy)
    {
        if (enemy == boss)
        {
            bossDamageEvents++;
            bossBaseDamagePosition = boss.transform.position;
        }
        else if (enemy == blockedBoss)
        {
            blockedBossDamageEvents++;
        }
    }

    private static void HandleImpactVisual(GameObject prefab, GameObject instance)
    {
        if (prefab == wizardData?.ExplosionEffectPrefab || prefab == bossData?.RangedImpactEffectPrefab)
        {
            impactVisualCount++;
        }
    }

    private static void ClearTargetEnemies()
    {
        for (int i = testEnemies.Count - 1; i >= 0; i--)
        {
            Enemy enemy = testEnemies[i];
            if (enemy != null && enemy != boss)
            {
                Object.Destroy(enemy.gameObject);
                testEnemies.RemoveAt(i);
            }
        }
    }

    private static void SetDeadline(float seconds)
    {
        phaseStarted = Time.realtimeSinceStartup;
        deadline = phaseStarted + seconds;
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
        Debug.LogError($"Wizard combat Play Mode verification failed: {exception}");
        Complete(false);
    }

    private static void Complete(bool success)
    {
        EditorApplication.update -= Tick;
        ProjectileImpactVisualSpawner.VisualSpawned -= HandleImpactVisual;
        if (enemySpawner != null)
        {
            enemySpawner.EnemyReachedBase -= HandleBaseDamage;
        }

        running = false;
        deadline = 0f;
        if (success)
        {
            Debug.Log(
                "WIZARD_COMBAT_VERIFICATION_PASSED: Boss final-WayPoint arrival/single base damage/existing pool return/no Player projectile; " +
                "Barracks-only ranged soldier hit/splash without PlayerHP damage/life-version cancellation/block-release movement/pool sparkle reset; normal-enemy melee regression; " +
                "Ground ground-only area damage; GroundAndAir air single damage/no explosion; mode upgrade persistence; " +
                "in-flight snapshot; Archer orbit aim/spawn/upgrade/unified panel-world sprite/hidden legacy renderers/Korean labels; TowerInfoPanel label/visibility; sale/refund/tile release.");
        }

        SessionState.SetInt(ResultKey, success ? 0 : 1);
        EditorApplication.ExitPlaymode();
    }

    private enum VerifyPhase
    {
        WaitForBossBaseArrival,
        WaitForRangedSoldierHit,
        WaitForReusedSoldierProjectile,
        VerifyBlockReleaseResume,
        WaitForMeleeSoldierHit,
        WaitForGroundImpact,
        VerifyGroundIgnoresAir,
        WaitForAirImpact,
        WaitForSnapshotImpact
    }
}

public sealed class WizardCombatVerifierBlocker : MonoBehaviour, IEnemyBlocker
{
    private IDamageable damageTarget;

    public bool CanBlockEnemy => damageTarget != null && damageTarget.IsAlive;
    public Transform BlockerTransform => transform;
    public IDamageable DamageTarget => damageTarget;

    public void Configure(IDamageable target)
    {
        damageTarget = target;
    }

    public void OnBlockedEnemyReleased(Enemy enemy)
    {
    }
}

public sealed class WizardCombatVerifierSoldierOwner : MonoBehaviour, ISoldierDeploymentOwner
{
    private SoldierSpawnController spawnController;

    public bool IsAvailableForSoldiers => true;
    public Vector2 RallyPoint { get; private set; }

    public void Configure(SoldierSpawnController controller, Vector2 rallyPoint)
    {
        spawnController = controller;
        RallyPoint = rallyPoint;
    }

    public Vector2 GetSoldierRallyPosition(int slotIndex)
    {
        return RallyPoint;
    }

    public void NotifySoldierDeathStarted(SoldierUnit soldier, int slotIndex)
    {
    }

    public void ReleaseSoldierToPool(SoldierUnit soldier, SoldierDespawnReason reason)
    {
        spawnController?.Release(soldier, reason);
    }
}

public sealed class WizardCombatVerifierAreaTarget : MonoBehaviour, IAreaDamageTarget
{
    public int HitCount { get; private set; }
    public float TotalDamage { get; private set; }
    public DamageFaction Faction => DamageFaction.Player;
    public bool IsAlive => true;
    public Transform DamageableTransform => transform;

    public void TakeDamage(float amount, DamageType damageType, GameObject source)
    {
        HitCount++;
        TotalDamage += amount;
    }
}
