using UnityEngine;

public interface ITowerDestructible
{
    Transform TowerTransform { get; }
    GameObject TowerGameObject { get; }
    bool IsValidDestructionTarget { get; }
    bool DestroyWithoutRefund();
}
