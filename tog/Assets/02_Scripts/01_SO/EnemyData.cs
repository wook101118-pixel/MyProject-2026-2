using System;
using _02_Scripts._01_Datas;
using UnityEngine;
using UnityEngine.Serialization;

namespace _02_Scripts._05_Enemy
{
    [CreateAssetMenu(menuName = "GameData/EnemyData")]
    public class EnemyData : ScriptableObject
    {
        [SerializeField] private string enemyName;
        [SerializeField] private MonsterType monsterType;
        [SerializeField] private GameObject enemyPrefab;
        [SerializeField] private float maxHp = 5f;
        [SerializeField] private float moveSpeed = 1f;
        [SerializeField] private int gold = 10;
        [SerializeField] private int damageToPlayer = 1;
        [SerializeField] private bool attacksPlayerBase = true;
        [SerializeField] private bool isFlying;
        [SerializeField] private bool canBeBlocked = true;
        [SerializeField] private int soldierAttackDamage = 1;
        [SerializeField] private float soldierAttackInterval = 1f;

        [Header("Ranged Soldier Attack")]
        [FormerlySerializedAs("usesRangedBaseAttack")]
        [SerializeField] private bool usesRangedSoldierAttack;
        [SerializeField] private float rangedAttackRange = 3.5f;
        [SerializeField] private float rangedAttackRate = 1.5f;
        [SerializeField] private GameObject rangedProjectilePrefab;
        [SerializeField] private float rangedProjectileSpeed = 5f;
        [SerializeField] private float rangedProjectileLifetime = 4f;
        [SerializeField] private GameObject rangedImpactEffectPrefab;
        [Min(0f)]
        [SerializeField] private float rangedImpactEffectSize = 1f;
        [Header("Ranged Explosion Damage")]
        [Min(0f)]
        [SerializeField] private float rangedExplosionRadius = 1.25f;
        [Min(0)]
        [SerializeField] private int rangedExplosionMaxTargets = 8;
        [SerializeField] private LayerMask rangedExplosionTargetLayers = 1;
        [SerializeField] private DamageFaction rangedExplosionTargetFaction = DamageFaction.Player;

        [Header("Support")]
        [SerializeField] private bool providesMoveSpeedSupport;
        [SerializeField] private float supportRange = 2.5f;
        [SerializeField] private float supportMoveSpeedMultiplier = 1.15f;
        [SerializeField] private float supportLingeringDuration = 3f;
        [SerializeField] private float supportScanInterval = 0.2f;

        [Header("Boss Intro")]
        [SerializeField] private BossIntroData bossIntroData;

        [Header("Optional Abilities")]
        [SerializeField] private BossTowerDestructionAbilityData towerDestructionAbility;

        public string EnemyName => enemyName;
        public MonsterType MonsterType => monsterType;
        public GameObject EnemyPrefab => enemyPrefab;
        public float MaxHp => maxHp;
        public float MoveSpeed => moveSpeed;
        public int Gold => gold;
        public int DamageToPlayer => damageToPlayer;
        public bool AttacksPlayerBase => attacksPlayerBase;
        public bool IsFlying => isFlying;
        public bool CanBeBlocked => canBeBlocked;
        public int SoldierAttackDamage => soldierAttackDamage;
        public float SoldierAttackInterval => soldierAttackInterval;
        public bool UsesRangedSoldierAttack => usesRangedSoldierAttack;
        public float RangedAttackRange => rangedAttackRange;
        public float RangedAttackRate => rangedAttackRate;
        public GameObject RangedProjectilePrefab => rangedProjectilePrefab;
        public float RangedProjectileSpeed => rangedProjectileSpeed;
        public float RangedProjectileLifetime => rangedProjectileLifetime;
        public GameObject RangedImpactEffectPrefab => rangedImpactEffectPrefab;
        public float RangedImpactEffectSize => rangedImpactEffectSize;
        public float RangedExplosionRadius => rangedExplosionRadius;
        public int RangedExplosionMaxTargets => rangedExplosionMaxTargets;
        public LayerMask RangedExplosionTargetLayers => rangedExplosionTargetLayers;
        public DamageFaction RangedExplosionTargetFaction => rangedExplosionTargetFaction;
        public bool ProvidesMoveSpeedSupport => providesMoveSpeedSupport;
        public float SupportRange => supportRange;
        public float SupportMoveSpeedMultiplier => supportMoveSpeedMultiplier;
        public float SupportLingeringDuration => supportLingeringDuration;
        public float SupportScanInterval => supportScanInterval;
        public BossIntroData BossIntroData => bossIntroData;
        public BossTowerDestructionAbilityData TowerDestructionAbility => towerDestructionAbility;

        private void OnValidate()
        {
            maxHp = Mathf.Max(0.01f, maxHp);
            moveSpeed = Mathf.Max(0f, moveSpeed);
            gold = Mathf.Max(0, gold);
            damageToPlayer = Mathf.Max(0, damageToPlayer);
            soldierAttackDamage = Mathf.Max(0, soldierAttackDamage);
            soldierAttackInterval = Mathf.Max(0.1f, soldierAttackInterval);
            rangedAttackRange = Mathf.Max(0f, rangedAttackRange);
            rangedAttackRate = Mathf.Max(0.01f, rangedAttackRate);
            rangedProjectileSpeed = Mathf.Max(0.01f, rangedProjectileSpeed);
            rangedProjectileLifetime = Mathf.Max(0.05f, rangedProjectileLifetime);
            rangedImpactEffectSize = Mathf.Max(0f, rangedImpactEffectSize);
            rangedExplosionRadius = Mathf.Max(0f, rangedExplosionRadius);
            rangedExplosionMaxTargets = Mathf.Max(0, rangedExplosionMaxTargets);
            supportRange = Mathf.Max(0f, supportRange);
            supportMoveSpeedMultiplier = Mathf.Max(0f, supportMoveSpeedMultiplier);
            supportLingeringDuration = Mathf.Max(0f, supportLingeringDuration);
            supportScanInterval = Mathf.Max(0.05f, supportScanInterval);
        }
    }

    public enum EnemyType
    {
        Slime,
        Goblin,
        Wolf,
        Bee,
        Mouse,
        HorseSoldier,
        Wizard
    }
}
