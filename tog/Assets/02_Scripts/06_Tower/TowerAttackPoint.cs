using System;
using UnityEngine;

[Serializable]
public sealed class TowerAttackSlot
{
    [SerializeField] private Transform projectileSpawnPoint;
    [SerializeField] private TowerAttackAnimation attackAnimation;

    public Transform ProjectileSpawnPoint => projectileSpawnPoint;
    public TowerAttackAnimation AttackAnimation => attackAnimation;
    public bool IsConfigured => projectileSpawnPoint != null;
}

[DisallowMultipleComponent]
public class TowerAttackPoint : MonoBehaviour
{
    [SerializeField] private Transform projectileSpawnPoint;
    [SerializeField] private TowerAttackAnimation attackAnimation;
    [Tooltip("Optional attack candidates. One configured slot is selected per attack; an empty array keeps the legacy single point.")]
    [SerializeField] private TowerAttackSlot[] attackSlots;

    private int activeSlotIndex = -1;

    public int AttackSlotCount => attackSlots != null ? attackSlots.Length : 0;
    public int ActiveSlotIndex => activeSlotIndex;

    public Transform ProjectileSpawnPoint
    {
        get
        {
            TowerAttackSlot slot = GetActiveSlot();
            if (slot != null && slot.ProjectileSpawnPoint != null)
            {
                return slot.ProjectileSpawnPoint;
            }

            return projectileSpawnPoint != null ? projectileSpawnPoint : transform;
        }
    }

    public TowerAttackAnimation AttackAnimation
    {
        get
        {
            TowerAttackSlot slot = GetActiveSlot();
            if (slot != null && slot.AttackAnimation != null)
            {
                return slot.AttackAnimation;
            }

            if (attackAnimation == null)
            {
                attackAnimation = GetComponent<TowerAttackAnimation>();
            }

            return attackAnimation;
        }
    }

    public bool SelectAttackSlot()
    {
        int validCount = 0;
        for (int i = 0; i < AttackSlotCount; i++)
        {
            if (attackSlots[i] != null && attackSlots[i].IsConfigured)
            {
                validCount++;
            }
        }

        if (validCount == 0)
        {
            activeSlotIndex = -1;
            return projectileSpawnPoint != null || transform != null;
        }

        int selectedOrdinal = UnityEngine.Random.Range(0, validCount);
        for (int i = 0; i < AttackSlotCount; i++)
        {
            if (attackSlots[i] == null || attackSlots[i].IsConfigured == false)
            {
                continue;
            }

            if (selectedOrdinal == 0)
            {
                activeSlotIndex = i;
                return true;
            }

            selectedOrdinal--;
        }

        activeSlotIndex = -1;
        return false;
    }

    public void ResetSelection()
    {
        activeSlotIndex = -1;
    }

    public Transform GetSlotSpawnPoint(int index)
    {
        return index >= 0 && index < AttackSlotCount && attackSlots[index] != null
            ? attackSlots[index].ProjectileSpawnPoint
            : null;
    }

    public TowerAttackAnimation GetSlotAnimation(int index)
    {
        return index >= 0 && index < AttackSlotCount && attackSlots[index] != null
            ? attackSlots[index].AttackAnimation
            : null;
    }

    private TowerAttackSlot GetActiveSlot()
    {
        return activeSlotIndex >= 0 && activeSlotIndex < AttackSlotCount
            ? attackSlots[activeSlotIndex]
            : null;
    }
}
