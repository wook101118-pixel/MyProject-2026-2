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
public static class BowAimPlayModeVerifier
{
    private const string PendingKey = "BowAimPlayModeVerifier.Pending";
    private const string ResultKey = "BowAimPlayModeVerifier.Result";
    private const string ScenePath = "Assets/01_Scenes/FirstStage.unity";
    private const string ArcherDataPath = "Assets/08_SO/Tower/Archer Tower Data.asset";
    private const string BarracksDataPath = "Assets/08_SO/Tower/Barracks Tower Data.asset";
    private const string WizardDataPath = "Assets/08_SO/Tower/Wizard Tower Data.asset";
    private const string SoldierTestEnemyDataPath = "Assets/08_SO/Enemy/Goblin Enemy Data.asset";
    private const string ArrowSpritePath = "Assets/03_Assets/UI/Tiny Swords/Units/Extra/Arrow/Arrow.png";

    private static readonly List<GameObject> spawnedObjects = new List<GameObject>();
    private static bool running;
    private static int errors;
    private static int archerFireCount;
    private static int wizardFireCount;
    private static bool archerAnimationComplete;
    private static bool wizardAnimationComplete;
    private static double deadline;

    static BowAimPlayModeVerifier()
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
        errors = 0;
        Application.logMessageReceived += CaptureRuntimeLog;

        try
        {
            TowerData archerData = RequireAsset<TowerData>(ArcherDataPath);
            BarracksTowerData barracksData = RequireAsset<BarracksTowerData>(BarracksDataPath);
            TowerData wizardData = RequireAsset<TowerData>(WizardDataPath);
            EnemyData soldierTestEnemyData = RequireAsset<EnemyData>(SoldierTestEnemyDataPath);

            VerifySceneUi(archerData, barracksData, wizardData);
            GameObject archer = SpawnPrefab(archerData.TowerPrefab, new Vector3(-3f, 0f, 0f));
            GameObject wizard = SpawnPrefab(wizardData.TowerPrefab, new Vector3(0f, 0f, 0f));
            BarracksLevelData barracksLevel = barracksData.GetBarracksLevelData(1);
            GameObject soldier = SpawnPrefab(barracksLevel.SoldierPrefab, new Vector3(3f, 0f, 0f));

            VerifyArcher(archer, archerData);
            VerifyWizard(wizard, wizardData);
            VerifySoldier(soldier, barracksData, soldierTestEnemyData);
            VerifyArrowPrefab(archerData.ProjectilePrefab);

            deadline = EditorApplication.timeSinceStartup + 5d;
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            errors++;
            Finish();
        }
    }

    private static void VerifyArcher(GameObject archer, TowerData data)
    {
        TowerAttackPoint point = archer.GetComponent<TowerAttackPoint>();
        TowerCharacterAim aim = archer.GetComponent<TowerCharacterAim>();
        TowerWeapon weapon = archer.GetComponent<TowerWeapon>();
        TowerLevelVisual visual = archer.GetComponent<TowerLevelVisual>();
        Require(point != null && point.AttackSlotCount == 2, "Archer runtime prefab does not have two attack slots.");
        Require(aim != null && aim.SlotCount == 2, "Archer runtime prefab does not have two character aim slots.");
        Require(weapon != null && visual != null && visual.TargetRenderer != null, "Archer runtime tower components are incomplete.");

        bool sawLeft = false;
        bool sawRight = false;
        UnityEngine.Random.InitState(260621);
        for (int i = 0; i < 128; i++)
        {
            point.SelectAttackSlot();
            sawLeft |= point.ActiveSlotIndex == 0;
            sawRight |= point.ActiveSlotIndex == 1;
        }
        Require(sawLeft && sawRight, "Archer Random.Range slot selection did not exercise both left and right archers.");

        GameObject aimTarget = new GameObject("ArcherAimVerificationTarget");
        spawnedObjects.Add(aimTarget);
        aimTarget.transform.position = archer.transform.position + Vector3.left * 2f;
        aim.SetTarget(aimTarget.transform);
        aim.RefreshVisualState();
        for (int i = 0; i < aim.SlotCount; i++)
        {
            Require(aim.GetSlot(i).CharacterRenderer.flipX, $"Archer slot {i} did not face a left-side target.");
        }

        weapon.Setup(null, data, null);
        weapon.CancelAttacks();
        for (int level = 1; level <= data.MaxLevel; level++)
        {
            weapon.ApplyTowerLevel(level);
            Require(visual.TargetRenderer.sprite == data.GetLevelData(level).WorldSprite,
                $"Archer level {level} upgrade did not preserve the Castle sprite.");
        }

        VerifySingleArrowLaunch(weapon, point, data);
        point.SelectAttackSlot();
        TowerAttackAnimation animation = point.AttackAnimation;
        Require(animation != null && animation.AttackClip != null && animation.AttackClip.name.Contains("Archer_Shoot_Black"),
            "Selected Archer is not using Archer_Shoot_Black.");
        animation.Play(1f, () => archerFireCount++, () => archerAnimationComplete = true);
    }

    private static void VerifySingleArrowLaunch(TowerWeapon weapon, TowerAttackPoint point, TowerData data)
    {
        GameObject target = new GameObject("ArrowLaunchVerificationTarget");
        spawnedObjects.Add(target);
        target.transform.position = weapon.transform.position + new Vector3(4f, 0.5f, 0f);
        EnemyHp hp = target.AddComponent<EnemyHp>();
        hp.Setup(100f, null);

        SetField(weapon, "attackTarget", target.transform);
        SetField(weapon, "attackTargetHp", hp);
        InvokePrivate(weapon, "PrepareAttackPresentation");
        Vector3 expectedSpawn = point.ProjectileSpawnPoint.position;
        int before = Object.FindObjectsByType<Projectile>(FindObjectsSortMode.None).Length;
        bool launched = (bool)InvokePrivate(weapon, "TrySpawnProjectile");
        Projectile[] afterProjectiles = Object.FindObjectsByType<Projectile>(FindObjectsSortMode.None);
        Require(launched, "TowerWeapon failed to launch the production Archer projectile.");
        Require(afterProjectiles.Length == before + 1, "One Archer attack did not create exactly one arrow.");

        Projectile launchedProjectile = null;
        for (int i = 0; i < afterProjectiles.Length; i++)
        {
            if (Vector3.Distance(afterProjectiles[i].transform.position, expectedSpawn) <= 0.001f)
            {
                launchedProjectile = afterProjectiles[i];
                break;
            }
        }
        Require(launchedProjectile != null, "Arrow was not created at the selected Archer's serialized spawn point.");
        if (launchedProjectile != null)
        {
            spawnedObjects.Add(launchedProjectile.gameObject);
        }
    }

    private static void VerifyWizard(GameObject wizard, TowerData data)
    {
        TowerAttackPoint point = wizard.GetComponent<TowerAttackPoint>();
        TowerWeapon weapon = wizard.GetComponent<TowerWeapon>();
        TowerLevelVisual visual = wizard.GetComponent<TowerLevelVisual>();
        Require(point != null && point.AttackSlotCount == 1, "Wizard runtime prefab does not have one Monk attack slot.");
        Require(weapon != null && visual != null && visual.TargetRenderer != null, "Wizard runtime tower components are incomplete.");
        TowerAttackAnimation animation = point != null ? point.GetSlotAnimation(0) : null;
        Require(animation != null && animation.AttackClip != null && animation.AttackClip.name.Contains("Monk_Heal_Black"),
            "Wizard attack is not wired to Monk_Heal_Black.");

        weapon.Setup(null, data, null);
        weapon.CancelAttacks();
        for (int level = 1; level <= data.MaxLevel; level++)
        {
            weapon.ApplyTowerLevel(level);
            Require(visual.TargetRenderer.sprite == data.GetLevelData(level).WorldSprite,
                $"Wizard level {level} upgrade did not preserve the Tower sprite.");
        }

        point.SelectAttackSlot();
        animation.Play(1f, () => wizardFireCount++, () => wizardAnimationComplete = true);
    }

    private static void VerifySoldier(GameObject soldier, BarracksTowerData data, EnemyData enemyData)
    {
        SoldierAnimationController controller = soldier.GetComponent<SoldierAnimationController>();
        Animator animator = soldier.GetComponentInChildren<Animator>(true);
        Require(controller != null && animator != null, "Barracks soldier runtime animation components are incomplete.");
        Require(controller.AttackAnimationCount == 2, "Barracks soldier does not expose two attack animation candidates.");

        bool sawAttack1 = false;
        bool sawAttack2 = false;
        UnityEngine.Random.InitState(260622);
        for (int i = 0; i < 128; i++)
        {
            controller.PlayAttack();
            string clipName = controller.LastAttackAnimation != null ? controller.LastAttackAnimation.name : string.Empty;
            sawAttack1 |= clipName.Contains("Warrior_Attack1_Black");
            sawAttack2 |= clipName.Contains("Warrior_Attack2_Black");
        }
        Require(sawAttack1 && sawAttack2, "Warrior Random.Range selection did not exercise both Attack1 and Attack2.");

        BarracksLevelData level = data.GetBarracksLevelData(1);
        Require(level != null && level.SoldierAnimatorController == animator.runtimeAnimatorController,
            "Barracks level data and soldier prefab do not share the Warrior controller.");
        AnimationClip[] attackCandidates = GetField<AnimationClip[]>(controller, "attackAnimations");
        for (int i = 0; i < attackCandidates.Length; i++)
        {
            Require(AnimationUtility.GetAnimationEvents(attackCandidates[i]).Length == 0,
                $"{attackCandidates[i].name} has an animation event that could duplicate SoldierCombat's timed damage.");
        }

        VerifySoldierDamageAppliedOnce(soldier, level, enemyData);
    }

    private static void VerifySoldierDamageAppliedOnce(
        GameObject soldier,
        BarracksLevelData level,
        EnemyData enemyData)
    {
        SoldierUnit unit = soldier.GetComponent<SoldierUnit>();
        SoldierCombat combat = soldier.GetComponent<SoldierCombat>();
        SoldierBlockController block = soldier.GetComponent<SoldierBlockController>();
        Require(unit != null && combat != null && block != null, "Production soldier is missing its combat/block components.");
        if (unit == null || combat == null || block == null)
        {
            return;
        }

        VerificationSoldierOwner owner = new VerificationSoldierOwner(soldier.transform.position);
        unit.Initialize(
            owner,
            0,
            level.SoldierData,
            null,
            soldier.transform.position,
            level.SoldierAnimatorController,
            level.SoldierIdleSprite);

        GameObject enemyObject = SpawnPrefab(enemyData.EnemyPrefab, soldier.transform.position + Vector3.right * 0.1f);
        Enemy enemy = enemyObject.GetComponent<Enemy>();
        Require(enemy != null, "Soldier damage verification enemy prefab is missing Enemy.");
        if (enemy == null)
        {
            return;
        }

        GameObject waypointA = new GameObject("SoldierDamageWaypointA");
        GameObject waypointB = new GameObject("SoldierDamageWaypointB");
        spawnedObjects.Add(waypointA);
        spawnedObjects.Add(waypointB);
        waypointA.transform.position = enemyObject.transform.position;
        waypointB.transform.position = enemyObject.transform.position + Vector3.right * 2f;
        enemy.Setup(null, new[] { waypointA.transform, waypointB.transform }, enemyData, null, true);

        Require(block.TryReserve(enemy) && block.TryBlockReserved(),
            "Production soldier/enemy could not enter the shared Barracks block contract.");
        SetField(unit, "<State>k__BackingField", SoldierState.Fighting);

        float before = enemy.Health.CurrentHp;
        combat.Tick(enemy, 0.01f);
        combat.Tick(enemy, level.SoldierData.AttackInterval * level.SoldierData.AttackImpactNormalizedTime + 0.01f);
        float afterTimedHit = enemy.Health.CurrentHp;
        combat.ApplyAnimationHit();
        float afterDuplicateAttempt = enemy.Health.CurrentHp;

        float appliedDamage = before - afterTimedHit;
        Require(appliedDamage >= level.SoldierData.MinDamage && appliedDamage <= level.SoldierData.MaxDamage,
            $"Soldier timed attack applied an unexpected damage amount: {appliedDamage}.");
        Require(Mathf.Approximately(afterTimedHit, afterDuplicateAttempt),
            "Soldier attack damage was applied again after the timed hit completed.");
    }

    private static void VerifyArrowPrefab(GameObject arrowPrefab)
    {
        SpriteRenderer renderer = arrowPrefab != null ? arrowPrefab.GetComponent<SpriteRenderer>() : null;
        BoxCollider2D collider = arrowPrefab != null ? arrowPrefab.GetComponent<BoxCollider2D>() : null;
        Require(renderer != null && renderer.sprite != null && AssetDatabase.GetAssetPath(renderer.sprite) == ArrowSpritePath,
            "Production arrow prefab does not use Extra/Arrow/Arrow.png.");
        Require(collider != null && collider.isTrigger && collider.size.x > collider.size.y,
            "Production arrow collider is not aligned with the horizontal arrow sprite.");
    }

    private static void VerifySceneUi(TowerData archer, TowerData barracks, TowerData wizard)
    {
        VerifyBuildButton("ArchorTowerImage", archer);
        VerifyBuildButton("BarracksTowerImage", barracks);
        VerifyBuildButton("WizardTowerImage", wizard);

        TowerDataPanelViewer viewer = FindSceneComponent<TowerDataPanelViewer>();
        Require(viewer != null, "FirstStage is missing TowerDataPanelViewer.");
        if (viewer != null)
        {
            TowerPanelVisualPresenter presenter = GetSerializedReference<TowerPanelVisualPresenter>(viewer, "towerVisualPresenter");
            Require(presenter != null, "TowerInfoPanel is missing its visual presenter reference.");
            if (presenter != null)
            {
                presenter.Present(archer.GetLevelData(1).PanelVisual);
                Require(presenter.PrimaryImage != null && presenter.PrimaryImage.sprite == archer.GetLevelData(1).PanelSprite &&
                        (presenter.OverlayImage == null || presenter.OverlayImage.enabled == false),
                    "TowerInfoPanel did not show the Castle image without the legacy bow overlay.");
            }
        }
    }

    private static void VerifyBuildButton(string objectName, TowerData data)
    {
        GameObject sceneObject = FindSceneObject(objectName);
        TowerBuildButton button = sceneObject != null ? sceneObject.GetComponent<TowerBuildButton>() : null;
        Require(button != null, $"FirstStage is missing {objectName}/TowerBuildButton.");
        if (button == null)
        {
            return;
        }

        TowerPanelVisualPresenter presenter = GetSerializedReference<TowerPanelVisualPresenter>(button, "visualPresenter");
        Image image = presenter != null ? presenter.PrimaryImage : GetSerializedReference<Image>(button, "iconImage");
        Require(image != null && image.sprite == data.GetLevelData(1).PanelSprite,
            $"{objectName} does not display its new building sprite.");
    }

    private static void Tick()
    {
        if (running == false)
        {
            return;
        }

        if (archerAnimationComplete && wizardAnimationComplete)
        {
            Require(archerFireCount == 1, $"Archer attack callback fired {archerFireCount} times instead of once.");
            Require(wizardFireCount == 1, $"Wizard attack callback fired {wizardFireCount} times instead of once.");
            Finish();
            return;
        }

        if (EditorApplication.timeSinceStartup >= deadline)
        {
            Require(false, "Timed out waiting for Archer/Wizard attack animation completion callbacks.");
            Finish();
        }
    }

    private static void Finish()
    {
        EditorApplication.update -= Tick;
        Application.logMessageReceived -= CaptureRuntimeLog;
        for (int i = 0; i < spawnedObjects.Count; i++)
        {
            if (spawnedObjects[i] != null)
            {
                Object.Destroy(spawnedObjects[i]);
            }
        }
        spawnedObjects.Clear();

        if (errors == 0)
        {
            Debug.Log("BLACK_TOWER_VISUAL_PLAYMODE_VERIFICATION_PASSED: FirstStage production prefabs use Castle/Archer x2/Arrow, Tower/Monk Heal, Barracks/Warrior; random candidates and single callbacks passed.");
        }
        else
        {
            Debug.LogError($"BLACK_TOWER_VISUAL_PLAYMODE_VERIFICATION_FAILED with {errors} error(s).");
        }

        running = false;
        SessionState.SetInt(ResultKey, errors == 0 ? 0 : 1);
        EditorApplication.ExitPlaymode();
    }

    private static void CaptureRuntimeLog(string condition, string stackTrace, LogType type)
    {
        if (type == LogType.Exception || type == LogType.Assert || type == LogType.Error)
        {
            errors++;
        }
    }

    private static GameObject SpawnPrefab(GameObject prefab, Vector3 position)
    {
        if (prefab == null)
        {
            throw new InvalidOperationException("A required production prefab is missing.");
        }
        GameObject clone = Object.Instantiate(prefab, position, Quaternion.identity);
        spawnedObjects.Add(clone);
        return clone;
    }

    private static void Require(bool condition, string message)
    {
        if (condition)
        {
            return;
        }
        Debug.LogError(message);
    }

    private static object InvokePrivate(object target, string methodName)
    {
        MethodInfo method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
        if (method == null)
        {
            throw new MissingMethodException(target.GetType().Name, methodName);
        }
        return method.Invoke(target, null);
    }

    private static void SetField(object target, string fieldName, object value)
    {
        FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        if (field == null)
        {
            throw new MissingFieldException(target.GetType().Name, fieldName);
        }
        field.SetValue(target, value);
    }

    private static T GetField<T>(object target, string fieldName)
    {
        FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        return field != null ? (T)field.GetValue(target) : default;
    }

    private static T GetSerializedReference<T>(Object target, string propertyName) where T : Object
    {
        SerializedProperty property = new SerializedObject(target).FindProperty(propertyName);
        return property != null ? property.objectReferenceValue as T : null;
    }

    private static T RequireAsset<T>(string path) where T : Object
    {
        T asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset == null)
        {
            throw new InvalidOperationException($"Required asset is missing: {path}");
        }
        return asset;
    }

    private static T FindSceneComponent<T>() where T : Component
    {
        T[] components = Resources.FindObjectsOfTypeAll<T>();
        for (int i = 0; i < components.Length; i++)
        {
            if (components[i] != null && components[i].gameObject.scene.IsValid())
            {
                return components[i];
            }
        }
        return null;
    }

    private static GameObject FindSceneObject(string objectName)
    {
        Transform[] transforms = Resources.FindObjectsOfTypeAll<Transform>();
        for (int i = 0; i < transforms.Length; i++)
        {
            if (transforms[i] != null && transforms[i].gameObject.scene.IsValid() && transforms[i].name == objectName)
            {
                return transforms[i].gameObject;
            }
        }
        return null;
    }

    private sealed class VerificationSoldierOwner : ISoldierDeploymentOwner
    {
        public VerificationSoldierOwner(Vector2 rallyPoint)
        {
            RallyPoint = rallyPoint;
        }

        public bool IsAvailableForSoldiers => true;
        public Vector2 RallyPoint { get; }
        public Vector2 GetSoldierRallyPosition(int slotIndex) => RallyPoint;
        public void NotifySoldierDeathStarted(SoldierUnit soldier, int slotIndex) { }
        public void ReleaseSoldierToPool(SoldierUnit soldier, SoldierDespawnReason reason) { }
    }
}
