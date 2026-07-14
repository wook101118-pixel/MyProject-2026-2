using _02_Scripts._03_Manager;
using _02_Scripts._05_Enemy;
using UnityEngine;

[DisallowMultipleComponent]
public class TowerRuntimeState : MonoBehaviour, ITowerDestructible
{
    private TowerData towerData;
    private TowerWeapon towerWeapon;
    private Tile buildTile;
    private PlayerGold playerGold;
    private WaveManager waveManager;
    private GameAudioService audioService;
    private TowerSpawner towerRegistry;
    private bool sold;
    private int currentLevel = 1;
    private int totalInvestment;

    public TowerData TowerData => towerData;
    public int CurrentLevel => currentLevel;
    public int MaxLevel => towerData != null ? towerData.MaxLevel : 1;
    public int TotalInvestment => totalInvestment;
    public bool IsMaxLevel => currentLevel >= MaxLevel;
    public int NextUpgradeCost => IsMaxLevel || towerData == null ? 0 : towerData.GetUpgradeCostToLevel(currentLevel + 1);
    public bool IsSold => sold;
    public int CurrentSellValue => CalculateSellValue();
    public Transform TowerTransform => transform;
    public GameObject TowerGameObject => gameObject;
    public bool IsValidDestructionTarget => sold == false && gameObject.activeInHierarchy;

    public void Initialize(
        TowerData data,
        Tile tile,
        PlayerGold gold,
        WaveManager waveState,
        GameAudioService audio,
        TowerWeapon weapon,
        TowerSpawner registry)
    {
        towerData = data;
        buildTile = tile;
        playerGold = gold;
        waveManager = waveState;
        audioService = audio;
        towerWeapon = weapon != null ? weapon : GetComponent<TowerWeapon>();
        towerRegistry = registry;
        sold = false;
        currentLevel = 1;
        totalInvestment = towerData != null ? towerData.BuildGold : 0;
        towerWeapon?.ApplyTowerLevel(currentLevel);
        towerRegistry?.RegisterActiveTower(this);
    }

    public bool TryUpgrade()
    {
        if (sold || towerData == null || towerWeapon == null)
        {
            PlayError();
            return false;
        }

        if (IsMaxLevel)
        {
            PlayError();
            return false;
        }

        int nextLevel = currentLevel + 1;
        int cost = towerData.GetUpgradeCostToLevel(nextLevel);
        if (playerGold == null || playerGold.CurrentGold < cost)
        {
            PlayError();
            return false;
        }

        playerGold.CurrentGold -= cost;
        totalInvestment += cost;
        currentLevel = nextLevel;
        towerWeapon.ApplyTowerLevel(currentLevel);
        audioService?.PlayUI(SoundId.TowerUpgrade);
        return true;
    }

    public bool Sell()
    {
        if (sold)
        {
            return false;
        }

        sold = true;
        towerRegistry?.PrepareTowerDestruction(this);
        towerWeapon?.CancelAttacks();

        int refund = CalculateSellValue();

        if (playerGold != null)
        {
            playerGold.CurrentGold += refund;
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
        if (sold)
        {
            return false;
        }

        sold = true;
        towerRegistry?.PrepareTowerDestruction(this);
        towerWeapon?.CancelAttacks();
        if (buildTile != null)
        {
            buildTile.IsBuildTower = false;
        }

        Destroy(gameObject);
        return true;
    }

    private void PlayError()
    {
        audioService?.PlayUI(SoundId.UIError);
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

    private void OnDisable()
    {
        towerWeapon?.CancelAttacks();
        towerRegistry?.UnregisterActiveTower(this);
    }
}
