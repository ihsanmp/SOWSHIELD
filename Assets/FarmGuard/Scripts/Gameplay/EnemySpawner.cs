using UnityEngine;

namespace FarmGuard
{
    /// <summary>
    /// Port dari EnemySpawners.gd: selama waktu perang (siang) memunculkan prajurit atau elite
    /// setiap 3 detik, maksimal 5 per hari; boss sekali di setiap hari kelipatan 7.
    /// </summary>
    public class EnemySpawner : MonoBehaviour
    {
        public GameObject enemy1Prefab;
        public GameObject enemy2Prefab;
        public GameObject enemy3Prefab;
        public float spawnInterval = 3f;
        public int maxSpawnPerWave = 5;
        public Transform[] spawnPositions;
        [Tooltip("Tempat musuh baru diletakkan (node Main di game asli).")]
        public Transform enemyParent;

        bool _enemy3SpawnedToday;
        int _currentSpawnCount;
        float _spawnTimer;

        void Update()
        {
            var main = GameManager.Instance;
            if (main == null)
                return;
            if (main.IsDaytime)
            {
                _spawnTimer -= Time.deltaTime;
                if (_spawnTimer <= 0f && _currentSpawnCount < maxSpawnPerWave)
                {
                    SpawnEnemy();
                    _spawnTimer = spawnInterval;
                    _currentSpawnCount += 1;
                }
                if (main.DayCount % 7 == 0 && !_enemy3SpawnedToday)
                {
                    Spawn(enemy3Prefab);
                    _enemy3SpawnedToday = true;
                }
            }
            else
            {
                _currentSpawnCount = 0;
                _spawnTimer = 0f;
                _enemy3SpawnedToday = false;
            }
        }

        void SpawnEnemy() => Spawn(Random.Range(0, 2) == 0 ? enemy1Prefab : enemy2Prefab);

        void Spawn(GameObject prefab)
        {
            if (prefab == null)
                return;
            var pos = spawnPositions != null && spawnPositions.Length > 0
                ? spawnPositions[Random.Range(0, spawnPositions.Length)].position
                : transform.position;
            var enemy = Instantiate(prefab, pos, Quaternion.identity, enemyParent);
            enemy.name = prefab.name;
        }
    }
}
