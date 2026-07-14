using System;
using UnityEngine;

[Serializable]
public sealed class TowerCharacterAimSlot
{
    [SerializeField] private Transform anchor;
    [SerializeField] private SpriteRenderer characterRenderer;
    [SerializeField] private Transform projectileSpawnPoint;

    public Transform Anchor => anchor;
    public SpriteRenderer CharacterRenderer => characterRenderer;
    public Transform ProjectileSpawnPoint => projectileSpawnPoint;
}

[DisallowMultipleComponent]
public sealed class TowerCharacterAim : MonoBehaviour
{
    [SerializeField] private TowerCharacterAimSlot[] slots;
    [SerializeField] private bool flipXWhenFacingLeft = true;
    [SerializeField] private float horizontalFacingDeadZone = 0.05f;
    [SerializeField] private float projectileDirectionOffset;

    private Transform target;

    public int SlotCount => slots != null ? slots.Length : 0;
    public Transform Target => target;

    public void SetTarget(Transform newTarget)
    {
        target = newTarget;
        RefreshVisualState();
    }

    public void ClearTarget()
    {
        target = null;
    }

    public void RefreshVisualState()
    {
        if (target == null || target.gameObject.activeInHierarchy == false)
        {
            return;
        }

        for (int i = 0; i < SlotCount; i++)
        {
            ApplySlot(slots[i]);
        }
    }

    public TowerCharacterAimSlot GetSlot(int index)
    {
        return index >= 0 && index < SlotCount ? slots[index] : null;
    }

    private void LateUpdate()
    {
        if (target == null || target.gameObject.activeInHierarchy == false)
        {
            target = null;
            return;
        }

        RefreshVisualState();
    }

    private void ApplySlot(TowerCharacterAimSlot slot)
    {
        if (slot == null || slot.Anchor == null)
        {
            return;
        }

        Vector2 direction = target.position - slot.Anchor.position;
        if (slot.CharacterRenderer != null && Mathf.Abs(direction.x) > horizontalFacingDeadZone)
        {
            slot.CharacterRenderer.flipX = flipXWhenFacingLeft && direction.x < 0f;
        }

        if (slot.ProjectileSpawnPoint != null && direction.sqrMagnitude > 0.0001f)
        {
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            slot.ProjectileSpawnPoint.rotation = Quaternion.Euler(0f, 0f, angle + projectileDirectionOffset);
        }
    }

    private void OnDisable()
    {
        target = null;
    }

    private void OnValidate()
    {
        horizontalFacingDeadZone = Mathf.Max(0f, horizontalFacingDeadZone);
    }
}
