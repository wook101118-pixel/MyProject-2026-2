using UnityEngine;

public enum DamageType
{
    Physical = 0,
    Magic = 1
}

public enum DamageFaction
{
    Player = 0,
    Enemy = 1
}

public interface IDamageable
{
    bool IsAlive { get; }
    Transform DamageableTransform { get; }
    void TakeDamage(float amount, DamageType damageType, GameObject source);
}

public interface ILifeVersionedDamageable : IDamageable
{
    int LifeVersion { get; }
}

public interface IAreaDamageTarget : IDamageable
{
    DamageFaction Faction { get; }
}

public interface IEnemyBlocker
{
    bool CanBlockEnemy { get; }
    Transform BlockerTransform { get; }
    IDamageable DamageTarget { get; }
    void OnBlockedEnemyReleased(Enemy enemy);
}

public interface ISoldierDeploymentOwner
{
    bool IsAvailableForSoldiers { get; }
    Vector2 RallyPoint { get; }
    Vector2 GetSoldierRallyPosition(int slotIndex);
    void NotifySoldierDeathStarted(SoldierUnit soldier, int slotIndex);
    void ReleaseSoldierToPool(SoldierUnit soldier, SoldierDespawnReason reason);
}
