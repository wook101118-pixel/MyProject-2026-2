using _02_Scripts._05_Enemy;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class TowerBuildButton : MonoBehaviour
{
    [SerializeField] private TowerSpawner towerSpawner;
    [SerializeField] private int towerDataIndex;
    [SerializeField] private Button button;
    [SerializeField] private Image iconImage;
    [SerializeField] private TowerPanelVisualPresenter visualPresenter;
    [SerializeField] private TextMeshProUGUI costText;
    [SerializeField] private PlayerGold playerGold;
    [SerializeField] private TowerBuildButtonSelectionView selectionView;
    [SerializeField] private TowerPurchaseSelectionController purchaseSelectionController;

    private TowerSpawner subscribedSpawner;
    private PlayerGold subscribedGold;

    private void Awake()
    {
        ResolveReferences();
        if (button != null)
        {
            button.onClick.RemoveListener(SelectTower);
            button.onClick.AddListener(SelectTower);
        }

        RefreshVisualState();
    }

    private void OnEnable()
    {
        ResolveReferences();
        SubscribeStateEvents();
        RefreshVisualState();
    }

    private void OnDisable()
    {
        UnsubscribeStateEvents();
    }

    public void Configure(
        TowerSpawner spawner,
        int dataIndex,
        PlayerGold gold,
        Sprite icon,
        int cost)
    {
        towerSpawner = spawner;
        towerDataIndex = dataIndex;
        playerGold = gold;
        ResolveReferences();

        TowerData configuredData = towerSpawner != null ? towerSpawner.GetAvailableTowerData(towerDataIndex) : null;
        if (visualPresenter != null)
        {
            visualPresenter.Present(
                configuredData != null
                    ? configuredData.GetLevelData(1).PanelVisual
                    : TowerPanelVisual.FromSprite(icon));
        }
        else if (iconImage != null)
        {
            iconImage.sprite = icon;
            iconImage.preserveAspect = true;
        }

        if (costText != null)
        {
            costText.text = cost.ToString();
        }

        SubscribeStateEvents();
        RefreshVisualState();
    }

    public void SetPurchaseSelectionController(TowerPurchaseSelectionController controller)
    {
        purchaseSelectionController = controller;
    }

    private void SelectTower()
    {
        if (towerSpawner == null)
        {
            RefreshVisualState();
            return;
        }

        if (towerSpawner.IsPurchaseSelectionBlocked)
        {
            purchaseSelectionController?.TryCancelTowerInfoSelection();
            RefreshVisualState();
            return;
        }

        if (purchaseSelectionController != null)
        {
            purchaseSelectionController.TrySelectTower(towerDataIndex);
        }
        else
        {
            towerSpawner.TrySelectTowerData(towerDataIndex);
        }
        RefreshVisualState();
    }

    private void RefreshInteractable()
    {
        if (button == null || towerSpawner == null || playerGold == null)
        {
            return;
        }

        button.interactable = towerSpawner.CanSelectTowerData(towerDataIndex);
    }

    private void RefreshSelection()
    {
        if (selectionView == null)
        {
            return;
        }

        bool isSelected = false;
        if (towerSpawner != null && towerSpawner.IsPurchaseSelectionBlocked == false)
        {
            TowerData towerData = towerSpawner.GetAvailableTowerData(towerDataIndex);
            isSelected = towerData != null && towerSpawner.SelectedTowerData == towerData;
        }

        selectionView.SetSelected(isSelected);
    }

    private void RefreshVisualState()
    {
        RefreshIcon();
        RefreshInteractable();
        RefreshSelection();
    }

    private void RefreshIcon()
    {
        if (visualPresenter == null || towerSpawner == null)
        {
            return;
        }

        TowerData data = towerSpawner.GetAvailableTowerData(towerDataIndex);
        if (data != null)
        {
            visualPresenter.Present(data.GetLevelData(1).PanelVisual);
        }
    }

    private void ResolveReferences()
    {
        if (button == null)
        {
            button = GetComponent<Button>();
        }

        if (iconImage == null)
        {
            iconImage = GetComponent<Image>();
        }

        if (costText == null)
        {
            costText = GetComponentInChildren<TextMeshProUGUI>(true);
        }

        if (selectionView == null)
        {
            selectionView = GetComponent<TowerBuildButtonSelectionView>();
        }

        if (selectionView == null)
        {
            selectionView = gameObject.AddComponent<TowerBuildButtonSelectionView>();
        }
    }

    private void SubscribeStateEvents()
    {
        if (subscribedSpawner != towerSpawner)
        {
            if (subscribedSpawner != null)
            {
                subscribedSpawner.SelectedTowerDataChanged -= HandleSelectedTowerDataChanged;
                subscribedSpawner.PurchaseSelectionBlockedChanged -= HandlePurchaseSelectionBlockedChanged;
            }

            subscribedSpawner = towerSpawner;

            if (subscribedSpawner != null)
            {
                subscribedSpawner.SelectedTowerDataChanged -= HandleSelectedTowerDataChanged;
                subscribedSpawner.SelectedTowerDataChanged += HandleSelectedTowerDataChanged;
                subscribedSpawner.PurchaseSelectionBlockedChanged -= HandlePurchaseSelectionBlockedChanged;
                subscribedSpawner.PurchaseSelectionBlockedChanged += HandlePurchaseSelectionBlockedChanged;
            }
        }

        if (subscribedGold != playerGold)
        {
            if (subscribedGold != null)
            {
                subscribedGold.GoldChanged -= HandleGoldChanged;
            }

            subscribedGold = playerGold;

            if (subscribedGold != null)
            {
                subscribedGold.GoldChanged -= HandleGoldChanged;
                subscribedGold.GoldChanged += HandleGoldChanged;
            }
        }
    }

    private void UnsubscribeStateEvents()
    {
        if (subscribedSpawner != null)
        {
            subscribedSpawner.SelectedTowerDataChanged -= HandleSelectedTowerDataChanged;
            subscribedSpawner.PurchaseSelectionBlockedChanged -= HandlePurchaseSelectionBlockedChanged;
            subscribedSpawner = null;
        }

        if (subscribedGold != null)
        {
            subscribedGold.GoldChanged -= HandleGoldChanged;
            subscribedGold = null;
        }
    }

    private void HandleSelectedTowerDataChanged(TowerData towerData)
    {
        RefreshSelection();
    }

    private void HandlePurchaseSelectionBlockedChanged(bool isBlocked)
    {
        RefreshVisualState();
    }

    private void HandleGoldChanged(int currentGold)
    {
        RefreshInteractable();
    }

    private void OnDestroy()
    {
        UnsubscribeStateEvents();

        if (button != null)
        {
            button.onClick.RemoveListener(SelectTower);
        }
    }
}
