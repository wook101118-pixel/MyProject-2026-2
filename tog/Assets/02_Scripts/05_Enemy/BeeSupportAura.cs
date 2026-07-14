using System.Collections.Generic;
using _02_Scripts._05_Enemy;
using UnityEngine;

[DisallowMultipleComponent]
public class BeeSupportAura : MonoBehaviour
{
    private const string ModifierCategory = "BeeSupport";
    private const int DefaultBufferSize = 32;

    private readonly Collider2D[] overlapResults = new Collider2D[DefaultBufferSize];
    private readonly Dictionary<Movement2D, float> lingeringTargets = new Dictionary<Movement2D, float>();
    private readonly List<Movement2D> removalBuffer = new List<Movement2D>();

    private Enemy owner;
    private float range = 2.5f;
    private float moveSpeedMultiplier = 1.15f;
    private float lingeringDuration = 3f;
    private float scanInterval = 0.2f;
    private float nextScanTime;
    private bool isActive;
    private LayerMask enemyLayerMask;
    private ContactFilter2D contactFilter;
    private RangeIndicator2D rangeIndicator;

    public void Configure(Enemy beeOwner, EnemyData enemyData)
    {
        owner = beeOwner;

        if (enemyData == null || enemyData.ProvidesMoveSpeedSupport == false)
        {
            DeactivateAndClear();
            return;
        }

        range = enemyData.SupportRange;
        moveSpeedMultiplier = enemyData.SupportMoveSpeedMultiplier;
        lingeringDuration = enemyData.SupportLingeringDuration;
        scanInterval = Mathf.Max(0.05f, enemyData.SupportScanInterval);
        enemyLayerMask = LayerMask.GetMask("Enemy");
        if (enemyLayerMask.value == 0)
        {
            enemyLayerMask = Physics2D.AllLayers;
        }

        contactFilter = new ContactFilter2D();
        contactFilter.SetLayerMask(enemyLayerMask);
        contactFilter.useTriggers = true;
        contactFilter.useLayerMask = true;

        EnsureRangeIndicator();
        rangeIndicator.SetColor(new Color(1f, 0.9f, 0.25f, 0.45f));
        rangeIndicator.Show(range);
        isActive = true;
        nextScanTime = 0f;
    }

    public void DeactivateAndClear()
    {
        isActive = false;

        foreach (Movement2D target in lingeringTargets.Keys)
        {
            if (target != null)
            {
                target.RemoveSpeedModifier(this);
            }
        }

        lingeringTargets.Clear();

        if (rangeIndicator != null)
        {
            rangeIndicator.Hide();
        }
    }

    private void Update()
    {
        if (isActive == false || owner == null || owner.State != EnemyState.Moving)
        {
            return;
        }

        if (Time.time >= nextScanTime)
        {
            ScanTargets();
            nextScanTime = Time.time + scanInterval;
        }

        UpdateLingeringTargets();
    }

    private void ScanTargets()
    {
        int count = Physics2D.OverlapCircle(transform.position, range, contactFilter, overlapResults);
        for (int i = 0; i < count; i++)
        {
            Collider2D hit = overlapResults[i];
            if (hit == null)
            {
                continue;
            }

            Enemy enemy = hit.GetComponentInParent<Enemy>();
            if (enemy == null || enemy == owner || enemy.CanReceiveSupport == false)
            {
                continue;
            }

            Movement2D movement = enemy.Movement;
            if (movement == null)
            {
                continue;
            }

            movement.SetSpeedModifier(this, ModifierCategory, moveSpeedMultiplier);
            lingeringTargets[movement] = Time.time + lingeringDuration;
        }
    }

    private void UpdateLingeringTargets()
    {
        removalBuffer.Clear();

        foreach (KeyValuePair<Movement2D, float> pair in lingeringTargets)
        {
            Movement2D target = pair.Key;
            if (target == null || target.gameObject.activeInHierarchy == false || Time.time >= pair.Value)
            {
                removalBuffer.Add(target);
            }
        }

        for (int i = 0; i < removalBuffer.Count; i++)
        {
            Movement2D target = removalBuffer[i];
            if (target != null)
            {
                target.RemoveSpeedModifier(this);
            }

            lingeringTargets.Remove(target);
        }
    }

    private void EnsureRangeIndicator()
    {
        if (rangeIndicator == null)
        {
            rangeIndicator = GetComponent<RangeIndicator2D>();
        }

        if (rangeIndicator == null)
        {
            rangeIndicator = gameObject.AddComponent<RangeIndicator2D>();
        }
    }

    private void OnDisable()
    {
        DeactivateAndClear();
    }
}
