using System;
using UnityEngine;
using UnityEngine.Serialization;

namespace _02_Scripts._05_Enemy
{
    [CreateAssetMenu(menuName = "Tower Data/Barracks Tower Data")]
    public class BarracksTowerData : TowerData
    {
        [SerializeField] private BarracksLevelData[] barracksLevels;

        public int BarracksLevelCount => barracksLevels == null ? 0 : barracksLevels.Length;

        public BarracksLevelData GetBarracksLevelData(int level)
        {
            if (barracksLevels == null || barracksLevels.Length == 0)
            {
                return null;
            }

            int index = Mathf.Clamp(level - 1, 0, barracksLevels.Length - 1);
            return barracksLevels[index];
        }

        private void OnValidate()
        {
            if (barracksLevels == null)
            {
                return;
            }

            for (int i = 0; i < barracksLevels.Length; i++)
            {
                barracksLevels[i]?.Validate();
            }
        }
    }

    [Serializable]
    public class BarracksLevelData
    {
        [SerializeField] private string displayName = "Militia Barracks";
        [Header("Visuals")]
        [FormerlySerializedAs("towerSprite")]
        [SerializeField] private Sprite worldSprite;
        [SerializeField] private Sprite panelSprite;
        [SerializeField] private GameObject soldierPrefab;
        [SerializeField] private RuntimeAnimatorController soldierAnimatorController;
        [SerializeField] private Sprite soldierIdleSprite;
        [SerializeField] private SoldierData soldierData = new SoldierData();
        [SerializeField] private int soldierCount = 3;
        [SerializeField] private float rallyRange = 2.5f;
        [SerializeField] private Vector2[] soldierSpawnOffsets =
        {
            new Vector2(-0.35f, 0.15f),
            new Vector2(0f, -0.2f),
            new Vector2(0.35f, 0.15f)
        };
        [SerializeField] private int upgradeCost;

        public string DisplayName => string.IsNullOrWhiteSpace(displayName) ? "Barracks" : displayName;
        public Sprite WorldSprite => worldSprite;
        public Sprite PanelSprite => panelSprite;
        public GameObject SoldierPrefab => soldierPrefab;
        public RuntimeAnimatorController SoldierAnimatorController => soldierAnimatorController;
        public Sprite SoldierIdleSprite => soldierIdleSprite;
        public SoldierData SoldierData => soldierData;
        public int SoldierCount => Mathf.Max(1, soldierCount);
        public float RallyRange => Mathf.Max(0.01f, rallyRange);
        public int UpgradeCost => Mathf.Max(0, upgradeCost);

        public Vector2 GetSlotOffset(int slotIndex)
        {
            if (soldierSpawnOffsets != null &&
                slotIndex >= 0 &&
                slotIndex < soldierSpawnOffsets.Length)
            {
                return soldierSpawnOffsets[slotIndex];
            }

            return GetDefaultOffset(slotIndex);
        }

        public void Validate()
        {
            soldierCount = Mathf.Max(1, soldierCount);
            rallyRange = Mathf.Max(0.01f, rallyRange);
            upgradeCost = Mathf.Max(0, upgradeCost);
            soldierData?.Validate();
        }

        private static Vector2 GetDefaultOffset(int slotIndex)
        {
            switch (slotIndex)
            {
                case 0:
                    return new Vector2(-0.35f, 0.15f);
                case 1:
                    return new Vector2(0f, -0.2f);
                case 2:
                    return new Vector2(0.35f, 0.15f);
                default:
                    return Vector2.zero;
            }
        }
    }

    [Serializable]
    public class SoldierData
    {
        [SerializeField] private float maxHealth = 30f;
        [Range(0f, 1f)]
        [SerializeField] private float armor;
        [SerializeField] private int minDamage = 1;
        [SerializeField] private int maxDamage = 3;
        [SerializeField] private float attackInterval = 1f;
        [SerializeField] private float moveSpeed = 2.5f;
        [SerializeField] private float detectionRange = 1.5f;
        [SerializeField] private float activityRange = 2.25f;
        [SerializeField] private float attackRange = 0.35f;
        [SerializeField] private float respawnDelay = 10f;
        [SerializeField] private float idleRegenerationPerSecond = 5f;
        [Tooltip("0.01 means 1% of max health per second.")]
        [SerializeField] private float combatRegenerationPercentPerSecond = 0.01f;
        [Tooltip("Health regeneration starts after this many seconds without taking damage.")]
        [SerializeField] private float regenerationDelayAfterDamage = 10f;
        [SerializeField] private float targetScanInterval = 0.15f;
        [Header("Blockade Queue")]
        [SerializeField] private float blockadeRadius = 0.65f;
        [SerializeField] private float waitingSpacing = 0.45f;
        [SerializeField] private float blockadeCheckInterval = 0.1f;
        [SerializeField] private float attackImpactNormalizedTime = 0.55f;
        [SerializeField] private float deathFadeDuration = 0.3f;

        public float MaxHealth => Mathf.Max(0.01f, maxHealth);
        public float Armor => Mathf.Clamp01(armor);
        public int MinDamage => Mathf.Max(0, Mathf.Min(minDamage, maxDamage));
        public int MaxDamage => Mathf.Max(MinDamage, maxDamage);
        public float AttackInterval => Mathf.Max(0.1f, attackInterval);
        public float MoveSpeed => Mathf.Max(0f, moveSpeed);
        public float DetectionRange => Mathf.Max(0f, detectionRange);
        public float ActivityRange => Mathf.Max(DetectionRange, activityRange);
        public float AttackRange => Mathf.Max(0f, attackRange);
        public float RespawnDelay => Mathf.Max(0f, respawnDelay);
        public float IdleRegenerationPerSecond => Mathf.Max(0f, idleRegenerationPerSecond);
        public float CombatRegenerationPercentPerSecond => Mathf.Max(0f, combatRegenerationPercentPerSecond);
        public float RegenerationDelayAfterDamage => Mathf.Max(0f, regenerationDelayAfterDamage);
        public float TargetScanInterval => Mathf.Max(0.05f, targetScanInterval);
        public float BlockadeRadius => Mathf.Max(0.05f, blockadeRadius);
        public float WaitingSpacing => Mathf.Max(0.1f, waitingSpacing);
        public float BlockadeCheckInterval => Mathf.Max(0.05f, blockadeCheckInterval);
        public float AttackImpactNormalizedTime => Mathf.Clamp01(attackImpactNormalizedTime);
        public float DeathFadeDuration => Mathf.Max(0.01f, deathFadeDuration);

        public void Validate()
        {
            maxHealth = Mathf.Max(0.01f, maxHealth);
            armor = Mathf.Clamp01(armor);
            minDamage = Mathf.Max(0, minDamage);
            maxDamage = Mathf.Max(minDamage, maxDamage);
            attackInterval = Mathf.Max(0.1f, attackInterval);
            moveSpeed = Mathf.Max(0f, moveSpeed);
            detectionRange = Mathf.Max(0f, detectionRange);
            activityRange = Mathf.Max(detectionRange, activityRange);
            attackRange = Mathf.Max(0f, attackRange);
            respawnDelay = Mathf.Max(0f, respawnDelay);
            idleRegenerationPerSecond = Mathf.Max(0f, idleRegenerationPerSecond);
            combatRegenerationPercentPerSecond = Mathf.Max(0f, combatRegenerationPercentPerSecond);
            regenerationDelayAfterDamage = Mathf.Max(0f, regenerationDelayAfterDamage);
            targetScanInterval = Mathf.Max(0.05f, targetScanInterval);
            blockadeRadius = Mathf.Max(0.05f, blockadeRadius);
            waitingSpacing = Mathf.Max(0.1f, waitingSpacing);
            blockadeCheckInterval = Mathf.Max(0.05f, blockadeCheckInterval);
            attackImpactNormalizedTime = Mathf.Clamp01(attackImpactNormalizedTime);
            deathFadeDuration = Mathf.Max(0.01f, deathFadeDuration);
        }
    }
}
