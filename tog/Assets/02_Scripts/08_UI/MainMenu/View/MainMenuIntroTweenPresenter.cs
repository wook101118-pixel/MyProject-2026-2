using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Plays a polished DOTween intro for the MainMenu center UI (CenterGlow, LogoImage,
/// LogoText and the MenuButtons group) and then a gentle, unscaled idle loop.
/// All references are wired explicitly through the inspector; nothing is searched for
/// or created at runtime. Original transform/colour state is captured once and restored
/// on disable so re-entering the scene never accumulates drift or duplicate tweens.
/// </summary>
[DisallowMultipleComponent]
public sealed class MainMenuIntroTweenPresenter : MonoBehaviour
{
    [Header("CenterGlow")]
    [SerializeField] private RectTransform centerGlowRect;
    [SerializeField] private Image centerGlowImage;

    [Header("LogoImage")]
    [SerializeField] private RectTransform logoImageRect;
    [SerializeField] private Image logoImage;

    [Header("LogoText (child of LogoImage)")]
    [SerializeField] private RectTransform logoTextRect;
    [SerializeField] private TMP_Text logoText;

    [Header("MenuButtons")]
    [SerializeField] private RectTransform menuButtonsRect;
    [SerializeField] private CanvasGroup menuButtonsGroup;
    [SerializeField] private RectTransform startButtonRect;
    [SerializeField] private RectTransform settingsButtonRect;
    [SerializeField] private RectTransform creditsButtonRect;
    [Tooltip("Optional. Animated like the other buttons when present; skipped when null.")]
    [SerializeField] private RectTransform quitButtonRect;

    [Header("Optional")]
    [SerializeField] private MainMenuView mainMenuView;

    [Header("Intro · CenterGlow")]
    [Min(0f)] [SerializeField] private float glowStartScale = 0.72f;
    [Min(0f)] [SerializeField] private float glowDuration = 0.65f;

    [Header("Intro · LogoImage")]
    [SerializeField] private float logoStartOffsetY = 135f;
    [Min(0f)] [SerializeField] private float logoStartScale = 0.75f;
    [SerializeField] private float logoStartRotationZ = -5f;
    [Min(0f)] [SerializeField] private float logoDuration = 0.8f;
    [Min(1f)] [SerializeField] private float logoBackOvershoot = 1.1f;

    [Header("Intro · LogoText")]
    [Min(0f)] [SerializeField] private float logoTextStartScale = 0.85f;
    [Min(0f)] [SerializeField] private float logoTextDuration = 0.4f;

    [Header("Intro · MenuButtons")]
    [SerializeField] private float menuStartOffsetY = -90f;
    [Min(0f)] [SerializeField] private float menuDuration = 0.6f;
    [Min(0f)] [SerializeField] private float buttonStartScale = 0.7f;
    [Min(0f)] [SerializeField] private float buttonPopDuration = 0.32f;
    [Min(0f)] [SerializeField] private float buttonStagger = 0.08f;
    [Min(1f)] [SerializeField] private float buttonBackOvershoot = 1.1f;

    [Header("Idle")]
    [Min(0f)] [SerializeField] private float glowBreathScale = 0.03f;     // rest *(1 ± value) -> 0.97 .. 1.03
    [Min(0.05f)] [SerializeField] private float glowBreathHalfPeriod = 1.6f;
    [SerializeField] private float logoFloatAmplitude = 5f;               // ± px around rest position
    [Min(0.05f)] [SerializeField] private float logoFloatHalfPeriod = 1.4f;

    private bool hasCaptured;
    private bool referencesValid;
    private bool warnedMissingReferences;

    private Vector3 glowOriginalScale;
    private float glowOriginalAlpha;

    private Vector2 logoOriginalPos;
    private Vector3 logoOriginalScale;
    private Quaternion logoOriginalRotation;
    private float logoOriginalAlpha;

    private Vector3 logoTextOriginalScale;
    private float logoTextOriginalAlpha;

    private Vector2 menuOriginalPos;
    private float menuGroupOriginalAlpha;
    private bool menuGroupOriginalInteractable;
    private bool menuGroupOriginalBlocksRaycasts;

    private Vector3 startButtonOriginalScale;
    private Vector3 settingsButtonOriginalScale;
    private Vector3 creditsButtonOriginalScale;
    private Vector3 quitButtonOriginalScale;

    private Sequence introSequence;
    private Sequence glowIdleSequence;
    private Sequence logoIdleSequence;

    private void Awake()
    {
        EnsureCaptured();
    }

    private void OnEnable()
    {
        if (!EnsureCaptured())
        {
            return;
        }

        KillAllTweens();
        ApplyIntroStartState();
        PlayIntro();
    }

    private void OnDisable()
    {
        KillAllTweens();
        RestoreOriginalState();
    }

    private void OnDestroy()
    {
        KillAllTweens();
    }

    /// <summary>Captures the authored state exactly once. Returns false when references are missing.</summary>
    private bool EnsureCaptured()
    {
        if (hasCaptured)
        {
            return referencesValid;
        }

        referencesValid = ValidateReferences();
        hasCaptured = true; // never retry capture; a warning has already been emitted when invalid
        if (!referencesValid)
        {
            return false;
        }

        glowOriginalScale = centerGlowRect.localScale;
        glowOriginalAlpha = centerGlowImage.color.a;

        logoOriginalPos = logoImageRect.anchoredPosition;
        logoOriginalScale = logoImageRect.localScale;
        logoOriginalRotation = logoImageRect.localRotation;
        logoOriginalAlpha = logoImage.color.a;

        logoTextOriginalScale = logoTextRect.localScale;
        logoTextOriginalAlpha = logoText.color.a;

        menuOriginalPos = menuButtonsRect.anchoredPosition;
        menuGroupOriginalAlpha = menuButtonsGroup.alpha;
        menuGroupOriginalInteractable = menuButtonsGroup.interactable;
        menuGroupOriginalBlocksRaycasts = menuButtonsGroup.blocksRaycasts;

        startButtonOriginalScale = startButtonRect.localScale;
        settingsButtonOriginalScale = settingsButtonRect.localScale;
        creditsButtonOriginalScale = creditsButtonRect.localScale;
        if (quitButtonRect != null)
        {
            quitButtonOriginalScale = quitButtonRect.localScale;
        }

        return true;
    }

    private bool ValidateReferences()
    {
        bool valid = centerGlowRect != null && centerGlowImage != null
            && logoImageRect != null && logoImage != null
            && logoTextRect != null && logoText != null
            && menuButtonsRect != null && menuButtonsGroup != null
            && startButtonRect != null && settingsButtonRect != null && creditsButtonRect != null;

        if (!valid && !warnedMissingReferences)
        {
            Debug.LogWarning(
                $"{nameof(MainMenuIntroTweenPresenter)} on '{name}' is missing one or more serialized references; the intro animation is skipped.",
                this);
            warnedMissingReferences = true;
        }

        return valid;
    }

    /// <summary>Snaps every animated element to its pre-intro starting pose.</summary>
    private void ApplyIntroStartState()
    {
        centerGlowRect.localScale = glowOriginalScale * glowStartScale;
        SetGraphicAlpha(centerGlowImage, 0f);

        logoImageRect.anchoredPosition = logoOriginalPos + new Vector2(0f, logoStartOffsetY);
        logoImageRect.localScale = logoOriginalScale * logoStartScale;
        logoImageRect.localRotation = logoOriginalRotation * Quaternion.Euler(0f, 0f, logoStartRotationZ);
        SetGraphicAlpha(logoImage, 0f);

        logoTextRect.localScale = logoTextOriginalScale * logoTextStartScale;
        SetGraphicAlpha(logoText, 0f);

        menuButtonsRect.anchoredPosition = menuOriginalPos + new Vector2(0f, menuStartOffsetY);
        menuButtonsGroup.alpha = 0f;
        menuButtonsGroup.interactable = false;
        menuButtonsGroup.blocksRaycasts = false;

        startButtonRect.localScale = startButtonOriginalScale * buttonStartScale;
        settingsButtonRect.localScale = settingsButtonOriginalScale * buttonStartScale;
        creditsButtonRect.localScale = creditsButtonOriginalScale * buttonStartScale;
        if (quitButtonRect != null)
        {
            quitButtonRect.localScale = quitButtonOriginalScale * buttonStartScale;
        }
    }

    private void PlayIntro()
    {
        introSequence = DOTween.Sequence().SetUpdate(true);

        // CenterGlow softly blooms in to its authored scale/alpha.
        introSequence.Append(centerGlowRect.DOScale(glowOriginalScale, glowDuration).SetEase(Ease.OutCubic));
        introSequence.Join(centerGlowImage.DOFade(glowOriginalAlpha, glowDuration).SetEase(Ease.OutCubic));

        // LogoImage drops into place with a restrained back ease while fading in and untilting.
        float logoStart = glowDuration * 0.28f;
        introSequence.Insert(logoStart, logoImageRect.DOAnchorPos(logoOriginalPos, logoDuration).SetEase(Ease.OutBack, logoBackOvershoot));
        introSequence.Insert(logoStart, logoImageRect.DOScale(logoOriginalScale, logoDuration).SetEase(Ease.OutBack, logoBackOvershoot));
        introSequence.Insert(logoStart, logoImageRect.DOLocalRotateQuaternion(logoOriginalRotation, logoDuration).SetEase(Ease.OutCubic));
        introSequence.Insert(logoStart, logoImage.DOFade(logoOriginalAlpha, logoDuration * 0.7f).SetEase(Ease.OutCubic));

        // LogoText pops only after the parent logo has mostly settled, so the motions do not pile up.
        float textStart = logoStart + logoDuration * 0.55f;
        introSequence.Insert(textStart, logoTextRect.DOScale(logoTextOriginalScale, logoTextDuration).SetEase(Ease.OutBack, logoBackOvershoot));
        introSequence.Insert(textStart, logoText.DOFade(logoTextOriginalAlpha, logoTextDuration).SetEase(Ease.OutCubic));

        // MenuButtons rise + fade in as a group...
        float menuStart = logoStart + logoDuration * 0.35f;
        introSequence.Insert(menuStart, menuButtonsRect.DOAnchorPos(menuOriginalPos, menuDuration).SetEase(Ease.OutCubic));
        introSequence.Insert(menuStart, menuButtonsGroup.DOFade(menuGroupOriginalAlpha, menuDuration).SetEase(Ease.OutCubic));

        // ...while each button scale-pops in a staggered order. Position is owned by the layout group.
        float buttonStart = menuStart + menuDuration * 0.2f;
        introSequence.Insert(buttonStart, startButtonRect.DOScale(startButtonOriginalScale, buttonPopDuration).SetEase(Ease.OutBack, buttonBackOvershoot));
        introSequence.Insert(buttonStart + buttonStagger, settingsButtonRect.DOScale(settingsButtonOriginalScale, buttonPopDuration).SetEase(Ease.OutBack, buttonBackOvershoot));
        introSequence.Insert(buttonStart + buttonStagger * 2f, creditsButtonRect.DOScale(creditsButtonOriginalScale, buttonPopDuration).SetEase(Ease.OutBack, buttonBackOvershoot));
        if (quitButtonRect != null)
        {
            introSequence.Insert(buttonStart + buttonStagger * 3f, quitButtonRect.DOScale(quitButtonOriginalScale, buttonPopDuration).SetEase(Ease.OutBack, buttonBackOvershoot));
        }

        introSequence.OnComplete(HandleIntroComplete);
    }

    private void HandleIntroComplete()
    {
        introSequence = null;

        // Back eases overshoot, so snap to the exact authored pose to keep final layout pixel-correct.
        logoImageRect.anchoredPosition = logoOriginalPos;
        logoImageRect.localScale = logoOriginalScale;
        logoImageRect.localRotation = logoOriginalRotation;
        logoTextRect.localScale = logoTextOriginalScale;
        menuButtonsRect.anchoredPosition = menuOriginalPos;
        startButtonRect.localScale = startButtonOriginalScale;
        settingsButtonRect.localScale = settingsButtonOriginalScale;
        creditsButtonRect.localScale = creditsButtonOriginalScale;
        if (quitButtonRect != null)
        {
            quitButtonRect.localScale = quitButtonOriginalScale;
        }

        // Restore interaction, then hand selection back to the existing MainMenuView flow.
        menuButtonsGroup.alpha = menuGroupOriginalAlpha;
        menuButtonsGroup.interactable = menuGroupOriginalInteractable;
        menuButtonsGroup.blocksRaycasts = menuGroupOriginalBlocksRaycasts;
        if (mainMenuView != null)
        {
            mainMenuView.SelectStartButton();
        }

        StartIdleLoops();
    }

    private void StartIdleLoops()
    {
        // CenterGlow breathes symmetrically around its rest scale (0.97 .. 1.03) with no snap.
        glowIdleSequence = DOTween.Sequence().SetUpdate(true).SetLoops(-1, LoopType.Restart);
        glowIdleSequence.Append(centerGlowRect.DOScale(glowOriginalScale * (1f + glowBreathScale), glowBreathHalfPeriod).SetEase(Ease.InOutSine));
        glowIdleSequence.Append(centerGlowRect.DOScale(glowOriginalScale * (1f - glowBreathScale), glowBreathHalfPeriod * 2f).SetEase(Ease.InOutSine));
        glowIdleSequence.Append(centerGlowRect.DOScale(glowOriginalScale, glowBreathHalfPeriod).SetEase(Ease.InOutSine));

        // LogoImage floats gently on Y around its rest position with no snap or rotation.
        float restY = logoOriginalPos.y;
        logoIdleSequence = DOTween.Sequence().SetUpdate(true).SetLoops(-1, LoopType.Restart);
        logoIdleSequence.Append(logoImageRect.DOAnchorPosY(restY + logoFloatAmplitude, logoFloatHalfPeriod).SetEase(Ease.InOutSine));
        logoIdleSequence.Append(logoImageRect.DOAnchorPosY(restY - logoFloatAmplitude, logoFloatHalfPeriod * 2f).SetEase(Ease.InOutSine));
        logoIdleSequence.Append(logoImageRect.DOAnchorPosY(restY, logoFloatHalfPeriod).SetEase(Ease.InOutSine));
    }

    private void RestoreOriginalState()
    {
        if (!hasCaptured || !referencesValid)
        {
            return;
        }

        centerGlowRect.localScale = glowOriginalScale;
        SetGraphicAlpha(centerGlowImage, glowOriginalAlpha);

        logoImageRect.anchoredPosition = logoOriginalPos;
        logoImageRect.localScale = logoOriginalScale;
        logoImageRect.localRotation = logoOriginalRotation;
        SetGraphicAlpha(logoImage, logoOriginalAlpha);

        logoTextRect.localScale = logoTextOriginalScale;
        SetGraphicAlpha(logoText, logoTextOriginalAlpha);

        menuButtonsRect.anchoredPosition = menuOriginalPos;
        menuButtonsGroup.alpha = menuGroupOriginalAlpha;
        menuButtonsGroup.interactable = menuGroupOriginalInteractable;
        menuButtonsGroup.blocksRaycasts = menuGroupOriginalBlocksRaycasts;

        startButtonRect.localScale = startButtonOriginalScale;
        settingsButtonRect.localScale = settingsButtonOriginalScale;
        creditsButtonRect.localScale = creditsButtonOriginalScale;
        if (quitButtonRect != null)
        {
            quitButtonRect.localScale = quitButtonOriginalScale;
        }
    }

    private void KillAllTweens()
    {
        KillSequence(ref introSequence);
        KillSequence(ref glowIdleSequence);
        KillSequence(ref logoIdleSequence);
    }

    private static void KillSequence(ref Sequence sequence)
    {
        if (sequence != null && sequence.IsActive())
        {
            sequence.Kill();
        }

        sequence = null;
    }

    private static void SetGraphicAlpha(Graphic graphic, float alpha)
    {
        Color color = graphic.color;
        color.a = alpha;
        graphic.color = color;
    }
}
