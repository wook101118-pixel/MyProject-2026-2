using System.Collections;
using _02_Scripts._05_Enemy;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Movement2D), typeof(EnemyHp))]
public sealed class EnemyTimedSlowController : MonoBehaviour
{
    private const string SlowCategory = "WizardShock";

    private Movement2D movement;
    private EnemyHp health;
    private Coroutine slowRoutine;

    private void Awake()
    {
        movement = GetComponent<Movement2D>();
        health = GetComponent<EnemyHp>();
    }

    private void OnEnable()
    {
        if (health == null)
        {
            health = GetComponent<EnemyHp>();
        }

        if (health != null)
        {
            health.LifeReset -= ClearSlow;
            health.LifeReset += ClearSlow;
        }
    }

    public void ApplySlow(float multiplier, float duration)
    {
        if (movement == null || isActiveAndEnabled == false || duration <= 0f)
        {
            return;
        }

        if (slowRoutine != null)
        {
            StopCoroutine(slowRoutine);
        }

        movement.SetSpeedModifier(this, SlowCategory, Mathf.Clamp01(multiplier));
        slowRoutine = StartCoroutine(RemoveAfter(duration));
    }

    private IEnumerator RemoveAfter(float duration)
    {
        yield return new WaitForSeconds(duration);
        slowRoutine = null;
        movement?.RemoveSpeedModifier(this);
    }

    private void ClearSlow()
    {
        if (slowRoutine != null)
        {
            StopCoroutine(slowRoutine);
            slowRoutine = null;
        }

        movement?.RemoveSpeedModifier(this);
    }

    private void OnDisable()
    {
        if (health != null)
        {
            health.LifeReset -= ClearSlow;
        }

        ClearSlow();
    }
}
