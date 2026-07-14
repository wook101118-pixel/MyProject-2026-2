using _02_Scripts._05_Enemy;
using UnityEngine;

public class Projectile : MonoBehaviour, ITowerProjectile
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 8f;

    [Header("Arc")]
    [SerializeField] private float arcHeightRatio = 0.18f;
    [SerializeField] private float minArcHeight = 0.25f;
    [SerializeField] private float maxArcHeight = 1.2f;

    [Header("Hit")]
    [SerializeField] private float hitDistance = 0.1f;

    [Header("Rotation")]
    [SerializeField] private float rotationOffset = -90f;

    private Transform target;
    private EnemyHp targetHp;

    private Vector3 startPosition;
    private Vector3 lastTargetPosition;

    private float elapsedTime;
    private float flightDuration;
    private float arcHeight;

    private int damage;
    private int targetLifeVersion;

    private bool hasFinished;
    private bool reservationActive;

    public bool Initialize(ProjectileLaunchContext context)
    {
        if (context.Target == null || context.TargetHp == null || context.Damage <= 0)
        {
            return false;
        }

        Setup(context.Target, context.TargetHp, context.Damage);
        return true;
    }

    public void Setup(
        Transform attackTarget,
        EnemyHp attackTargetHp,
        int attackDamage)
    {
        target = attackTarget;
        targetHp = attackTargetHp;
        damage = attackDamage;

        hasFinished = false;
        reservationActive = false;
        elapsedTime = 0f;

        startPosition = transform.position;

        if (target == null || targetHp == null)
        {
            Destroy(gameObject);
            return;
        }

        reservationActive = true;
        targetLifeVersion = targetHp.LifeVersion;

        lastTargetPosition = target.position;
        lastTargetPosition.z = startPosition.z;

        float distance =
            Vector3.Distance(startPosition, lastTargetPosition);

        float safeMoveSpeed = Mathf.Max(moveSpeed, 0.01f);

        flightDuration =
            Mathf.Max(distance / safeMoveSpeed, 0.05f);

        arcHeight = Mathf.Clamp(
            distance * arcHeightRatio,
            minArcHeight,
            maxArcHeight
        );
    }

    private void Update()
    {
        if (hasFinished)
        {
            return;
        }

        if (IsTargetLifeValid() == false)
        {
            FinishWithoutHit(false);
            return;
        }

        if (targetHp.IsDead)
        {
            FinishWithoutHit();
            return;
        }

        UpdateTargetPosition();

        elapsedTime += Time.deltaTime;

        float t = Mathf.Clamp01(
            elapsedTime / flightDuration
        );

        Vector3 nextPosition = GetArcPosition(
            startPosition,
            lastTargetPosition,
            t
        );

        // 적을 직접 바라보는 것이 아니라
        // 실제 포물선 이동 방향을 바라본다.
        Vector3 moveDirection =
            nextPosition - transform.position;

        RotateToMoveDirection(moveDirection);

        transform.position = nextPosition;

        bool flightCompleted = t >= 1f;

        bool reachedTarget =
            Vector3.Distance(
                transform.position,
                lastTargetPosition
            ) <= hitDistance;

        if (flightCompleted || reachedTarget)
        {
            HitTarget();
        }
    }

    private void UpdateTargetPosition()
    {
        if (target == null ||
            targetHp == null ||
            targetHp.IsDead)
        {
            return;
        }

        lastTargetPosition = target.position;
        lastTargetPosition.z = startPosition.z;
    }

    private Vector3 GetArcPosition(
        Vector3 start,
        Vector3 end,
        float t)
    {
        // 시작점과 도착점 사이의 기본 직선 위치
        Vector3 linePosition =
            Vector3.Lerp(start, end, t);

        // 0 → 1 → 0 형태의 포물선 높이
        float height =
            4f * arcHeight * t * (1f - t);

        return linePosition + Vector3.up * height;
    }

    private void RotateToMoveDirection(
        Vector3 direction)
    {
        if (direction.sqrMagnitude <= 0.0001f)
        {
            return;
        }

        float angle =
            Mathf.Atan2(direction.y, direction.x) *
            Mathf.Rad2Deg;

        transform.rotation = Quaternion.Euler(
            0f,
            0f,
            angle + rotationOffset
        );
    }

    private void HitTarget()
    {
        if (hasFinished)
        {
            return;
        }

        if (IsTargetLifeValid() == false)
        {
            FinishWithoutHit(false);
            return;
        }

        if (targetHp.IsDead)
        {
            FinishWithoutHit();
            return;
        }

        hasFinished = true;
        reservationActive = false;

        targetHp.ApplyReservedDamage(damage);

        Destroy(gameObject);
    }

    private void FinishWithoutHit(
        bool releaseReservation = true)
    {
        if (hasFinished)
        {
            return;
        }

        hasFinished = true;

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

    private bool IsTargetLifeValid()
    {
        return targetHp != null &&
               targetHp.LifeVersion == targetLifeVersion;
    }

    private void ReleaseReservation()
    {
        if (reservationActive == false)
        {
            return;
        }

        if (targetHp != null && targetHp.IsDead == false)
        {
            targetHp.ReleaseReservedDamage(damage);
        }

        reservationActive = false;
    }

    private void OnDestroy()
    {
        if (hasFinished)
        {
            return;
        }

        ReleaseReservation();
    }
}
