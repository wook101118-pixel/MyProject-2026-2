using UnityEngine;

[CreateAssetMenu(menuName = "GameData/Enemy Abilities/Boss Tower Destruction")]
public sealed class BossTowerDestructionAbilityData : ScriptableObject
{
    [SerializeField] private bool abilityEnabled = true;
    [Min(0f)]
    [SerializeField] private float cooldown = 12f;
    [Min(0f)]
    [SerializeField] private float firstCastDelay = 4f;
    [Min(0f)]
    [SerializeField] private float castDelay = 0.6f;
    [Min(0f)]
    [SerializeField] private float impactDelay = 0.7f;
    [Min(0f)]
    [SerializeField] private float attackRange = 7f;
    [SerializeField] private GameObject lightningVfxPrefab;
    [SerializeField] private SoundId soundId = SoundId.TowerAttackMagic;

    public bool AbilityEnabled => abilityEnabled;
    public float Cooldown => Mathf.Max(0f, cooldown);
    public float FirstCastDelay => Mathf.Max(0f, firstCastDelay);
    public float CastDelay => Mathf.Max(0f, castDelay);
    public float ImpactDelay => Mathf.Max(0f, impactDelay);
    public float AttackRange => Mathf.Max(0f, attackRange);
    public GameObject LightningVfxPrefab => lightningVfxPrefab;
    public SoundId SoundId => soundId;

    private void OnValidate()
    {
        cooldown = Mathf.Max(0f, cooldown);
        firstCastDelay = Mathf.Max(0f, firstCastDelay);
        castDelay = Mathf.Max(0f, castDelay);
        impactDelay = Mathf.Max(0f, impactDelay);
        attackRange = Mathf.Max(0f, attackRange);
    }
}
