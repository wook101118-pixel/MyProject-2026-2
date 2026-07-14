using System;
using UnityEngine;

namespace _02_Scripts._03_Manager
{
    public sealed class WaveIntermissionController : MonoBehaviour
    {
        [SerializeField] private WaveManager waveManager;
        [SerializeField] private PlayerGold playerGold;
        [SerializeField] private GameTimeController gameTimeController;
        [SerializeField] private GameAudioService audioService;
        [SerializeField, Min(0f)] private float totalCooldown = 10f;
        [SerializeField] private EarlyWaveRewardPolicy rewardPolicy = new EarlyWaveRewardPolicy();

        private float remainingTime;
        private bool countdownActive;
        private bool startRequestInProgress;
        private bool automaticStartEnabled = true;

        public float TotalCooldown => totalCooldown;
        public float RemainingTime => remainingTime;
        public bool IsCountingDown => countdownActive;
        public bool CanStartEarly => countdownActive && startRequestInProgress == false &&
                                     waveManager != null && waveManager.HasNextWave &&
                                     IsCountdownState() && IsPaused == false;
        public EarlyWaveRewardPolicy RewardPolicy => rewardPolicy;
        public event Action<float> RemainingTimeChanged;

        public void SetAutomaticStartEnabled(bool enabled)
        {
            automaticStartEnabled = enabled;
        }

        private void OnEnable()
        {
            if (waveManager == null)
            {
                return;
            }

            waveManager.StateChanged -= HandleWaveStateChanged;
            waveManager.StateChanged += HandleWaveStateChanged;
            waveManager.WaveSpawnCompleted -= HandleWaveSpawnCompleted;
            waveManager.WaveSpawnCompleted += HandleWaveSpawnCompleted;
            waveManager.WaveStarted -= HandleWaveStarted;
            waveManager.WaveStarted += HandleWaveStarted;
            if (gameTimeController != null)
            {
                gameTimeController.PauseStateChanged -= HandlePauseStateChanged;
                gameTimeController.PauseStateChanged += HandlePauseStateChanged;
            }
            HandleWaveStateChanged(waveManager.CurrentState);

            if (waveManager.CurrentWaveSpawnCompleted && waveManager.HasNextWave && IsCountdownState())
            {
                BeginCountdown();
            }
        }

        private void OnDisable()
        {
            if (waveManager != null)
            {
                waveManager.StateChanged -= HandleWaveStateChanged;
                waveManager.WaveSpawnCompleted -= HandleWaveSpawnCompleted;
                waveManager.WaveStarted -= HandleWaveStarted;
            }

            if (gameTimeController != null)
            {
                gameTimeController.PauseStateChanged -= HandlePauseStateChanged;
            }

            CancelCountdown();
            startRequestInProgress = false;
        }

        private void Update()
        {
            if (countdownActive == false || waveManager == null)
            {
                return;
            }

            if (IsCountdownState() == false || waveManager.HasNextWave == false)
            {
                CancelCountdown();
                return;
            }

            if (IsPaused)
            {
                return;
            }

            SetRemainingTime(Mathf.Max(0f, remainingTime - Time.deltaTime));
            if (remainingTime > 0f || startRequestInProgress || automaticStartEnabled == false)
            {
                return;
            }

            bool started;
            startRequestInProgress = true;
            try
            {
                started = waveManager.TryStartNextWave();
            }
            finally
            {
                startRequestInProgress = false;
            }

            if (started == false && IsCountdownState() && waveManager.HasNextWave)
            {
                countdownActive = true;
            }
        }

        public bool TryStartEarly()
        {
            if (waveManager == null || playerGold == null || CanStartEarly == false)
            {
                return false;
            }

            int reward = rewardPolicy.Calculate(remainingTime, totalCooldown);
            bool started;
            startRequestInProgress = true;
            try
            {
                started = waveManager.TryStartNextWave();
            }
            finally
            {
                startRequestInProgress = false;
            }

            if (started == false)
            {
                return false;
            }

            playerGold.CurrentGold += reward;
            return true;
        }

        public int CalculateReward(float timeRemaining)
        {
            return rewardPolicy.Calculate(timeRemaining, totalCooldown);
        }

        private void HandleWaveStateChanged(WaveState state)
        {
            if (state == WaveState.Preparation || state == WaveState.Victory || state == WaveState.Defeat)
            {
                CancelCountdown();
            }
        }

        private void HandleWaveSpawnCompleted(int waveNumber)
        {
            if (waveManager != null &&
                waveNumber == waveManager.CurrentWaveIndex + 1 &&
                waveManager.HasNextWave &&
                IsCountdownState())
            {
                BeginCountdown();
                return;
            }

            CancelCountdown();
        }

        private void HandleWaveStarted(int waveNumber)
        {
            if (waveManager == null || waveManager.CurrentWaveSpawnCompleted == false)
            {
                CancelCountdown();
            }
        }

        private void HandlePauseStateChanged(bool paused)
        {
            RemainingTimeChanged?.Invoke(remainingTime);
        }

        private void BeginCountdown()
        {
            bool wasCountingDown = countdownActive;
            countdownActive = true;
            SetRemainingTime(totalCooldown);
            if (wasCountingDown == false)
            {
                audioService?.PlayImportant(SoundId.WaveReady);
            }
        }

        private bool IsCountdownState()
        {
            return waveManager != null &&
                   (waveManager.CurrentState == WaveState.WaveRunning ||
                    waveManager.CurrentState == WaveState.BetweenWaves);
        }

        private bool IsPaused => gameTimeController != null && gameTimeController.IsPaused;

        private void CancelCountdown()
        {
            countdownActive = false;
            SetRemainingTime(0f);
        }

        private void SetRemainingTime(float value)
        {
            remainingTime = Mathf.Max(0f, value);
            RemainingTimeChanged?.Invoke(remainingTime);
        }

        private void OnValidate()
        {
            totalCooldown = Mathf.Max(0f, totalCooldown);
            rewardPolicy ??= new EarlyWaveRewardPolicy();
            rewardPolicy.ClampSerializedValues();
        }
    }
}
