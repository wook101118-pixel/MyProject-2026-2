using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class Loding : MonoBehaviour
{
    public static string NextSceneName;

    [Header("Default Load Target")]
    [SerializeField] private string defaultSceneName = "Stage";

    [Header("UI")]
    [SerializeField] private Slider progressSlider;
    [SerializeField] private TextMeshProUGUI percentText;
    [SerializeField] private TextMeshProUGUI loadingText;

    [Header("Option")]
    [SerializeField] private float loadingTime = 3f;
    [SerializeField] private float dotChangeTime = 0.3f;

    private void Start()
    {
        StartCoroutine(LoadSceneRoutine());
    }

    private IEnumerator LoadSceneRoutine()
    {
        string targetSceneName = string.IsNullOrEmpty(NextSceneName) ? defaultSceneName : NextSceneName;

        AsyncOperation operation = SceneManager.LoadSceneAsync(targetSceneName);
        operation.allowSceneActivation = false;

        if (FadeManager.Instance != null) yield return FadeManager.Instance.FadeIn();

        float timer = 0f;
        float dotTimer = 0f;
        int dotCount = 1;

        if (progressSlider != null)
        {
            progressSlider.minValue = 0f;
            progressSlider.maxValue = 1f;
            progressSlider.value = 0f;
        }

        while (timer < loadingTime)
        {
            timer += Time.deltaTime;
            dotTimer += Time.deltaTime;

            float progress = Mathf.Clamp01(timer / loadingTime);

            if (progressSlider != null) progressSlider.value = progress;

            if (percentText != null) percentText.text = Mathf.RoundToInt(progress * 100f) + "%";


            if (loadingText != null && dotTimer >= dotChangeTime)
            {
                dotTimer = 0f;
                dotCount++;

                if (dotCount > 5) dotCount = 1;

                loadingText.text = "Loading" + new string('.', dotCount);
            }

            yield return null;
        }

        if (progressSlider != null) progressSlider.value = 1f;

        if (percentText != null) percentText.text = "100%";

        if (loadingText != null) loadingText.text = "Loading.....";

        while (operation.progress < 0.9f) yield return null;
        

        if (FadeManager.Instance != null) yield return FadeManager.Instance.FadeOut();


        operation.allowSceneActivation = true;
        NextSceneName = null;
    }
}