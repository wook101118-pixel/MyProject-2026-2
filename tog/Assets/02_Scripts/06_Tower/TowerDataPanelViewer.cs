using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public interface ITowerInfoPanel
{
    void Show(ISelectableTower tower);
    void Hide();
}

public class TowerDataPanelViewer : MonoBehaviour, ITowerInfoPanel
{
    [Header("Text")]
    [SerializeField] private TextMeshProUGUI towerNameText;
    [SerializeField] private TextMeshProUGUI damageText;
    [SerializeField] private TextMeshProUGUI rateText;
    [SerializeField] private TextMeshProUGUI rangeText;
    [SerializeField] private TextMeshProUGUI levelText;

    [Header("Image")]
    [SerializeField] private Image towerImage;
    [SerializeField] private TowerPanelVisualPresenter towerVisualPresenter;

    [Header("Buttons")]
    [SerializeField] private Button upgradeButton;
    [SerializeField] private Button sellButton;
    [SerializeField] private TextMeshProUGUI upgradeButtonText;
    [SerializeField] private TextMeshProUGUI upgradeCostText;
    [SerializeField] private TextMeshProUGUI sellButtonText;
    [SerializeField] private Button attackModeButton;
    [SerializeField] private TextMeshProUGUI attackModeButtonText;
    [SerializeField] private Button exitButton;

    [Header("Gold")]
    [SerializeField] private PlayerGold playerGold;

    [Header("Upgrade Text Colors")]
    [SerializeField] private Color normalUpgradeTextColor = Color.clear;
    [SerializeField] private Color insufficientGoldTextColor = Color.red;

    private ISelectableTower selectedTower;
    private TowerSelectionManager selectionManager;
    private ITowerAttackModeSwitchable attackModeSwitchable;

    private void Awake()
    {
        ResolveButtonReferences();
        CacheNormalUpgradeTextColor();
        SubscribeButtons();

        if (selectedTower == null)
        {
            Hide();
        }
    }

    private void OnEnable()
    {
        SubscribeGold();
    }

    private void OnDisable()
    {
        UnsubscribeGold();
        ResetUpgradeTextColor();
    }

    private void OnDestroy()
    {
        UnsubscribeButtons();
        UnsubscribeGold();
    }

    private void Update()
    {
    }

    public void Initialize(TowerSelectionManager manager)
    {
        selectionManager = manager;
    }

    public void Show(ISelectableTower tower)
    {
        selectedTower = tower;
        attackModeSwitchable = ResolveAttackModeSwitchable(tower);
        gameObject.SetActive(true);
        SubscribeGold();
        Refresh();
    }

    public void Hide()
    {
        selectedTower = null;
        attackModeSwitchable = null;
        SetTowerVisual(default);
        SetAttackModeButtonState(false, string.Empty);
        ResetUpgradeTextColor();
        gameObject.SetActive(false);
    }

    public void OnPanel()
    {
        Show(selectedTower);
    }

    public void OnUpgradeClicked()
    {
        if (selectedTower == null)
        {
            Refresh();
            return;
        }

        selectedTower.TryUpgrade();
        selectionManager?.RefreshSelectedTower();
        Refresh();
    }

    public void OnSellClicked()
    {
        if (selectedTower == null)
        {
            Refresh();
            return;
        }

        if (selectedTower.Sell())
        {
            selectionManager?.ClearSelection();
            Hide();
        }
    }

    public void OnExitClicked()
    {
        if (selectionManager != null)
        {
            selectionManager.ClearSelection();
            return;
        }

        Hide();
    }

    public void OnAttackModeClicked()
    {
        if (selectedTower == null || attackModeSwitchable == null)
        {
            SetAttackModeButtonState(false, string.Empty);
            return;
        }

        attackModeSwitchable.ToggleAttackMode();
        selectionManager?.RefreshSelectedTower();
        Refresh();
    }

    private void Refresh()
    {
        if (selectedTower == null)
        {
            SetText(towerNameText, "타워");
            SetText(damageText, "데미지 : -");
            SetText(rateText, "공격주기 : -");
            SetText(rangeText, "공격범위 : -");
            SetText(levelText, "레벨 : -");
            SetTowerVisual(default);
            SetButtonState(false, "-", false);
            SetAttackModeButtonState(false, string.Empty);
            ResetUpgradeTextColor();
            return;
        }

        SetText(towerNameText, selectedTower.TowerName);
        SetText(damageText, $"데미지 : {selectedTower.DamageDisplay}");
        SetText(rateText, $"공격주기 : {selectedTower.RateDisplay}");
        SetText(rangeText, $"공격범위 : {selectedTower.RangeDisplay}");
        SetText(levelText, $"레벨 : {selectedTower.Level}");
        SetTowerVisual(selectedTower.PanelVisual);
        SetAttackModeButtonState(
            attackModeSwitchable != null,
            attackModeSwitchable != null ? attackModeSwitchable.AttackModeDisplay : string.Empty);

        if (selectedTower.CanSell == false)
        {
            SetButtonState(false, "-", false);
            ResetUpgradeTextColor();
            return;
        }

        if (selectedTower.IsMaxLevel)
        {
            SetButtonState(false, "최대 레벨", false);
        }
        else
        {
            SetButtonState(selectedTower.CanUpgrade, $"{selectedTower.NextUpgradeCost}", true);
        }

        RefreshUpgradeTextColor();

        if (sellButton != null)
        {
            sellButton.interactable = true;
        }

        if (sellButtonText != null)
        {
            sellButtonText.text = selectedTower.SellValue > 0 ? $"팔기 {selectedTower.SellValue}" : "팔기";
        }
    }

    private void SetText(TextMeshProUGUI text, string value)
    {
        if (text != null)
        {
            text.text = value;
        }
    }

    private void SetTowerVisual(_02_Scripts._05_Enemy.TowerPanelVisual visual)
    {
        if (towerVisualPresenter != null)
        {
            towerVisualPresenter.Present(visual);
            return;
        }

        SetTowerImage(visual.PrimarySprite);
    }

    private void SetTowerImage(Sprite sprite)
    {
        if (towerImage == null)
        {
            return;
        }

        towerImage.sprite = sprite;
        towerImage.enabled = sprite != null;
    }

    private void SetAttackModeButtonState(bool visible, string label)
    {
        if (attackModeButton != null)
        {
            attackModeButton.gameObject.SetActive(visible);
            attackModeButton.interactable = visible;
        }

        if (attackModeButtonText != null)
        {
            attackModeButtonText.text = label;
        }
    }

    private void SetButtonState(bool canUpgrade, string upgradeLabel, bool canShowUpgradeCommand)
    {
        if (upgradeButton != null)
        {
            upgradeButton.interactable = canUpgrade;
        }

        if (upgradeButtonText != null)
        {
            upgradeButtonText.text = canShowUpgradeCommand ? "업그레이드" : upgradeLabel;
        }

        if (upgradeCostText != null)
        {
            upgradeCostText.text = canShowUpgradeCommand ? $"가격 : {upgradeLabel}" : string.Empty;
        }

        if (sellButton != null)
        {
            sellButton.interactable = selectedTower != null;
        }
    }

    private void ResolveButtonReferences()
    {
        Button[] buttons = GetComponentsInChildren<Button>(true);
        for (int i = 0; i < buttons.Length; i++)
        {
            Button button = buttons[i];
            if (button == null)
            {
                continue;
            }

            string buttonName = button.name;
            if (upgradeButton == null && buttonName.Contains("Upgrade"))
            {
                upgradeButton = button;
            }
            else if (sellButton == null && buttonName.Contains("Sell"))
            {
                sellButton = button;
            }
            else if (exitButton == null && (buttonName.Contains("Exit") || buttonName.Contains("Close")))
            {
                exitButton = button;
            }
        }

        ResolveUpgradeTexts();
    }

    private void ResolveUpgradeTexts()
    {
        if (upgradeButtonText != null && IsUpgradeCommandText(upgradeButtonText) == false)
        {
            if (upgradeCostText == null)
            {
                upgradeCostText = upgradeButtonText;
            }

            upgradeButtonText = null;
        }

        if (upgradeButton != null)
        {
            TextMeshProUGUI[] upgradeTexts = upgradeButton.GetComponentsInChildren<TextMeshProUGUI>(true);
            for (int i = 0; i < upgradeTexts.Length; i++)
            {
                TextMeshProUGUI text = upgradeTexts[i];
                if (text == null)
                {
                    continue;
                }

                string textName = text.name;
                if (upgradeButtonText == null &&
                    IsUpgradeCommandText(text))
                {
                    upgradeButtonText = text;
                    continue;
                }

                if (upgradeCostText == null && textName.Contains("Upgrade"))
                {
                    upgradeCostText = text;
                }
            }
        }

        TextMeshProUGUI[] texts = GetComponentsInChildren<TextMeshProUGUI>(true);
        for (int i = 0; i < texts.Length; i++)
        {
            TextMeshProUGUI text = texts[i];
            if (text == null)
            {
                continue;
            }

            string textName = text.name;
            if (upgradeButtonText == null && textName.Contains("Upgrade"))
            {
                upgradeButtonText = text;
            }
            else if (upgradeCostText == null && textName.Contains("Upgrade"))
            {
                upgradeCostText = text;
            }
            else if (sellButtonText == null && textName.Contains("Sell"))
            {
                sellButtonText = text;
            }
        }
    }

    private bool IsUpgradeCommandText(TextMeshProUGUI text)
    {
        if (text == null)
        {
            return false;
        }

        return string.Equals(text.name, "Text (TMP)", System.StringComparison.OrdinalIgnoreCase) ||
               string.Equals(text.text, "UPGRADE", System.StringComparison.OrdinalIgnoreCase) ||
               string.Equals(text.text, "업그레이드", System.StringComparison.Ordinal);
    }

    private void SubscribeButtons()
    {
        if (upgradeButton != null)
        {
            upgradeButton.onClick.RemoveListener(OnUpgradeClicked);
            upgradeButton.onClick.AddListener(OnUpgradeClicked);
        }

        if (sellButton != null)
        {
            sellButton.onClick.RemoveListener(OnSellClicked);
            sellButton.onClick.AddListener(OnSellClicked);
        }

        if (attackModeButton != null)
        {
            attackModeButton.onClick.RemoveListener(OnAttackModeClicked);
            attackModeButton.onClick.AddListener(OnAttackModeClicked);
        }

        if (exitButton != null)
        {
            exitButton.onClick.RemoveListener(OnExitClicked);
            exitButton.onClick.AddListener(OnExitClicked);
        }
    }

    private void UnsubscribeButtons()
    {
        if (upgradeButton != null)
        {
            upgradeButton.onClick.RemoveListener(OnUpgradeClicked);
        }

        if (sellButton != null)
        {
            sellButton.onClick.RemoveListener(OnSellClicked);
        }

        if (attackModeButton != null)
        {
            attackModeButton.onClick.RemoveListener(OnAttackModeClicked);
        }

        if (exitButton != null)
        {
            exitButton.onClick.RemoveListener(OnExitClicked);
        }
    }

    private void SubscribeGold()
    {
        if (playerGold != null)
        {
            playerGold.GoldChanged -= HandleGoldChanged;
            playerGold.GoldChanged += HandleGoldChanged;
        }
    }

    private void UnsubscribeGold()
    {
        if (playerGold != null)
        {
            playerGold.GoldChanged -= HandleGoldChanged;
        }
    }

    private void HandleGoldChanged(int currentGold)
    {
        if (selectedTower != null && gameObject.activeInHierarchy)
        {
            Refresh();
        }
    }

    private void CacheNormalUpgradeTextColor()
    {
        if (upgradeButtonText != null && normalUpgradeTextColor.a <= 0f)
        {
            normalUpgradeTextColor = upgradeButtonText.color;
        }
    }

    private void RefreshUpgradeTextColor()
    {
        if (upgradeButtonText == null)
        {
            return;
        }

        upgradeButtonText.color = HasInsufficientGoldForUpgrade()
            ? insufficientGoldTextColor
            : normalUpgradeTextColor;
    }

    private bool HasInsufficientGoldForUpgrade()
    {
        return selectedTower != null &&
               selectedTower.IsMaxLevel == false &&
               selectedTower.NextUpgradeCost > 0 &&
               playerGold != null &&
               playerGold.CurrentGold < selectedTower.NextUpgradeCost;
    }

    private void ResetUpgradeTextColor()
    {
        if (upgradeButtonText != null)
        {
            upgradeButtonText.color = normalUpgradeTextColor;
        }
    }

    private static ITowerAttackModeSwitchable ResolveAttackModeSwitchable(ISelectableTower tower)
    {
        if (tower?.TowerGameObject == null)
        {
            return null;
        }

        MonoBehaviour[] behaviours = tower.TowerGameObject.GetComponents<MonoBehaviour>();
        for (int i = 0; i < behaviours.Length; i++)
        {
            if (behaviours[i] is ITowerAttackModeSwitchable switchable)
            {
                return switchable;
            }
        }

        return null;
    }
}
