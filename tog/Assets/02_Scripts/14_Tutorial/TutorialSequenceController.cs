using System;
using System.Collections;
using System.Collections.Generic;
using _02_Scripts._01_Datas;
using _02_Scripts._03_Manager;
using _02_Scripts._05_Enemy;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public enum TutorialStep
{
    StartInfo,
    GroundLaneInfo,
    ArcherSelect,
    ArcherPlace,
    Wave1Start,
    Wave1Running,
    ArcherReselect,
    ArcherUpgrade,
    BarracksSelect,
    BarracksPlace,
    Wave2Start,
    WaitForWave2Enemy,
    SkillIntro,
    Lightning,
    Meteor,
    SoldierSquad,
    SkillDoneInfo,
    Speed,
    Wave2Running,
    AirLaneInfo,
    WizardSelect,
    WizardPlace,
    WizardReselect,
    WizardMode,
    Wave3Start,
    Wave3Running,
    BossLaneInfo,
    BossPreparation,
    Wave4Start,
    BossRunning,
    Complete
}

[DisallowMultipleComponent]
public sealed class TutorialSequenceController : MonoBehaviour
{
    [Header("Core References")]
    [SerializeField] private GameTimeController gameTimeController;
    [SerializeField] private EnemySpawner enemySpawner;
    [SerializeField] private WaveManager waveManager;
    [SerializeField] private WaveIntermissionController intermissionController;
    [SerializeField] private TowerSpawner towerSpawner;
    [SerializeField] private TowerSelectionManager towerSelectionManager;
    [SerializeField] private SkillController skillController;
    [SerializeField] private TutorialSkillUseRule skillUseRule;
    [SerializeField] private TutorialTowerPlacementRule towerPlacementRule;
    [SerializeField] private TutorialOverlayView overlayView;
    [SerializeField] private TutorialLaneHighlighter laneHighlighter;
    [SerializeField] private TutorialCompletionPresenter completionPresenter;
    [SerializeField] private PlayerGold playerGold;

    [Header("Tower Data")]
    [SerializeField] private TowerData archerTowerData;
    [SerializeField] private BarracksTowerData barracksTowerData;
    [SerializeField] private TowerData wizardTowerData;

    [Header("Paths")]
    [SerializeField] private Transform[] tutorialPath;

    [Header("Placement Tiles")]
    [SerializeField] private Tile archerPlacementTile;
    [SerializeField] private Tile barracksPlacementTile;
    [SerializeField] private Tile wizardPlacementTile;

    [Header("Skill Practice Areas")]
    [SerializeField] private Collider2D lightningPracticeArea;
    [SerializeField] private Collider2D meteorPracticeArea;
    [SerializeField] private Collider2D soldierPracticeArea;

    [Header("UI Focus Targets")]
    [SerializeField] private RectTransform playerHpText;
    [SerializeField] private RectTransform playerGoldText;
    [SerializeField] private RectTransform archerButtonTarget;
    [SerializeField] private RectTransform barracksButtonTarget;
    [SerializeField] private RectTransform wizardButtonTarget;
    [SerializeField] private RectTransform waveButtonTarget;
    [SerializeField] private RectTransform towerInfoPanelTarget;
    [SerializeField] private RectTransform upgradeButtonTarget;
    [SerializeField] private RectTransform attackModeButtonTarget;
    [SerializeField] private RectTransform skillHudTarget;
    [SerializeField] private RectTransform skillSlot1Target;
    [SerializeField] private RectTransform skillSlot2Target;
    [SerializeField] private RectTransform skillSlot3Target;
    [SerializeField] private RectTransform gameSpeedTarget;

    [Header("UI Interaction")]
    [SerializeField] private Button archerButton;
    [SerializeField] private Button barracksButton;
    [SerializeField] private Button wizardButton;
    [SerializeField] private Button waveButton;
    [SerializeField] private Button upgradeButton;
    [SerializeField] private Button sellButton;
    [SerializeField] private Button attackModeButton;
    [SerializeField] private Button speedButton;
    [SerializeField] private Button skillSlot1Button;
    [SerializeField] private Button skillSlot2Button;
    [SerializeField] private Button skillSlot3Button;
    [SerializeField] private Selectable[] gatedSelectables;

    [Header("Messages")]
    [SerializeField] private TutorialMessageData messageData;

    [Header("Balance")]
    [SerializeField] private int bossPreparationGold = 150;

    private TutorialStep currentStep;
    private GameObject archerTowerObject;
    private GameObject wizardTowerObject;
    private ISelectableTower subscribedTower;
    private int upgradeStartLevel;
    private bool bossGoldGranted;
    private bool eventsSubscribed;

    public TutorialStep CurrentStep => currentStep;
    public Tile ArcherPlacementTile => archerPlacementTile;
    public Tile BarracksPlacementTile => barracksPlacementTile;
    public Tile WizardPlacementTile => wizardPlacementTile;
    public Collider2D LightningPracticeArea => lightningPracticeArea;
    public Collider2D MeteorPracticeArea => meteorPracticeArea;
    public Collider2D SoldierPracticeArea => soldierPracticeArea;
    public IReadOnlyList<Transform> TutorialPath => tutorialPath;
    public bool GroundEnemyBlockedObserved { get; private set; }
    public event Action<TutorialStep> StepChanged;

    private void Awake()
    {
        if (messageData == null)
        {
            Debug.LogWarning($"{nameof(TutorialSequenceController)} on {name} needs a Tutorial Message Data reference.", this);
        }
    }

    private void OnEnable()
    {
        SubscribeEvents();
        intermissionController?.SetAutomaticStartEnabled(false);
        skillUseRule?.LockAll();
        towerPlacementRule?.LockAll();
        skillController?.SetSkillUseRuleSource(skillUseRule);
    }

    private void Start()
    {
        SetStep(TutorialStep.StartInfo);
    }

    private void Update()
    {
        if (GroundEnemyBlockedObserved == false && enemySpawner != null && enemySpawner.EnemyList != null)
        {
            for (int i = 0; i < enemySpawner.EnemyList.Count; i++)
            {
                Enemy enemy = enemySpawner.EnemyList[i];
                if (enemy != null && enemy.PathId == StagePathId.Ground &&
                    (enemy.IsBlockedByBarracks || enemy.IsReservedByBarracks || enemy.IsWaitingAtBarracksBlockade))
                {
                    GroundEnemyBlockedObserved = true;
                    break;
                }
            }
        }
    }

    private void LateUpdate()
    {
        if (gatedSelectables != null)
        {
            for (int i = 0; i < gatedSelectables.Length; i++)
            {
                if (gatedSelectables[i] != null) gatedSelectables[i].interactable = false;
            }
        }

        SetInteractable(archerButton, currentStep == TutorialStep.ArcherSelect);
        SetInteractable(barracksButton, false);
        SetInteractable(wizardButton, false);
        SetInteractable(waveButton, currentStep == TutorialStep.Wave1Start);
        SetInteractable(upgradeButton, false);
        SetInteractable(attackModeButton, false);
        SetInteractable(speedButton, currentStep == TutorialStep.Speed);
        SetInteractable(sellButton, false);
        SetInteractable(skillSlot1Button, currentStep == TutorialStep.Lightning &&
            skillController != null && skillController.CanSelectSlot(0));
        SetInteractable(skillSlot2Button, false);
        SetInteractable(skillSlot3Button, false);
    }

    private void OnDisable()
    {
        UnsubscribeEvents();
        UnsubscribeTower();
        gameTimeController?.ReleasePause(this);
        intermissionController?.SetAutomaticStartEnabled(true);
        skillUseRule?.UnlockAll();
        towerPlacementRule?.UnlockAll();
        RestoreControls();
    }

    private void OnDestroy()
    {
        gameTimeController?.ReleasePause(this);
    }

    private void SubscribeEvents()
    {
        if (eventsSubscribed) return;
        if (overlayView != null) overlayView.ContinueRequested += HandleContinue;
        if (towerSpawner != null)
        {
            towerSpawner.SelectedTowerDataChanged += HandleTowerDataSelected;
            towerSpawner.TowerSpawned += HandleTowerSpawned;
        }
        if (towerSelectionManager != null) towerSelectionManager.SelectionChanged += HandleTowerSelected;
        if (waveManager != null)
        {
            waveManager.WaveStarted += HandleWaveStarted;
            waveManager.StateChanged += HandleWaveStateChanged;
        }
        if (enemySpawner != null)
        {
            enemySpawner.EnemySpawned += HandleEnemySpawned;
            enemySpawner.WaveCleared += HandleWaveCleared;
        }
        if (gameTimeController != null) gameTimeController.UserSpeedChanged += HandleSpeedChanged;
        if (skillController != null)
        {
            skillController.TargetingChanged += HandleSkillTargetingChanged;
            skillController.SkillExecuted += HandleSkillExecuted;
        }
        eventsSubscribed = true;
    }

    private void UnsubscribeEvents()
    {
        if (eventsSubscribed == false) return;
        if (overlayView != null) overlayView.ContinueRequested -= HandleContinue;
        if (towerSpawner != null)
        {
            towerSpawner.SelectedTowerDataChanged -= HandleTowerDataSelected;
            towerSpawner.TowerSpawned -= HandleTowerSpawned;
        }
        if (towerSelectionManager != null) towerSelectionManager.SelectionChanged -= HandleTowerSelected;
        if (waveManager != null)
        {
            waveManager.WaveStarted -= HandleWaveStarted;
            waveManager.StateChanged -= HandleWaveStateChanged;
        }
        if (enemySpawner != null)
        {
            enemySpawner.EnemySpawned -= HandleEnemySpawned;
            enemySpawner.WaveCleared -= HandleWaveCleared;
        }
        if (gameTimeController != null) gameTimeController.UserSpeedChanged -= HandleSpeedChanged;
        if (skillController != null)
        {
            skillController.TargetingChanged -= HandleSkillTargetingChanged;
            skillController.SkillExecuted -= HandleSkillExecuted;
        }
        eventsSubscribed = false;
    }

    private void HandleContinue()
    {
        if (currentStep == TutorialStep.StartInfo) SetStep(TutorialStep.ArcherSelect);
    }

    private void HandleTowerDataSelected(TowerData data)
    {
        if (currentStep == TutorialStep.ArcherSelect && data == archerTowerData) SetStep(TutorialStep.ArcherPlace);
    }

    private void HandleTowerSpawned(TowerSpawnResult result)
    {
        if (currentStep == TutorialStep.ArcherPlace && result.TowerData == archerTowerData && result.Tile == archerPlacementTile)
        {
            archerTowerObject = result.TowerObject;
            SetStep(TutorialStep.Wave1Start);
        }
    }

    private void HandleTowerSelected(ISelectableTower tower)
    {
        UnsubscribeTower();
        if (tower != null)
        {
            subscribedTower = tower;
            subscribedTower.InfoChanged += HandleTowerInfoChanged;
        }

        if (currentStep == TutorialStep.ArcherReselect && tower != null && tower.TowerGameObject == archerTowerObject)
        {
            upgradeStartLevel = tower.Level;
            SetStep(TutorialStep.ArcherUpgrade);
        }
        else if (currentStep == TutorialStep.WizardReselect && tower != null && tower.TowerGameObject == wizardTowerObject)
        {
            SubscribeWizardMode(wizardTowerObject);
            SetStep(TutorialStep.WizardMode);
        }
    }

    private void HandleTowerInfoChanged(ISelectableTower tower)
    {
        if (currentStep == TutorialStep.ArcherUpgrade && tower != null && tower.TowerGameObject == archerTowerObject &&
            tower.Level > upgradeStartLevel)
        {
            SetStep(TutorialStep.BarracksSelect);
        }
    }

    private void SubscribeWizardMode(GameObject towerObject)
    {
        WizardTowerAttackModeController controller = towerObject != null
            ? towerObject.GetComponent<WizardTowerAttackModeController>()
            : null;
        if (controller == null) return;
        controller.AttackModeChanged -= HandleWizardModeChanged;
        controller.AttackModeChanged += HandleWizardModeChanged;
    }

    private void HandleWizardModeChanged()
    {
        WizardTowerAttackModeController controller = wizardTowerObject != null
            ? wizardTowerObject.GetComponent<WizardTowerAttackModeController>()
            : null;
        if (currentStep == TutorialStep.WizardMode && controller != null &&
            controller.AttackMode == TowerAttackMode.GroundAndAir)
        {
            controller.AttackModeChanged -= HandleWizardModeChanged;
            SetStep(TutorialStep.Wave3Start);
        }
    }

    private void HandleWaveStarted(int waveNumber)
    {
        if (waveNumber == 1 && currentStep == TutorialStep.Wave1Start)
        {
            SetStep(TutorialStep.WaitForWave2Enemy);
        }
    }

    private void HandleEnemySpawned(Enemy enemy)
    {
        if (currentStep == TutorialStep.WaitForWave2Enemy && enemy != null && enemy.PathId == StagePathId.Ground)
        {
            SetStep(TutorialStep.Lightning);
        }
    }

    private void HandleWaveCleared()
    {
        int waveNumber = waveManager != null ? waveManager.CurrentWaveIndex + 1 : 0;
        if (waveNumber == 1 && currentStep == TutorialStep.Wave1Running) SetStep(TutorialStep.ArcherReselect);
        else if (waveNumber == 2)
        {
            if (currentStep == TutorialStep.Wave2Running) SetStep(TutorialStep.AirLaneInfo);
        }
        else if (waveNumber == 3 && currentStep == TutorialStep.Wave3Running) SetStep(TutorialStep.BossLaneInfo);
    }

    private void HandleWaveStateChanged(WaveState state)
    {
        if (state == WaveState.Victory && currentStep == TutorialStep.BossRunning)
        {
            SetStep(TutorialStep.Complete);
        }
    }

    private void HandleSpeedChanged(float speed)
    {
        if (currentStep == TutorialStep.Speed) SetStep(TutorialStep.Complete);
    }

    private void HandleSkillTargetingChanged(int slotIndex, SkillData skill)
    {
        if (skill == null) return;
        if (currentStep == TutorialStep.Lightning && slotIndex == 0) laneHighlighter?.ShowArea(lightningPracticeArea);
    }

    private void HandleSkillExecuted(SkillExecutionResult result)
    {
        if (result.Succeeded == false) return;
        if (currentStep == TutorialStep.Lightning && result.SlotIndex == 0)
        {
            skillUseRule?.LockAll();
            StartCoroutine(ShowCooldownThenAdvance("번개 사용 완료. 마지막으로 배속을 변경하세요.", TutorialStep.Speed));
        }
    }

    private IEnumerator ShowCooldownThenAdvance(string message, TutorialStep next)
    {
        laneHighlighter?.HideArea();
        overlayView?.Show(message, skillHudTarget, null, false);
        yield return new WaitForSecondsRealtime(0.35f);
        SetStep(next);
    }

    private void SetStep(TutorialStep next)
    {
        currentStep = next;
        laneHighlighter?.HideAll();
        if (next != TutorialStep.ArcherPlace)
        {
            towerPlacementRule?.LockAll();
        }
        switch (next)
        {
            case TutorialStep.StartInfo:
                ShowInfo(Message(data => data.StartMessage), playerHpText, playerGoldText);
                break;
            case TutorialStep.GroundLaneInfo:
                laneHighlighter?.ShowLane(tutorialPath);
                ShowInfo(Message(data => data.PathIntroMessage), null, null);
                break;
            case TutorialStep.ArcherSelect:
                ShowAction(Message(data => data.ArcherMessage), archerButtonTarget, null);
                break;
            case TutorialStep.ArcherPlace:
                towerPlacementRule?.Allow(archerTowerData, archerPlacementTile);
                laneHighlighter?.ShowTile(archerPlacementTile);
                ShowAction(Message(data => data.ArcherMessage), null, null);
                break;
            case TutorialStep.Wave1Start:
                ShowAction(Message(data => data.Wave1Message), waveButtonTarget, null);
                break;
            case TutorialStep.Wave1Running:
                ShowAction(Message(data => data.Wave1Message), null, null);
                break;
            case TutorialStep.ArcherReselect:
                ShowAction(Message(data => data.UpgradeMessage), null, null);
                break;
            case TutorialStep.ArcherUpgrade:
                ShowAction(Message(data => data.UpgradeMessage), towerInfoPanelTarget, upgradeButtonTarget);
                break;
            case TutorialStep.BarracksSelect:
                towerSelectionManager?.ClearSelection();
                ShowAction(Message(data => data.BarracksMessage), barracksButtonTarget, null);
                break;
            case TutorialStep.BarracksPlace:
                towerPlacementRule?.Allow(barracksTowerData, barracksPlacementTile);
                laneHighlighter?.ShowTile(barracksPlacementTile);
                ShowAction(Message(data => data.BarracksMessage), null, null);
                break;
            case TutorialStep.Wave2Start:
                ShowAction(Message(data => data.Wave2Message), waveButtonTarget, null);
                break;
            case TutorialStep.WaitForWave2Enemy:
                ShowAction(Message(data => data.WaitForWave2EnemyMessage), null, null);
                break;
            case TutorialStep.SkillIntro:
                skillUseRule?.LockAll();
                ShowInfo(Message(data => data.SkillIntroMessage), skillHudTarget, null);
                break;
            case TutorialStep.Lightning:
                skillUseRule?.Allow(0, lightningPracticeArea);
                laneHighlighter?.ShowArea(lightningPracticeArea);
                ShowAction(Message(data => data.LightningMessage), skillSlot1Target, null);
                break;
            case TutorialStep.Meteor:
                skillUseRule?.Allow(1, meteorPracticeArea);
                laneHighlighter?.ShowArea(meteorPracticeArea);
                ShowAction(Message(data => data.MeteorMessage), skillSlot2Target, null);
                break;
            case TutorialStep.SoldierSquad:
                skillUseRule?.Allow(2, soldierPracticeArea);
                laneHighlighter?.ShowArea(soldierPracticeArea);
                ShowAction(Message(data => data.SoldierMessage), skillSlot3Target, null);
                break;
            case TutorialStep.SkillDoneInfo:
                skillUseRule?.UnlockAll();
                ShowInfo(Message(data => data.SkillDoneMessage), skillHudTarget, null);
                break;
            case TutorialStep.Speed:
                skillUseRule?.LockAll();
                ShowAction(Message(data => data.SpeedMessage), gameSpeedTarget, null);
                break;
            case TutorialStep.Wave2Running:
                ShowAction(Message(data => data.Wave2RunningMessage), null, null);
                break;
            case TutorialStep.AirLaneInfo:
                laneHighlighter?.ShowLane(tutorialPath);
                ShowInfo(Message(data => data.AirEnemyMessage), null, null);
                break;
            case TutorialStep.WizardSelect:
                ShowAction(Message(data => data.WizardMessage), wizardButtonTarget, null);
                break;
            case TutorialStep.WizardPlace:
                towerPlacementRule?.Allow(wizardTowerData, wizardPlacementTile);
                laneHighlighter?.ShowTile(wizardPlacementTile);
                ShowAction(Message(data => data.WizardMessage), null, null);
                break;
            case TutorialStep.WizardReselect:
                ShowAction(Message(data => data.WizardReselectMessage), null, null);
                break;
            case TutorialStep.WizardMode:
                ShowAction(Message(data => data.WizardMessage), towerInfoPanelTarget, attackModeButtonTarget);
                break;
            case TutorialStep.Wave3Start:
                ShowAction(Message(data => data.Wave3StartMessage), waveButtonTarget, null);
                break;
            case TutorialStep.Wave3Running:
                ShowAction(Message(data => data.Wave3RunningMessage), null, null);
                break;
            case TutorialStep.BossLaneInfo:
                laneHighlighter?.ShowLane(tutorialPath);
                ShowInfo(Message(data => data.BossIntroMessage), null, null);
                break;
            case TutorialStep.BossPreparation:
                towerPlacementRule?.UnlockAll();
                if (bossGoldGranted == false && playerGold != null)
                {
                    playerGold.CurrentGold += Mathf.Max(0, bossPreparationGold);
                    bossGoldGranted = true;
                }
                ShowInfo(Message(data => data.BossPreparationMessage), playerGoldText, null);
                break;
            case TutorialStep.Wave4Start:
                ShowAction(Message(data => data.Wave4StartMessage), waveButtonTarget, null);
                break;
            case TutorialStep.BossRunning:
                ShowAction(Message(data => data.BossRunningMessage), null, null);
                break;
            case TutorialStep.Complete:
                skillUseRule?.LockAll();
                towerPlacementRule?.LockAll();
                gameTimeController?.RequestPause(this);
                overlayView?.Hide();
                laneHighlighter?.HideAll();
                completionPresenter?.Show();
                break;
        }

        StepChanged?.Invoke(currentStep);
    }

    private string Message(Func<TutorialMessageData, string> selector)
    {
        return messageData != null ? selector(messageData) : string.Empty;
    }

    private void ShowInfo(string message, RectTransform primary, RectTransform secondary)
    {
        gameTimeController?.RequestPause(this);
        overlayView?.Show(message, primary, secondary, true);
    }

    private void ShowAction(string message, RectTransform primary, RectTransform secondary)
    {
        gameTimeController?.ReleasePause(this);
        overlayView?.Show(message, primary, secondary, false);
    }

    private void UnsubscribeTower()
    {
        if (subscribedTower != null) subscribedTower.InfoChanged -= HandleTowerInfoChanged;
        subscribedTower = null;
    }

    private void RestoreControls()
    {
        SetInteractable(archerButton, true);
        SetInteractable(barracksButton, true);
        SetInteractable(wizardButton, true);
        SetInteractable(waveButton, true);
        SetInteractable(upgradeButton, true);
        SetInteractable(sellButton, true);
        SetInteractable(attackModeButton, true);
        SetInteractable(speedButton, true);
        SetInteractable(skillSlot1Button, true);
        SetInteractable(skillSlot2Button, true);
        SetInteractable(skillSlot3Button, true);
    }

    private static void SetInteractable(Button button, bool value)
    {
        if (button != null) button.interactable = value;
    }
}
