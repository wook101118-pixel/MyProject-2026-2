using UnityEngine;

public class StageButton : MonoBehaviour
{
    public void LoadInGame()
    {
        if(SceneTransitionManager.Instance == null)
        {
            Debug.LogWarning("SceneTransitionManager媛 ?놁쑝誘濡??ㅻ쪟媛 諛쒖깮?덉뒿?덈떎");
            return;
        }

        SceneTransitionManager.Instance.LoadSceneDirect("InGame");
    }    
}
