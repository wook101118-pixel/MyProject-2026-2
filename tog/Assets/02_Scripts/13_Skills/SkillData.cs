using UnityEngine;

public enum SkillTargetMode
{
    Immediate,
    WorldPosition,
    Area,
    Global
}

[CreateAssetMenu(menuName = "GameData/Skills/SkillData")]
public sealed class SkillData : ScriptableObject
{
    [Header("Identity")]
    [SerializeField] private string skillId;
    [SerializeField] private string displayName;
    [TextArea]
    [SerializeField] private string description;
    [SerializeField] private Sprite icon;

    [Header("Timing and Targeting")]
    [Min(0f)]
    [SerializeField] private float cooldown;
    [SerializeField] private SkillTargetMode targetMode;
    [Min(0f)]
    [SerializeField] private float range;
    [Min(0f)]
    [SerializeField] private float effectRadius;

    [Header("Target Validation")]
    [SerializeField] private bool requireTargetCollider;
    [SerializeField] private LayerMask validTargetLayers = ~0;

    [Header("Effect")]
    [SerializeField] private SoundId useSoundId = SoundId.SkillUse;
    [SerializeField] private GameObject effectPrefab;
    [Min(0)]
    [SerializeField] private int damage;
    [Min(0f)]
    [SerializeField] private float duration;

    public string SkillId => string.IsNullOrWhiteSpace(skillId) ? string.Empty : skillId.Trim();
    public string DisplayName => displayName;
    public string Description => description;
    public Sprite Icon => icon;
    public float Cooldown => cooldown;
    public SkillTargetMode TargetMode => targetMode;
    public float Range => range;
    public float EffectRadius => effectRadius;
    public bool RequireTargetCollider => requireTargetCollider;
    public LayerMask ValidTargetLayers => validTargetLayers;
    public SoundId UseSoundId => useSoundId;
    public GameObject EffectPrefab => effectPrefab;
    public int Damage => damage;
    public float Duration => duration;

    private void OnValidate()
    {
        cooldown = Mathf.Max(0f, cooldown);
        range = Mathf.Max(0f, range);
        effectRadius = Mathf.Max(0f, effectRadius);
        damage = Mathf.Max(0, damage);
        duration = Mathf.Max(0f, duration);

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (string.IsNullOrWhiteSpace(skillId))
        {
            Debug.LogWarning($"{nameof(SkillData)} '{name}' needs a stable Skill Id.", this);
        }
#endif
    }
}
