using _02_Scripts._05_Enemy;
using UnityEngine;

[DisallowMultipleComponent]
public class SoldierCombat : MonoBehaviour
{
    private SoldierUnit owner;
    private SoldierAnimationController animationController;
    private SoldierData data;
    private float attackTimer;
    private bool pendingAttack;
    private bool pendingHitApplied;
    private float pendingHitTime;
    private Enemy pendingEnemy;

    public void Initialize(SoldierUnit soldierOwner, SoldierAnimationController soldierAnimation)
    {
        owner = soldierOwner;
        animationController = soldierAnimation;
        ResetCombat();
    }

    public void ApplyData(SoldierData soldierData)
    {
        data = soldierData;
        attackTimer = 0f;
        pendingAttack = false;
        pendingHitApplied = false;
        pendingEnemy = null;
    }

    public void Tick(Enemy blockedEnemy, float deltaTime)
    {
        if (owner == null || data == null || owner.State != SoldierState.Fighting)
        {
            return;
        }

        if (pendingAttack)
        {
            pendingHitTime -= deltaTime;
            if (pendingHitTime <= 0f)
            {
                ApplyPendingHit();
            }
        }

        attackTimer -= deltaTime;
        if (attackTimer > 0f || pendingAttack)
        {
            return;
        }

        if (owner.CanAttack(blockedEnemy) == false)
        {
            return;
        }

        pendingEnemy = blockedEnemy;
        pendingAttack = true;
        pendingHitApplied = false;
        pendingHitTime = data.AttackInterval * data.AttackImpactNormalizedTime;
        attackTimer = data.AttackInterval;
        animationController?.SetDirection(blockedEnemy.transform.position - transform.position);
        animationController?.PlayAttack();
    }

    public void ApplyAnimationHit()
    {
        ApplyPendingHit();
    }

    public void ResetCombat()
    {
        attackTimer = 0f;
        pendingAttack = false;
        pendingHitApplied = false;
        pendingHitTime = 0f;
        pendingEnemy = null;
    }

    private void ApplyPendingHit()
    {
        if (pendingAttack == false || pendingHitApplied)
        {
            return;
        }

        pendingHitApplied = true;
        Enemy target = pendingEnemy;
        pendingAttack = false;
        pendingEnemy = null;

        if (owner == null || owner.CanAttack(target) == false || target.Health == null)
        {
            return;
        }

        int damage = Random.Range(data.MinDamage, data.MaxDamage + 1);
        if (damage > 0)
        {
            target.Health.TakeDamage(damage);
        }
    }
}
