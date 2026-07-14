using UnityEngine;

[DisallowMultipleComponent]
public sealed class TutorialSkillUseRule : MonoBehaviour, ISkillUseRule
{
    private int allowedSlotIndex = -1;
    private Collider2D allowedArea;
    private bool unrestricted;

    public int AllowedSlotIndex => allowedSlotIndex;
    public Collider2D AllowedArea => allowedArea;
    public bool IsUnrestricted => unrestricted;

    public void LockAll()
    {
        unrestricted = false;
        allowedSlotIndex = -1;
        allowedArea = null;
    }

    public void Allow(int slotIndex, Collider2D practiceArea)
    {
        unrestricted = false;
        allowedSlotIndex = slotIndex;
        allowedArea = practiceArea;
    }

    public void UnlockAll()
    {
        unrestricted = true;
        allowedSlotIndex = -1;
        allowedArea = null;
    }

    public bool CanSelectSlot(int slotIndex, SkillData skillData)
    {
        return unrestricted || skillData != null && slotIndex == allowedSlotIndex;
    }

    public bool CanExecute(int slotIndex, SkillData skillData, Vector3 targetPosition)
    {
        if (unrestricted)
        {
            return true;
        }

        return skillData != null && slotIndex == allowedSlotIndex && allowedArea != null &&
               allowedArea.bounds.Contains(new Vector3(targetPosition.x, targetPosition.y, allowedArea.bounds.center.z));
    }
}
