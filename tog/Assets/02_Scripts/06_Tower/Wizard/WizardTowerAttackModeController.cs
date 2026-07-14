using System;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class WizardTowerAttackModeController : MonoBehaviour, ITowerAttackModeSwitchable, ITowerAttackProfileController
{
    [SerializeField] private TowerAttackMode attackMode = TowerAttackMode.Ground;

    private ITowerAttackModeProfileProvider profileProvider;
    private int currentLevel = 1;

    public TowerAttackMode AttackMode => attackMode;
    public string AttackModeDisplay => attackMode == TowerAttackMode.Ground ? "지상 공격" : "공중+지상 공격";

    public event Action AttackModeChanged;
    public event Action ProfileChanged;

    public void Initialize(ITowerAttackModeProfileProvider provider, int level)
    {
        profileProvider = provider;
        currentLevel = Mathf.Max(1, level);
    }

    public void ApplyLevel(int level)
    {
        currentLevel = Mathf.Max(1, level);
    }

    public TowerAttackProfile GetProfile()
    {
        return profileProvider != null
            ? profileProvider.GetAttackProfile(currentLevel, attackMode)
            : default;
    }

    public void ToggleAttackMode()
    {
        attackMode = attackMode == TowerAttackMode.Ground
            ? TowerAttackMode.GroundAndAir
            : TowerAttackMode.Ground;

        AttackModeChanged?.Invoke();
        ProfileChanged?.Invoke();
    }
}
