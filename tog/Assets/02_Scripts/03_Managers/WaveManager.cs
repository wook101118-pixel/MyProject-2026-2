using System;
using System.Collections;
using _02_Scripts._01_Datas;
using UnityEngine;

namespace _02_Scripts._03_Manager
{
    public enum WaveState
    {
        Preparation,
        WaveRunning,
        BetweenWaves,
        Victory,
        Defeat
    }

    public class WaveManager : MonoBehaviour
    {
        [SerializeField] private StageData stageData;
        [SerializeField] private EnemySpawner enemySpawner;
        [SerializeField] private GameAudioService audioService;
        [Min(0f)]
        [SerializeField] private float victoryConfirmationDuration = 2f;

        private int currentWaveIndex = -1;
        private EnemySpawner subscribedEnemySpawner;
        private bool victoryMusicPlayed;
        private bool hasAnyWaveStarted;
        private bool isStartingWave;
        private bool currentWaveSpawnCompleted;
        private Coroutine victoryConfirmationRoutine;
        private float victoryConfirmationElapsed;
        private int lastWaveStartFrame = -1;
        private WaveState currentState = WaveState.Preparation;
        
        public int CurrentWaveIndex => currentWaveIndex;
        public int TotalWaveCount => stageData != null ? stageData.WaveCount : 0;
        public bool HasAnyWaveStarted => hasAnyWaveStarted;
        public bool HasNextWave => stageData != null && currentWaveIndex < stageData.WaveCount - 1;
        public WaveState CurrentState => currentState;
        public bool CurrentWaveSpawnCompleted => currentWaveSpawnCompleted;
        public bool IsVictoryConfirmationPending => victoryConfirmationRoutine != null;
        public float VictoryConfirmationElapsed => victoryConfirmationElapsed;
        public event Action<WaveState> StateChanged;
        public event Action<int> WaveStarted;
        public event Action<int> WaveSpawnCompleted;

        private void Awake()
        {
            if (transform.parent == null)
            {
                DontDestroyOnLoad(gameObject);
            }
        }

        private void OnEnable()
        {
            SubscribeToEnemySpawner();
        }

        private void OnDisable()
        {
            CancelVictoryConfirmation();
            UnsubscribeFromEnemySpawner();
        }

        public void StartNextWave()
        {
            TryStartNextWave();
        }

        public bool TryStartNextWave()
        {
            if (isStartingWave || Time.frameCount == lastWaveStartFrame ||
                stageData == null || enemySpawner == null)
            {
                return false;
            }

            if (currentState != WaveState.Preparation &&
                currentState != WaveState.WaveRunning &&
                currentState != WaveState.BetweenWaves)
            {
                return false;
            }

            int nextWaveIndex = currentWaveIndex + 1;
            if (nextWaveIndex < 0 || nextWaveIndex >= stageData.WaveCount)
            {
                return false;
            }

            WaveInfo nextWave = stageData.GetWave(nextWaveIndex);
            if (nextWave == null)
            {
                return false;
            }

            isStartingWave = true;
            int previousWaveIndex = currentWaveIndex;
            bool previousHasAnyWaveStarted = hasAnyWaveStarted;
            WaveState previousState = currentState;

            try
            {
                SubscribeToEnemySpawner();
                currentWaveIndex = nextWaveIndex;
                hasAnyWaveStarted = true;
                currentWaveSpawnCompleted = false;
                victoryMusicPlayed = false;
                SetState(WaveState.WaveRunning);

                if (enemySpawner.TryStartWave(nextWave) == false)
                {
                    currentWaveIndex = previousWaveIndex;
                    hasAnyWaveStarted = previousHasAnyWaveStarted;
                    SetState(previousState);
                    return false;
                }

                lastWaveStartFrame = Time.frameCount;

                if (audioService != null)
                {
                    audioService.PlayImportant(SoundId.WaveStart);

                    if (currentWaveIndex >= stageData.WaveCount - 1)
                    {
                        audioService.PlayImportant(SoundId.LastWaveWarning);
                    }
                }
            }
            finally
            {
                isStartingWave = false;
            }

            WaveStarted?.Invoke(currentWaveIndex + 1);
            return true;
        }

        private void HandleWaveCleared()
        {
            if (currentState == WaveState.Defeat || currentState == WaveState.Victory)
            {
                return;
            }

            if (IsFinalWaveReadyForVictoryConfirmation())
            {
                BeginVictoryConfirmation();
                return;
            }

            audioService?.PlayImportant(SoundId.WaveClear);

            UpdateClearedState();
        }

        private void HandleWaveSpawnCompleted()
        {
            if (currentState != WaveState.WaveRunning || currentWaveIndex < 0 || currentWaveSpawnCompleted)
            {
                return;
            }

            currentWaveSpawnCompleted = true;
            WaveSpawnCompleted?.Invoke(currentWaveIndex + 1);
        }

        private void UpdateClearedState()
        {
            SetState(hasAnyWaveStarted ? WaveState.BetweenWaves : WaveState.Preparation);
        }

        private void HandleBaseDefeated()
        {
            CancelVictoryConfirmation();
            SetState(WaveState.Defeat);
        }

        private bool IsFinalWaveReadyForVictoryConfirmation()
        {
            return stageData != null &&
                   stageData.WaveCount > 0 &&
                   hasAnyWaveStarted &&
                   currentWaveIndex == stageData.WaveCount - 1 &&
                   currentWaveSpawnCompleted;
        }

        private void BeginVictoryConfirmation()
        {
            if (victoryConfirmationRoutine != null)
            {
                return;
            }

            victoryConfirmationElapsed = 0f;
            victoryConfirmationRoutine = StartCoroutine(ConfirmVictoryAfterStableClear());
        }

        private IEnumerator ConfirmVictoryAfterStableClear()
        {
            float requiredDuration = Mathf.Max(0f, victoryConfirmationDuration);
            while (currentState != WaveState.Defeat && currentState != WaveState.Victory)
            {
                if (IsFinalWaveReadyForVictoryConfirmation() == false ||
                    enemySpawner == null || enemySpawner.HasActiveWaveWork)
                {
                    victoryConfirmationElapsed = 0f;
                    yield return null;
                    continue;
                }

                victoryConfirmationElapsed += Time.unscaledDeltaTime;
                if (victoryConfirmationElapsed < requiredDuration)
                {
                    yield return null;
                    continue;
                }

                victoryConfirmationRoutine = null;
                victoryConfirmationElapsed = requiredDuration;
                audioService?.PlayImportant(SoundId.WaveClear);
                if (victoryMusicPlayed == false)
                {
                    victoryMusicPlayed = true;
                    audioService?.PlayBGM(SoundId.VictoryMusic);
                }

                SetState(WaveState.Victory);
                yield break;
            }

            victoryConfirmationRoutine = null;
            victoryConfirmationElapsed = 0f;
        }

        private void CancelVictoryConfirmation()
        {
            if (victoryConfirmationRoutine != null)
            {
                StopCoroutine(victoryConfirmationRoutine);
                victoryConfirmationRoutine = null;
            }

            victoryConfirmationElapsed = 0f;
        }

        private void SetState(WaveState nextState)
        {
            if (currentState == nextState)
            {
                return;
            }

            currentState = nextState;
            StateChanged?.Invoke(currentState);
        }

        private void OnValidate()
        {
            victoryConfirmationDuration = Mathf.Max(0f, victoryConfirmationDuration);
        }

        private void SubscribeToEnemySpawner()
        {
            if (enemySpawner == null || subscribedEnemySpawner == enemySpawner)
            {
                return;
            }

            UnsubscribeFromEnemySpawner();
            enemySpawner.WaveCleared -= HandleWaveCleared;
            enemySpawner.WaveSpawnCompleted -= HandleWaveSpawnCompleted;
            enemySpawner.BaseDefeated -= HandleBaseDefeated;
            enemySpawner.WaveCleared += HandleWaveCleared;
            enemySpawner.WaveSpawnCompleted += HandleWaveSpawnCompleted;
            enemySpawner.BaseDefeated += HandleBaseDefeated;
            subscribedEnemySpawner = enemySpawner;
        }

        private void UnsubscribeFromEnemySpawner()
        {
            if (subscribedEnemySpawner == null)
            {
                return;
            }

            subscribedEnemySpawner.WaveCleared -= HandleWaveCleared;
            subscribedEnemySpawner.WaveSpawnCompleted -= HandleWaveSpawnCompleted;
            subscribedEnemySpawner.BaseDefeated -= HandleBaseDefeated;
            subscribedEnemySpawner = null;
        }
    }
}
