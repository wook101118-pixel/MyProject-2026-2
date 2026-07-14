using System.Collections;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class BackgroundSlideshow : MonoBehaviour
{
    [Header("Images")]
    [SerializeField] private Image backgroundImageA;
    [SerializeField] private Image backgroundImageB;
    [SerializeField] private CanvasGroup backgroundGroupA;
    [SerializeField] private CanvasGroup backgroundGroupB;

    [Header("Slides")]
    [SerializeField] private Sprite[] backgroundSprites;
    [SerializeField] private Color[] fallbackColors =
    {
        new Color(0.09f, 0.13f, 0.18f, 1f),
        new Color(0.14f, 0.09f, 0.07f, 1f),
        new Color(0.06f, 0.12f, 0.1f, 1f)
    };

    [Header("Timing")]
    [Min(0.1f)]
    [SerializeField] private float displayDuration = 7f;
    [Min(0f)]
    [SerializeField] private float crossFadeDuration = 1.2f;

    [Header("Ken Burns")]
    [SerializeField] private bool useSlowZoom = true;
    [Min(0.01f)]
    [SerializeField] private float startScale = 1f;
    [Min(0.01f)]
    [SerializeField] private float endScale = 1.04f;

    private Coroutine slideshowCoroutine;
    private bool warnedMissingReferences;

    private void Awake()
    {
        ConfigureImages();
        ValidateReferences();
    }

    private void OnEnable()
    {
        StartSlideshow();
    }

    private void OnDisable()
    {
        StopSlideshow();
    }

    public void StartSlideshow()
    {
        if (slideshowCoroutine != null)
        {
            return;
        }

        if (HasRequiredReferences() == false)
        {
            ValidateReferences();
            return;
        }

        slideshowCoroutine = StartCoroutine(SlideshowRoutine());
    }

    public void StopSlideshow()
    {
        if (slideshowCoroutine != null)
        {
            StopCoroutine(slideshowCoroutine);
            slideshowCoroutine = null;
        }
    }

    private IEnumerator SlideshowRoutine()
    {
        int slideIndex = 0;
        Image currentImage = backgroundImageA;
        Image nextImage = backgroundImageB;
        CanvasGroup currentGroup = backgroundGroupA;
        CanvasGroup nextGroup = backgroundGroupB;

        ApplySlide(currentImage, slideIndex);
        currentGroup.alpha = 1f;
        nextGroup.alpha = 0f;
        SetImageScale(currentImage, startScale);

        while (enabled)
        {
            yield return PlaySlowZoom(currentImage);

            int validSpriteCount = CountValidSprites();
            bool canCrossFade = validSpriteCount != 1 || HasFallbackSlides();
            if (canCrossFade == false)
            {
                SetImageScale(currentImage, startScale);
                continue;
            }

            slideIndex = GetNextSlideIndex(slideIndex);
            ApplySlide(nextImage, slideIndex);
            nextGroup.alpha = 0f;
            SetImageScale(nextImage, startScale);

            yield return CrossFade(currentGroup, nextGroup, currentImage, nextImage);

            Image tempImage = currentImage;
            currentImage = nextImage;
            nextImage = tempImage;

            CanvasGroup tempGroup = currentGroup;
            currentGroup = nextGroup;
            nextGroup = tempGroup;
        }
    }

    private IEnumerator PlaySlowZoom(Image image)
    {
        float duration = Mathf.Max(0.1f, displayDuration);
        if (useSlowZoom == false)
        {
            yield return WaitUnscaled(duration);
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float scale = Mathf.Lerp(startScale, endScale, t);
            SetImageScale(image, scale);
            yield return null;
        }

        SetImageScale(image, endScale);
    }

    private IEnumerator CrossFade(CanvasGroup fromGroup, CanvasGroup toGroup, Image fromImage, Image toImage)
    {
        float duration = Mathf.Max(0f, crossFadeDuration);
        if (duration <= 0f)
        {
            fromGroup.alpha = 0f;
            toGroup.alpha = 1f;
            SetImageScale(fromImage, startScale);
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            fromGroup.alpha = 1f - t;
            toGroup.alpha = t;

            if (useSlowZoom)
            {
                float scale = Mathf.Lerp(startScale, endScale, t);
                SetImageScale(toImage, scale);
            }

            yield return null;
        }

        fromGroup.alpha = 0f;
        toGroup.alpha = 1f;
        SetImageScale(fromImage, startScale);
    }

    private IEnumerator WaitUnscaled(float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }
    }

    private void ApplySlide(Image image, int slideIndex)
    {
        if (image == null)
        {
            return;
        }

        Sprite sprite = GetSpriteForSlide(slideIndex);
        image.sprite = sprite;
        image.enabled = true;
        image.preserveAspect = true;
        image.raycastTarget = false;

        if (sprite == null)
        {
            image.color = GetFallbackColor(slideIndex);
        }
        else
        {
            image.color = Color.white;
        }
    }

    private Sprite GetSpriteForSlide(int slideIndex)
    {
        int validSpriteCount = CountValidSprites();
        if (validSpriteCount <= 0)
        {
            return null;
        }

        int targetValidIndex = Mathf.Abs(slideIndex) % validSpriteCount;
        int seenValidSprites = 0;
        for (int i = 0; i < backgroundSprites.Length; i++)
        {
            Sprite sprite = backgroundSprites[i];
            if (sprite == null)
            {
                continue;
            }

            if (seenValidSprites == targetValidIndex)
            {
                return sprite;
            }

            seenValidSprites++;
        }

        return null;
    }

    private int GetNextSlideIndex(int currentIndex)
    {
        return currentIndex + 1;
    }

    private int CountValidSprites()
    {
        if (backgroundSprites == null)
        {
            return 0;
        }

        int count = 0;
        for (int i = 0; i < backgroundSprites.Length; i++)
        {
            if (backgroundSprites[i] != null)
            {
                count++;
            }
        }

        return count;
    }

    private bool HasFallbackSlides()
    {
        return CountValidSprites() <= 0 && fallbackColors != null && fallbackColors.Length > 1;
    }

    private Color GetFallbackColor(int slideIndex)
    {
        if (fallbackColors == null || fallbackColors.Length == 0)
        {
            return new Color(0.08f, 0.1f, 0.12f, 1f);
        }

        int index = Mathf.Abs(slideIndex) % fallbackColors.Length;
        return fallbackColors[index];
    }

    private void SetImageScale(Image image, float scale)
    {
        if (image != null)
        {
            image.rectTransform.localScale = Vector3.one * Mathf.Max(0.01f, scale);
        }
    }

    private void ConfigureImages()
    {
        ConfigureImage(backgroundImageA);
        ConfigureImage(backgroundImageB);
    }

    private void ConfigureImage(Image image)
    {
        if (image == null)
        {
            return;
        }

        image.preserveAspect = true;
        image.raycastTarget = false;
    }

    private bool HasRequiredReferences()
    {
        return backgroundImageA != null &&
               backgroundImageB != null &&
               backgroundGroupA != null &&
               backgroundGroupB != null;
    }

    private void ValidateReferences()
    {
        if (warnedMissingReferences || HasRequiredReferences())
        {
            return;
        }

        Debug.LogWarning($"{nameof(BackgroundSlideshow)} on {name} needs two Images and two CanvasGroups.", this);
        warnedMissingReferences = true;
    }

    private void OnValidate()
    {
        displayDuration = Mathf.Max(0.1f, displayDuration);
        crossFadeDuration = Mathf.Max(0f, crossFadeDuration);
        startScale = Mathf.Max(0.01f, startScale);
        endScale = Mathf.Max(0.01f, endScale);
        ConfigureImages();
    }
}
