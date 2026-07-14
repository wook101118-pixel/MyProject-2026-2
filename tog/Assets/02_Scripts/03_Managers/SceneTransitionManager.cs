using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneTransitionManager : MonoBehaviour
{
    public static SceneTransitionManager Instance { get; private set; }

    [SerializeField] private string loadingSceneName;

    private string fadeInSceneName;


    private void Awake()
    {
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }
    public void LoadSceneWithLoading(string targetSceneName)
    {
        StartCoroutine(LoadSceneRoutine(targetSceneName));
    }

    public void LoadSceneDirect(string targetSceneName)
    {
        StartCoroutine(LoadSceneDirectRoutine(targetSceneName));
    }

    private IEnumerator LoadSceneRoutine(string targetSceneName)
    {
        fadeInSceneName = targetSceneName;
        Loding.NextSceneName = targetSceneName;

        if (FadeManager.Instance == null) Debug.LogError("FadeManager가 비워져있습니다!");
            
        
        else if (FadeManager.Instance != null) yield return FadeManager.Instance.FadeOut();
        
        SceneManager.LoadScene(loadingSceneName);
    }

    private IEnumerator LoadSceneDirectRoutine(string targetSceneName)
    {
        fadeInSceneName = targetSceneName;

        if (FadeManager.Instance == null) Debug.LogError("FadeManager is missing.");

        else if (FadeManager.Instance != null) yield return FadeManager.Instance.FadeOut();

        SceneManager.LoadScene(targetSceneName);
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if(scene.name != fadeInSceneName) return;

        fadeInSceneName = null;

        if (FadeManager.Instance != null) StartCoroutine(FadeManager.Instance.FadeIn());
    }
}
