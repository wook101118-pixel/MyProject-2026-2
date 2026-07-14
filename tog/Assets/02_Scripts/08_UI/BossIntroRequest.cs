using _02_Scripts._01_Datas;
using UnityEngine;

public readonly struct BossIntroRequest
{
    public BossIntroRequest(BossIntroData introData, GameObject bossObject)
    {
        IntroData = introData;
        BossObject = bossObject;
    }

    public BossIntroData IntroData { get; }
    public GameObject BossObject { get; }
    public bool HasIntroData => IntroData != null;
    public string BossId => IntroData != null ? IntroData.BossId : string.Empty;
}
