using UnityEngine;

[DisallowMultipleComponent]
public sealed class LightningAreaDamageSkillEffect : SkillEffectBehaviour
{
    [Min(0f)]
    [SerializeField] private float minimumVisualDuration = 0.18f;

    public override bool Execute(SkillExecutionContext context)
    {
        if (context.SkillData == null)
        {
            return false;
        }

        bool executed = AreaDamageSkillExecutor.Apply(context, gameObject);
        if (executed)
        {
            Destroy(gameObject, Mathf.Max(minimumVisualDuration, context.SkillData.Duration));
        }

        return executed;
    }
}
