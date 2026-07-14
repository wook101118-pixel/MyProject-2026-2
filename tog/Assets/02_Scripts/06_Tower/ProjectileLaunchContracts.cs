using System.Collections.Generic;
using _02_Scripts._05_Enemy;
using UnityEngine;

public interface ITowerProjectile
{
    bool Initialize(ProjectileLaunchContext context);
}

public readonly struct ProjectileLaunchContext
{
    public ProjectileLaunchContext(
        Transform target,
        Enemy primaryEnemy,
        EnemyHp targetHp,
        int damage,
        TowerData towerData,
        int towerLevel,
        IReadOnlyList<Enemy> enemies)
        : this(
            target,
            primaryEnemy,
            targetHp,
            damage,
            towerData,
            towerLevel,
            enemies,
            TowerAttackProfile.FromLevel(towerData.GetLevelData(towerLevel)))
    {
    }

    public ProjectileLaunchContext(
        Transform target,
        Enemy primaryEnemy,
        EnemyHp targetHp,
        int damage,
        TowerData towerData,
        int towerLevel,
        IReadOnlyList<Enemy> enemies,
        TowerAttackProfile attackProfile)
    {
        Target = target;
        PrimaryEnemy = primaryEnemy;
        TargetHp = targetHp;
        Damage = damage;
        TowerData = towerData;
        TowerLevel = towerLevel;
        Enemies = enemies;
        AttackProfile = attackProfile;
    }

    public Transform Target { get; }
    public Enemy PrimaryEnemy { get; }
    public EnemyHp TargetHp { get; }
    public int Damage { get; }
    public TowerData TowerData { get; }
    public int TowerLevel { get; }
    public IReadOnlyList<Enemy> Enemies { get; }
    public TowerAttackProfile AttackProfile { get; }
}
