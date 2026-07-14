using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class GlobalFullHealSkillEffect : SkillEffectBehaviour
{
    [Header("Heal Visual")]
    [SerializeField] private GameObject healVisualPrefab;
    [SerializeField] private Vector3 visualOffset = new Vector3(0f, 0.8f, 0f);
    [SerializeField] private Vector3 visualScale = Vector3.one;
    [Min(0.1f)]
    [SerializeField] private float visualDuration = 1.1f;

    public override bool Execute(SkillExecutionContext context)
    {
        SoldierHealth[] activeSoldierHealth = Object.FindObjectsByType<SoldierHealth>(
            FindObjectsInactive.Exclude,
            FindObjectsSortMode.None);
        List<SoldierHealth> livingAllies = new List<SoldierHealth>(activeSoldierHealth.Length);

        for (int i = 0; i < activeSoldierHealth.Length; i++)
        {
            SoldierHealth health = activeSoldierHealth[i];
            if (health != null &&
                health.gameObject.scene.IsValid() &&
                health.isActiveAndEnabled &&
                health.gameObject.activeInHierarchy &&
                health.IsAlive)
            {
                livingAllies.Add(health);
            }
        }

        if (livingAllies.Count == 0)
        {
            return false;
        }

        for (int i = 0; i < livingAllies.Count; i++)
        {
            SoldierHealth health = livingAllies[i];
            if (health == null || health.IsAlive == false || health.gameObject.activeInHierarchy == false)
            {
                continue;
            }

            health.RestoreFullHealth();
            SpawnVisual(health.transform.position);
        }

        Destroy(gameObject, visualDuration);
        return true;
    }

    private void SpawnVisual(Vector3 soldierPosition)
    {
        if (healVisualPrefab == null)
        {
            return;
        }

        GameObject visual = Instantiate(
            healVisualPrefab,
            soldierPosition + visualOffset,
            Quaternion.identity,
            transform);
        visual.transform.localScale = visualScale;
    }

    private void OnValidate()
    {
        visualDuration = Mathf.Max(0.1f, visualDuration);
    }
}
