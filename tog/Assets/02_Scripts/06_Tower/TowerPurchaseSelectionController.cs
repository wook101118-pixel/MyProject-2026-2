using _02_Scripts._05_Enemy;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class TowerPurchaseSelectionController : MonoBehaviour
{
    [SerializeField] private TowerSpawner towerSpawner;
    [SerializeField] private TowerSelectionManager towerSelectionManager;
    [SerializeField] private StageGameplayInputGate inputGate;
    [SerializeField] private GameAudioService audioService;

    public bool TrySelectTower(int towerDataIndex)
    {
        if (towerSpawner == null || inputGate != null && inputGate.BlocksTowerHotkeys)
        {
            return false;
        }

        TowerData previousSelection = towerSpawner.SelectedTowerData;
        towerSelectionManager?.ClearSelection();

        if (towerSpawner.TrySelectTowerData(towerDataIndex) == false)
        {
            audioService?.PlayUI(SoundId.UIError);
            return false;
        }

        if (previousSelection != towerSpawner.SelectedTowerData)
        {
            audioService?.PlayUI(SoundId.TowerSelect);
        }

        return true;
    }

    public bool ClearPurchaseSelection(bool playSound)
    {
        if (towerSpawner == null || towerSpawner.SelectedTowerData == null)
        {
            return false;
        }

        towerSpawner.ClearSelectedTowerData();
        if (playSound)
        {
            audioService?.PlayUI(SoundId.TowerDeselect);
        }

        return true;
    }

    public bool IsTowerSelected(int towerDataIndex)
    {
        if (towerSpawner == null || towerSpawner.SelectedTowerData == null)
        {
            return false;
        }

        return towerSpawner.GetAvailableTowerData(towerDataIndex) == towerSpawner.SelectedTowerData;
    }

    public bool TryCancelTowerInfoSelection()
    {
        if (towerSelectionManager == null || towerSelectionManager.HasSelection == false)
        {
            return false;
        }

        towerSelectionManager.ClearSelection();
        audioService?.PlayUI(SoundId.TowerDeselect);
        return true;
    }
}
