using UnityEngine;

namespace SowShield
{
    /// <summary>
    /// Port dari EnemySpawners.gd, diubah menjadi per LEVEL (sama dengan versi web):
    /// - Level n berisi 3 + (n - 1) prajurit/elite acak (maksimal 12), muncul tiap 3 detik.
    /// - Level 5 dan 10 ditambah satu boss.
    /// - Setelah semua musuh level itu muncul dan dikalahkan, GameManager.LevelCleared() dipanggil.
    ///   Level berikutnya dimulai lewat StartLevel() setelah teks "DAY n" selesai.
    /// </summary>
    public class EnemySpawner : MonoBehaviour
    {
        public GameObject enemy1Prefab;
        public GameObject enemy2Prefab;
        public GameObject enemy3Prefab;
        [Tooltip("Monster (Goblin, Skeleton, Mushroom); muncul mulai level 3.")]
        public GameObject[] monsterPrefabs;
        [Tooltip("Monster terbang mirip pterosaurus; muncul mulai level 11.")]
        public GameObject flyerPrefab;
        [Tooltip("Boss raksasa level 10, 15, 20, 25, 30: Giant Goblin, Golem, Fenrir, Minotaur, Naga. Level 5: enemy3Prefab.")]
        public GameObject[] bigBossPrefabs;
        public float spawnInterval = 3f;
        public Transform[] spawnPositions;
        [Tooltip("Tempat musuh baru diletakkan (node Main di game asli).")]
        public Transform enemyParent;

        // Musuh makin banyak tiap level: 3 di level 1, +2 tiap level sampai level 10 (21), lalu +1 tiap level
        // (paling banyak 40), dan datang makin rapat.
        public const int BaseEnemies = 3;
        public const int EnemiesPerLevel = 2;
        public const int FastGrowthUntil = 10;
        public const int MaxEnemies = 40;
        const float SpawnIntervalStep = 0.15f; // jeda antar musuh berkurang 0,15 detik tiap level
        const float MinSpawnInterval = 1.4f;
        public const int BossEvery = 5;

        int _spawnCount;
        float _spawnTimer;
        bool _bossSpawned;

        /// <summary>True selama menunggu StartLevel() (awal permainan dan saat pergantian hari).</summary>
        public bool LevelDone { get; private set; } = true;

        public static int EnemiesForLevel(int level)
        {
            var fast = Mathf.Min(level, FastGrowthUntil) - 1;
            var slow = Mathf.Max(level - FastGrowthUntil, 0);
            return Mathf.Min(BaseEnemies + EnemiesPerLevel * fast + slow, MaxEnemies);
        }

        public float SpawnIntervalFor(int level) => Mathf.Max(MinSpawnInterval, spawnInterval - SpawnIntervalStep * (level - 1));
        public bool HasBoss(int level) => level % BossEvery == 0;

        /// <summary>Peluang monster: 15% per level di atas level 2, paling banyak 60% (sama dengan web).</summary>
        public static float MonsterChance(int level) => Mathf.Clamp(0.15f * (level - 2), 0f, 0.6f);

        /// <summary>Peluang monster terbang: 8% per level di atas level 10, paling banyak 35% (sama dengan web).</summary>
        public static float FlyerChance(int level) => Mathf.Clamp(0.08f * (level - 10), 0f, 0.35f);

        /// <summary>Boss untuk level boss: level 5 ksatria asli, level 10 ke atas boss raksasa sesuai urutan.</summary>
        GameObject BossFor(int level)
        {
            var i = level / BossEvery - 2;
            if (i >= 0 && bigBossPrefabs != null && bigBossPrefabs.Length > 0)
                return bigBossPrefabs[Mathf.Min(i, bigBossPrefabs.Length - 1)] ?? enemy3Prefab;
            return enemy3Prefab;
        }
        public int TotalForLevel(int level) => EnemiesForLevel(level) + (HasBoss(level) ? 1 : 0);

        static int Level => GameManager.Instance != null ? GameManager.Instance.DayCount : 1;

        /// <summary>Musuh yang masih harus dikalahkan di level ini (belum muncul + masih hidup).</summary>
        public int EnemiesLeft()
        {
            var notSpawned = EnemiesForLevel(Level) - _spawnCount;
            if (HasBoss(Level) && !_bossSpawned)
                notSpawned += 1;
            return Mathf.Max(notSpawned, 0) + FindObjectsByType<EnemyBase>(FindObjectsSortMode.None).Length;
        }

        /// <summary>Bagian level yang sudah selesai (untuk progress bar).</summary>
        public float LevelFraction()
        {
            var total = TotalForLevel(Level);
            return total > 0 ? 1f - (float)EnemiesLeft() / total : 1f;
        }

        public void StartLevel()
        {
            _spawnCount = 0;
            _spawnTimer = 0f;
            _bossSpawned = false;
            LevelDone = false;
        }

        void Update()
        {
            // GameEnded: musuh terakhir bisa kalah di frame yang sama saat kandang runtuh; level tidak boleh dianggap selesai.
            if (LevelDone || GameManager.Instance == null || GameManager.GameEnded)
                return;
            _spawnTimer -= Time.deltaTime;
            if (_spawnTimer <= 0f && _spawnCount < EnemiesForLevel(Level))
            {
                SpawnEnemy();
                _spawnTimer = SpawnIntervalFor(Level);
                _spawnCount += 1;
            }
            if (HasBoss(Level) && !_bossSpawned)
            {
                Spawn(BossFor(Level));
                _bossSpawned = true;
            }
            if (EnemiesLeft() == 0)
            {
                LevelDone = true;
                GameManager.Instance.LevelCleared();
            }
        }

        void SpawnEnemy()
        {
            if (flyerPrefab != null && Random.value < FlyerChance(Level))
                Spawn(flyerPrefab);
            else if (monsterPrefabs != null && monsterPrefabs.Length > 0 && Random.value < MonsterChance(Level))
                Spawn(monsterPrefabs[Random.Range(0, monsterPrefabs.Length)]);
            else
                Spawn(Random.Range(0, 2) == 0 ? enemy1Prefab : enemy2Prefab);
        }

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
