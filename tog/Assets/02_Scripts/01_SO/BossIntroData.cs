using UnityEngine;

namespace _02_Scripts._01_Datas
{
    [CreateAssetMenu(menuName = "GameData/BossIntroData")]
    public class BossIntroData : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string bossId;

        [Header("Text")]
        [SerializeField] private string bossTitle;
        [SerializeField] private string bossName;

        [Header("Visual")]
        [SerializeField] private Sprite bossSprite;
        [SerializeField] private Color backgroundColor = new Color(1f, 0.45f, 0.08f, 0.82f);
        [SerializeField] private Color bannerColor = new Color(0.04f, 0.025f, 0.02f, 0.92f);
        [SerializeField] private Color titleColor = Color.white;
        [SerializeField] private Color nameColor = new Color(1f, 0.92f, 0.16f, 1f);

        [Header("Audio")]
        [SerializeField] private bool hasIntroSound;
        [SerializeField] private SoundId introSoundId = SoundId.WaveStart;

        [Header("Timing")]
        [Min(0f)]
        [SerializeField] private float displayDuration = 2.5f;

        public string BossId => string.IsNullOrWhiteSpace(bossId) ? string.Empty : bossId.Trim();
        public string BossTitle => bossTitle;
        public string BossName => bossName;
        public Sprite BossSprite => bossSprite;
        public Color BackgroundColor => backgroundColor;
        public Color BannerColor => bannerColor;
        public Color TitleColor => titleColor;
        public Color NameColor => nameColor;
        public bool HasIntroSound => hasIntroSound;
        public SoundId IntroSoundId => introSoundId;
        public float DisplayDuration => displayDuration;

        public bool HasValidBossId => string.IsNullOrWhiteSpace(BossId) == false;

        public bool TryGetIntroSoundId(out SoundId soundId)
        {
            soundId = introSoundId;
            return hasIntroSound;
        }

        private void OnValidate()
        {
            displayDuration = Mathf.Max(0f, displayDuration);

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            WarnIfBossIdIsEmpty();
            WarnIfDuplicateBossIdIsLoaded();
#endif
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private void WarnIfBossIdIsEmpty()
        {
            if (string.IsNullOrWhiteSpace(bossId) == false)
            {
                return;
            }

            Debug.LogWarning($"{nameof(BossIntroData)} '{name}' needs a stable Boss Id. Do not use Boss Name as the ID.", this);
        }

        private void WarnIfDuplicateBossIdIsLoaded()
        {
            string normalizedBossId = BossId;
            if (string.IsNullOrWhiteSpace(normalizedBossId))
            {
                return;
            }

            BossIntroData[] loadedIntroData = Resources.FindObjectsOfTypeAll<BossIntroData>();
            for (int i = 0; i < loadedIntroData.Length; i++)
            {
                BossIntroData other = loadedIntroData[i];
                if (other == null || other == this)
                {
                    continue;
                }

                if (string.Equals(other.BossId, normalizedBossId, System.StringComparison.Ordinal))
                {
                    Debug.LogWarning(
                        $"{nameof(BossIntroData)} Boss Id '{normalizedBossId}' is also used by '{other.name}'. Boss Id values should be unique.",
                        this);
                    return;
                }
            }
        }
#endif
    }
}
