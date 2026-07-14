#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using _02_Scripts._05_Enemy;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Object = UnityEngine.Object;

[InitializeOnLoad]
public static class GlobalHealPlayModeVerifier
{
    private const string PendingKey = "GlobalHealPlayModeVerifier.Pending";
    private const string ResultKey = "GlobalHealPlayModeVerifier.Result";

    static GlobalHealPlayModeVerifier()
    {
        EditorApplication.playModeStateChanged -= HandlePlayModeState;
        EditorApplication.playModeStateChanged += HandlePlayModeState;
        if (SessionState.GetBool(PendingKey, false) && EditorApplication.isPlaying)
        {
            EditorApplication.delayCall += Begin;
        }
    }

    public static void RunBatch()
    {
        SessionState.SetBool(PendingKey, true);
        SessionState.SetInt(ResultKey, -1);
        EditorSceneManager.OpenScene("Assets/01_Scenes/FirstStage.unity");
        EditorApplication.EnterPlaymode();
    }

    private static void HandlePlayModeState(PlayModeStateChange state)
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
        if (Object.FindFirstObjectByType<GlobalHealVerificationRunner>() != null)
        {
            return;
        }

        GameObject runnerObject = new GameObject("Global Heal Verification Runner");
        Object.DontDestroyOnLoad(runnerObject);
        runnerObject.AddComponent<GlobalHealVerificationRunner>().Begin(Complete);
    }

    private static void Complete(int result)
    {
        SessionState.SetInt(ResultKey, result);
        EditorApplication.ExitPlaymode();
    }
}

public sealed class GlobalHealVerificationRunner : MonoBehaviour
{
    private const string BarracksSoldierPrefabPath = "Assets/05_Prefabs/Units/Soldiers/BarracksSoldier.prefab";
    private const string HealControllerPath = "Assets/03_Assets/UI/Tiny Swords/Units/Extra/Heal Effect/Heal.controller";

    private Action<int> completion;

    public void Begin(Action<int> onComplete)
    {
        completion = onComplete;
        StartCoroutine(Run());
    }

    private IEnumerator Run()
    {
        yield return null;
        IEnumerator verification = Verify();
        while (true)
        {
            bool moved;
            object current;
            try
            {
                moved = verification.MoveNext();
                current = moved ? verification.Current : null;
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                completion?.Invoke(1);
                yield break;
            }

            if (moved == false)
            {
                break;
            }

            yield return current;
        }

        Debug.Log("GLOBAL_HEAL_PLAYMODE_VERIFICATION_PASSED");
        completion?.Invoke(0);
    }

    private IEnumerator Verify()
    {
        SkillController skills = Object.FindFirstObjectByType<SkillController>();
        EnemySpawner enemySpawner = Object.FindFirstObjectByType<EnemySpawner>();
        Require(skills != null && enemySpawner != null, "FirstStage skill references are incomplete.");
        Require(skills.SlotCount == 4, "FirstStage SkillController does not have four slots.");
        Require(skills.GetSkillAt(0)?.SkillId == "lightning" &&
                skills.GetSkillAt(1)?.SkillId == "meteor" &&
                skills.GetSkillAt(2)?.SkillId == "soldier-squad",
            "Existing Q/W/E skills changed order.");

        SkillData heal = skills.GetSkillAt(3);
        Require(heal != null && heal.SkillId == "heal" && heal.DisplayName == "HEAL" &&
                Mathf.Approximately(heal.Cooldown, 30f) && heal.TargetMode == SkillTargetMode.Global &&
                heal.Damage == 0 && heal.EffectPrefab != null,
            "Heal Skill data is not configured as heal/HEAL/30/Global/0.");

        InputActionReference[] slotActions = GetField<InputActionReference[]>(skills, "selectSlotActions");
        InputAction slot4Action = slotActions != null && slotActions.Length == 4 ? slotActions[3]?.action : null;
        Require(slot4Action != null && slot4Action.name == "SkillSlot4" &&
                slot4Action.enabled && slot4Action.bindings.Count > 0 && slot4Action.bindings[0].path == "<Keyboard>/r",
            "SkillSlot4 is not wired to the default R binding.");

        Button slot4Button = Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .FirstOrDefault(button => button != null && button.name == "SkillSlot4");
        Require(slot4Button != null, "SkillHUD has no fourth button.");

        Require(Object.FindObjectsByType<SoldierHealth>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Length == 0,
            "Heal verification expected no active soldiers at scene start.");
        Require(skills.CanSelectSlot(3), "Heal slot was unavailable before its first use.");
        Require(skills.TryUseSkillAt(3, Vector3.zero) == false && skills.GetRemainingCooldown(3) <= 0f,
            "Heal started cooldown even though no living ally existed.");

        SoldierData soldierData = new SoldierData();
        HealVerifierDeploymentOwner owner = new GameObject("Heal Verify Barracks Owner")
            .AddComponent<HealVerifierDeploymentOwner>();
        owner.RallyPointValue = new Vector2(1000f, 1000f);

        GameObject soldierPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BarracksSoldierPrefabPath);
        Require(soldierPrefab != null, "BarracksSoldier prefab is missing.");
        SoldierUnit barracksSoldier = Object.Instantiate(soldierPrefab).GetComponent<SoldierUnit>();
        barracksSoldier.Initialize(owner, 0, soldierData, enemySpawner, owner.RallyPointValue, null, null);
        SoldierHealth barracksHealth = barracksSoldier.GetComponent<SoldierHealth>();
        barracksHealth.TakeDamage(10f, DamageType.Physical, gameObject);

        HashSet<SoldierUnit> soldiersBeforeSquad = Object
            .FindObjectsByType<SoldierUnit>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
            .ToHashSet();
        Require(ExecuteSkillPrefab(skills.GetSkillAt(2), owner.RallyPointValue + Vector2.right * 4f, enemySpawner),
            "Temporary soldier skill could not execute for Heal verification.");
        yield return null;
        SoldierUnit[] temporarySoldiers = Object
            .FindObjectsByType<SoldierUnit>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
            .Where(soldier => soldiersBeforeSquad.Contains(soldier) == false)
            .ToArray();
        Require(temporarySoldiers.Length == 2, "TemporarySoldierSquadSkillEffect did not create two soldiers.");
        SoldierHealth temporaryDamaged = temporarySoldiers[0].GetComponent<SoldierHealth>();
        SoldierHealth temporaryFull = temporarySoldiers[1].GetComponent<SoldierHealth>();
        temporaryDamaged.TakeDamage(5f, DamageType.Physical, gameObject);

        SoldierHealth dead = CreateHealthProbe("Dead Soldier", soldierData);
        dead.TakeDamage(1000f, DamageType.Physical, gameObject);
        SoldierHealth inactive = CreateHealthProbe("Inactive Soldier", soldierData);
        inactive.TakeDamage(7f, DamageType.Physical, gameObject);
        float inactiveHealthBefore = inactive.CurrentHealth;
        inactive.gameObject.SetActive(false);
        SoldierHealth pooled = CreateHealthProbe("Pooled Soldier", soldierData);
        pooled.MarkReturnedToPool();
        pooled.gameObject.SetActive(false);

        GameObject enemyObject = new GameObject("Heal Verify Enemy", typeof(SpriteRenderer));
        EnemyHp enemyHealth = enemyObject.AddComponent<EnemyHp>();
        enemyHealth.Setup(20f, null);
        enemyHealth.TakeDamage(5f);
        float enemyHealthBefore = enemyHealth.CurrentHealth;

        int livingAllies = Object.FindObjectsByType<SoldierHealth>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
            .Count(health => health != null && health.isActiveAndEnabled && health.IsAlive);
        RuntimeAnimatorController healController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(HealControllerPath);
        int visualsBefore = CountHealVisuals(healController);

        Require(skills.CanSelectSlot(3), "Heal slot became unavailable before execution.");
        skills.SelectSlot(3);
        yield return null;

        Require(Mathf.Approximately(barracksHealth.CurrentHealth, barracksHealth.MaxHealth),
            "Damaged Barracks soldier was not fully healed.");
        Require(Mathf.Approximately(temporaryDamaged.CurrentHealth, temporaryDamaged.MaxHealth) &&
                Mathf.Approximately(temporaryFull.CurrentHealth, temporaryFull.MaxHealth),
            "Temporary soldiers were not both at full health after Heal.");
        Require(Mathf.Approximately(enemyHealth.CurrentHealth, enemyHealthBefore), "Enemy health changed during Heal.");
        Require(dead.IsAlive == false && dead.CurrentHealth <= 0f, "Dead soldier was revived by Heal.");
        Require(Mathf.Approximately(inactive.CurrentHealth, inactiveHealthBefore), "Inactive soldier was healed.");
        Require(pooled.IsAlive == false && pooled.CurrentHealth <= 0f, "Pooled soldier was revived or healed.");
        Require(CountHealVisuals(healController) == visualsBefore + livingAllies,
            "Heal did not create exactly one animation per living active ally.");

        float cooldownAfterUse = skills.GetRemainingCooldown(3);
        Require(cooldownAfterUse > 29f && cooldownAfterUse <= 30f, "Heal did not begin its 30 second cooldown.");
        Require(slot4Button.interactable == false, "Heal HUD button remained interactable during cooldown.");
        Require(skills.TryUseSkillAt(3, Vector3.zero) == false, "Heal API allowed reuse during cooldown.");

        skills.SelectSlot(3);
        yield return null;
        Require(CountHealVisuals(healController) == visualsBefore + livingAllies &&
                skills.GetRemainingCooldown(3) <= cooldownAfterUse,
            "R key reused Heal during cooldown.");

        yield return new WaitForSeconds(1.2f);
        yield return null;
        Require(CountHealVisuals(healController) == visualsBefore,
            "Heal animations were not removed after approximately 1.1 seconds.");

        Require(ExecuteSkillPrefab(heal, Vector3.zero, enemySpawner),
            "Heal failed when living allies existed but were already at full health.");
        Require(Mathf.Approximately(enemyHealth.CurrentHealth, enemyHealthBefore),
            "Enemy health changed during full-health Heal execution.");
        yield return new WaitForSeconds(1.2f);
    }

    private static SoldierHealth CreateHealthProbe(string objectName, SoldierData data)
    {
        SoldierHealth health = new GameObject(objectName).AddComponent<SoldierHealth>();
        health.Initialize(null, data);
        return health;
    }

    private static bool ExecuteSkillPrefab(SkillData data, Vector3 target, EnemySpawner enemySpawner)
    {
        if (data == null || data.EffectPrefab == null)
        {
            return false;
        }

        GameObject effectObject = Object.Instantiate(data.EffectPrefab, target, Quaternion.identity);
        SkillExecutionContext context = new SkillExecutionContext(data, target, target, enemySpawner);
        bool succeeded = false;
        MonoBehaviour[] behaviours = effectObject.GetComponentsInChildren<MonoBehaviour>(true);
        for (int i = 0; i < behaviours.Length; i++)
        {
            if (behaviours[i] is ISkillEffect effect)
            {
                succeeded |= effect.Execute(context);
            }
        }

        if (succeeded == false)
        {
            Object.Destroy(effectObject);
        }

        return succeeded;
    }

    private static int CountHealVisuals(RuntimeAnimatorController controller)
    {
        return Object.FindObjectsByType<Animator>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
            .Count(animator => animator != null && animator.runtimeAnimatorController == controller);
    }

    private static T GetField<T>(object target, string fieldName) where T : class
    {
        return target?.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(target) as T;
    }

    private static void Require(bool condition, string message)
    {
        if (condition == false)
        {
            throw new InvalidOperationException(message);
        }
    }
}

public sealed class HealVerifierDeploymentOwner : MonoBehaviour, ISoldierDeploymentOwner
{
    public Vector2 RallyPointValue { get; set; }
    public bool IsAvailableForSoldiers => true;
    public Vector2 RallyPoint => RallyPointValue;
    public Vector2 GetSoldierRallyPosition(int slotIndex) => RallyPointValue;
    public void NotifySoldierDeathStarted(SoldierUnit soldier, int slotIndex) { }
    public void ReleaseSoldierToPool(SoldierUnit soldier, SoldierDespawnReason reason) { }
}
#endif
