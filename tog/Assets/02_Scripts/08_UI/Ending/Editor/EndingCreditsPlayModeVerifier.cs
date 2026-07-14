#if UNITY_EDITOR
using System;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[InitializeOnLoad]
public static class EndingCreditsPlayModeVerifier
{
    private const string ScenePath = "Assets/01_Scenes/Ending.unity";
    private const string PhaseKey = "EndingCreditsPlayModeVerifier.Phase";
    private const float VerificationScrollSpeed = 120f;

    private static EndingCreditsController controller;
    private static float phaseStartedAt;
    private static float sampleStartedAt;
    private static float sampleStartY;
    private static float sampleStartTextY;
    private static float sampleStartImagesRootY;
    private static float sampleStartFirstPhotoY;
    private static float sampleStartSecondPhotoY;
    private static float zeroScaleSpeed;
    private static RectTransform creditsViewport;
    private static RectTransform creditsTextRect;
    private static RectTransform creditImagesRoot;
    private static RectTransform firstPhotoRect;
    private static RectTransform secondPhotoRect;
    private static string unexpectedError;
    private static bool logSubscribed;
    private static CanvasGroup endingFadeOverlay;
    private static bool endingExitFadeObserved;

    static EndingCreditsPlayModeVerifier()
    {
        EditorApplication.update -= Update;
        EditorApplication.update += Update;
    }

    [MenuItem("Tools/Tower of Guardians/Ending/Run Play Mode Verification")]
    public static void RunFromMenu()
    {
        BeginVerification();
    }

    public static void RunBatch()
    {
        BeginVerification();
    }

    private static void BeginVerification()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            throw new InvalidOperationException("Stop Play Mode before starting the ending credits verifier.");
        }

        SessionState.SetString(PhaseKey, "EnteringPlayMode");
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        EditorApplication.isPlaying = true;
    }

    private static void Update()
    {
        string phase = SessionState.GetString(PhaseKey, string.Empty);
        if (string.IsNullOrEmpty(phase))
        {
            return;
        }

        try
        {
            switch (phase)
            {
                case "EnteringPlayMode":
                    if (EditorApplication.isPlaying)
                    {
                        SubscribeToLogs();
                        SetPhase("WaitingForInitialization");
                    }
                    break;

                case "WaitingForInitialization":
                    VerifyInitializationWhenReady();
                    break;

                case "MeasuringTimeScaleZero":
                    MeasureTimeScaleZero();
                    break;

                case "MeasuringTimeScaleThree":
                    MeasureTimeScaleThree();
                    break;

                case "WaitingForEndActions":
                    VerifyEndActionsWhenReady();
                    break;

                case "WaitingForMainMenu":
                    VerifyMainMenuWhenReady();
                    break;

                case "LeavingPlayModeSuccess":
                    FinishAfterPlayMode(0);
                    break;

                case "LeavingPlayModeFailure":
                    FinishAfterPlayMode(1);
                    break;
            }
        }
        catch (Exception exception)
        {
            Fail(exception.Message);
        }
    }

    private static void VerifyInitializationWhenReady()
    {
        if (controller == null)
        {
            controller = UnityEngine.Object.FindFirstObjectByType<EndingCreditsController>();
            if (controller != null)
            {
                SetFloat(controller, "initialDelay", 0f);
                SetFloat(controller, "scrollSpeed", VerificationScrollSpeed);
                SetFloat(controller, "endHoldDuration", 0f);
                SetFloat(controller, "endActionsFadeDuration", 0.05f);
                SetString(controller, "developerName", "개발자 <이름>");
                Time.timeScale = 0f;
                InvokeLayoutRefresh(controller);
            }
        }

        if (controller == null || controller.IsInitialized == false)
        {
            EnsureNotTimedOut(8f, "EndingCreditsController did not initialize.");
            return;
        }

        AssertApproximately(controller.CurrentY, controller.StartY, 2f, "Credits did not initialize at the calculated start position.");
        if (controller.EndY <= controller.StartY || controller.CreditsHeight <= 1080f)
        {
            throw new InvalidOperationException($"Calculated credits bounds are invalid. Start={controller.StartY}, End={controller.EndY}, Height={controller.CreditsHeight}");
        }

        SerializedObject serialized = new SerializedObject(controller);
        TMP_Text text = serialized.FindProperty("creditsText").objectReferenceValue as TMP_Text;
        creditsViewport = serialized.FindProperty("creditsViewport").objectReferenceValue as RectTransform;
        creditImagesRoot = serialized.FindProperty("creditImagesRoot").objectReferenceValue as RectTransform;
        CanvasGroup actions = serialized.FindProperty("endActions").objectReferenceValue as CanvasGroup;
        if (text == null || text.text.TrimStart().StartsWith("<size=76><b>THE END</b></size>", StringComparison.Ordinal) == false)
        {
            throw new InvalidOperationException("THE END is not the first rendered credits line.");
        }

        VerifyDeveloperHighlight(serialized, text);
        VerifyPhotoLayout(serialized, text);

        if (actions == null || actions.alpha > 0.001f || actions.interactable || actions.blocksRaycasts)
        {
            throw new InvalidOperationException("EndActions must start hidden and non-interactable.");
        }

        BeginMovementSample();
        SetPhase("MeasuringTimeScaleZero", false);
    }

    private static void MeasureTimeScaleZero()
    {
        float elapsed = Time.realtimeSinceStartup - sampleStartedAt;
        if (elapsed < 0.35f)
        {
            return;
        }

        zeroScaleSpeed = (controller.CurrentY - sampleStartY) / elapsed;
        AssertApproximately(zeroScaleSpeed, VerificationScrollSpeed, 24f, $"Unexpected scroll speed at Time.timeScale=0 ({zeroScaleSpeed:F2}).");
        VerifySynchronizedMovement("Time.timeScale=0");

        Time.timeScale = 3f;
        BeginMovementSample();
        SetPhase("MeasuringTimeScaleThree", false);
    }

    private static void MeasureTimeScaleThree()
    {
        float elapsed = Time.realtimeSinceStartup - sampleStartedAt;
        if (elapsed < 0.35f)
        {
            return;
        }

        float threeScaleSpeed = (controller.CurrentY - sampleStartY) / elapsed;
        AssertApproximately(threeScaleSpeed, VerificationScrollSpeed, 24f, $"Unexpected scroll speed at Time.timeScale=3 ({threeScaleSpeed:F2}).");
        AssertApproximately(threeScaleSpeed, zeroScaleSpeed, 18f, "Scroll speed changed when Time.timeScale changed from 0 to 3.");
        VerifySynchronizedMovement("Time.timeScale=3");

        SetFloat(controller, "scrollSpeed", 50000f);
        SetPhase("WaitingForEndActions");
    }

    private static void VerifyEndActionsWhenReady()
    {
        if (controller != null && controller.HasReachedEnd && controller.AreEndActionsVisible)
        {
            AssertApproximately(controller.CurrentY, controller.EndY, 2f, "Credits did not stop at the calculated end position.");
            ThrowIfUnexpectedError();

            SerializedObject serialized = new SerializedObject(controller);
            Button button = serialized.FindProperty("mainMenuButton").objectReferenceValue as Button;
            if (button == null || button.interactable == false)
            {
                throw new InvalidOperationException("MainMenuButton did not become interactable after the credits ended.");
            }

            VerifyLastCreditsLinePassedViewport(serialized);

            endingFadeOverlay = FindEndingFadeOverlay();
            endingExitFadeObserved = false;
            button.onClick.Invoke();
            if (SceneManager.GetActiveScene().name != "Ending")
            {
                throw new InvalidOperationException("Ending MainMenu button loaded MainMenu instantly instead of starting a fade.");
            }

            SetPhase("WaitingForMainMenu");
            return;
        }

        EnsureNotTimedOut(8f, "Credits did not reach the end or reveal EndActions.");
    }

    private static void VerifyMainMenuWhenReady()
    {
        // While still in Ending, the exit overlay should be fading to black (input-blocking),
        // proving the BGM+screen fade runs before the scene swaps.
        if (SceneManager.GetActiveScene().name == "Ending" && endingFadeOverlay != null &&
            endingFadeOverlay.alpha > 0.1f && endingFadeOverlay.blocksRaycasts)
        {
            endingExitFadeObserved = true;
        }

        if (SceneManager.GetActiveScene().name == "MainMenu")
        {
            ThrowIfUnexpectedError();
            if (endingFadeOverlay != null && endingExitFadeObserved == false)
            {
                throw new InvalidOperationException("Ending exit fade was not observed before MainMenu loaded.");
            }

            Debug.Log($"ENDING_CREDITS_PLAYMODE_VERIFICATION_COMPLETE start={controller?.StartY:F2} end={controller?.EndY:F2} speedAt0={zeroScaleSpeed:F2}");
            Time.timeScale = 1f;
            UnsubscribeFromLogs();
            SessionState.SetString(PhaseKey, "LeavingPlayModeSuccess");
            EditorApplication.isPlaying = false;
            return;
        }

        EnsureNotTimedOut(8f, "MainMenu was not loaded after one button click.");
    }

    private static CanvasGroup FindEndingFadeOverlay()
    {
        foreach (CanvasGroup group in UnityEngine.Object.FindObjectsByType<CanvasGroup>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (group.name == "SceneFadeOverlay")
            {
                return group;
            }
        }

        return null;
    }

    private static void SetPhase(string phase, bool resetTimer = true)
    {
        SessionState.SetString(PhaseKey, phase);
        if (resetTimer)
        {
            phaseStartedAt = Time.realtimeSinceStartup;
        }
    }

    private static void EnsureNotTimedOut(float timeout, string message)
    {
        if (Time.realtimeSinceStartup - phaseStartedAt > timeout)
        {
            throw new TimeoutException(message);
        }
    }

    private static void AssertApproximately(float actual, float expected, float tolerance, string message)
    {
        if (Mathf.Abs(actual - expected) > tolerance)
        {
            throw new InvalidOperationException($"{message} Expected {expected:F2}, actual {actual:F2}, tolerance {tolerance:F2}.");
        }
    }

    private static void VerifyDeveloperHighlight(SerializedObject serialized, TMP_Text text)
    {
        Color markColor = serialized.FindProperty("nameHighlightColor").colorValue;
        Color nameTextColor = serialized.FindProperty("highlightedNameTextColor").colorValue;
        string escapedDeveloper = "개발자 &lt;이름&gt;";
        string expectedTag = $"<mark=#{ColorUtility.ToHtmlStringRGBA(markColor)}><color=#{ColorUtility.ToHtmlStringRGBA(nameTextColor)}><b>{escapedDeveloper}</b></color></mark>";
        if (text.text.Contains(expectedTag, StringComparison.Ordinal) == false)
        {
            throw new InvalidOperationException("Developer name highlight tag or rich-text escaping is incorrect.");
        }

        string template = serialized.FindProperty("creditsTemplate").stringValue;
        int expectedHighlightCount = CountOccurrences(template, "{DEVELOPER_NAME}");
        int actualHighlightCount = CountOccurrences(text.text, "<mark=#");
        if (actualHighlightCount != expectedHighlightCount)
        {
            throw new InvalidOperationException($"Developer highlight count is incorrect. Expected {expectedHighlightCount}, actual {actualHighlightCount}.");
        }

        if (text.text.StartsWith("<mark=", StringComparison.Ordinal) || text.text.Contains("<mark=#", StringComparison.Ordinal) == false)
        {
            throw new InvalidOperationException("Highlighting must apply to developer names only, not THE END or headings.");
        }
    }

    private static void VerifyPhotoLayout(SerializedObject serialized, TMP_Text text)
    {
        if (creditsViewport == null || creditImagesRoot == null)
        {
            throw new InvalidOperationException("CreditsViewport or CreditImagesRoot is not wired.");
        }

        RectTransform creditsContent = serialized.FindProperty("creditsContent").objectReferenceValue as RectTransform;
        if (creditsContent == null || creditImagesRoot.parent != creditsContent)
        {
            throw new InvalidOperationException("CreditImagesRoot must move as a child of CreditsContent.");
        }

        SerializedProperty photos = serialized.FindProperty("creditPhotos");
        if (photos == null || photos.arraySize < 2)
        {
            throw new InvalidOperationException("Play Mode verification requires the two saved credit photo slots.");
        }

        Image firstImage = photos.GetArrayElementAtIndex(0).FindPropertyRelative("image").objectReferenceValue as Image;
        Image secondImage = photos.GetArrayElementAtIndex(1).FindPropertyRelative("image").objectReferenceValue as Image;
        if (firstImage == null || secondImage == null)
        {
            throw new InvalidOperationException("The first two credit photo Image references are missing.");
        }

        if (firstImage.raycastTarget || secondImage.raycastTarget || firstImage.preserveAspect == false || secondImage.preserveAspect == false)
        {
            throw new InvalidOperationException("Credit photos must preserve aspect and have Raycast Target disabled.");
        }

        firstPhotoRect = firstImage.rectTransform;
        secondPhotoRect = secondImage.rectTransform;
        creditsTextRect = text.rectTransform;
        if (firstPhotoRect.anchoredPosition.x >= 0f || secondPhotoRect.anchoredPosition.x <= 0f)
        {
            throw new InvalidOperationException($"Credit photos did not alternate left then right. FirstX={firstPhotoRect.anchoredPosition.x:F2}, SecondX={secondPhotoRect.anchoredPosition.x:F2}");
        }

        GetHorizontalBoundsInViewport(creditsTextRect, out float textMinX, out float textMaxX);
        GetHorizontalBoundsInViewport(firstPhotoRect, out float firstMinX, out float firstMaxX);
        GetHorizontalBoundsInViewport(secondPhotoRect, out float secondMinX, out float secondMaxX);
        if (firstMaxX > textMinX + 0.5f || secondMinX < textMaxX - 0.5f)
        {
            throw new InvalidOperationException("A credit photo overlaps the centered credits text area.");
        }

        if (firstMinX < creditsViewport.rect.xMin - 0.5f || secondMaxX > creditsViewport.rect.xMax + 0.5f)
        {
            throw new InvalidOperationException("A credit photo extends outside the CreditsViewport width.");
        }
    }

    private static void GetHorizontalBoundsInViewport(RectTransform rect, out float minimum, out float maximum)
    {
        Vector3[] corners = new Vector3[4];
        rect.GetWorldCorners(corners);
        minimum = float.PositiveInfinity;
        maximum = float.NegativeInfinity;
        for (int index = 0; index < corners.Length; index++)
        {
            float x = creditsViewport.InverseTransformPoint(corners[index]).x;
            minimum = Mathf.Min(minimum, x);
            maximum = Mathf.Max(maximum, x);
        }
    }

    private static void BeginMovementSample()
    {
        sampleStartedAt = Time.realtimeSinceStartup;
        sampleStartY = controller.CurrentY;
        sampleStartTextY = GetViewportLocalY(creditsTextRect);
        sampleStartImagesRootY = GetViewportLocalY(creditImagesRoot);
        sampleStartFirstPhotoY = GetViewportLocalY(firstPhotoRect);
        sampleStartSecondPhotoY = GetViewportLocalY(secondPhotoRect);
    }

    private static void VerifySynchronizedMovement(string phase)
    {
        float contentDelta = controller.CurrentY - sampleStartY;
        AssertApproximately(GetViewportLocalY(creditsTextRect) - sampleStartTextY, contentDelta, 1f, $"CreditsText was not synchronized during {phase}.");
        AssertApproximately(GetViewportLocalY(creditImagesRoot) - sampleStartImagesRootY, contentDelta, 1f, $"CreditImagesRoot was not synchronized during {phase}.");
        AssertApproximately(GetViewportLocalY(firstPhotoRect) - sampleStartFirstPhotoY, contentDelta, 1f, $"CreditImage01 was not synchronized during {phase}.");
        AssertApproximately(GetViewportLocalY(secondPhotoRect) - sampleStartSecondPhotoY, contentDelta, 1f, $"CreditImage02 was not synchronized during {phase}.");
    }

    private static float GetViewportLocalY(RectTransform rect)
    {
        return creditsViewport.InverseTransformPoint(rect.position).y;
    }

    private static void VerifyLastCreditsLinePassedViewport(SerializedObject serialized)
    {
        TMP_Text text = serialized.FindProperty("creditsText").objectReferenceValue as TMP_Text;
        RectTransform viewport = serialized.FindProperty("creditsViewport").objectReferenceValue as RectTransform;
        if (text == null || viewport == null)
        {
            throw new InvalidOperationException("Cannot verify the last credits line without CreditsText and CreditsViewport.");
        }

        text.ForceMeshUpdate(true, true);
        TMP_TextInfo textInfo = text.textInfo;
        for (int index = textInfo.characterCount - 1; index >= 0; index--)
        {
            TMP_CharacterInfo character = textInfo.characterInfo[index];
            if (character.isVisible == false)
            {
                continue;
            }

            Vector3 worldTop = text.rectTransform.TransformPoint(character.topRight);
            float viewportY = viewport.InverseTransformPoint(worldTop).y;
            if (viewportY < viewport.rect.yMax - 2f)
            {
                throw new InvalidOperationException($"EndActions appeared before the last rendered credits line passed the viewport. LastY={viewportY:F2}, ViewportTop={viewport.rect.yMax:F2}");
            }

            return;
        }

        throw new InvalidOperationException("CreditsText has no visible character for end-position verification.");
    }

    private static int CountOccurrences(string source, string value)
    {
        int count = 0;
        int searchStart = 0;
        while (searchStart < source.Length)
        {
            int found = source.IndexOf(value, searchStart, StringComparison.Ordinal);
            if (found < 0)
            {
                break;
            }

            count++;
            searchStart = found + value.Length;
        }

        return count;
    }

    private static void InvokeLayoutRefresh(EndingCreditsController target)
    {
        MethodInfo method = typeof(EndingCreditsController).GetMethod("RecalculateLayout", BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("Could not find EndingCreditsController.RecalculateLayout for verification.");
        method.Invoke(target, new object[] { 0f });
    }

    private static void SubscribeToLogs()
    {
        if (logSubscribed)
        {
            return;
        }

        unexpectedError = null;
        Application.logMessageReceived += CaptureLog;
        logSubscribed = true;
    }

    private static void UnsubscribeFromLogs()
    {
        if (logSubscribed == false)
        {
            return;
        }

        Application.logMessageReceived -= CaptureLog;
        logSubscribed = false;
    }

    private static void CaptureLog(string condition, string stackTrace, LogType type)
    {
        if ((type == LogType.Error || type == LogType.Exception || type == LogType.Assert) &&
            condition.StartsWith("ENDING_CREDITS_PLAYMODE_VERIFICATION_FAILED", StringComparison.Ordinal) == false)
        {
            unexpectedError ??= $"{type}: {condition}";
        }
    }

    private static void ThrowIfUnexpectedError()
    {
        if (string.IsNullOrEmpty(unexpectedError) == false)
        {
            throw new InvalidOperationException($"Console contained an unexpected error during verification: {unexpectedError}");
        }
    }

    private static void Fail(string reason)
    {
        Debug.LogError($"ENDING_CREDITS_PLAYMODE_VERIFICATION_FAILED: {reason}");
        Time.timeScale = 1f;
        UnsubscribeFromLogs();
        SessionState.SetString(PhaseKey, "LeavingPlayModeFailure");
        if (EditorApplication.isPlaying)
        {
            EditorApplication.isPlaying = false;
        }
        else
        {
            FinishAfterPlayMode(1);
        }
    }

    private static void FinishAfterPlayMode(int exitCode)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            return;
        }

        SessionState.EraseString(PhaseKey);
        controller = null;
        creditsViewport = null;
        creditsTextRect = null;
        creditImagesRoot = null;
        firstPhotoRect = null;
        secondPhotoRect = null;
        endingFadeOverlay = null;
        endingExitFadeObserved = false;
        if (Application.isBatchMode)
        {
            EditorApplication.Exit(exitCode);
        }
    }

    private static void SetFloat(UnityEngine.Object target, string propertyName, float value)
    {
        SerializedObject serialized = new SerializedObject(target);
        SerializedProperty property = serialized.FindProperty(propertyName) ?? throw new InvalidOperationException($"Missing serialized property '{propertyName}'.");
        property.floatValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetString(UnityEngine.Object target, string propertyName, string value)
    {
        SerializedObject serialized = new SerializedObject(target);
        SerializedProperty property = serialized.FindProperty(propertyName) ?? throw new InvalidOperationException($"Missing serialized property '{propertyName}'.");
        property.stringValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }
}
#endif
