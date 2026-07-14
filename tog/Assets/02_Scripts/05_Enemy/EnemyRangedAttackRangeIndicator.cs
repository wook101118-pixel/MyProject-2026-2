using _02_Scripts._05_Enemy;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class EnemyRangedAttackRangeIndicator : MonoBehaviour
{
    [SerializeField] private RangeIndicator2D rangeIndicator;

    private Enemy owner;
    private float radius;
    private bool configured;

    public float Radius => radius;

    public void Configure(Enemy enemy, EnemyData data)
    {
        owner = enemy;
        radius = data != null ? data.RangedAttackRange : 0f;
        configured = data != null && data.UsesRangedSoldierAttack && radius > 0f;
        RefreshVisibility();
    }

    public void Hide()
    {
        rangeIndicator?.Hide();
    }

    private void LateUpdate()
    {
        RefreshVisibility();
    }

    private void RefreshVisibility()
    {
        if (rangeIndicator == null)
        {
            return;
        }

        if (configured && owner != null && owner.IsAlive && owner.gameObject.activeInHierarchy)
        {
            rangeIndicator.Show(owner.transform, radius);
        }
        else
        {
            rangeIndicator.Hide();
        }
    }

    private void OnEnable()
    {
        rangeIndicator?.Hide();
    }

    private void OnDisable()
    {
        rangeIndicator?.Hide();
    }
}
