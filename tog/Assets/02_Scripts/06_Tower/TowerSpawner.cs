using System;
using System.Collections.Generic;
using _02_Scripts._05_Enemy;
using _02_Scripts._03_Manager;
using _02_Scripts._06_Tower;
using UnityEngine;

public readonly struct TowerSpawnResult
{
    public TowerSpawnResult(TowerData towerData, GameObject towerObject, Tile tile)
    {
        TowerData = towerData;
        TowerObject = towerObject;
        Tile = tile;
    }

    public TowerData TowerData { get; }
    public GameObject TowerObject { get; }
    public Tile Tile { get; }
}

public interface ITowerPlacementRule
{
    bool CanPlace(TowerData towerData, Tile tile);
}

public class TowerSpawner : MonoBehaviour
{
    [SerializeField] private TowerData selectedTowerData;
    [SerializeField] private TowerData[] availableTowerData;
    [SerializeField] private EnemySpawner enemySpawner;
    [Tooltip("Provides the path used to initialize Barracks RallyPoints. EnemySpawner implements this for the current waypoint path.")]
    [SerializeField] private MonoBehaviour stagePathProviderSource;
    [SerializeField] private PlayerGold playerGold;
    [SerializeField] private GameAudioService audioService;
    [SerializeField] private TowerSelectionManager towerSelectionManager;
    [SerializeField] private WaveManager waveManager;
    [Tooltip("Optional stage-specific placement restriction. Leave null for normal stages.")]
    [SerializeField] private MonoBehaviour placementRuleSource;

    private readonly IBarracksRallyPointInitializer barracksRallyPointInitializer =
        new BarracksRallyPointInitializer(new PathClosestPointCalculator());

    private bool purchaseSelectionBlocked;
    private readonly List<ITowerDestructible> activeTowers = new List<ITowerDestructible>();

    public event Action<TowerData> SelectedTowerDataChanged;
    public event Action<bool> PurchaseSelectionBlockedChanged;
    public event Action<TowerSpawnResult> TowerSpawned;

    public TowerData SelectedTowerData => selectedTowerData;
    public bool IsPurchaseSelectionBlocked => purchaseSelectionBlocked;
    public IReadOnlyList<ITowerDestructible> ActiveTowers => activeTowers;
    public ITowerPlacementRule PlacementRule => placementRuleSource as ITowerPlacementRule;

    public void RegisterActiveTower(ITowerDestructible tower)
    {
        if (tower != null && activeTowers.Contains(tower) == false)
        {
            activeTowers.Add(tower);
        }
    }

    public void UnregisterActiveTower(ITowerDestructible tower)
    {
        if (tower != null)
        {
            activeTowers.Remove(tower);
        }
    }

    public void PrepareTowerDestruction(ITowerDestructible tower)
    {
        if (tower == null)
        {
            return;
        }

        if (towerSelectionManager != null &&
            towerSelectionManager.SelectedTower != null &&
            towerSelectionManager.SelectedTower.TowerGameObject == tower.TowerGameObject)
        {
            towerSelectionManager.ClearSelection();
        }

        UnregisterActiveTower(tower);
    }

    public void RemoveInvalidTowerEntries()
    {
        for (int i = activeTowers.Count - 1; i >= 0; i--)
        {
            ITowerDestructible tower = activeTowers[i];
            if (tower == null || tower.TowerGameObject == null || tower.IsValidDestructionTarget == false)
            {
                activeTowers.RemoveAt(i);
            }
        }
    }

    public TowerData GetAvailableTowerData(int index)
    {
        if (availableTowerData == null || index < 0 || index >= availableTowerData.Length)
        {
            return null;
        }

        return availableTowerData[index];
    }

    public bool CanSpawnTower(Transform tileTransform)
    {
        return TryGetBuildableTile(tileTransform, out _);
    }

    private void SetSelectedTowerData(TowerData towerData)
    {
        if (purchaseSelectionBlocked && towerData != null)
        {
            return;
        }

        if (selectedTowerData == towerData)
        {
            return;
        }

        selectedTowerData = towerData;
        SelectedTowerDataChanged?.Invoke(selectedTowerData);
    }

    public void ClearSelectedTowerData()
    {
        SetSelectedTowerData(null);
    }

    public void SetPurchaseSelectionBlocked(bool isBlocked)
    {
        if (isBlocked)
        {
            ClearSelectedTowerData();
        }

        if (purchaseSelectionBlocked == isBlocked)
        {
            return;
        }

        purchaseSelectionBlocked = isBlocked;
        PurchaseSelectionBlockedChanged?.Invoke(purchaseSelectionBlocked);
    }

    public bool TrySelectTowerData(int index)
    {
        if (CanSelectTowerData(index) == false)
        {
            return false;
        }

        TowerData towerData = availableTowerData[index];
        SetSelectedTowerData(towerData);
        return true;
    }

    public bool CanSelectTowerData(int index)
    {
        if (purchaseSelectionBlocked ||
            availableTowerData == null ||
            index < 0 ||
            index >= availableTowerData.Length)
        {
            return false;
        }

        TowerData towerData = availableTowerData[index];
        return towerData != null && playerGold != null && playerGold.CurrentGold >= towerData.BuildGold;
    }

    public bool TrySpawnTower(Transform tileTransform)
    {
        if (TryGetBuildableTile(tileTransform, out Tile tile) == false) return false;

        TowerData spawningData = selectedTowerData;

        GameObject clone = Instantiate(
            spawningData.TowerPrefab,
            tileTransform.position,
            Quaternion.identity
        );

        if (clone == null)
        {
            return false;
        }

        bool initialized = TryInitializeSpawnedTower(clone, tile);
        if (initialized == false)
        {
            Destroy(clone);
            return false;
        }

        tile.IsBuildTower = true;
        playerGold.CurrentGold -= spawningData.BuildGold;

        TowerSelectionHitbox selectionHitbox = clone.GetComponent<TowerSelectionHitbox>();
        if (selectionHitbox == null)
        {
            selectionHitbox = clone.AddComponent<TowerSelectionHitbox>();
        }

        selectionHitbox.ApplySettings();

        TowerPanelClick towerPanelClick = clone.GetComponent<TowerPanelClick>();
        TowerWeapon towerWeapon = clone.GetComponent<TowerWeapon>();
        if (towerPanelClick != null && towerWeapon != null)
        {
            towerPanelClick.Initialize(towerSelectionManager, towerWeapon);
        }

        audioService?.PlayWorld(SoundId.TowerPlace, tileTransform.position);
        audioService?.PlayUI(SoundId.GoldSpend);
        TowerSpawned?.Invoke(new TowerSpawnResult(spawningData, clone, tile));

        return true;
    }

    public void SpawnTower(Transform tileTransform)
    {
        TrySpawnTower(tileTransform);
    }

    private bool TryGetBuildableTile(Transform tileTransform, out Tile tile)
    {
        tile = null;

        if (selectedTowerData == null) return false;
        if (selectedTowerData.TowerPrefab == null) return false;
        if (playerGold == null) return false;
        if (selectedTowerData.BuildGold > playerGold.CurrentGold) return false;
        if (tileTransform == null) return false;

        tile = tileTransform.GetComponent<Tile>();
        return tile != null && tile.IsBuildTower == false &&
               (PlacementRule == null || PlacementRule.CanPlace(selectedTowerData, tile));
    }

    private bool TryInitializeSpawnedTower(GameObject clone, Tile tile)
    {
        if (selectedTowerData is BarracksTowerData barracksTowerData)
        {
            BarracksTower barracksTower = clone.GetComponent<BarracksTower>();
            if (barracksTower == null)
            {
                Debug.LogError($"{selectedTowerData.TowerName} prefab needs a {nameof(BarracksTower)} component.", clone);
                return false;
            }

            BarracksInitializationContext context = new BarracksInitializationContext(
                barracksTowerData,
                tile,
                playerGold,
                ResolveWaveManager(),
                enemySpawner,
                audioService,
                this,
                ResolveStagePathProvider(),
                barracksRallyPointInitializer);

            barracksTower.Initialize(context);
            return true;
        }

        TowerWeapon towerWeapon = clone.GetComponent<TowerWeapon>();
        if (towerWeapon != null)
        {
            towerWeapon.Setup(enemySpawner, selectedTowerData, audioService);
        }

        TowerRuntimeState runtimeState = clone.GetComponent<TowerRuntimeState>();
        if (runtimeState == null)
        {
            runtimeState = clone.AddComponent<TowerRuntimeState>();
        }

        runtimeState.Initialize(selectedTowerData, tile, playerGold, ResolveWaveManager(), audioService, towerWeapon, this);
        return true;
    }

    private void OnDestroy()
    {
        activeTowers.Clear();
    }

    private IStagePathProvider ResolveStagePathProvider()
    {
        if (stagePathProviderSource is IStagePathProvider explicitProvider)
        {
            return explicitProvider;
        }

        return enemySpawner as IStagePathProvider;
    }

    private WaveManager ResolveWaveManager()
    {
        if (waveManager != null)
        {
            return waveManager;
        }

        waveManager = FindFirstObjectByType<WaveManager>();
        return waveManager;
    }
}
