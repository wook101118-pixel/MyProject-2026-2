using _02_Scripts._05_Enemy;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class TutorialTowerPlacementRule : MonoBehaviour, ITowerPlacementRule
{
    private TowerData allowedData;
    private Tile allowedTile;
    private bool unrestricted;

    public void LockAll()
    {
        unrestricted = false;
        allowedData = null;
        allowedTile = null;
    }

    public void Allow(TowerData data, Tile tile)
    {
        unrestricted = false;
        allowedData = data;
        allowedTile = tile;
    }

    public void UnlockAll()
    {
        unrestricted = true;
        allowedData = null;
        allowedTile = null;
    }

    public bool CanPlace(TowerData towerData, Tile tile)
    {
        return unrestricted || towerData != null && tile != null && towerData == allowedData && tile == allowedTile;
    }
}
