using System;
using _02_Scripts._05_Enemy;
using UnityEngine;

public interface ISelectableTower
{
    Transform TowerTransform { get; }
    GameObject TowerGameObject { get; }
    string TowerName { get; }
    string DamageDisplay { get; }
    string RateDisplay { get; }
    string RangeDisplay { get; }
    Sprite PanelSprite { get; }
    TowerPanelVisual PanelVisual { get; }
    int Level { get; }
    float SelectionRange { get; }
    bool IsMaxLevel { get; }
    int NextUpgradeCost { get; }
    int SellValue { get; }
    bool CanUpgrade { get; }
    bool CanSell { get; }

    event Action<ISelectableTower> InfoChanged;

    bool TryUpgrade();
    bool Sell();
    void OnSelected();
    void OnDeselected();
}
