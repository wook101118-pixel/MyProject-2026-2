using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class TowerBuildButtonSelectionView : MonoBehaviour
{
    [SerializeField] private Image selectionBorder;
    [SerializeField] private Color selectedBorderColor = new Color(1f, 0.84f, 0f, 0.6f);
    [Min(1f)]
    [SerializeField] private float borderThickness = 5f;

    private static readonly string[] EdgeNames = { "Top", "Bottom", "Left", "Right" };

    private void Awake()
    {
        EnsureBorder();
        SetSelected(false);
    }

    public void SetSelected(bool isSelected)
    {
        EnsureBorder();

        if (selectionBorder == null)
        {
            return;
        }

        ApplyBorderColor();
        selectionBorder.gameObject.SetActive(isSelected);
    }

    private void EnsureBorder()
    {
        if (selectionBorder == null)
        {
            selectionBorder = CreateImage("SelectionBorder", transform);
        }

        if (selectionBorder == null)
        {
            return;
        }

        RectTransform borderRect = selectionBorder.rectTransform;
        borderRect.anchorMin = Vector2.zero;
        borderRect.anchorMax = Vector2.one;
        borderRect.offsetMin = Vector2.zero;
        borderRect.offsetMax = Vector2.zero;
        borderRect.SetAsLastSibling();

        selectionBorder.raycastTarget = false;
        selectionBorder.color = Color.clear;

        EnsureEdge(EdgeNames[0], new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, borderThickness));
        EnsureEdge(EdgeNames[1], Vector2.zero, new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, borderThickness));
        EnsureEdge(EdgeNames[2], Vector2.zero, new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(borderThickness, 0f));
        EnsureEdge(EdgeNames[3], new Vector2(1f, 0f), Vector2.one, new Vector2(1f, 0.5f), new Vector2(borderThickness, 0f));
    }

    private void EnsureEdge(
        string edgeName,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 pivot,
        Vector2 sizeDelta)
    {
        Transform existing = selectionBorder.transform.Find(edgeName);
        Image edge = existing != null ? existing.GetComponent<Image>() : null;
        if (edge == null)
        {
            edge = CreateImage(edgeName, selectionBorder.transform);
        }

        if (edge == null)
        {
            return;
        }

        RectTransform rect = edge.rectTransform;
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = sizeDelta;
        edge.raycastTarget = false;
        edge.color = selectedBorderColor;
    }

    private void ApplyBorderColor()
    {
        for (int i = 0; i < EdgeNames.Length; i++)
        {
            Transform edgeTransform = selectionBorder.transform.Find(EdgeNames[i]);
            Image edge = edgeTransform != null ? edgeTransform.GetComponent<Image>() : null;
            if (edge != null)
            {
                edge.color = selectedBorderColor;
            }
        }
    }

    private static Image CreateImage(string objectName, Transform parent)
    {
        GameObject imageObject = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        imageObject.transform.SetParent(parent, false);
        Image image = imageObject.GetComponent<Image>();
        image.raycastTarget = false;
        return image;
    }
}
