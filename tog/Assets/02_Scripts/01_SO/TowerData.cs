using System;
using UnityEngine;

namespace _02_Scripts._05_Enemy
{
    public readonly struct TowerPanelVisual
    {
        public TowerPanelVisual(
            Sprite primarySprite,
            Sprite overlaySprite,
            Vector2 overlayAnchor,
            Vector2 overlaySizeRatio,
            float overlayRotation,
            bool overlayFlipX,
            bool overlayFlipY)
        {
            PrimarySprite = primarySprite;
            OverlaySprite = overlaySprite;
            OverlayAnchor = overlayAnchor;
            OverlaySizeRatio = overlaySizeRatio;
            OverlayRotation = overlayRotation;
            OverlayFlipX = overlayFlipX;
            OverlayFlipY = overlayFlipY;
        }

        public Sprite PrimarySprite { get; }
        public Sprite OverlaySprite { get; }
        public Vector2 OverlayAnchor { get; }
        public Vector2 OverlaySizeRatio { get; }
        public float OverlayRotation { get; }
        public bool OverlayFlipX { get; }
        public bool OverlayFlipY { get; }
        public bool HasOverlay => OverlaySprite != null;

        public static TowerPanelVisual FromSprite(Sprite sprite)
        {
            return new TowerPanelVisual(sprite, null, Vector2.zero, Vector2.zero, 0f, false, false);
        }
    }

    [Serializable]
    public class TowerLevelData
    {
        private const int CurrentAttackTimingVersion = 1;

        [SerializeField] private int attackDamage = 1;
        [SerializeField] private float attackRate = 1f;
        [Min(0f)]
        [SerializeField] private float firstAttackTime;
        [SerializeField, HideInInspector] private int attackTimingVersion;
        [SerializeField] private float attackRange = 2f;
        [SerializeField] private int upgradeGold;
        [Header("Visuals")]
        [SerializeField] private Sprite worldSprite;
        [SerializeField] private Sprite panelSprite;
        [SerializeField] private Sprite panelOverlaySprite;
        [SerializeField] private Vector2 panelOverlayAnchor = new Vector2(0.5f, 0.5f);
        [SerializeField] private Vector2 panelOverlaySizeRatio = new Vector2(0.3f, 0.3f);
        [SerializeField] private float panelOverlayRotation;
        [SerializeField] private bool panelOverlayFlipX;
        [SerializeField] private bool panelOverlayFlipY;

        public int AttackDamage => attackDamage;
        public float AttackRate => attackRate;
        public float FirstAttackTime => firstAttackTime;
        public float AttackRange => attackRange;
        public int UpgradeGold => upgradeGold;
        public Sprite WorldSprite => worldSprite;
        public Sprite PanelSprite => panelSprite;
        public TowerPanelVisual PanelVisual => new TowerPanelVisual(
            panelSprite,
            panelOverlaySprite,
            panelOverlayAnchor,
            panelOverlaySizeRatio,
            panelOverlayRotation,
            panelOverlayFlipX,
            panelOverlayFlipY);

        public TowerLevelData()
        {
            firstAttackTime = attackRate;
            attackTimingVersion = CurrentAttackTimingVersion;
        }

        public TowerLevelData(int damage, float rate, float range, int upgradeCost)
        {
            attackDamage = damage;
            attackRate = rate;
            firstAttackTime = rate;
            attackTimingVersion = CurrentAttackTimingVersion;
            attackRange = range;
            upgradeGold = upgradeCost;
        }

        public void Validate()
        {
            attackDamage = Mathf.Max(0, attackDamage);
            attackRate = Mathf.Max(0.01f, attackRate);

            if (attackTimingVersion < CurrentAttackTimingVersion)
            {
                firstAttackTime = attackRate;
                attackTimingVersion = CurrentAttackTimingVersion;
            }

            firstAttackTime = Mathf.Max(0f, firstAttackTime);
            attackRange = Mathf.Max(0f, attackRange);
            upgradeGold = Mathf.Max(0, upgradeGold);
            panelOverlayAnchor.x = Mathf.Clamp01(panelOverlayAnchor.x);
            panelOverlayAnchor.y = Mathf.Clamp01(panelOverlayAnchor.y);
            panelOverlaySizeRatio.x = Mathf.Max(0f, panelOverlaySizeRatio.x);
            panelOverlaySizeRatio.y = Mathf.Max(0f, panelOverlaySizeRatio.y);
        }
    }

    [CreateAssetMenu(menuName = "GameData/TowerData")]
    public class TowerData : ScriptableObject
    {
        /// <summary>
        /// Single source of truth for every tower's maximum level (L1 → L2 → L3).
        /// All tower kinds share this rule instead of hardcoding the number per asset.
        /// </summary>
        public const int SharedMaxLevel = 3;

        [SerializeField] private string towerName;
        [SerializeField] private GameObject towerPrefab;
        [SerializeField] private GameObject projectilePrefab;
        [SerializeField] private RuntimeAnimatorController attackAnimatorController;
        [SerializeField] private SoundId attackSoundId = SoundId.TowerAttackArrow;
        [SerializeField] private int buildGold = 50;
        [SerializeField] private float attackRange = 2f;
        [SerializeField] private float attackRate = 1f;
        [SerializeField] private int attackDamage = 1;
        [Min(1)]
        [SerializeField] private int maxLevel = SharedMaxLevel;
        [SerializeField] private TowerLevelData[] levels =
        {
            new TowerLevelData(1, 1f, 2f, 0),
            new TowerLevelData(2, 0.85f, 2.5f, 40),
            new TowerLevelData(3, 0.7f, 3f, 80)
        };

        public string TowerName => towerName;
        public GameObject TowerPrefab => towerPrefab;
        public GameObject ProjectilePrefab => projectilePrefab;
        public RuntimeAnimatorController AttackAnimatorController => attackAnimatorController;
        public SoundId AttackSoundId => attackSoundId;
        public int BuildGold => buildGold;
        public float AttackRange => attackRange;
        public float AttackRate => attackRate;
        public int AttackDamage => attackDamage;
        public int MaxLevel => SharedMaxLevel;

        public TowerLevelData GetLevelData(int level)
        {
            int clampedLevel = Mathf.Clamp(level, 1, MaxLevel);
            int index = clampedLevel - 1;

            if (levels != null && index >= 0 && index < levels.Length && levels[index] != null)
            {
                return levels[index];
            }

            return new TowerLevelData(attackDamage, attackRate, attackRange, 0);
        }

        public int GetUpgradeCostToLevel(int targetLevel)
        {
            if (targetLevel <= 1 || targetLevel > MaxLevel)
            {
                return 0;
            }

            return GetLevelData(targetLevel).UpgradeGold;
        }

        private void OnValidate()
        {
            buildGold = Mathf.Max(0, buildGold);
            attackRange = Mathf.Max(0f, attackRange);
            attackRate = Mathf.Max(0.01f, attackRate);
            attackDamage = Mathf.Max(0, attackDamage);
            maxLevel = SharedMaxLevel;

            if (levels == null || levels.Length == 0)
            {
                levels = new[] { new TowerLevelData(attackDamage, attackRate, attackRange, 0) };
            }

            for (int i = 0; i < levels.Length; i++)
            {
                if (levels[i] == null)
                {
                    levels[i] = new TowerLevelData(attackDamage, attackRate, attackRange, 0);
                }

                levels[i].Validate();
            }
        }
    }
}
