using UnityEngine;

[DisallowMultipleComponent]
public class SoldierBlockController : MonoBehaviour
{
    private SoldierUnit owner;

    public Enemy ReservedEnemy { get; private set; }
    public Enemy BlockedEnemy { get; private set; }
    public Enemy CurrentTarget => BlockedEnemy != null ? BlockedEnemy : ReservedEnemy;
    public bool HasReservation => ReservedEnemy != null;
    public bool HasBlock => BlockedEnemy != null;

    public void Initialize(SoldierUnit soldierOwner)
    {
        owner = soldierOwner;
        ClearLocalReferences();
    }

    public bool TryReserve(Enemy enemy)
    {
        if (owner == null ||
            owner.CanBlockEnemy == false ||
            enemy == null ||
            ReservedEnemy != null ||
            BlockedEnemy != null)
        {
            return false;
        }

        if (enemy.TryReserveForBarracks(owner) == false)
        {
            return false;
        }

        ReservedEnemy = enemy;
        return true;
    }

    public bool TryBlockReserved()
    {
        if (ReservedEnemy == null || owner == null)
        {
            return false;
        }

        Enemy target = ReservedEnemy;
        if (target.TryBlockForBarracks(owner) == false)
        {
            ReleaseReservation();
            return false;
        }

        ReservedEnemy = null;
        BlockedEnemy = target;
        return true;
    }

    public void ReleaseReservation()
    {
        if (ReservedEnemy == null)
        {
            return;
        }

        Enemy target = ReservedEnemy;
        ReservedEnemy = null;
        target.ReleaseBarracksReservation(owner);
    }

    public void ReleaseBlock()
    {
        if (BlockedEnemy == null)
        {
            return;
        }

        Enemy target = BlockedEnemy;
        BlockedEnemy = null;
        target.ReleaseBarracksBlock(owner);
    }

    public void ReleaseAll()
    {
        ReleaseReservation();
        ReleaseBlock();
        ClearLocalReferences();
    }

    public void NotifyEnemyReleased(Enemy enemy)
    {
        if (enemy == null)
        {
            return;
        }

        if (ReservedEnemy == enemy)
        {
            ReservedEnemy = null;
        }

        if (BlockedEnemy == enemy)
        {
            BlockedEnemy = null;
        }
    }

    public void ClearLocalReferences()
    {
        ReservedEnemy = null;
        BlockedEnemy = null;
    }
}
