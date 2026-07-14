using System.Collections.Generic;
using _02_Scripts._05_Enemy;
using UnityEngine;

public readonly struct SkillExecutionContext
{
    public SkillExecutionContext(
        SkillData skillData,
        Vector3 origin,
        Vector3 targetPosition,
        EnemySpawner enemySpawner)
    {
        SkillData = skillData;
        Origin = origin;
        TargetPosition = targetPosition;
        EnemySpawner = enemySpawner;
    }

    public SkillData SkillData { get; }
    public Vector3 Origin { get; }
    public Vector3 TargetPosition { get; }
    public EnemySpawner EnemySpawner { get; }
    public IReadOnlyList<Enemy> Enemies => EnemySpawner != null ? EnemySpawner.EnemyList : null;
}

public interface ISkillEffect
{
    bool Execute(SkillExecutionContext context);
}

public interface ISkillUseRule
{
    bool CanSelectSlot(int slotIndex, SkillData skillData);
    bool CanExecute(int slotIndex, SkillData skillData, Vector3 targetPosition);
}

public readonly struct SkillExecutionResult
{
    public SkillExecutionResult(
        int slotIndex,
        SkillData skillData,
        Vector3 targetPosition,
        GameObject effectObject,
        bool succeeded)
    {
        SlotIndex = slotIndex;
        SkillData = skillData;
        TargetPosition = targetPosition;
        EffectObject = effectObject;
        Succeeded = succeeded;
    }

    public int SlotIndex { get; }
    public SkillData SkillData { get; }
    public Vector3 TargetPosition { get; }
    public GameObject EffectObject { get; }
    public bool Succeeded { get; }
}

public abstract class SkillEffectBehaviour : MonoBehaviour, ISkillEffect
{
    public abstract bool Execute(SkillExecutionContext context);
}
