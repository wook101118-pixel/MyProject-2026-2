using _02_Scripts._05_Enemy;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class WizardTowerProjectile : MonoBehaviour, ITowerProjectile
{
    [SerializeField] private float moveSpeed = 7f;
    [SerializeField] private float hitDistance = 0.08f;
    [SerializeField] private float rotationOffset = -90f;

    private readonly WizardAreaDamageResolver damageResolver = new WizardAreaDamageResolver();

    private ProjectileLaunchContext context;
    private ProjectileSparkleEffect sparkleEffect;
    private int targetLifeVersion;
    private bool reservationActive;
    private bool finished;

    public bool Initialize(ProjectileLaunchContext launchContext)
    {
        if (launchContext.Target == null ||
            launchContext.TargetHp == null ||
            launchContext.PrimaryEnemy == null)
        {
            return false;
        }

        context = launchContext;
        targetLifeVersion = launchContext.TargetHp.LifeVersion;
        reservationActive = true;
        finished = false;
        sparkleEffect ??= GetComponent<ProjectileSparkleEffect>();
        sparkleEffect?.Play();
        return true;
    }

    private void Update()
    {
        if (finished)
        {
            return;
        }

        if (IsTargetLifeValid() == false)
        {
            FinishWithoutHit(false);
            return;
        }

        if (context.Target.gameObject.activeInHierarchy == false || context.TargetHp.IsDead)
        {
            FinishWithoutHit();
            return;
        }

        Vector3 targetPosition = context.Target.position;
        targetPosition.z = transform.position.z;
        Vector3 direction = targetPosition - transform.position;
        Rotate(direction);
        transform.position = Vector3.MoveTowards(
            transform.position,
            targetPosition,
            Mathf.Max(0.01f, moveSpeed) * Time.deltaTime);

        if ((transform.position - targetPosition).sqrMagnitude <= hitDistance * hitDistance)
        {
            Explode(targetPosition);
        }
    }

    private void Explode(Vector3 center)
    {
        if (finished)
        {
            return;
        }

        WizardAreaDamageResult result;
        if (context.AttackProfile.Impact.UsesAreaDamage)
        {
            result = damageResolver.ResolveAndApply(
                context.Enemies,
                context.PrimaryEnemy,
                context.TargetHp,
                targetLifeVersion,
                center,
                context.Damage,
                context.AttackProfile,
                reservationActive);
        }
        else
        {
            bool consumed = ApplySingleTargetDamage();
            result = new WizardAreaDamageResult(consumed ? 1 : 0, consumed);
        }

        if (result.PrimaryReservationConsumed)
        {
            reservationActive = false;
        }
        else
        {
            ReleaseReservation();
        }

        ProjectileImpactVisualSpawner.Spawn(
            context.AttackProfile.Impact.VisualPrefab,
            center,
            context.AttackProfile.Impact.VisualSize);
        sparkleEffect?.StopAndClear();
        finished = true;
        Destroy(gameObject);
    }

    private bool ApplySingleTargetDamage()
    {
        if (reservationActive == false || IsTargetLifeValid() == false || context.TargetHp.IsDead)
        {
            return false;
        }

        context.TargetHp.ApplyReservedDamage(context.Damage);
        return true;
    }

    private void Rotate(Vector3 direction)
    {
        if (direction.sqrMagnitude <= 0.0001f)
        {
            return;
        }

        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, angle + rotationOffset);
    }

    private bool IsTargetLifeValid()
    {
        return context.Target != null &&
               context.TargetHp != null &&
               context.TargetHp.LifeVersion == targetLifeVersion;
    }

    private void FinishWithoutHit(bool releaseReservation = true)
    {
        if (finished)
        {
            return;
        }

        finished = true;
        sparkleEffect?.StopAndClear();
        if (releaseReservation)
        {
            ReleaseReservation();
        }
        else
        {
            reservationActive = false;
        }

        Destroy(gameObject);
    }

    private void ReleaseReservation()
    {
        if (reservationActive == false)
        {
            return;
        }

        if (context.TargetHp != null &&
            context.TargetHp.LifeVersion == targetLifeVersion &&
            context.TargetHp.IsDead == false)
        {
            context.TargetHp.ReleaseReservedDamage(context.Damage);
        }

        reservationActive = false;
    }

    private void OnDestroy()
    {
        if (finished == false)
        {
            ReleaseReservation();
        }
    }
}
