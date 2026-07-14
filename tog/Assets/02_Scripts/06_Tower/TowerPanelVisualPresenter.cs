using _02_Scripts._05_Enemy;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class TowerPanelVisualPresenter : MonoBehaviour
{
    [SerializeField] private Image primaryImage;
    [SerializeField] private Image overlayImage;

    public Image PrimaryImage => primaryImage;
    public Image OverlayImage => overlayImage;

    public void Present(TowerPanelVisual visual)
    {
        SetImage(primaryImage, visual.PrimarySprite);

        if (overlayImage == null)
        {
            return;
        }

        SetImage(overlayImage, visual.OverlaySprite);
        if (visual.HasOverlay == false)
        {
            return;
        }

        RectTransform primaryRect = primaryImage != null ? primaryImage.rectTransform : null;
        RectTransform overlayRect = overlayImage.rectTransform;
        Vector2 sourceSize = primaryRect != null ? primaryRect.rect.size : Vector2.zero;
        if (sourceSize.x <= 0f || sourceSize.y <= 0f)
        {
            sourceSize = primaryRect != null ? primaryRect.sizeDelta : overlayRect.sizeDelta;
        }

        overlayRect.anchorMin = visual.OverlayAnchor;
        overlayRect.anchorMax = visual.OverlayAnchor;
        overlayRect.pivot = new Vector2(0.5f, 0.5f);
        overlayRect.anchoredPosition = Vector2.zero;
        overlayRect.sizeDelta = Vector2.Scale(sourceSize, visual.OverlaySizeRatio);
        overlayRect.localRotation = Quaternion.Euler(0f, 0f, visual.OverlayRotation);
        overlayRect.localScale = new Vector3(
            visual.OverlayFlipX ? -1f : 1f,
            visual.OverlayFlipY ? -1f : 1f,
            1f);
        overlayRect.SetAsLastSibling();
    }

    public void Clear()
    {
        SetImage(primaryImage, null);
        SetImage(overlayImage, null);
    }

    private static void SetImage(Image image, Sprite sprite)
    {
        if (image == null)
        {
            return;
        }

        image.sprite = sprite;
        image.preserveAspect = true;
        image.enabled = sprite != null;
    }
}
