using System;
using System.Collections.Generic;
using _02_Scripts._03_Manager;
using _02_Scripts._05_Enemy;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(BarracksBlockadeController))]
public class BarracksTower : MonoBehaviour, ISelectableTower, ISoldierDeploymentOwner, ITowerDestructible
{
    [SerializeField] private BarracksTowerData barracksData;
    [SerializeField] private TowerLevelVisual levelVisual;
    [SerializeField] private Transform soldierSpawnOrigin;
    [SerializeField] private RallyPointController rallyPointController;
    [SerializeField] private SoldierSpawnController spawnController;
    [SerializeField] private BarracksBlockadeController blockadeController;

    [Header("Rally Point Debug")]
    [SerializeField] private bool drawInitialRallyPointGizmos;
    [SerializeField] private Color pathPointGizmoColor = new Color(0.1f, 0.75f, 1f, 0.9f);
    [SerializeField] private Color finalRallyPointGizmoColor = new Color(0.2f, 1f, 0.35f, 0.9f);
    [SerializeField] private Color rangeLimitedGizmoColor = new Color(1f, 0.85f, 0.1f, 0.9f);

    private SoldierSlot[] slots = Array.Empty<SoldierSlot>();
    private EnemySpawner enemySpawner;
    private PlayerGold playerGold;
    private WaveManager waveManager;
    private GameAudioService audioService;
    private Tile buildTile;
    private TowerSpawner towerRegistry;
    private bool initialized;
    private bool isSelling;
    private bool isUpgrading;
    private int currentLevel = 1;
    private int totalInvestment;
    private Vector2 rallyPoint;
    private BarracksRallyPointInitializationResult initialRallyPointDebug;
    private bool hasInitialRallyPointDebug;

    public Transform TowerTransform => transform;
    public GameObject TowerGameObject => gameObject;
    public string TowerName => CurrentLevelData != null ? CurrentLevelData.DisplayName : name;
    public string DamageDisplay
    {
        get
        {
            SoldierData soldierData = CurrentSoldierData;
            return soldierData != null ? $"{soldierData.MinDamage}-{soldierData.MaxDamage}" : "-";
        }
    }
    public string RateDisplay => CurrentSoldierData != null ? $"{CurrentSoldierData.AttackInterval:0.##}s" : "-";
    public string RangeDisplay => CurrentLevelData != null ? CurrentLevelData.RallyRange.ToString("0.##") : "-";
    public Sprite PanelSprite => CurrentLevelData != null ? CurrentLevelData.PanelSprite : null;
    public TowerPanelVisual PanelVisual => TowerPanelVisual.FromSprite(PanelSprite);
    public int Level => currentLevel;
    public float SelectionRange => CurrentLevelData != null ? CurrentLevelData.RallyRange : 0f;
    public bool IsMaxLevel => barracksData == null || currentLevel >= barracksData.BarracksLevelCount;
    public int NextUpgradeCost => IsMaxLevel ? 0 : CurrentLevelData != null ? CurrentLevelData.UpgradeCost : 0;
    public int SellValue => CalculateSellValue();
    public bool CanUpgrade => initialized && isSelling == false && isUpgrading == false &&
                              IsMaxLevel == false &&
                              playerGold != null &&
                              playerGold.CurrentGold >= NextUpgradeCost;
    public bool CanSell => initialized && isSelling == false;
    public bool IsSelected { get; private set; }
    public bool IsAvailableForSoldiers => initialized && isSelling == false && gameObject.activeInHierarchy;
    public Vector2 RallyPoint => rallyPoint;
    public SoldierData ActiveSoldierData => CurrentSoldierData;
    public bool IsValidDestructionTarget => initialized && isSelling == false && gameObject.activeInHierarchy;

    public event Action<ISelectableTower> InfoChanged;

    private BarracksLevelData CurrentLevelData =>
        barracksData != null ? barracksData.GetBarracksLevelData(currentLevel) : null;

    private SoldierData CurrentSoldierData => CurrentLevelData != null ? CurrentLevelData.SoldierData : null;

    private void Awake()
    {
        ResolveReferences();
    }

    private void Update()
    {
        if (initialized == false || isSelling)
        {
            return;
        }

        TickRespawns(Time.deltaTime);
    }

    public void Initialize(BarracksInitializationContext context)
    {
        if (context == null)
        {
            Debug.LogWarning($"{nameof(BarracksTower)} on {name} needs an initialization context.", this);
            return;
        }

        ResolveReferences();
        blockadeController?.ReleaseAllWaiting();
        CleanupSlots(SoldierDespawnReason.ManualCleanup, false);

        barracksData = context.Data;
        buildTile = context.BuildTile;
        playerGold = context.PlayerGold;
        waveManager = context.WaveManager;
        enemySpawner = context.EnemySpawner;
        audioService = context.AudioService;
        towerRegistry = context.TowerRegistry;
        isSelling = false;
        isUpgrading = false;
        initialized = true;
        currentLevel = 1;
        totalInvestment = barracksData != null ? barracksData.BuildGold : 0;

        ApplyTowerVisual();
        InitializeRallyPoint(context.StagePathProvider, context.RallyPointInitializer);
        InitializeSlots();
        SpawnAllMissingSoldiers();
        blockadeController?.Initialize(this, enemySpawner, CurrentSoldierData);
        rallyPointController?.Initialize(this);
        rallyPointController?.SetVisible(false);
        InfoChanged?.Invoke(this);
        towerRegistry?.RegisterActiveTower(this);
    }

    public bool TryUpgrade()
    {
        if (CanUpgrade == false)
        {
            audioService?.PlayUI(SoundId.UIError);
            return false;
        }

        BarracksLevelData nextLevelData = barracksData.GetBarracksLevelData(currentLevel + 1);
        if (nextLevelData == null)
        {
            audioService?.PlayUI(SoundId.UIError);
            return false;
        }

        isUpgrading = true;
        int cost = NextUpgradeCost;
        playerGold.CurrentGold -= cost;
        totalInvestment += cost;

        ReleaseAllSoldierCombat();
        CancelAllRespawns();

        currentLevel++;
        ApplyTowerVisual();
        ClampRallyPointToRange();
        rallyPointController?.UpdateMarkerPosition();

        EnsureSlotCount(CurrentLevelData.SoldierCount);
        for (int i = 0; i < slots.Length; i++)
        {
            SoldierSlot slot = slots[i];
            if (slot.CurrentSoldier != null && slot.CurrentSoldier.IsAlive)
            {
                slot.CurrentSoldier.ApplyLevelData(
                    CurrentLevelData.SoldierData,
                    CurrentLevelData.SoldierAnimatorController,
                    CurrentLevelData.SoldierIdleSprite,
                    true);
                continue;
            }

            ReleaseSlotSoldier(slot, SoldierDespawnReason.UpgradeReplacement, false);
            SpawnSoldierInSlot(slot);
        }

        isUpgrading = false;
        blockadeController?.ApplyData(CurrentSoldierData);
        audioService?.PlayUI(SoundId.TowerUpgrade);
        InfoChanged?.Invoke(this);
        return true;
    }

    public bool Sell()
    {
        if (CanSell == false)
        {
            return false;
        }

        isSelling = true;
        towerRegistry?.PrepareTowerDestruction(this);
        OnDeselected();
        blockadeController?.ReleaseAllWaiting();
        CleanupSlots(SoldierDespawnReason.TowerSold, false);

        if (playerGold != null)
        {
            playerGold.CurrentGold += CalculateSellValue();
        }

        if (buildTile != null)
        {
            buildTile.IsBuildTower = false;
        }

        audioService?.PlayUI(SoundId.TowerSell);
        Destroy(gameObject);
        return true;
    }

    public bool DestroyWithoutRefund()
    {
        if (IsValidDestructionTarget == false)
        {
            return false;
        }

        isSelling = true;
        towerRegistry?.PrepareTowerDestruction(this);
        OnDeselected();
        blockadeController?.ReleaseAllWaiting();
        CleanupSlots(SoldierDespawnReason.TowerDestroyed, false);
        if (buildTile != null)
        {
            buildTile.IsBuildTower = false;
        }

        Destroy(gameObject);
        return true;
    }

    public void OnSelected()
    {
        IsSelected = true;
        rallyPointController?.SetVisible(true);
    }

    public void OnDeselected()
    {
        IsSelected = false;
        rallyPointController?.SetVisible(false);
    }

    public Vector2 GetSoldierRallyPosition(int slotIndex)
    {
        BarracksLevelData levelData = CurrentLevelData;
        Vector2 offset = levelData != null ? levelData.GetSlotOffset(slotIndex) : Vector2.zero;
        return rallyPoint + offset;
    }

    public void SetRallyPoint(Vector2 requestedPosition)
    {
        if (CurrentLevelData == null)
        {
            return;
        }

        Vector2 towerPosition = transform.position;
        Vector2 direction = requestedPosition - towerPosition;
        Vector2 clamped = Vector2.ClampMagnitude(direction, CurrentLevelData.RallyRange);
        Vector2 newRallyPoint = towerPosition + clamped;
        bool changed = (newRallyPoint - rallyPoint).sqrMagnitude > 0.0001f;
        rallyPoint = newRallyPoint;
        rallyPointController?.UpdateMarkerPosition();
        if (changed)
        {
            blockadeController?.RequestImmediateRefresh(true);
        }
    }

    public void NotifySoldierDeathStarted(SoldierUnit soldier, int slotIndex)
    {
        if (isSelling || IsValidSlotSoldier(soldier, slotIndex) == false)
        {
            return;
        }

        slots[slotIndex].IsDying = true;
        blockadeController?.RequestImmediateRefresh();
    }

    public void ReleaseSoldierToPool(SoldierUnit soldier, SoldierDespawnReason reason)
    {
        if (soldier == null)
        {
            return;
        }

        int slotIndex = soldier.SlotIndex;
        SoldierSlot slot = slotIndex >= 0 && slotIndex < slots.Length ? slots[slotIndex] : null;
        bool ownsSlotSoldier = slot != null && slot.CurrentSoldier == soldier;

        if (ownsSlotSoldier)
        {
            slot.CurrentSoldier = null;
            slot.IsDying = false;
        }

        spawnController.Release(soldier, reason);
        blockadeController?.RequestImmediateRefresh();

        if (ownsSlotSoldier &&
            reason == SoldierDespawnReason.Death &&
            initialized &&
            isSelling == false)
        {
            StartRespawn(slot);
        }
    }

    private void ResolveReferences()
    {
        if (spawnController == null)
        {
            spawnController = GetComponent<SoldierSpawnController>();
        }

        if (spawnController == null)
        {
            spawnController = gameObject.AddComponent<SoldierSpawnController>();
        }

        if (rallyPointController == null)
        {
            rallyPointController = GetComponent<RallyPointController>();
        }

        if (rallyPointController == null)
        {
            rallyPointController = gameObject.AddComponent<RallyPointController>();
        }

        if (blockadeController == null)
        {
            blockadeController = GetComponent<BarracksBlockadeController>();
        }

        if (soldierSpawnOrigin == null)
        {
            Transform spawnOrigin = transform.Find("SoldierSpawnOrigin");
            soldierSpawnOrigin = spawnOrigin != null ? spawnOrigin : transform;
        }
    }

    private void ApplyTowerVisual()
    {
        BarracksLevelData levelData = CurrentLevelData;
        if (levelData != null)
        {
            levelVisual?.Apply(levelData.WorldSprite, currentLevel);
        }
    }

    private void InitializeRallyPoint(
        IStagePathProvider stagePathProvider,
        IBarracksRallyPointInitializer rallyPointInitializer)
    {
        hasInitialRallyPointDebug = false;

        BarracksLevelData levelData = CurrentLevelData;
        float range = levelData != null ? levelData.RallyRange : 2.5f;
        rallyPoint = (Vector2)transform.position + Vector2.down * range * 0.6f;
        ClampRallyPointToRange();

        if (rallyPointInitializer == null)
        {
            WarnInitialRallyPointFallback("No rally point initializer was provided.");
            return;
        }

        if (rallyPointInitializer.TryInitialize(this, stagePathProvider, out initialRallyPointDebug) == false)
        {
            WarnInitialRallyPointFallback("No valid stage path segment was available.");
            return;
        }

        hasInitialRallyPointDebug = true;
        if (initialRallyPointDebug.RangeLimited)
        {
            Debug.LogWarning(
                $"{nameof(BarracksTower)} on {name} initialized its RallyPoint toward the nearest path, " +
                "but the point was outside rallyRange and was clamped.",
                this);
        }
    }

    private void ClampRallyPointToRange()
    {
        if (CurrentLevelData == null)
        {
            return;
        }

        SetRallyPoint(rallyPoint);
    }

    private void InitializeSlots()
    {
        BarracksLevelData levelData = CurrentLevelData;
        int count = levelData != null ? levelData.SoldierCount : 3;
        EnsureSlotCount(count);
        CancelAllRespawns();
    }

    private void EnsureSlotCount(int count)
    {
        count = Mathf.Max(1, count);
        if (slots != null && slots.Length == count)
        {
            for (int i = 0; i < slots.Length; i++)
            {
                slots[i].SlotIndex = i;
            }

            return;
        }

        CleanupSlots(SoldierDespawnReason.ManualCleanup, false);
        slots = new SoldierSlot[count];
        for (int i = 0; i < slots.Length; i++)
        {
            slots[i] = new SoldierSlot { SlotIndex = i };
        }
    }

    private void SpawnAllMissingSoldiers()
    {
        for (int i = 0; i < slots.Length; i++)
        {
            SpawnSoldierInSlot(slots[i]);
        }
    }

    private void SpawnSoldierInSlot(SoldierSlot slot)
    {
        if (slot == null || slot.CurrentSoldier != null || CurrentLevelData == null)
        {
            return;
        }

        Vector2 spawnPosition = soldierSpawnOrigin != null ? soldierSpawnOrigin.position : transform.position;
        SoldierUnit soldier = spawnController.Spawn(this, slot.SlotIndex, CurrentLevelData, enemySpawner, spawnPosition);
        if (soldier == null)
        {
            StartRespawn(slot);
            return;
        }

        slot.CurrentSoldier = soldier;
        slot.IsRespawning = false;
        slot.RemainingRespawnTime = 0f;
        slot.IsDying = false;
        blockadeController?.RequestImmediateRefresh();
    }

    public void CollectBlockadeSoldiers(List<SoldierUnit> results)
    {
        if (results == null || slots == null || CurrentSoldierData == null)
        {
            return;
        }

        float activityRangeSqr = CurrentSoldierData.ActivityRange * CurrentSoldierData.ActivityRange;
        for (int i = 0; i < slots.Length; i++)
        {
            SoldierUnit soldier = slots[i]?.CurrentSoldier;
            if (soldier == null ||
                soldier.CanBlockEnemy == false ||
                ((Vector2)soldier.transform.position - rallyPoint).sqrMagnitude > activityRangeSqr)
            {
                continue;
            }

            results.Add(soldier);
        }
    }

    private void TickRespawns(float deltaTime)
    {
        if (deltaTime <= 0f || slots == null)
        {
            return;
        }

        for (int i = 0; i < slots.Length; i++)
        {
            SoldierSlot slot = slots[i];
            if (slot == null || slot.IsRespawning == false)
            {
                continue;
            }

            slot.RemainingRespawnTime -= deltaTime;
            if (slot.RemainingRespawnTime > 0f)
            {
                continue;
            }

            slot.IsRespawning = false;
            slot.RemainingRespawnTime = 0f;
            SpawnSoldierInSlot(slot);
        }
    }

    private void StartRespawn(SoldierSlot slot)
    {
        if (slot == null || slot.CurrentSoldier != null || isSelling || CurrentSoldierData == null)
        {
            return;
        }

        slot.IsRespawning = true;
        slot.RemainingRespawnTime = CurrentSoldierData.RespawnDelay;
    }

    private void CancelAllRespawns()
    {
        if (slots == null)
        {
            return;
        }

        for (int i = 0; i < slots.Length; i++)
        {
            SoldierSlot slot = slots[i];
            if (slot == null)
            {
                continue;
            }

            slot.IsRespawning = false;
            slot.RemainingRespawnTime = 0f;
        }
    }

    private void ReleaseAllSoldierCombat()
    {
        if (slots == null)
        {
            return;
        }

        for (int i = 0; i < slots.Length; i++)
        {
            SoldierUnit soldier = slots[i]?.CurrentSoldier;
            if (soldier != null)
            {
                soldier.ResetCombatAndReturnToRally();
            }
        }
    }

    private void CleanupSlots(SoldierDespawnReason reason, bool startRespawn)
    {
        if (slots == null)
        {
            return;
        }

        for (int i = 0; i < slots.Length; i++)
        {
            ReleaseSlotSoldier(slots[i], reason, startRespawn);
        }
    }

    private void ReleaseSlotSoldier(SoldierSlot slot, SoldierDespawnReason reason, bool startRespawn)
    {
        if (slot == null)
        {
            return;
        }

        slot.IsRespawning = false;
        slot.RemainingRespawnTime = 0f;
        SoldierUnit soldier = slot.CurrentSoldier;
        if (soldier != null)
        {
            soldier.ForceDespawn(reason);
        }

        slot.CurrentSoldier = null;
        slot.IsDying = false;

        if (startRespawn)
        {
            StartRespawn(slot);
        }
    }

    private bool IsValidSlotSoldier(SoldierUnit soldier, int slotIndex)
    {
        return soldier != null &&
               slotIndex >= 0 &&
               slotIndex < slots.Length &&
               slots[slotIndex] != null &&
               slots[slotIndex].CurrentSoldier == soldier;
    }

    private int CalculateSellValue()
    {
        int refund = totalInvestment;
        if (waveManager != null && waveManager.HasAnyWaveStarted)
        {
            refund = Mathf.FloorToInt(totalInvestment * 0.5f);
        }

        return Mathf.Max(0, refund);
    }

    private void WarnInitialRallyPointFallback(string reason)
    {
        Debug.LogWarning(
            $"{nameof(BarracksTower)} on {name} could not initialize RallyPoint from the stage path. {reason} " +
            "The fallback RallyPoint was kept.",
            this);
    }

    private void OnDrawGizmosSelected()
    {
        if (drawInitialRallyPointGizmos == false || hasInitialRallyPointDebug == false)
        {
            return;
        }

        Vector3 towerPosition = transform.position;
        Vector3 requestedPathPoint = initialRallyPointDebug.RequestedPathPoint;
        Vector3 finalRallyPoint = initialRallyPointDebug.FinalRallyPoint;
        Vector3 segmentStart = initialRallyPointDebug.ClosestPoint.SegmentStart;
        Vector3 segmentEnd = initialRallyPointDebug.ClosestPoint.SegmentEnd;

        Gizmos.color = pathPointGizmoColor;
        Gizmos.DrawLine(segmentStart, segmentEnd);
        Gizmos.DrawWireSphere(requestedPathPoint, 0.12f);
        Gizmos.DrawLine(towerPosition, requestedPathPoint);

        Gizmos.color = initialRallyPointDebug.RangeLimited ? rangeLimitedGizmoColor : finalRallyPointGizmoColor;
        Gizmos.DrawWireSphere(finalRallyPoint, 0.16f);
        Gizmos.DrawLine(requestedPathPoint, finalRallyPoint);
    }

    private void OnDisable()
    {
        towerRegistry?.UnregisterActiveTower(this);
        blockadeController?.ReleaseAllWaiting();
        if (initialized && isSelling == false)
        {
            CleanupSlots(SoldierDespawnReason.SceneCleanup, false);
        }
    }

    private sealed class SoldierSlot
    {
        public int SlotIndex;
        public SoldierUnit CurrentSoldier;
        public bool IsDying;
        public bool IsRespawning;
        public float RemainingRespawnTime;
    }
}
