using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class BossIntroView : MonoBehaviour
{
    [Header("Root")]
    [SerializeField] private CanvasGroup rootCanvasGroup;

    [Header("Background")]
    [SerializeField] private Image darkOverlay;
    [SerializeField] private RectTransform comicBackground;
    [SerializeField] private RectTransform diagonalBanner;

    [Header("Texts")]
    [SerializeField] private TMP_Text bossTitleText;
    [SerializeField] private TMP_Text bossNameText;

    [Header("Boss Image")]
    [SerializeField] private RectTransform bossImageContainer;
    [SerializeField] private Image bossImageSlot;

    [Header("Effects")]
    [SerializeField] private Image impactFlash;

    [Header("Boss Health")]
    [SerializeField] private RectTransform bossHealthBarRoot;
    [SerializeField] private Image bossHealthFill;

    private bool warnedMissingReferences;

    public CanvasGroup RootCanvasGroup => rootCanvasGroup;
    public Image DarkOverlay => darkOverlay;
    public RectTransform ComicBackground => comicBackground;
    public RectTransform DiagonalBanner => diagonalBanner;
    public TMP_Text BossTitleText => bossTitleText;
    public TMP_Text BossNameText => bossNameText;
    public RectTransform BossImageContainer => bossImageContainer;
    public Image BossImageSlot => bossImageSlot;
    public Image ImpactFlash => impactFlash;
    public RectTransform BossHealthBarRoot => bossHealthBarRoot;
    public Image BossHealthFill => bossHealthFill;

    private void Awake()
    {
        ValidateReferences();
        ApplyInitialVisualState();
    }

    public void Show()
    {
        gameObject.SetActive(true);

        if (rootCanvasGroup != null)
        {
            rootCanvasGroup.alpha = 1f;
            rootCanvasGroup.interactable = false;
        }
    }

    public void Hide()
    {
        if (rootCanvasGroup != null)
        {
            rootCanvasGroup.alpha = 0f;
            rootCanvasGroup.interactable = false;
        }

        gameObject.SetActive(false);
    }

    public void SetTexts(string title, string bossName)
    {
        if (bossTitleText != null)
        {
            bossTitleText.text = title;
        }

        if (bossNameText != null)
        {
            bossNameText.text = bossName;
        }
    }

    public void SetTextColors(Color titleColor, Color bossNameColor)
    {
        if (bossTitleText != null)
        {
            bossTitleText.color = titleColor;
        }

        if (bossNameText != null)
        {
            bossNameText.color = bossNameColor;
        }
    }

    public void SetDarkOverlayColor(Color color)
    {
        if (darkOverlay != null)
        {
            darkOverlay.color = color;
        }
    }

    public void SetBossSprite(Sprite sprite)
    {
        if (bossImageSlot == null)
        {
            return;
        }

        bossImageSlot.sprite = sprite;
        bossImageSlot.enabled = sprite != null;
    }

    public void ClearBossSprite()
    {
        SetBossSprite(null);
    }

    public void SetImpactFlashAlpha(float alpha)
    {
        if (impactFlash == null)
        {
            return;
        }

        Color color = impactFlash.color;
        color.a = Mathf.Clamp01(alpha);
        impactFlash.color = color;
    }

    public void SetBossHealthVisible(bool visible)
    {
        if (bossHealthBarRoot != null)
        {
            bossHealthBarRoot.gameObject.SetActive(visible);
        }
    }

    public void SetBossHealthFill(float normalizedValue)
    {
        if (bossHealthFill != null)
        {
            bossHealthFill.fillAmount = Mathf.Clamp01(normalizedValue);
        }
    }

    public void ApplyInitialVisualState()
    {
        if (rootCanvasGroup != null)
        {
            rootCanvasGroup.alpha = 0f;
            rootCanvasGroup.interactable = false;
        }

        SetImpactFlashAlpha(0f);
        SetBossHealthVisible(false);

        if (bossImageSlot != null)
        {
            bossImageSlot.preserveAspect = true;
            bossImageSlot.raycastTarget = false;
            bossImageSlot.enabled = bossImageSlot.sprite != null;
        }
    }

    private void ValidateReferences()
    {
        if (warnedMissingReferences)
        {
            return;
        }

        if (rootCanvasGroup == null ||
            darkOverlay == null ||
            comicBackground == null ||
            diagonalBanner == null ||
            bossTitleText == null ||
            bossNameText == null ||
            bossImageContainer == null ||
            bossImageSlot == null ||
            impactFlash == null ||
            bossHealthBarRoot == null ||
            bossHealthFill == null)
        {
            Debug.LogWarning($"{nameof(BossIntroView)} on {name} has missing UI references.", this);
            warnedMissingReferences = true;
        }
    }

    private void OnValidate()
    {
        if (bossImageSlot != null)
        {
            bossImageSlot.preserveAspect = true;
            bossImageSlot.raycastTarget = false;
        }

        if (impactFlash != null)
        {
            impactFlash.raycastTarget = false;
        }
    }
}
