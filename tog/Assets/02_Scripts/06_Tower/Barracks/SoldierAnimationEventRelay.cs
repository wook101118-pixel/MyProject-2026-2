using UnityEngine;

[DisallowMultipleComponent]
public class SoldierAnimationEventRelay : MonoBehaviour
{
    [SerializeField] private SoldierUnit soldierUnit;

    private void Awake()
    {
        if (soldierUnit == null)
        {
            soldierUnit = GetComponentInParent<SoldierUnit>();
        }
    }

    public void ApplyAttackHit()
    {
        soldierUnit?.ApplyAttackHit();
    }
}
