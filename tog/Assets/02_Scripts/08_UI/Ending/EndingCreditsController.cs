using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[System.Serializable]
public sealed class CreditPhotoEntry
{
    public Image image;
    public string anchorText;
    [Min(1)] public int anchorOccurrence = 1;
    public Vector2 displaySize = new Vector2(320f, 180f);
    public float verticalOffset;
}

[DisallowMultipleComponent]
public sealed class EndingCreditsController : MonoBehaviour
{
    public const string DefaultCreditsTemplate = @"THE END


모든 전투가 끝났습니다.

수많은 적의 공격 속에서도
왕국은 끝까지 살아남았습니다.

이 승리는
당신의 선택과 용기로 만들어졌습니다.


{GAME_TITLE}


A GAME BY

{DEVELOPER_NAME}


한 명의 개발자가
기획부터 완성까지 제작한 게임입니다.



CREATIVE LEADERSHIP
크리에이티브 총괄

GAME DIRECTOR
게임 총괄 및 연출

CREATIVE DIRECTOR
게임 콘셉트 및 창작 방향

PROJECT LEAD
프로젝트 총괄

PRODUCER
제작 및 프로젝트 관리

PRODUCTION MANAGEMENT
개발 일정 및 제작 관리

{DEVELOPER_NAME}



GAME DESIGN
게임 디자인

CORE GAMEPLAY DESIGN
핵심 게임플레이 설계

TOWER DEFENSE DESIGN
타워 디펜스 시스템 설계

COMBAT DESIGN
전투 시스템 설계

TOWER DESIGN
타워 시스템 설계

ENEMY DESIGN
적 시스템 설계

BOSS DESIGN
보스 전투 설계

WAVE DESIGN
웨이브 시스템 설계

LEVEL DESIGN
레벨 디자인

DIFFICULTY DESIGN
난이도 설계

PROGRESSION DESIGN
게임 진행 구조 설계

ECONOMY DESIGN
재화 및 비용 설계

BALANCE DESIGN
게임 밸런스 조정

PLAYER EXPERIENCE DESIGN
플레이어 경험 설계

{DEVELOPER_NAME}



PROGRAMMING
프로그래밍

LEAD PROGRAMMER
수석 프로그래머

GAMEPLAY PROGRAMMING
게임플레이 프로그래밍

UNITY ENGINEERING
Unity 엔진 개발

C# PROGRAMMING
C# 프로그래밍

GAME ARCHITECTURE
게임 구조 및 시스템 설계

TOWER SYSTEM PROGRAMMING
타워 설치 및 성장 시스템 개발

TARGETING SYSTEM PROGRAMMING
타겟 탐색 시스템 개발

PROJECTILE SYSTEM PROGRAMMING
투사체 시스템 개발

ENEMY SYSTEM PROGRAMMING
적 이동 및 전투 시스템 개발

BOSS SYSTEM PROGRAMMING
보스 전투 시스템 개발

BARRACKS SYSTEM PROGRAMMING
병영 및 병사 시스템 개발

WIZARD SYSTEM PROGRAMMING
마법사 전투 시스템 개발

DAMAGE SYSTEM PROGRAMMING
피해 처리 시스템 개발

STATUS EFFECT PROGRAMMING
상태 효과 시스템 개발

WAVE SYSTEM PROGRAMMING
웨이브 진행 시스템 개발

SPAWN SYSTEM PROGRAMMING
적 생성 시스템 개발

ANIMATION PROGRAMMING
애니메이션 시스템 연동

USER INTERFACE PROGRAMMING
UI 시스템 개발

INPUT SYSTEM PROGRAMMING
입력 시스템 개발

CAMERA PROGRAMMING
카메라 시스템 개발

AUDIO PROGRAMMING
오디오 시스템 개발

OBJECT POOLING
오브젝트 풀링 시스템 개발

PERFORMANCE OPTIMIZATION
성능 최적화

EDITOR TOOLS
개발 및 검증 도구 제작

DEBUGGING
디버깅 및 오류 수정

{DEVELOPER_NAME}



WORLD & LEVEL
월드 및 레벨 제작

MAP DESIGN
맵 디자인

PATH DESIGN
적 이동 경로 설계

TOWER PLACEMENT DESIGN
타워 설치 구역 설계

SPAWN POINT DESIGN
적 출현 지점 구성

STAGE COMPOSITION
스테이지 구성

BOSS ENCOUNTER DESIGN
보스 등장 및 전투 구성

SCENE ASSEMBLY
게임 장면 제작

{DEVELOPER_NAME}



ART DIRECTION
아트 디렉션

VISUAL DIRECTION
게임 비주얼 연출

UI DESIGN
사용자 인터페이스 디자인

UX DESIGN
사용자 경험 디자인

ICON COMPOSITION
아이콘 구성 및 적용

ANIMATION DIRECTION
애니메이션 연출

VISUAL EFFECTS
시각 효과 구성

PARTICLE EFFECTS
파티클 효과 구성

LIGHTING
조명 연출

MATERIAL SETUP
머티리얼 구성

ASSET SELECTION
게임 에셋 선정

ASSET CUSTOMIZATION
에셋 수정 및 조정

ASSET INTEGRATION
게임 에셋 적용 및 최적화

{DEVELOPER_NAME}



AUDIO DIRECTION
사운드 디렉션

MUSIC SELECTION
배경음악 선정 및 적용

SOUND EFFECT SELECTION
효과음 선정

AUDIO EDITING
오디오 편집

AUDIO IMPLEMENTATION
게임 사운드 적용

AUDIO MIXING
사운드 밸런스 조정

{DEVELOPER_NAME}



WRITING
글 및 텍스트 작성

WORLD BUILDING
세계관 구성

STORY CONCEPT
스토리 구상

UI TEXT
UI 문구 작성

TUTORIAL TEXT
튜토리얼 문구 작성

ENDING DIRECTION
엔딩 연출

CREDITS DESIGN
엔딩 크레딧 제작

{DEVELOPER_NAME}



QUALITY ASSURANCE
품질 검수

GAMEPLAY TESTING
게임플레이 테스트

SYSTEM TESTING
시스템 테스트

BALANCE TESTING
밸런스 테스트

REGRESSION TESTING
기능 회귀 테스트

BUG TRACKING
버그 추적 및 수정

PERFORMANCE TESTING
성능 테스트

FINAL REVIEW
최종 검수

{DEVELOPER_NAME}



TECHNICAL PRODUCTION
기술 제작 관리

PROJECT ORGANIZATION
프로젝트 구조 및 파일 관리

VERSION CONTROL
버전 관리

DATA MANAGEMENT
게임 데이터 관리

BUILD MANAGEMENT
게임 빌드 관리

DOCUMENTATION
개발 문서 작성

RELEASE PREPARATION
출시 준비

{DEVELOPER_NAME}



SPECIAL THANKS
특별히 감사드립니다

게임을 플레이해 주신 모든 분들

개발 과정에서 응원해 준
가족과 친구들

소중한 의견을 전해 준
테스트 플레이어 여러분

Unity 개발자 커뮤니티

그리고

수많은 오류와 실패 속에서도
끝까지 포기하지 않은
나 자신에게



ORIGINAL CONCEPT BY
{DEVELOPER_NAME}

DESIGNED BY
{DEVELOPER_NAME}

PROGRAMMED BY
{DEVELOPER_NAME}

DIRECTED BY
{DEVELOPER_NAME}

PRODUCED BY
{DEVELOPER_NAME}



MADE WITH UNITY


MADE BY ONE DEVELOPER

한 사람의 아이디어와 노력으로
이 게임을 완성했습니다.



{GAME_TITLE}


플레이해 주셔서
진심으로 감사합니다.

여러분의 플레이가
이 세계의 이야기를 완성했습니다.


THANK YOU FOR PLAYING
";

    private const float EntryPadding = 48f;
    private const float ExitPadding = 12f;
    private const float ViewportEdgePadding = 24f;
    private static readonly Vector2 DefaultPhotoSize = new Vector2(320f, 180f);

    [Header("References")]
    [SerializeField] private RectTransform creditsViewport;
    [SerializeField] private RectTransform creditsContent;
    [SerializeField] private TMP_Text creditsText;
    [SerializeField] private RectTransform creditImagesRoot;
    [SerializeField] private CanvasGroup endActions;
    [SerializeField] private Button mainMenuButton;
    [SerializeField] private SceneTransitionService sceneTransitionService;
    [SerializeField] private GameAudioService audioService;

    [Header("Audio")]
    [Tooltip("Scene-entry fade-in for the ending BGM. Starts at volume 0 and ramps to the target.")]
    [Min(0f)]
    [SerializeField] private float bgmFadeInDuration = 2.5f;
    [SerializeField] private float bgmFadeOutDuration = 1.5f;

    [Header("Credits")]
    [SerializeField] private string gameTitle = "타워 오브 가디언즈";
    [SerializeField] private string developerName = "개발자 이름";
    [TextArea(20, 80)]
    [SerializeField] private string creditsTemplate = DefaultCreditsTemplate;

    [Header("Credit Photos")]
    [SerializeField] private List<CreditPhotoEntry> creditPhotos = new List<CreditPhotoEntry>();
    [Min(1f)]
    [SerializeField] private float centerTextWidth = 760f;
    [Min(0f)]
    [SerializeField] private float photoGap = 70f;

    [Header("Developer Name Highlight")]
    [SerializeField] private Color nameHighlightColor = new Color(1f, 0.92f, 0.25f, 0.75f);
    [SerializeField] private Color highlightedNameTextColor = Color.black;

    [Header("Timing")]
    [Min(0f)]
    [SerializeField] private float initialDelay = 2f;
    [Min(1f)]
    [SerializeField] private float scrollSpeed = 45f;
    [Min(0f)]
    [SerializeField] private float endHoldDuration = 2f;
    [Min(0f)]
    [SerializeField] private float endActionsFadeDuration = 1f;

    private Coroutine creditsRoutine;
    private float startY;
    private float endY;
    private float creditsHeight;
    private bool isInitialized;
    private bool hasReachedEnd;
    private bool isRecalculatingLayout;
    private readonly HashSet<int> warnedPhotoAnchors = new HashSet<int>();

    public bool IsInitialized => isInitialized;
    public bool HasReachedEnd => hasReachedEnd;
    public float StartY => startY;
    public float EndY => endY;
    public float CreditsHeight => creditsHeight;
    public float CurrentY => creditsContent == null ? 0f : creditsContent.anchoredPosition.y;
    public float ScrollSpeed => scrollSpeed;
    public bool AreEndActionsVisible => endActions != null && endActions.alpha >= 0.999f && endActions.interactable;

    private void OnEnable()
    {
        ResetRuntimeState();
        SubscribeToMainMenuButton();
        ValidateInspectorReferences();

        if (audioService != null)
        {
            audioService.PlayBGM(SoundId.EndingBGM, bgmFadeInDuration);
        }

        if (HasScrollingReferences())
        {
            creditsRoutine = StartCoroutine(PlayCredits());
        }
    }

    private void OnDisable()
    {
        if (creditsRoutine != null)
        {
            StopCoroutine(creditsRoutine);
            creditsRoutine = null;
        }

        if (mainMenuButton != null)
        {
            mainMenuButton.onClick.RemoveListener(LoadMainMenu);
        }

        if (audioService != null)
        {
            audioService.StopBGM(bgmFadeOutDuration);
        }
    }

    private void Update()
    {
        // ESC exits the ending at any point, returning to the MainMenu like the end button.
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
        {
            LoadMainMenu();
        }
    }

    private IEnumerator PlayCredits()
    {
        yield return null;
        RecalculateLayout(0f);

        float elapsed = 0f;
        while (elapsed < initialDelay)
        {
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        while (creditsContent.anchoredPosition.y < endY)
        {
            Vector2 position = creditsContent.anchoredPosition;
            position.y = Mathf.MoveTowards(position.y, endY, scrollSpeed * Time.unscaledDeltaTime);
            creditsContent.anchoredPosition = position;
            yield return null;
        }

        hasReachedEnd = true;
        elapsed = 0f;
        while (elapsed < endHoldDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        yield return FadeInEndActions();
        creditsRoutine = null;
    }

    private IEnumerator FadeInEndActions()
    {
        if (endActions == null)
        {
            yield break;
        }

        float duration = Mathf.Max(0f, endActionsFadeDuration);
        if (duration <= 0f)
        {
            SetEndActionsState(1f, true);
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            endActions.alpha = Mathf.Clamp01(elapsed / duration);
            yield return null;
        }

        SetEndActionsState(1f, true);
    }

    private void RecalculateLayout(float normalizedProgress)
    {
        if (isRecalculatingLayout || HasScrollingReferences() == false)
        {
            return;
        }

        isRecalculatingLayout = true;
        try
        {
            string title = string.IsNullOrWhiteSpace(gameTitle) ? "타워 오브 가디언즈" : gameTitle.Trim();
            string developer = string.IsNullOrWhiteSpace(developerName) ? "개발자 이름" : developerName.Trim();
            string source = string.IsNullOrEmpty(creditsTemplate) ? DefaultCreditsTemplate : creditsTemplate;
            creditsText.text = CreateStyledCredits(source, title, developer);

            float layoutScale = ApplyResponsiveHorizontalLayout();
            Canvas.ForceUpdateCanvases();
            float availableWidth = Mathf.Max(1f, creditsText.rectTransform.rect.width);
            creditsHeight = Mathf.Ceil(creditsText.GetPreferredValues(creditsText.text, availableWidth, 0f).y);
            creditsContent.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, creditsHeight);
            Canvas.ForceUpdateCanvases();
            creditsText.ForceMeshUpdate(true, true);
            LayoutCreditPhotos(layoutScale);

            startY = creditsViewport.rect.yMin - EntryPadding;
            endY = creditsViewport.rect.yMax + creditsHeight + ExitPadding;

            Vector2 position = creditsContent.anchoredPosition;
            position.x = 0f;
            position.y = hasReachedEnd ? endY : Mathf.Lerp(startY, endY, Mathf.Clamp01(normalizedProgress));
            creditsContent.anchoredPosition = position;
            isInitialized = true;
        }
        finally
        {
            isRecalculatingLayout = false;
        }
    }

    private void OnRectTransformDimensionsChange()
    {
        if (Application.isPlaying == false || isInitialized == false || isRecalculatingLayout)
        {
            return;
        }

        float progress = Mathf.InverseLerp(startY, endY, CurrentY);
        RecalculateLayout(progress);
    }

    private string CreateStyledCredits(string template, string title, string developer)
    {
        string normalized = template
            .Replace("\r\n", "\n")
            .Replace('\r', '\n');

        string[] lines = normalized.Split('\n');
        string highlightTag = CreateDeveloperHighlightTag(developer);
        StringBuilder builder = new StringBuilder(normalized.Length * 2);
        for (int index = 0; index < lines.Length; index++)
        {
            string sourceLine = lines[index].Trim();
            if (sourceLine.Length > 0)
            {
                bool containsDeveloperPlaceholder = sourceLine.Contains("{DEVELOPER_NAME}");
                string resolvedLine = sourceLine
                    .Replace("{GAME_TITLE}", title)
                    .Replace("{DEVELOPER_NAME}", developer);
                string styledLine = EscapeRichText(sourceLine)
                    .Replace("{GAME_TITLE}", EscapeRichText(title))
                    .Replace("{DEVELOPER_NAME}", highlightTag);

                if (resolvedLine == "THE END" || resolvedLine == "THANK YOU FOR PLAYING")
                {
                    builder.Append("<size=76><b>").Append(styledLine).Append("</b></size>");
                }
                else if (resolvedLine == title)
                {
                    builder.Append("<size=58><b>").Append(styledLine).Append("</b></size>");
                }
                else if (containsDeveloperPlaceholder && sourceLine == "{DEVELOPER_NAME}")
                {
                    builder.Append("<size=40>").Append(styledLine).Append("</size>");
                }
                else if (IsUppercaseHeading(resolvedLine))
                {
                    builder.Append("<size=32><b>").Append(styledLine).Append("</b></size>");
                }
                else
                {
                    builder.Append("<size=27>").Append(styledLine).Append("</size>");
                }
            }

            if (index < lines.Length - 1)
            {
                builder.Append('\n');
            }
        }

        return builder.ToString();
    }

    private string CreateDeveloperHighlightTag(string developer)
    {
        string markColor = ColorUtility.ToHtmlStringRGBA(nameHighlightColor);
        string textColor = ColorUtility.ToHtmlStringRGBA(highlightedNameTextColor);
        return $"<mark=#{markColor}><color=#{textColor}><b>{EscapeRichText(developer)}</b></color></mark>";
    }

    private float ApplyResponsiveHorizontalLayout()
    {
        float viewportWidth = Mathf.Max(1f, creditsViewport.rect.width);
        float desiredTextWidth = Mathf.Max(1f, centerTextWidth);
        float widestPhoto = 0f;
        bool hasPhotoSlot = false;

        if (creditPhotos != null)
        {
            for (int index = 0; index < creditPhotos.Count; index++)
            {
                CreditPhotoEntry entry = creditPhotos[index];
                if (entry == null || entry.image == null || string.IsNullOrWhiteSpace(entry.anchorText))
                {
                    continue;
                }

                hasPhotoSlot = true;
                widestPhoto = Mathf.Max(widestPhoto, GetUsablePhotoSize(entry).x);
            }
        }

        float requiredWidth = desiredTextWidth + (ViewportEdgePadding * 2f);
        if (hasPhotoSlot)
        {
            requiredWidth += (Mathf.Max(0f, photoGap) + widestPhoto) * 2f;
        }

        float layoutScale = Mathf.Min(1f, viewportWidth / Mathf.Max(1f, requiredWidth));
        float textWidth = Mathf.Min(viewportWidth, desiredTextWidth * layoutScale);
        RectTransform textRect = creditsText.rectTransform;
        textRect.anchorMin = new Vector2(0.5f, 0f);
        textRect.anchorMax = new Vector2(0.5f, 1f);
        textRect.pivot = new Vector2(0.5f, 0.5f);
        textRect.anchoredPosition = Vector2.zero;
        textRect.sizeDelta = new Vector2(textWidth, 0f);

        creditImagesRoot.anchorMin = Vector2.zero;
        creditImagesRoot.anchorMax = Vector2.one;
        creditImagesRoot.pivot = new Vector2(0.5f, 0.5f);
        creditImagesRoot.anchoredPosition = Vector2.zero;
        creditImagesRoot.sizeDelta = Vector2.zero;
        return layoutScale;
    }

    private void LayoutCreditPhotos(float layoutScale)
    {
        if (creditPhotos == null || creditPhotos.Count == 0)
        {
            return;
        }

        TMP_TextInfo textInfo = creditsText.textInfo;
        string renderedCharacters = CreateRenderedCharacterString(textInfo);
        float viewportWidth = Mathf.Max(1f, creditsViewport.rect.width);
        float textWidth = creditsText.rectTransform.rect.width;
        float scaledGap = Mathf.Max(0f, photoGap) * layoutScale;
        float sideWidth = Mathf.Max(0f, ((viewportWidth - textWidth) * 0.5f) - scaledGap - (ViewportEdgePadding * layoutScale));

        for (int index = 0; index < creditPhotos.Count; index++)
        {
            CreditPhotoEntry entry = creditPhotos[index];
            if (entry == null || entry.image == null || string.IsNullOrWhiteSpace(entry.anchorText))
            {
                continue;
            }

            Image image = entry.image;
            image.preserveAspect = true;
            image.raycastTarget = false;
            image.enabled = image.sprite != null;

            int characterIndex = FindAnchorCharacterIndex(renderedCharacters, entry.anchorText.Trim(), Mathf.Max(1, entry.anchorOccurrence));
            if (characterIndex < 0 || characterIndex >= textInfo.characterCount)
            {
                image.enabled = false;
                WarnMissingPhotoAnchorOnce(index, entry);
                continue;
            }

            int lineNumber = textInfo.characterInfo[characterIndex].lineNumber;
            if (lineNumber < 0 || lineNumber >= textInfo.lineCount)
            {
                image.enabled = false;
                WarnMissingPhotoAnchorOnce(index, entry);
                continue;
            }

            Vector2 desiredSize = GetUsablePhotoSize(entry) * layoutScale;
            float additionalScale = desiredSize.x <= 0f ? 1f : Mathf.Min(1f, sideWidth / desiredSize.x);
            Vector2 finalSize = desiredSize * additionalScale;
            RectTransform imageRect = image.rectTransform;
            imageRect.anchorMin = new Vector2(0.5f, 0.5f);
            imageRect.anchorMax = new Vector2(0.5f, 0.5f);
            imageRect.pivot = new Vector2(0.5f, 0.5f);
            imageRect.localScale = Vector3.one;
            imageRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, finalSize.x);
            imageRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, finalSize.y);

            TMP_LineInfo line = textInfo.lineInfo[lineNumber];
            float lineCenterY = (line.ascender + line.descender) * 0.5f;
            Vector3 worldLineCenter = creditsText.rectTransform.TransformPoint(new Vector3(0f, lineCenterY, 0f));
            float rootLocalY = creditImagesRoot.InverseTransformPoint(worldLineCenter).y + entry.verticalOffset;
            float horizontalOffset = (textWidth * 0.5f) + scaledGap + (finalSize.x * 0.5f);
            float side = index % 2 == 0 ? -1f : 1f;
            imageRect.anchoredPosition = new Vector2(horizontalOffset * side, rootLocalY);
        }
    }

    private static Vector2 GetUsablePhotoSize(CreditPhotoEntry entry)
    {
        float width = entry.displaySize.x > 0f ? entry.displaySize.x : DefaultPhotoSize.x;
        float height = entry.displaySize.y > 0f ? entry.displaySize.y : DefaultPhotoSize.y;
        return new Vector2(width, height);
    }

    private static string CreateRenderedCharacterString(TMP_TextInfo textInfo)
    {
        StringBuilder rendered = new StringBuilder(textInfo.characterCount);
        for (int index = 0; index < textInfo.characterCount; index++)
        {
            rendered.Append(textInfo.characterInfo[index].character);
        }

        return rendered.ToString();
    }

    private static int FindAnchorCharacterIndex(string renderedCharacters, string anchorText, int occurrence)
    {
        int searchStart = 0;
        for (int matchIndex = 1; matchIndex <= occurrence; matchIndex++)
        {
            int found = renderedCharacters.IndexOf(anchorText, searchStart, System.StringComparison.Ordinal);
            if (found < 0)
            {
                return -1;
            }

            if (matchIndex == occurrence)
            {
                return found;
            }

            searchStart = found + anchorText.Length;
        }

        return -1;
    }

    private void WarnMissingPhotoAnchorOnce(int index, CreditPhotoEntry entry)
    {
        if (warnedPhotoAnchors.Add(index) == false)
        {
            return;
        }

        Debug.LogWarning(
            $"{nameof(EndingCreditsController)} credit photo entry #{index + 1} could not find anchorText '{entry.anchorText}' occurrence {Mathf.Max(1, entry.anchorOccurrence)} in the rendered credits.",
            this);
    }

    private static bool IsUppercaseHeading(string value)
    {
        bool containsEnglishLetter = false;
        foreach (char character in value)
        {
            if (character >= 'a' && character <= 'z')
            {
                return false;
            }

            if (character >= 'A' && character <= 'Z')
            {
                containsEnglishLetter = true;
            }
        }

        return containsEnglishLetter;
    }

    private static string EscapeRichText(string value)
    {
        return value.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");
    }

    private void ResetRuntimeState()
    {
        isInitialized = false;
        hasReachedEnd = false;
        SetEndActionsState(0f, false);
    }

    private void SetEndActionsState(float alpha, bool acceptsInput)
    {
        if (endActions == null)
        {
            return;
        }

        endActions.alpha = alpha;
        endActions.interactable = acceptsInput;
        endActions.blocksRaycasts = acceptsInput;
    }

    private void SubscribeToMainMenuButton()
    {
        if (mainMenuButton == null)
        {
            return;
        }

        mainMenuButton.onClick.RemoveListener(LoadMainMenu);
        mainMenuButton.onClick.AddListener(LoadMainMenu);
    }

    private void LoadMainMenu()
    {
        if (sceneTransitionService == null)
        {
            Debug.LogWarning($"{nameof(EndingCreditsController)} on '{name}' cannot load MainMenu because the Scene Transition Service reference is missing.", this);
            return;
        }

        sceneTransitionService.TryLoadConfiguredScene();
    }

    private bool HasScrollingReferences()
    {
        return creditsViewport != null && creditsContent != null && creditsText != null && creditImagesRoot != null;
    }

    private bool ValidateInspectorReferences()
    {
        List<string> missing = new List<string>();
        AddIfMissing(creditsViewport, nameof(creditsViewport), missing);
        AddIfMissing(creditsContent, nameof(creditsContent), missing);
        AddIfMissing(creditsText, nameof(creditsText), missing);
        AddIfMissing(creditImagesRoot, nameof(creditImagesRoot), missing);
        AddIfMissing(endActions, nameof(endActions), missing);
        AddIfMissing(mainMenuButton, nameof(mainMenuButton), missing);
        AddIfMissing(sceneTransitionService, nameof(sceneTransitionService), missing);

        ValidateCreditPhotoEntries();

        if (missing.Count == 0)
        {
            return true;
        }

        Debug.LogWarning(
            $"{nameof(EndingCreditsController)} on '{name}' is missing Inspector reference(s): {string.Join(", ", missing)}.",
            this);
        return false;
    }

    private void ValidateCreditPhotoEntries()
    {
        if (creditPhotos == null || creditPhotos.Count == 0)
        {
            return;
        }

        for (int index = 0; index < creditPhotos.Count; index++)
        {
            CreditPhotoEntry entry = creditPhotos[index];
            bool missingImage = entry == null || entry.image == null;
            bool missingAnchorText = entry == null || string.IsNullOrWhiteSpace(entry.anchorText);
            if (missingImage == false && missingAnchorText == false)
            {
                continue;
            }

            List<string> missing = new List<string>();
            if (missingImage)
            {
                missing.Add(nameof(CreditPhotoEntry.image));
            }

            if (missingAnchorText)
            {
                missing.Add(nameof(CreditPhotoEntry.anchorText));
            }

            Debug.LogWarning(
                $"{nameof(EndingCreditsController)} credit photo entry #{index + 1} is missing required value(s): {string.Join(", ", missing)}.",
                this);
        }
    }

    private static void AddIfMissing(Object value, string fieldName, ICollection<string> missing)
    {
        if (value == null)
        {
            missing.Add(fieldName);
        }
    }

    private void OnValidate()
    {
        bgmFadeInDuration = Mathf.Max(0f, bgmFadeInDuration);
        bgmFadeOutDuration = Mathf.Max(0f, bgmFadeOutDuration);
        initialDelay = Mathf.Max(0f, initialDelay);
        scrollSpeed = Mathf.Max(1f, scrollSpeed);
        endHoldDuration = Mathf.Max(0f, endHoldDuration);
        endActionsFadeDuration = Mathf.Max(0f, endActionsFadeDuration);
        centerTextWidth = Mathf.Max(1f, centerTextWidth);
        photoGap = Mathf.Max(0f, photoGap);

        if (creditPhotos == null)
        {
            creditPhotos = new List<CreditPhotoEntry>();
            return;
        }

        foreach (CreditPhotoEntry entry in creditPhotos)
        {
            if (entry == null)
            {
                continue;
            }

            entry.anchorOccurrence = Mathf.Max(1, entry.anchorOccurrence);
            entry.displaySize = GetUsablePhotoSize(entry);
            if (entry.image != null)
            {
                entry.image.preserveAspect = true;
                entry.image.raycastTarget = false;
            }
        }
    }
}
