using UnityEngine;

[CreateAssetMenu(menuName = "GameData/Tutorial/Tutorial Message Data")]
public sealed class TutorialMessageData : ScriptableObject
{
    [Header("Introduction and Towers")]
    [TextArea] [SerializeField] private string startMessage = "필수 튜토리얼입니다. 안내 순서대로 궁수타워 설치, 번개 사용, 배속 변경을 진행하세요.";
    [TextArea] [SerializeField] private string pathIntroMessage = "이 하나의 길에서는 지상 몬스터가 등장합니다.";
    [TextArea] [SerializeField] private string archerMessage = "궁수타워만 사용할 수 있습니다. 궁수타워를 선택해 표시된 타일에 설치하세요.";
    [TextArea] [SerializeField] private string wave1Message = "웨이브 시작 버튼을 눌러 적을 출현시키세요.";
    [TextArea] [SerializeField] private string upgradeMessage = "설치한 궁수타워를 선택하고 실제로 업그레이드하세요.";
    [TextArea] [SerializeField] private string barracksMessage = "병영을 표시된 타일에 설치하세요. 병영은 지상 몬스터의 이동을 막습니다.";
    [TextArea] [SerializeField] private string wave2Message = "웨이브 스킵 버튼으로 두 번째 웨이브를 조기 시작하세요. 남은 시간에 따른 골드 보상을 받습니다.";
    [TextArea] [SerializeField] private string waitForWave2EnemyMessage = "적이 나타날 때까지 잠시 기다리세요.";

    [Header("Skills and Speed")]
    [TextArea] [SerializeField] private string skillIntroMessage = "스킬은 강력한 효과를 사용한 뒤 일정 시간 재사용할 수 없습니다. Q/W/E로 선택하고 좌클릭으로 위치를 확정하며, 우클릭 또는 ESC로 취소합니다.";
    [TextArea] [SerializeField] private string lightningMessage = "번개만 사용할 수 있습니다. Q 또는 첫 번째 스킬 버튼으로 선택해 표시된 영역에 사용하세요.";
    [TextArea] [SerializeField] private string meteorMessage = "W 또는 두 번째 버튼으로 메테오를 선택하고 표시된 영역에 사용하세요.";
    [TextArea] [SerializeField] private string soldierMessage = "E 또는 세 번째 버튼으로 민병대를 선택하고 길 옆 표시 영역에 배치하세요.";
    [TextArea] [SerializeField] private string skillDoneMessage = "스킬은 재사용 대기시간이 끝나면 다시 사용할 수 있습니다.";
    [TextArea] [SerializeField] private string speedMessage = "배속 버튼을 눌러 게임 속도를 변경하면 튜토리얼이 끝납니다.";

    [Header("Air and Boss Waves")]
    [TextArea] [SerializeField] private string wave2RunningMessage = "두 번째 웨이브를 클리어하세요.";
    [TextArea] [SerializeField] private string airEnemyMessage = "같은 길에서 공중 몬스터가 등장합니다. 병영과 민병대는 공중 몬스터를 막을 수 없습니다.";
    [TextArea] [SerializeField] private string wizardMessage = "마법사타워를 표시된 타일에 설치하고 선택한 뒤 공격 모드를 공중+지상 공격으로 바꾸세요.";
    [TextArea] [SerializeField] private string wizardReselectMessage = "설치한 마법사타워를 선택하세요.";
    [TextArea] [SerializeField] private string wave3StartMessage = "웨이브 버튼을 눌러 공중 몬스터 웨이브를 시작하세요.";
    [TextArea] [SerializeField] private string wave3RunningMessage = "GroundAndAir 모드의 마법사타워로 공중 몬스터를 처치하세요.";
    [TextArea] [SerializeField] private string bossIntroMessage = "같은 길에서 강력한 보스가 등장합니다.";
    [TextArea] [SerializeField] private string bossPreparationMessage = "보스 준비 골드 150을 지급했습니다. 타워 추가와 업그레이드를 마친 뒤 직접 마지막 웨이브를 시작하세요.";
    [TextArea] [SerializeField] private string wave4StartMessage = "준비가 끝나면 마지막 웨이브를 직접 시작하세요.";
    [TextArea] [SerializeField] private string bossRunningMessage = "Wizard Boss를 처치하세요. 보스 인트로 후 이동과 전투가 다시 시작됩니다.";

    public string StartMessage => startMessage;
    public string PathIntroMessage => pathIntroMessage;
    public string ArcherMessage => archerMessage;
    public string Wave1Message => wave1Message;
    public string UpgradeMessage => upgradeMessage;
    public string BarracksMessage => barracksMessage;
    public string Wave2Message => wave2Message;
    public string WaitForWave2EnemyMessage => waitForWave2EnemyMessage;
    public string SkillIntroMessage => skillIntroMessage;
    public string LightningMessage => lightningMessage;
    public string MeteorMessage => meteorMessage;
    public string SoldierMessage => soldierMessage;
    public string SkillDoneMessage => skillDoneMessage;
    public string SpeedMessage => speedMessage;
    public string Wave2RunningMessage => wave2RunningMessage;
    public string AirEnemyMessage => airEnemyMessage;
    public string WizardMessage => wizardMessage;
    public string WizardReselectMessage => wizardReselectMessage;
    public string Wave3StartMessage => wave3StartMessage;
    public string Wave3RunningMessage => wave3RunningMessage;
    public string BossIntroMessage => bossIntroMessage;
    public string BossPreparationMessage => bossPreparationMessage;
    public string Wave4StartMessage => wave4StartMessage;
    public string BossRunningMessage => bossRunningMessage;
}
