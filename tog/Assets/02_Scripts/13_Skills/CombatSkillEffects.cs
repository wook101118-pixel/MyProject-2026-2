using UnityEngine;

public static class AreaDamageSkillExecutor
{
    public static bool Apply(SkillExecutionContext context, GameObject source)
    {
        SkillData data = context.SkillData;
        if (data == null || data.Damage <= 0 || data.EffectRadius <= 0f || data.ValidTargetLayers.value == 0)
        {
            return false;
        }

        AreaDamageRequest request = new AreaDamageRequest(
            context.TargetPosition,
            data.EffectRadius,
            data.Damage,
            0,
            data.ValidTargetLayers,
            DamageFaction.Enemy,
            DamageType.Magic,
            source);
        new AreaDamageResolver2D().ResolveAndApply(request);
        return true;
    }
}
