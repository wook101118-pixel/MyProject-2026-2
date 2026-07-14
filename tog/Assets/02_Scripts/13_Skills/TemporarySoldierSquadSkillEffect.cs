using System;
using System.Collections;
using System.Collections.Generic;
using _02_Scripts._05_Enemy;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(SoldierSpawnController))]
public sealed class TemporarySoldierSquadSkillEffect : SkillEffectBehaviour, ISoldierDeploymentOwner
{
    [Header("Deployment")]
    [SerializeField] private GameObject soldierPrefab;
    [SerializeField] private TemporarySoldierVisualProfile[] visualProfiles = new TemporarySoldierVisualProfile[2];
    [SerializeField] private Vector2 firstSoldierOffset = new Vector2(-0.4f, 0f);
    [SerializeField] private Vector2 secondSoldierOffset = new Vector2(0.4f, 0f);
    [Min(0.1f)]
    [SerializeField] private float lifetime = 30f;

    [Header("Soldier Balance")]
    [SerializeField] private SoldierData soldierData = new SoldierData();

    private readonly List<SoldierUnit> soldiers = new List<SoldierUnit>(2);
    private SoldierSpawnController spawnController;
    private EnemySpawner enemySpawner;
    private Vector2 rallyPoint;
    private bool active;

    public bool IsAvailableForSoldiers => active && isActiveAndEnabled;
    public Vector2 RallyPoint => rallyPoint;
    public int VisualProfileCount => visualProfiles != null ? visualProfiles.Length : 0;
    public TemporarySoldierVisualProfile GetVisualProfile(int index) =>
        index >= 0 && index < VisualProfileCount ? visualProfiles[index] : null;

    public override bool Execute(SkillExecutionContext context)
    {
        if (active || context.EnemySpawner == null || soldierPrefab == null || soldierData == null ||
            VisualProfileCount != 2 || visualProfiles[0] == null || visualProfiles[1] == null)
        {
            return false;
        }

        spawnController = GetComponent<SoldierSpawnController>();
        enemySpawner = context.EnemySpawner;
        rallyPoint = context.TargetPosition;
        active = true;

        if (SpawnSoldier(0, firstSoldierOffset) == false || SpawnSoldier(1, secondSoldierOffset) == false)
        {
            Cleanup(SoldierDespawnReason.ManualCleanup);
            return false;
        }

        StartCoroutine(LifetimeRoutine());
        return true;
    }

    public Vector2 GetSoldierRallyPosition(int slotIndex)
    {
        return rallyPoint + (slotIndex == 0 ? firstSoldierOffset : secondSoldierOffset);
    }

    public void NotifySoldierDeathStarted(SoldierUnit soldier, int slotIndex)
    {
    }

    public void ReleaseSoldierToPool(SoldierUnit soldier, SoldierDespawnReason reason)
    {
        if (soldier == null)
        {
            return;
        }

        soldiers.Remove(soldier);
        spawnController?.Release(soldier, reason);
    }

    private bool SpawnSoldier(int slotIndex, Vector2 offset)
    {
        TemporarySoldierVisualProfile profile = GetVisualProfile(slotIndex);
        if (profile == null || profile.AnimatorController == null || profile.IdleSprite == null)
        {
            return false;
        }

        Vector2 position = rallyPoint + offset;
        SoldierUnit soldier = spawnController.Spawn(
            this,
            slotIndex,
            soldierPrefab,
            soldierData,
            enemySpawner,
            position,
            profile.AnimatorController,
            profile.IdleSprite);
        if (soldier == null)
        {
            return false;
        }

        soldiers.Add(soldier);
        return true;
    }

    private IEnumerator LifetimeRoutine()
    {
        yield return new WaitForSeconds(Mathf.Max(0.1f, lifetime));
        Cleanup(SoldierDespawnReason.SceneCleanup);
        Destroy(gameObject);
    }

    private void Cleanup(SoldierDespawnReason reason)
    {
        if (active == false)
        {
            return;
        }

        active = false;
        SoldierUnit[] copy = soldiers.ToArray();
        for (int i = 0; i < copy.Length; i++)
        {
            if (copy[i] != null)
            {
                copy[i].ForceDespawn(reason);
            }
        }

        soldiers.Clear();
    }

    private void OnDisable()
    {
        Cleanup(SoldierDespawnReason.SceneCleanup);
    }

    private void OnValidate()
    {
        lifetime = Mathf.Max(0.1f, lifetime);
        soldierData ??= new SoldierData();
        soldierData.Validate();
    }
}

[Serializable]
public sealed class TemporarySoldierVisualProfile
{
    [SerializeField] private RuntimeAnimatorController animatorController;
    [SerializeField] private Sprite idleSprite;

    public RuntimeAnimatorController AnimatorController => animatorController;
    public Sprite IdleSprite => idleSprite;
}
