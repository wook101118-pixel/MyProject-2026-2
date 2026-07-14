using UnityEngine;

public interface ITowerAttackTimingPolicy
{
    void Reset();
    void BeginAttackSequence(float currentTime, float attackRate, float firstAttackTime);
    float GetCurrentAttackPeriod(float attackRate);
    void RecordSuccessfulAttack(float currentTime);
}

public sealed class TowerAttackTimingPolicy : ITowerAttackTimingPolicy
{
    private bool hasSuccessfulAttack;
    private float lastSuccessfulAttackTime;
    private bool isFirstAttackInSequence;
    private float firstAttackPeriod;

    public bool HasSuccessfulAttack => hasSuccessfulAttack;
    public float LastSuccessfulAttackTime => lastSuccessfulAttackTime;
    public bool IsFirstAttackInSequence => isFirstAttackInSequence;

    public void Reset()
    {
        hasSuccessfulAttack = false;
        lastSuccessfulAttackTime = 0f;
        isFirstAttackInSequence = false;
        firstAttackPeriod = 0f;
    }

    public void BeginAttackSequence(float currentTime, float attackRate, float firstAttackTime)
    {
        float safeAttackRate = Mathf.Max(0.01f, attackRate);
        float safeFirstAttackTime = Mathf.Max(0f, firstAttackTime);

        isFirstAttackInSequence = true;

        if (hasSuccessfulAttack == false)
        {
            firstAttackPeriod = safeFirstAttackTime;
            return;
        }

        float elapsedSinceLastSuccess = Mathf.Max(0f, currentTime - lastSuccessfulAttackTime);
        float remainingCooldown = safeAttackRate - elapsedSinceLastSuccess;
        firstAttackPeriod = remainingCooldown > 0f ? remainingCooldown : safeFirstAttackTime;
    }

    public float GetCurrentAttackPeriod(float attackRate)
    {
        return isFirstAttackInSequence
            ? firstAttackPeriod
            : Mathf.Max(0.01f, attackRate);
    }

    public void RecordSuccessfulAttack(float currentTime)
    {
        hasSuccessfulAttack = true;
        lastSuccessfulAttackTime = currentTime;
        isFirstAttackInSequence = false;
    }
}
