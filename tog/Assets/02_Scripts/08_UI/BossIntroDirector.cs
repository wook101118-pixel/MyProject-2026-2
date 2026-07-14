using System;
using System.Collections;
using _02_Scripts._01_Datas;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

#if DOTWEEN || BOSS_INTRO_USE_DOTWEEN
using DG.Tweening;
#endif

[DisallowMultipleComponent]
public sealed class BossIntroDirector : MonoBehaviour
{
    private enum IntroEase
    {
        Linear,
        OutQuad,
        OutBack
    }

    [Header("References")]
    [SerializeField] private BossIntroView bossIntroView;
    [SerializeField] private GameAudioService audioService;
    [SerializeField] private Image backgroundColorImage;
    [SerializeField] private Image bannerColorImage;
    [SerializeField] private Transform cameraShakeTarget;

    [Header("Durations")]
    [Min(0f)]
    [SerializeField] private float overlayFadeDuration = 0.15f;
    [Min(0f)]
    [SerializeField] private float backgroundInDuration = 0.2f;
    [Min(0f)]
    [SerializeField] private float impactFlashDuration = 0.12f;
    [Min(0f)]
    [SerializeField] private float bannerInDuration = 0.3f;
    [Min(0f)]
    [SerializeField] private float textPopDuration = 0.2f;
    [Min(0f)]
    [SerializeField] private float bossImageInDuration = 0.35f;
    [Min(0f)]
    [SerializeField] private float holdDuration = 0.8f;
    [Min(0f)]
    [SerializeField] private float healthBarInDuration = 0.3f;
    [Min(0f)]
    [SerializeField] private float outroFadeDuration = 0.25f;

    [Header("Motion")]
    [SerializeField] private Vector2 bannerStartOffset = new Vector2(-1200f, -220f);
    [SerializeField] private Vector2 bossImageStartOffset = new Vector2(900f, 0f);
    [SerializeField] private float backgroundStartScale = 0.9f;
    [SerializeField] private float titleStartScale = 0.7f;
    [SerializeField] private float nameStartScale = 0.65f;
    [SerializeField] private float bossImageStartScale = 0.65f;
    [SerializeField] private IntroEase backgroundEase = IntroEase.OutQuad;
    [SerializeField] private IntroEase bannerEase = IntroEase.OutBack;
    [SerializeField] private IntroEase textEase = IntroEase.OutBack;
    [SerializeField] private IntroEase bossImageEase = IntroEase.OutBack;

    [Header("Colors")]
    [SerializeField] private Color darkOverlayColor = new Color(0f, 0f, 0f, 0.72f);
    [SerializeField] private Color impactFlashColor = new Color(1f, 1f, 1f, 0f);

    [Header("Camera Shake")]
    [Min(0f)]
    [SerializeField] private float cameraShakeDuration = 0.18f;
    [Min(0f)]
    [SerializeField] private float cameraShakeStrength = 0.08f;
    [Min(1f)]
    [SerializeField] private float cameraShakeFrequency = 35f;

    private Vector2 originalBannerPosition;
    private Vector2 originalBossImagePosition;
    private Vector3 originalComicBackgroundScale = Vector3.one;
    private Vector3 originalTitleScale = Vector3.one;
    private Vector3 originalNameScale = Vector3.one;
    private Vector3 originalBossImageScale = Vector3.one;
    private Vector3 cameraShakeBaseLocalPosition;
    private Coroutine activeCoroutine;
    private Coroutine cameraShakeCoroutine;
    private Action completionCallback;
    private bool capturedInitialState;
    private bool isPlaying;
    private bool isCleaningUp;
    private bool warnedMissingView;
    private bool warnedFallbackTween;

#if DOTWEEN || BOSS_INTRO_USE_DOTWEEN
    private Sequence activeSequence;
#endif

    public bool IsPlaying => isPlaying;

    private void Reset()
    {
        bossIntroView = GetComponent<BossIntroView>();
    }

    private void Awake()
    {
        ResolveOptionalReferences();
        CaptureInitialState();
    }

    public void Play(BossIntroRequest request, Action onComplete)
    {
        if (request.HasIntroData == false)
        {
            onComplete?.Invoke();
            return;
        }

        if (bossIntroView == null)
        {
            WarnMissingView();
            onComplete?.Invoke();
            return;
        }

        CancelActiveIntro(true);

        completionCallback = onComplete;
        isPlaying = true;

        bossIntroView.Show();
        ResolveOptionalReferences();
        CaptureInitialState();
        ApplyIntroData(request.IntroData);
        PrepareInitialVisualState();
        PlayIntroSound(request.IntroData);

#if DOTWEEN || BOSS_INTRO_USE_DOTWEEN
        PlayDotweenSequence(request.IntroData);
#else
        WarnFallbackTween();
        activeCoroutine = StartCoroutine(PlayFallbackSequence(request.IntroData));
#endif
    }

    public void CancelActiveIntro(bool invokeCompletion)
    {
        if (isPlaying == false && completionCallback == null)
        {
            return;
        }

        CompleteIntro(invokeCompletion);
    }

    private void ApplyIntroData(BossIntroData introData)
    {
        bossIntroView.SetTexts(introData.BossTitle, introData.BossName);
        bossIntroView.SetTextColors(introData.TitleColor, introData.NameColor);
        bossIntroView.SetBossSprite(introData.BossSprite);

        if (backgroundColorImage != null)
        {
            backgroundColorImage.color = introData.BackgroundColor;
        }

        if (bannerColorImage != null)
        {
            bannerColorImage.color = introData.BannerColor;
        }
    }

    private void PrepareInitialVisualState()
    {
        if (bossIntroView.RootCanvasGroup != null)
        {
            bossIntroView.RootCanvasGroup.alpha = 1f;
            bossIntroView.RootCanvasGroup.interactable = false;
        }

        SetGraphicColor(bossIntroView.DarkOverlay, darkOverlayColor, 0f);
        SetGraphicColor(bossIntroView.ImpactFlash, impactFlashColor, 0f);

        if (bossIntroView.ComicBackground != null)
        {
            bossIntroView.ComicBackground.localScale = originalComicBackgroundScale * Mathf.Max(0f, backgroundStartScale);
        }

        if (bossIntroView.DiagonalBanner != null)
        {
            bossIntroView.DiagonalBanner.anchoredPosition = originalBannerPosition + bannerStartOffset;
        }

        RectTransform titleRect = GetTextRect(bossIntroView.BossTitleText);
        if (titleRect != null)
        {
            titleRect.localScale = originalTitleScale * Mathf.Max(0f, titleStartScale);
        }

        RectTransform nameRect = GetTextRect(bossIntroView.BossNameText);
        if (nameRect != null)
        {
            nameRect.localScale = originalNameScale * Mathf.Max(0f, nameStartScale);
        }

        if (bossIntroView.BossImageContainer != null)
        {
            bossIntroView.BossImageContainer.anchoredPosition = originalBossImagePosition + bossImageStartOffset;
            bossIntroView.BossImageContainer.localScale = originalBossImageScale * Mathf.Max(0f, bossImageStartScale);
        }

        bossIntroView.SetImpactFlashAlpha(0f);
        bossIntroView.SetBossHealthVisible(false);
        bossIntroView.SetBossHealthFill(0f);

        if (cameraShakeTarget != null)
        {
            cameraShakeBaseLocalPosition = cameraShakeTarget.localPosition;
        }
    }

#if DOTWEEN || BOSS_INTRO_USE_DOTWEEN
    private void PlayDotweenSequence(BossIntroData introData)
    {
        activeSequence = DOTween.Sequence();
        activeSequence.SetUpdate(true);

        if (bossIntroView.DarkOverlay != null)
        {
            activeSequence.Append(bossIntroView.DarkOverlay.DOFade(darkOverlayColor.a, overlayFadeDuration));
        }

        if (bossIntroView.ComicBackground != null)
        {
            activeSequence.Append(
                bossIntroView.ComicBackground
                    .DOScale(originalComicBackgroundScale, backgroundInDuration)
                    .SetEase(ToDotweenEase(backgroundEase)));
        }

        if (bossIntroView.ImpactFlash != null)
        {
            activeSequence.Append(bossIntroView.ImpactFlash.DOFade(1f, impactFlashDuration * 0.5f));
            activeSequence.Append(bossIntroView.ImpactFlash.DOFade(0f, impactFlashDuration * 0.5f));
        }

        if (bossIntroView.DiagonalBanner != null)
        {
            activeSequence.Append(
                bossIntroView.DiagonalBanner
                    .DOAnchorPos(originalBannerPosition, bannerInDuration)
                    .SetEase(ToDotweenEase(bannerEase)));
        }

        RectTransform titleRect = GetTextRect(bossIntroView.BossTitleText);
        if (titleRect != null)
        {
            activeSequence.Append(titleRect.DOScale(originalTitleScale, textPopDuration).SetEase(ToDotweenEase(textEase)));
        }

        RectTransform nameRect = GetTextRect(bossIntroView.BossNameText);
        if (nameRect != null)
        {
            activeSequence.Append(nameRect.DOScale(originalNameScale, textPopDuration).SetEase(ToDotweenEase(textEase)));
        }

        if (bossIntroView.BossImageContainer != null)
        {
            activeSequence.Append(
                bossIntroView.BossImageContainer
                    .DOAnchorPos(originalBossImagePosition, bossImageInDuration)
                    .SetEase(ToDotweenEase(bossImageEase)));
            activeSequence.Join(
                bossIntroView.BossImageContainer
                    .DOScale(originalBossImageScale, bossImageInDuration)
                    .SetEase(ToDotweenEase(bossImageEase)));
        }

        activeSequence.AppendCallback(StartCameraShake);
        activeSequence.AppendInterval(cameraShakeDuration);
        activeSequence.AppendInterval(GetDisplayDuration(introData));
        activeSequence.AppendCallback(() => bossIntroView.SetBossHealthVisible(true));

        if (bossIntroView.BossHealthFill != null)
        {
            activeSequence.Append(bossIntroView.BossHealthFill.DOFillAmount(1f, healthBarInDuration));
        }

        if (bossIntroView.RootCanvasGroup != null)
        {
            activeSequence.Append(bossIntroView.RootCanvasGroup.DOFade(0f, outroFadeDuration));
        }

        activeSequence.OnComplete(() => CompleteIntro(true));
    }

    private Ease ToDotweenEase(IntroEase ease)
    {
        switch (ease)
        {
            case IntroEase.OutQuad:
                return Ease.OutQuad;
            case IntroEase.OutBack:
                return Ease.OutBack;
            default:
                return Ease.Linear;
        }
    }
#endif

    private IEnumerator PlayFallbackSequence(BossIntroData introData)
    {
        yield return AnimateGraphicAlpha(bossIntroView.DarkOverlay, 0f, darkOverlayColor.a, overlayFadeDuration, IntroEase.Linear);
        yield return AnimateScale(bossIntroView.ComicBackground, bossIntroView.ComicBackground.localScale, originalComicBackgroundScale, backgroundInDuration, backgroundEase);

        yield return AnimateGraphicAlpha(bossIntroView.ImpactFlash, 0f, 1f, impactFlashDuration * 0.5f, IntroEase.OutQuad);
        yield return AnimateGraphicAlpha(bossIntroView.ImpactFlash, 1f, 0f, impactFlashDuration * 0.5f, IntroEase.OutQuad);

        yield return AnimateAnchoredPosition(bossIntroView.DiagonalBanner, bossIntroView.DiagonalBanner.anchoredPosition, originalBannerPosition, bannerInDuration, bannerEase);

        RectTransform titleRect = GetTextRect(bossIntroView.BossTitleText);
        yield return AnimateScale(titleRect, titleRect != null ? titleRect.localScale : Vector3.one, originalTitleScale, textPopDuration, textEase);

        RectTransform nameRect = GetTextRect(bossIntroView.BossNameText);
        yield return AnimateScale(nameRect, nameRect != null ? nameRect.localScale : Vector3.one, originalNameScale, textPopDuration, textEase);

        yield return AnimateBossImageEntry();
        yield return AnimateCameraShake();
        yield return WaitUnscaled(GetDisplayDuration(introData));

        bossIntroView.SetBossHealthVisible(true);
        yield return AnimateHealthFill(0f, 1f, healthBarInDuration);
        yield return AnimateCanvasGroupAlpha(bossIntroView.RootCanvasGroup, 1f, 0f, outroFadeDuration, IntroEase.Linear);

        activeCoroutine = null;
        CompleteIntro(true);
    }

    private IEnumerator AnimateBossImageEntry()
    {
        RectTransform imageContainer = bossIntroView.BossImageContainer;
        if (imageContainer == null)
        {
            yield break;
        }

        Vector2 fromPosition = imageContainer.anchoredPosition;
        Vector3 fromScale = imageContainer.localScale;
        float duration = Mathf.Max(0f, bossImageInDuration);
        if (duration <= 0f)
        {
            imageContainer.anchoredPosition = originalBossImagePosition;
            imageContainer.localScale = originalBossImageScale;
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = EvaluateEase(Mathf.Clamp01(elapsed / duration), bossImageEase);
            imageContainer.anchoredPosition = Vector2.LerpUnclamped(fromPosition, originalBossImagePosition, t);
            imageContainer.localScale = Vector3.LerpUnclamped(fromScale, originalBossImageScale, t);
            yield return null;
        }

        imageContainer.anchoredPosition = originalBossImagePosition;
        imageContainer.localScale = originalBossImageScale;
    }

    private IEnumerator AnimateCameraShake()
    {
        if (cameraShakeTarget == null || cameraShakeDuration <= 0f || cameraShakeStrength <= 0f)
        {
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < cameraShakeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float normalizedTime = Mathf.Clamp01(elapsed / cameraShakeDuration);
            float strength = cameraShakeStrength * (1f - normalizedTime);
            float sample = elapsed * cameraShakeFrequency;
            float x = (Mathf.PerlinNoise(sample, 0.17f) - 0.5f) * 2f * strength;
            float y = (Mathf.PerlinNoise(0.31f, sample) - 0.5f) * 2f * strength;

            cameraShakeTarget.localPosition = cameraShakeBaseLocalPosition + new Vector3(x, y, 0f);
            yield return null;
        }

        ResetCameraShakeTarget();
    }

    private IEnumerator AnimateGraphicAlpha(Graphic graphic, float from, float to, float duration, IntroEase ease)
    {
        if (graphic == null)
        {
            yield break;
        }

        if (duration <= 0f)
        {
            SetGraphicAlpha(graphic, to);
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = EvaluateEase(Mathf.Clamp01(elapsed / duration), ease);
            SetGraphicAlpha(graphic, Mathf.LerpUnclamped(from, to, t));
            yield return null;
        }

        SetGraphicAlpha(graphic, to);
    }

    private IEnumerator AnimateCanvasGroupAlpha(CanvasGroup canvasGroup, float from, float to, float duration, IntroEase ease)
    {
        if (canvasGroup == null)
        {
            yield break;
        }

        if (duration <= 0f)
        {
            canvasGroup.alpha = to;
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = EvaluateEase(Mathf.Clamp01(elapsed / duration), ease);
            canvasGroup.alpha = Mathf.LerpUnclamped(from, to, t);
            yield return null;
        }

        canvasGroup.alpha = to;
    }

    private IEnumerator AnimateHealthFill(float from, float to, float duration)
    {
        if (duration <= 0f)
        {
            bossIntroView.SetBossHealthFill(to);
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            bossIntroView.SetBossHealthFill(Mathf.Lerp(from, to, t));
            yield return null;
        }

        bossIntroView.SetBossHealthFill(to);
    }

    private IEnumerator AnimateAnchoredPosition(RectTransform rectTransform, Vector2 from, Vector2 to, float duration, IntroEase ease)
    {
        if (rectTransform == null)
        {
            yield break;
        }

        if (duration <= 0f)
        {
            rectTransform.anchoredPosition = to;
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = EvaluateEase(Mathf.Clamp01(elapsed / duration), ease);
            rectTransform.anchoredPosition = Vector2.LerpUnclamped(from, to, t);
            yield return null;
        }

        rectTransform.anchoredPosition = to;
    }

    private IEnumerator AnimateScale(RectTransform rectTransform, Vector3 from, Vector3 to, float duration, IntroEase ease)
    {
        if (rectTransform == null)
        {
            yield break;
        }

        if (duration <= 0f)
        {
            rectTransform.localScale = to;
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = EvaluateEase(Mathf.Clamp01(elapsed / duration), ease);
            rectTransform.localScale = Vector3.LerpUnclamped(from, to, t);
            yield return null;
        }

        rectTransform.localScale = to;
    }

    private IEnumerator WaitUnscaled(float duration)
    {
        float elapsed = 0f;
        duration = Mathf.Max(0f, duration);
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }
    }

    private void StartCameraShake()
    {
        if (cameraShakeCoroutine != null)
        {
            StopCoroutine(cameraShakeCoroutine);
        }

        cameraShakeCoroutine = StartCoroutine(AnimateCameraShake());
    }

    private void PlayIntroSound(BossIntroData introData)
    {
        if (introData == null || introData.TryGetIntroSoundId(out SoundId soundId) == false)
        {
            return;
        }

        audioService?.PlayImportant(soundId);
    }

    private void CompleteIntro(bool invokeCompletion)
    {
        if (isCleaningUp)
        {
            return;
        }

        isCleaningUp = true;

        StopActiveAnimations();
        RestoreFinalVisualState();

        Action callback = completionCallback;
        completionCallback = null;
        isPlaying = false;

        if (bossIntroView != null)
        {
            bossIntroView.Hide();
        }

        isCleaningUp = false;

        if (invokeCompletion)
        {
            callback?.Invoke();
        }
    }

    private void StopActiveAnimations()
    {
        if (activeCoroutine != null)
        {
            StopCoroutine(activeCoroutine);
            activeCoroutine = null;
        }

        if (cameraShakeCoroutine != null)
        {
            StopCoroutine(cameraShakeCoroutine);
            cameraShakeCoroutine = null;
        }

#if DOTWEEN || BOSS_INTRO_USE_DOTWEEN
        if (activeSequence != null)
        {
            activeSequence.Kill(false);
            activeSequence = null;
        }
#endif
    }

    private void RestoreFinalVisualState()
    {
        ResetCameraShakeTarget();

        if (bossIntroView == null)
        {
            return;
        }

        if (bossIntroView.RootCanvasGroup != null)
        {
            bossIntroView.RootCanvasGroup.alpha = 0f;
            bossIntroView.RootCanvasGroup.interactable = false;
        }

        if (bossIntroView.ComicBackground != null)
        {
            bossIntroView.ComicBackground.localScale = originalComicBackgroundScale;
        }

        if (bossIntroView.DiagonalBanner != null)
        {
            bossIntroView.DiagonalBanner.anchoredPosition = originalBannerPosition;
        }

        RectTransform titleRect = GetTextRect(bossIntroView.BossTitleText);
        if (titleRect != null)
        {
            titleRect.localScale = originalTitleScale;
        }

        RectTransform nameRect = GetTextRect(bossIntroView.BossNameText);
        if (nameRect != null)
        {
            nameRect.localScale = originalNameScale;
        }

        if (bossIntroView.BossImageContainer != null)
        {
            bossIntroView.BossImageContainer.anchoredPosition = originalBossImagePosition;
            bossIntroView.BossImageContainer.localScale = originalBossImageScale;
        }

        bossIntroView.SetImpactFlashAlpha(0f);
        bossIntroView.SetBossHealthVisible(false);
        bossIntroView.SetBossHealthFill(0f);
        bossIntroView.ClearBossSprite();
    }

    private void ResetCameraShakeTarget()
    {
        if (cameraShakeTarget != null)
        {
            cameraShakeTarget.localPosition = cameraShakeBaseLocalPosition;
        }
    }

    private void ResolveOptionalReferences()
    {
        if (bossIntroView == null)
        {
            bossIntroView = GetComponent<BossIntroView>();
        }

        if (bossIntroView == null)
        {
            return;
        }

        if (backgroundColorImage == null && bossIntroView.ComicBackground != null)
        {
            backgroundColorImage = FindChildImage(bossIntroView.ComicBackground, "MainColorPanel");
        }

        if (bannerColorImage == null && bossIntroView.DiagonalBanner != null)
        {
            bannerColorImage = bossIntroView.DiagonalBanner.GetComponent<Image>();
        }
    }

    private void CaptureInitialState()
    {
        if (capturedInitialState || bossIntroView == null)
        {
            return;
        }

        if (bossIntroView.ComicBackground != null)
        {
            originalComicBackgroundScale = bossIntroView.ComicBackground.localScale;
        }

        if (bossIntroView.DiagonalBanner != null)
        {
            originalBannerPosition = bossIntroView.DiagonalBanner.anchoredPosition;
        }

        RectTransform titleRect = GetTextRect(bossIntroView.BossTitleText);
        if (titleRect != null)
        {
            originalTitleScale = titleRect.localScale;
        }

        RectTransform nameRect = GetTextRect(bossIntroView.BossNameText);
        if (nameRect != null)
        {
            originalNameScale = nameRect.localScale;
        }

        if (bossIntroView.BossImageContainer != null)
        {
            originalBossImagePosition = bossIntroView.BossImageContainer.anchoredPosition;
            originalBossImageScale = bossIntroView.BossImageContainer.localScale;
        }

        if (cameraShakeTarget != null)
        {
            cameraShakeBaseLocalPosition = cameraShakeTarget.localPosition;
        }

        capturedInitialState = true;
    }

    private Image FindChildImage(RectTransform root, string childName)
    {
        Image[] images = root.GetComponentsInChildren<Image>(true);
        for (int i = 0; i < images.Length; i++)
        {
            if (images[i] != null && images[i].name == childName)
            {
                return images[i];
            }
        }

        return images.Length > 0 ? images[0] : null;
    }

    private RectTransform GetTextRect(TMP_Text text)
    {
        return text != null ? text.rectTransform : null;
    }

    private float GetDisplayDuration(BossIntroData introData)
    {
        if (introData != null && introData.DisplayDuration > 0f)
        {
            return introData.DisplayDuration;
        }

        return holdDuration;
    }

    private void SetGraphicColor(Graphic graphic, Color color, float alpha)
    {
        if (graphic == null)
        {
            return;
        }

        color.a = Mathf.Clamp01(alpha);
        graphic.color = color;
    }

    private void SetGraphicAlpha(Graphic graphic, float alpha)
    {
        if (graphic == null)
        {
            return;
        }

        Color color = graphic.color;
        color.a = Mathf.Clamp01(alpha);
        graphic.color = color;
    }

    private float EvaluateEase(float t, IntroEase ease)
    {
        switch (ease)
        {
            case IntroEase.OutQuad:
                return 1f - (1f - t) * (1f - t);
            case IntroEase.OutBack:
                const float c1 = 1.70158f;
                const float c3 = c1 + 1f;
                float shifted = t - 1f;
                return 1f + c3 * shifted * shifted * shifted + c1 * shifted * shifted;
            default:
                return t;
        }
    }

    private void WarnMissingView()
    {
        if (warnedMissingView)
        {
            return;
        }

        Debug.LogWarning($"{nameof(BossIntroDirector)} on {name} needs a BossIntroView reference.", this);
        warnedMissingView = true;
    }

    private void WarnFallbackTween()
    {
        if (warnedFallbackTween)
        {
            return;
        }

        Debug.LogWarning(
            $"{nameof(BossIntroDirector)} is using its fallback intro animation because DOTween is not available in this project. Import DOTween and define BOSS_INTRO_USE_DOTWEEN to use the DOTween Sequence path.",
            this);
        warnedFallbackTween = true;
    }

    private void OnDisable()
    {
        if (isCleaningUp)
        {
            return;
        }

        if (isPlaying || completionCallback != null)
        {
            CompleteIntro(true);
            return;
        }

        StopActiveAnimations();
        ResetCameraShakeTarget();
    }

    private void OnDestroy()
    {
        if (isPlaying || completionCallback != null)
        {
            CompleteIntro(true);
            return;
        }

        StopActiveAnimations();
        ResetCameraShakeTarget();
    }

    private void OnValidate()
    {
        overlayFadeDuration = Mathf.Max(0f, overlayFadeDuration);
        backgroundInDuration = Mathf.Max(0f, backgroundInDuration);
        impactFlashDuration = Mathf.Max(0f, impactFlashDuration);
        bannerInDuration = Mathf.Max(0f, bannerInDuration);
        textPopDuration = Mathf.Max(0f, textPopDuration);
        bossImageInDuration = Mathf.Max(0f, bossImageInDuration);
        holdDuration = Mathf.Max(0f, holdDuration);
        healthBarInDuration = Mathf.Max(0f, healthBarInDuration);
        outroFadeDuration = Mathf.Max(0f, outroFadeDuration);
        backgroundStartScale = Mathf.Max(0f, backgroundStartScale);
        titleStartScale = Mathf.Max(0f, titleStartScale);
        nameStartScale = Mathf.Max(0f, nameStartScale);
        bossImageStartScale = Mathf.Max(0f, bossImageStartScale);
        cameraShakeDuration = Mathf.Max(0f, cameraShakeDuration);
        cameraShakeStrength = Mathf.Max(0f, cameraShakeStrength);
        cameraShakeFrequency = Mathf.Max(1f, cameraShakeFrequency);
    }
}
