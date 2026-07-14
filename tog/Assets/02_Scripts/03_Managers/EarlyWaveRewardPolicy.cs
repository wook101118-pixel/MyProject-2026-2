using System;
using UnityEngine;

namespace _02_Scripts._03_Manager
{
    [Serializable]
    public sealed class EarlyWaveRewardPolicy
    {
        [SerializeField, Min(0)] private int minimumReward = 10;
        [SerializeField, Min(0)] private int maximumReward = 50;

        public int MinimumReward => Mathf.Min(minimumReward, maximumReward);
        public int MaximumReward => Mathf.Max(minimumReward, maximumReward);

        public int Calculate(float remainingTime, float totalCooldown)
        {
            float ratio = totalCooldown > 0f
                ? Mathf.Clamp01(remainingTime / totalCooldown)
                : 0f;

            return Mathf.RoundToInt(Mathf.Lerp(MinimumReward, MaximumReward, ratio));
        }

        public void ClampSerializedValues()
        {
            minimumReward = Mathf.Max(0, minimumReward);
            maximumReward = Mathf.Max(0, maximumReward);
        }
    }
}
