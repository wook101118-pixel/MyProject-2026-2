using _02_Scripts._05_Enemy;
using UnityEngine;

namespace _02_Scripts._01_Datas
{
    public enum StagePathId
    {
        Ground = 0,
        Air = 1,
        Boss = 2
    }

    [CreateAssetMenu(menuName = "GameData/StageData")]
    public class StageData : ScriptableObject
    {
        [SerializeField] private WaveInfo[] waves;

        public int WaveCount => waves == null ? 0 : waves.Length;

        public WaveInfo GetWave(int index)
        {
            if (waves == null || index < 0 || index >= waves.Length) return null;
            return waves[index];
        }
    }
    
    
    
    [System.Serializable]
    public class WaveInfo
    {
        [SerializeField] private EnemyData[] enemies;
        [SerializeField] private int maxEnemyCount = 10;
        [SerializeField] private float spawnTime = 1f;
        [SerializeField] private StagePathId pathId = StagePathId.Ground;

        public int MaxEnemyCount => maxEnemyCount;
        public float SpawnTime => spawnTime;
        public StagePathId PathId => pathId;

        public EnemyData GetRandomEnemy()
        {
            if (enemies == null || enemies.Length == 0) return null;
            return enemies[Random.Range(0, enemies.Length)];
        }
    }
}
