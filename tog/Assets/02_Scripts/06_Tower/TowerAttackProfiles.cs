using System;
using _02_Scripts._05_Enemy;
using UnityEngine;

public enum TowerAttackMode
{
    Ground = 0,
    GroundAndAir = 1
}

public readonly struct TowerTargetPolicy
{
    public TowerTargetPolicy(bool targetsGround, bool targetsAir)
    {
        TargetsGround = targetsGround;
        TargetsAir = targetsAir;
    }

    public bool TargetsGround { get; }
    public bool TargetsAir { get; }

    public bool Allows(Enemy enemy)
    {
        if (enemy == null)
        {
            return false;
        }

        return enemy.IsFlying ? TargetsAir : TargetsGround;
    }

    public static TowerTargetPolicy GroundOnly => new TowerTargetPolicy(true, false);
    public static TowerTargetPolicy GroundAndAir => new TowerTargetPolicy(true, true);
}

public readonly struct TowerImpactProfile
{
    public TowerImpactProfile(
        bool usesAreaDamage,
        float radius,
        int maxTargets,
        float slowDuration,
        float slowMultiplier,
        GameObject visualPrefab,
        float visualSize)
    {
        UsesAreaDamage = usesAreaDamage;
        Radius = Mathf.Max(0f, radius);
        MaxTargets = Mathf.Max(1, maxTargets);
        SlowDuration = Mathf.Max(0f, slowDuration);
        SlowMultiplier = Mathf.Clamp01(slowMultiplier);
        VisualPrefab = visualPrefab;
        VisualSize = Mathf.Max(0f, visualSize);
    }

    public bool UsesAreaDamage { get; }
    public float Radius { get; }
    public int MaxTargets { get; }
    public float SlowDuration { get; }
    public float SlowMultiplier { get; }
    public GameObject VisualPrefab { get; }
    public float VisualSize { get; }
    public bool AppliesSlow => UsesAreaDamage && SlowMultiplier > 0f && SlowMultiplier < 1f && SlowDuration > 0f;
    public bool SpawnsVisual => VisualPrefab != null && VisualSize > 0f;

    public static TowerImpactProfile SingleTarget => new TowerImpactProfile(false, 0f, 1, 0f, 0f, null, 0f);
}

public readonly struct TowerAttackProfile
{
    public TowerAttackProfile(
        int damage,
        float attackRate,
        float firstAttackTime,
        float attackRange,
        TowerTargetPolicy targetPolicy,
        TowerImpactProfile impact)
    {
        Damage = Mathf.Max(0, damage);
        AttackRate = Mathf.Max(0.01f, attackRate);
        FirstAttackTime = Mathf.Max(0f, firstAttackTime);
        AttackRange = Mathf.Max(0f, attackRange);
        TargetPolicy = targetPolicy;
        Impact = impact;
    }

    public int Damage { get; }
    public float AttackRate { get; }
    public float FirstAttackTime { get; }
    public float AttackRange { get; }
    public TowerTargetPolicy TargetPolicy { get; }
    public TowerImpactProfile Impact { get; }

    public static TowerAttackProfile FromLevel(TowerLevelData level)
    {
        return new TowerAttackProfile(
            level.AttackDamage,
            level.AttackRate,
            level.FirstAttackTime,
            level.AttackRange,
            TowerTargetPolicy.GroundAndAir,
            TowerImpactProfile.SingleTarget);
    }
}

public interface ITowerAttackModeProfileProvider
{
    TowerAttackProfile GetAttackProfile(int level, TowerAttackMode mode);
}

public interface ITowerAttackModeSwitchable
{
    TowerAttackMode AttackMode { get; }
    string AttackModeDisplay { get; }
    event Action AttackModeChanged;
    void ToggleAttackMode();
}

public interface ITowerAttackProfileController
{
    event Action ProfileChanged;
    void Initialize(ITowerAttackModeProfileProvider provider, int level);
    void ApplyLevel(int level);
    TowerAttackProfile GetProfile();
}
