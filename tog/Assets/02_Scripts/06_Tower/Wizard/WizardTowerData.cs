using System;
using _02_Scripts._05_Enemy;
using UnityEngine;

[CreateAssetMenu(menuName = "GameData/Towers/Wizard Tower Data")]
public sealed class WizardTowerData : TowerData, ITowerAttackModeProfileProvider
{
    [SerializeField] private GameObject explosionEffectPrefab;
    [SerializeField] private WizardLevelData[] wizardLevels =
    {
        new WizardLevelData(0.7f, 3, 1f, 0f),
        new WizardLevelData(0.9f, 5, 1f, 0f),
        new WizardLevelData(1.15f, 7, 1f, 0.8f)
    };
    [Header("Ground + Air Single Target")]
    [SerializeField] private WizardSingleTargetLevelData[] groundAndAirLevels =
    {
        new WizardSingleTargetLevelData(9, 1.26f, 0.63f, 3.5f),
        new WizardSingleTargetLevelData(18, 1.19f, 0.595f, 4f),
        new WizardSingleTargetLevelData(33, 1.12f, 0.56f, 4.5f)
    };

    public GameObject ExplosionEffectPrefab => explosionEffectPrefab;

    public WizardLevelData GetWizardLevelData(int level)
    {
        if (wizardLevels == null || wizardLevels.Length == 0)
        {
            return WizardLevelData.Default;
        }

        int index = Mathf.Clamp(level - 1, 0, wizardLevels.Length - 1);
        return wizardLevels[index] ?? WizardLevelData.Default;
    }

    public WizardSingleTargetLevelData GetGroundAndAirLevelData(int level)
    {
        if (groundAndAirLevels == null || groundAndAirLevels.Length == 0)
        {
            TowerLevelData baseLevel = GetLevelData(level);
            return WizardSingleTargetLevelData.FromBaseLevel(baseLevel);
        }

        int index = Mathf.Clamp(level - 1, 0, groundAndAirLevels.Length - 1);
        return groundAndAirLevels[index] ?? WizardSingleTargetLevelData.FromBaseLevel(GetLevelData(level));
    }

    public TowerAttackProfile GetAttackProfile(int level, TowerAttackMode mode)
    {
        TowerLevelData baseLevel = GetLevelData(level);
        if (mode == TowerAttackMode.GroundAndAir)
        {
            WizardSingleTargetLevelData single = GetGroundAndAirLevelData(level);
            return new TowerAttackProfile(
                single.AttackDamage,
                single.AttackRate,
                single.FirstAttackTime,
                single.AttackRange,
                TowerTargetPolicy.GroundAndAir,
                TowerImpactProfile.SingleTarget);
        }

        WizardLevelData area = GetWizardLevelData(level);
        TowerImpactProfile impact = new TowerImpactProfile(
            true,
            area.ExplosionRadius,
            area.MaxTargets,
            area.SlowDuration,
            area.SlowMultiplier,
            explosionEffectPrefab,
            area.ExplosionRadius);

        return new TowerAttackProfile(
            baseLevel.AttackDamage,
            baseLevel.AttackRate,
            baseLevel.FirstAttackTime,
            baseLevel.AttackRange,
            TowerTargetPolicy.GroundOnly,
            impact);
    }
}

[Serializable]
public sealed class WizardLevelData
{
    private static readonly WizardLevelData defaultValue = new WizardLevelData(0.7f, 3, 1f, 0f);

    [Min(0f)]
    [SerializeField] private float explosionRadius = 0.7f;
    [Min(1)]
    [SerializeField] private int maxTargets = 3;
    [Min(0f)]
    [SerializeField] private float slowDuration = 1f;
    [Range(0f, 1f)]
    [SerializeField] private float slowMultiplier;

    public WizardLevelData(float radius, int targets, float duration, float multiplier)
    {
        explosionRadius = radius;
        maxTargets = targets;
        slowDuration = duration;
        slowMultiplier = multiplier;
    }

    public static WizardLevelData Default => defaultValue;
    public float ExplosionRadius => Mathf.Max(0f, explosionRadius);
    public int MaxTargets => Mathf.Max(1, maxTargets);
    public float SlowDuration => Mathf.Max(0f, slowDuration);
    public float SlowMultiplier => Mathf.Clamp01(slowMultiplier);
    public bool AppliesSlow => SlowMultiplier > 0f && SlowMultiplier < 1f && SlowDuration > 0f;
}

[Serializable]
public sealed class WizardSingleTargetLevelData
{
    [Min(0)]
    [SerializeField] private int attackDamage = 9;
    [Min(0.01f)]
    [SerializeField] private float attackRate = 1.26f;
    [Min(0f)]
    [SerializeField] private float firstAttackTime = 0.63f;
    [Min(0f)]
    [SerializeField] private float attackRange = 3.5f;

    public WizardSingleTargetLevelData(int damage, float rate, float firstTime, float range)
    {
        attackDamage = damage;
        attackRate = rate;
        firstAttackTime = firstTime;
        attackRange = range;
    }

    public int AttackDamage => Mathf.Max(0, attackDamage);
    public float AttackRate => Mathf.Max(0.01f, attackRate);
    public float FirstAttackTime => Mathf.Max(0f, firstAttackTime);
    public float AttackRange => Mathf.Max(0f, attackRange);

    public static WizardSingleTargetLevelData FromBaseLevel(TowerLevelData level)
    {
        return new WizardSingleTargetLevelData(
            Mathf.RoundToInt(level.AttackDamage * 0.6f),
            level.AttackRate * 0.7f,
            level.FirstAttackTime * 0.7f,
            level.AttackRange);
    }
}
