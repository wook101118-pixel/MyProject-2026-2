using _02_Scripts._01_Datas;
using _02_Scripts._03_Manager;
using TMPro;
using UnityEngine;

public class TextTMPViewer : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI textPlayerHp;
    [SerializeField] private TextMeshProUGUI textPlayerGold;
    [SerializeField] private TextMeshProUGUI textCurrentWave;
    [SerializeField] private PlayerHP playerHp;
    [SerializeField] private PlayerGold playerGold;
    [SerializeField] private WaveManager waveManager;
    [SerializeField] private StageData stageData;

    private void Update()
    {
        textPlayerHp.text = playerHp.CurrentHp + "/" + playerHp.MaxHp;
        textPlayerGold.text = playerGold.CurrentGold.ToString();
        textCurrentWave.text = "Wave : " + (waveManager.CurrentWaveIndex + 1) + "/" + stageData.WaveCount;
    }
}
