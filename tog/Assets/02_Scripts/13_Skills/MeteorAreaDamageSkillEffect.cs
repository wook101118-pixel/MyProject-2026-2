using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class MeteorAreaDamageSkillEffect : SkillEffectBehaviour
{
    [Min(0.01f)]
    [SerializeField] private float fallDuration = 1f;
    [Min(0f)]
    [SerializeField] private float startHeight = 7f;
    [SerializeField] private float rotationSpeed = 240f;
    [SerializeField] private GameObject impactEffectPrefab;

    private bool executing;

    public override bool Execute(SkillExecutionContext context)
    {
        if (executing || context.SkillData == null)
        {
            return false;
        }

        executing = true;
        StartCoroutine(FallAndImpact(context));
        return true;
    }

    private IEnumerator FallAndImpact(SkillExecutionContext context)
    {
        Vector3 impactPosition = context.TargetPosition;
        Vector3 startPosition = impactPosition + Vector3.up * startHeight;
        transform.position = startPosition;
        float duration = Mathf.Max(0.01f, fallDuration);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            transform.position = Vector3.Lerp(startPosition, impactPosition, t);
            transform.Rotate(0f, 0f, rotationSpeed * Time.deltaTime);
            yield return null;
        }

        transform.position = impactPosition;
        AreaDamageSkillExecutor.Apply(context, gameObject);

        if (impactEffectPrefab != null)
        {
            ProjectileImpactVisualSpawner.Spawn(
                impactEffectPrefab,
                impactPosition,
                context.SkillData.EffectRadius);
        }

        Destroy(gameObject, Mathf.Max(0f, context.SkillData.Duration));
    }
}
