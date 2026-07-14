using System;
using UnityEngine;

[DisallowMultipleComponent]
public class EnemyDeathHandler : MonoBehaviour
{
    private EnemyAnimation enemyAnimation;
    private Action completeCallback;
    private bool isRunning;

    public void Initialize(EnemyAnimation animation)
    {
        enemyAnimation = animation;
    }

    public bool Begin(Action onComplete)
    {
        if (enemyAnimation == null)
        {
            return false;
        }

        Cancel();

        isRunning = true;
        completeCallback = onComplete;
        enemyAnimation.PlayDeath(enemyAnimation.GetDeathDuration(), Complete);
        return true;
    }

    public void Cancel()
    {
        isRunning = false;
        completeCallback = null;
        enemyAnimation?.CancelDeath();
    }

    private void Complete()
    {
        if (isRunning == false)
        {
            return;
        }

        isRunning = false;
        Action callback = completeCallback;
        completeCallback = null;
        callback?.Invoke();
    }
}
