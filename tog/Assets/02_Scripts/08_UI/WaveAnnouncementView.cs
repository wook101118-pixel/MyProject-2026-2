using System.Collections;
using _02_Scripts._03_Manager;
using TMPro;
using UnityEngine;

[RequireComponent(typeof(CanvasGroup))]
public sealed class WaveAnnouncementView : MonoBehaviour
{
    [SerializeField] private WaveManager waveManager;
    [SerializeField] private TMP_Text announcementText;
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField, Min(0f)] private float fadeInDuration = 0.35f;
    [SerializeField, Min(0f)] private float holdDuration = 1f;
    [SerializeField, Min(0f)] private float fadeOutDuration = 0.45f;

    private Coroutine announcementCoroutine;

    public float CurrentAlpha => canvasGroup != null ? canvasGroup.alpha : 0f;
    public string CurrentText => announcementText != null ? announcementText.text : string.Empty;

    private void Awake()
    {
        PrepareHiddenState();
    }

    private void OnEnable()
    {
        PrepareHiddenState();

        if (waveManager != null)
        {
            waveManager.WaveStarted -= ShowWave;
            waveManager.WaveStarted += ShowWave;
        }
    }

    private void OnDisable()
    {
        if (waveManager != null)
        {
            waveManager.WaveStarted -= ShowWave;
        }

        if (announcementCoroutine != null)
        {
            StopCoroutine(announcementCoroutine);
            announcementCoroutine = null;
        }

        PrepareHiddenState();
    }

    public void ShowWave(int waveNumber)
    {
        if (announcementText == null || canvasGroup == null || waveNumber <= 0)
        {
            return;
        }

        if (announcementCoroutine != null)
        {
            StopCoroutine(announcementCoroutine);
        }

        announcementText.text = $"{waveNumber}웨이브";
        canvasGroup.alpha = 0f;
        announcementCoroutine = StartCoroutine(PlayAnnouncement());
    }

    private IEnumerator PlayAnnouncement()
    {
        yield return FadeTo(1f, fadeInDuration);

        float holdElapsed = 0f;
        while (holdElapsed < holdDuration)
        {
            holdElapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        yield return FadeTo(0f, fadeOutDuration);
        canvasGroup.alpha = 0f;
        announcementCoroutine = null;
    }

    private IEnumerator FadeTo(float targetAlpha, float duration)
    {
        float startAlpha = canvasGroup.alpha;
        if (duration <= 0f)
        {
            canvasGroup.alpha = targetAlpha;
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            canvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, Mathf.Clamp01(elapsed / duration));
            yield return null;
        }

        canvasGroup.alpha = targetAlpha;
    }

    private void PrepareHiddenState()
    {
        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;
        }

        if (announcementText != null)
        {
            announcementText.raycastTarget = false;
        }
    }

    private void OnValidate()
    {
        fadeInDuration = Mathf.Max(0f, fadeInDuration);
        holdDuration = Mathf.Max(0f, holdDuration);
        fadeOutDuration = Mathf.Max(0f, fadeOutDuration);
    }
}
