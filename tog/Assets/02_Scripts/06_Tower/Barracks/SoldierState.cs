public enum SoldierState
{
    Spawning,
    MovingToRally,
    Idle,
    Chasing,
    Fighting,
    Dead,
    Respawning
}

public enum SoldierDespawnReason
{
    Death,
    TowerSold,
    TowerDestroyed,
    UpgradeReplacement,
    SceneCleanup,
    ManualCleanup
}
