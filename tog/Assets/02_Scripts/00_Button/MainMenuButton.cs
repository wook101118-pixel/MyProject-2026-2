using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuButton : MonoBehaviour
{ 
    public void StartButton()
    {
        if (SceneTransitionManager.Instance == null)
        {
            Debug.LogWarning("SceneManager湲??놁쑝誘濡??ㅻ쪟媛 諛쒖깮?덉뒿?덈떎");
            return;
        }

        SceneTransitionManager.Instance.LoadSceneWithLoading("Stage");
    }

    public void SettingButton()
    {
        SceneManager.LoadScene("Setting");
    }
}
