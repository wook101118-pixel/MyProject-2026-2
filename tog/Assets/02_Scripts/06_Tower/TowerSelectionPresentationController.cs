using UnityEngine;

[DisallowMultipleComponent]
public class TowerSelectionPresentationController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private TowerDataPanelViewer towerInfoPanel;
    [SerializeField] private RangeIndicator2D rangeIndicator;

    [Header("Range")]
    [SerializeField] private Color selectedRangeColor = new Color(1f, 0f, 0f, 0.45f);

    public void Initialize(TowerSelectionManager manager)
    {
        if (towerInfoPanel != null)
        {
            towerInfoPanel.Initialize(manager);
        }

        EnsureRangeIndicator();
        Hide();
    }

    public void Show(ISelectableTower tower)
    {
        if (tower == null)
        {
            Hide();
            return;
        }

        if (towerInfoPanel != null)
        {
            towerInfoPanel.Show(tower);
        }

        ShowRangeIndicator(tower);
    }

    public void Hide()
    {
        if (towerInfoPanel != null)
        {
            towerInfoPanel.Hide();
        }

        HideRangeIndicator();
    }

    private void ShowRangeIndicator(ISelectableTower tower)
    {
        EnsureRangeIndicator();

        if (rangeIndicator == null || tower == null)
        {
            return;
        }

        rangeIndicator.SetColor(selectedRangeColor);
        rangeIndicator.Show(tower.TowerTransform, tower.SelectionRange);
    }

    private void HideRangeIndicator()
    {
        if (rangeIndicator != null)
        {
            rangeIndicator.Hide();
        }
    }

    private void EnsureRangeIndicator()
    {
        if (rangeIndicator != null)
        {
            return;
        }

        GameObject indicatorObject = new GameObject("Selected Tower Range Indicator");
        indicatorObject.transform.SetParent(transform, false);
        rangeIndicator = indicatorObject.AddComponent<RangeIndicator2D>();
    }
}
