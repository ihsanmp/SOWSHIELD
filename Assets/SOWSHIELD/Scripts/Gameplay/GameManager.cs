using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SowShield
{
    /// <summary>
    /// Port dari GamePlayScene.gd (node "Main"): koin, jumlah kill, label HUD, dan alur permainan.
    /// Perubahan (sama dengan versi web):
    /// - Permainan berbasis LEVEL (20 level, DayCount = level). Level naik setelah semua musuh level itu
    ///   dikalahkan (EnemySpawner). Siklus siang/malam berbasis waktu dihapus: selalu siang.
    /// - Saat ganti hari: kuis pemulihan HP (MathQuiz, selalu muncul, juga saat HP penuh), layar langsung gelap,
    ///   teks besar "DAY n" muncul, lalu level berikutnya dimulai. Setelah level 20: layar VICTORY.
    /// - Nilai koin naik seiring level (CoinReward). Biaya upgrade naik per status (UpgradePanel.StatCost).
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        /// <summary>True setelah layar VICTORY muncul (menu pause tidak boleh melanjutkan game).</summary>
        public static bool GameEnded { get; private set; }

        public const int MaxLevel = 20;
        const float FadeIn = 0.3f;    // layar menggelap
        const float TextHold = 1.7f;  // teks "DAY n" terlihat penuh
        const float FadeOut = 0.35f;  // layar terang kembali

        [Header("Referensi")]
        public Player player;
        [Tooltip("Pengganti CanvasModulate: Light2D global yang mewarnai dunia.")]
        public Light2D globalLight;
        public TMP_Text killCountLabel;
        public TMP_Text scoreLabel;
        public MathQuiz quiz;
        public EnemySpawner spawner;
        public LevelBar levelBar;
        [Tooltip("Panel upgrade, ditutup saat kuis muncul.")]
        public GameObject upgradePanel;

        [Header("Pergantian hari")]
        [Tooltip("Lapisan hitam layar penuh (dengan CanvasGroup) berisi teks DAY n.")]
        public CanvasGroup dayFade;
        public TMP_Text dayTitle;
        public TMP_Text daySubtitle;

        [Header("Layar VICTORY")]
        public GameObject victoryPanel;
        public TMP_Text victoryStats;
        public Button victoryRestart;
        public Button victoryMenu;

        static readonly Color ColorDay = new Color(1f, 1f, 1f);
        static readonly Color SubtitleColor = new Color32(0xff, 0xf1, 0xd0, 0xff);
        static readonly Color BossColor = new Color32(0xff, 0x7a, 0x6b, 0xff);

        public int DayCount { get; private set; } = 1;
        bool _won;
        public bool IsDaytime => true;
        public int Coin { get; set; }
        public int KillCount { get; private set; }
        public int EliteKillCount { get; private set; }

        void Awake()
        {
            Instance = this;
            GameEnded = false;
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
            GameEnded = false;
        }

        void Start()
        {
            if (globalLight == null)
                Debug.LogError("⚠️ Light2D global tidak ditemukan di Main!");
            else
                globalLight.color = ColorDay;
            UpdateScoreLabel();
            UpdateKillLabel();
            if (victoryPanel)
                victoryPanel.SetActive(false);
            if (victoryRestart)
                victoryRestart.onClick.AddListener(() => LoadScene(SceneNames.Gameplay));
            if (victoryMenu)
                victoryMenu.onClick.AddListener(() => LoadScene(SceneNames.Lobby));
            // Lanjutkan dari simpanan progres (CONTINUE di lobby / Game Over), bila ada.
            var save = SaveGame.Load();
            if (save != null && save.level >= 1)
            {
                // Simpanan dari versi 30 level: lanjut di level terakhir yang sekarang, progresnya tetap.
                save.level = Mathf.Min(save.level, MaxLevel);
                ApplySave(save);
            }
            StartCoroutine(ShowDay(DayCount));
        }

        void Update()
        {
            if (levelBar == null || spawner == null)
                return;
            // Hanya kemenangan yang menampilkan bar penuh "Cleared!"; kalah karena kandang hancur tidak.
            if (_won)
                levelBar.SetProgress(MaxLevel, 1f, 0, true);
            else if (spawner.LevelDone)
                levelBar.SetProgress(DayCount, 0f, spawner.TotalForLevel(DayCount));
            else
                levelBar.SetProgress(DayCount, spawner.LevelFraction(), spawner.EnemiesLeft());
        }

        int _hpLostAtStart; // player.HpLostTotal saat level ini dimulai (achievement "Untouchable")

        /// <summary>Nilai satu koin (dalam koin): level 1-3 x1, level 4-6 x2, dst.</summary>
        public int CoinReward() => 1 + (DayCount - 1) / 3;

        void AskHeal()
        {
            // Kuis muncul di setiap pergantian hari, juga saat HP penuh. Bila kuis lain masih terbuka (kuis bangkit
            // saat HP habis), MathQuiz mengantrekannya dan menampilkannya sesudahnya.
            if (player == null)
                return;
            if (quiz == null)
            {
                player.HealFull();
                return;
            }
            if (upgradePanel)
                upgradePanel.SetActive(false);
            var sub = player.CurrentHp >= player.maxHp
                ? "Your HP is full. Answer correctly to start the next day."
                : "Answer correctly to restore your HP to full.";
            quiz.Ask("LEVEL CLEARED!", sub, false, HealAndSave);
        }

        /// <summary>
        /// Simpan juga di sini, bukan hanya di awal level: bila level selesai saat pemain jatuh, level baru dimulai
        /// sebelum ia bangkit dan SaveProgress di ShowDay dilewati. Kuis ini muncul setelah pemain bangkit.
        /// </summary>
        void HealAndSave()
        {
            player.HealFull();
            SaveProgress();
        }

        /// <summary>Dipanggil EnemySpawner saat semua musuh level ini sudah dikalahkan.</summary>
        public void LevelCleared()
        {
            // Achievement "Untouchable": hari ini selesai tanpa nyawa berkurang (serangan yang ditahan armor tidak dihitung).
            if (player && player.HpLostTotal == _hpLostAtStart && !player.Downed)
                Achievements.Add(Achievements.Stat.Flawless);
            if (DayCount >= MaxLevel)
            {
                ShowVictory();
                return;
            }
            AskHeal();
            DayCount += 1;
            // Armor dari upgrade Defense penuh lagi di level baru.
            if (player)
                player.RefillArmor();
            // Kebun di depan kandang ditanami lagi (HP penuh) di level baru.
            if (FarmBase.Instance != null)
                FarmBase.Instance.RestoreGarden();
            StartCoroutine(ShowDay(DayCount));
        }

        /// <summary>Layar langsung gelap, teks "DAY n" muncul, lalu terang kembali dan level dimulai.
        /// Memakai waktu game, jadi ikut berhenti selama kuis atau menu pause.</summary>
        IEnumerator ShowDay(int level)
        {
            var boss = spawner != null && spawner.HasBoss(level);
            if (dayTitle)
                dayTitle.text = $"DAY {level}";
            if (daySubtitle)
            {
                daySubtitle.text = $"LEVEL {level} / {MaxLevel}" + (boss ? "   ·   BOSS LEVEL!" : "");
                daySubtitle.color = boss ? BossColor : SubtitleColor;
            }
            if (dayFade)
            {
                dayFade.gameObject.SetActive(true);
                yield return Fade(0f, 1f, FadeIn);
                yield return Wait(TextHold);
                yield return Fade(1f, 0f, FadeOut);
                dayFade.gameObject.SetActive(false);
            }
            if (spawner)
                spawner.StartLevel();
            Achievements.Reach(Achievements.Stat.Level, level);
            if (player)
                _hpLostAtStart = player.HpLostTotal;
            // Checkpoint: progres disimpan di awal tiap level.
            SaveProgress();
        }

        void ApplySave(SaveData s)
        {
            DayCount = s.level;
            Coin = s.coin;
            KillCount = s.kills;
            EliteKillCount = s.eliteKills;
            UpdateScoreLabel();
            UpdateKillLabel();
            if (player)
                player.LoadSaved(s);
            var up = FindFirstObjectByType<UpgradePanel>(FindObjectsInactive.Include);
            if (up)
                up.SetPoints(s.atkPoints, s.hpPoints, s.armorPoints, s.magicPoints);
            if (player)
                player.SetMagicLevel(s.magicPoints);
            if (quiz)
                quiz.SetSolved(s.solved);
            Debug.Log($"[SaveGame] Lanjut dari level {s.level}");
        }

        /// <summary>Simpan progres sekarang (awal level dan setelah upgrade).</summary>
        public void SaveProgress()
        {
            if (GameEnded || player == null || player.Downed)
                return;
            SaveGame.Save(Progress());
        }

        /// <summary>
        /// Pemain mati karena kehabisan kesempatan di kuis bangkit (MathQuiz): CONTINUE mengulang hari yang sama dengan
        /// HP penuh. Koin, kill, dan status kembali ke checkpoint terakhir hari ini. Bila hari berganti saat pemain
        /// masih jatuh, checkpoint hari ini belum ada, jadi dibuat dari keadaan sekarang.
        /// </summary>
        public void SaveForRetry()
        {
            if (player == null)
                return;
            var s = SaveGame.Load();
            if (s == null || s.level != DayCount)
                s = Progress();
            s.hp = s.maxHp;
            SaveGame.Save(s);
        }

        SaveData Progress()
        {
            var up = FindFirstObjectByType<UpgradePanel>(FindObjectsInactive.Include);
            var data = new SaveData
            {
                level = DayCount,
                atk = player.atk,
                maxHp = player.maxHp,
                armor = player.armor,
                hp = player.CurrentHp,
                coin = Coin,
                kills = KillCount,
                eliteKills = EliteKillCount,
                solved = quiz ? quiz.Solved : 0,
            };
            if (up)
                (data.atkPoints, data.hpPoints, data.armorPoints, data.magicPoints) = up.Points;
            return data;
        }

        IEnumerator Fade(float from, float to, float seconds)
        {
            for (var t = 0f; t < seconds; t += Time.deltaTime)
            {
                dayFade.alpha = Mathf.Lerp(from, to, t / seconds);
                yield return null;
            }
            dayFade.alpha = to;
        }

        static IEnumerator Wait(float seconds)
        {
            for (var t = 0f; t < seconds; t += Time.deltaTime)
                yield return null;
        }

        /// <summary>Permainan berhenti tanpa menang (kandang hancur, lihat FarmBase); menu pause tidak bisa melanjutkan.</summary>
        public void EndGame()
        {
            GameEnded = true;
            if (upgradePanel)
                upgradePanel.SetActive(false);
            Time.timeScale = 0f;
        }

        void ShowVictory()
        {
            GameEnded = true;
            _won = true;
            // Permainan tamat: simpanan dihapus, RESTART memulai dari level 1.
            SaveGame.Clear();
            Achievements.Add(Achievements.Stat.Wins);
            if (GameSettings.Difficulty == 2)
                Achievements.Add(Achievements.Stat.HardWins);
            if (upgradePanel)
                upgradePanel.SetActive(false);
            if (victoryStats)
                victoryStats.text = $"You protected the farm for {MaxLevel} days!\nEnemies defeated: {KillCount}";
            if (victoryPanel)
            {
                victoryPanel.SetActive(true);
                victoryPanel.transform.SetAsLastSibling();
            }
            Time.timeScale = 0f;
        }

        static void LoadScene(string scene)
        {
            GameEnded = false;
            Time.timeScale = 1f;
            SceneManager.LoadScene(scene);
        }

        public void AddCoin(int amount)
        {
            Coin += amount * CoinReward();
            Achievements.Add(Achievements.Stat.Coins, amount * CoinReward() * 10); // sama dengan angka di layar
            UpdateScoreLabel();
        }

        public void UpdateScoreLabel()
        {
            if (scoreLabel)
                scoreLabel.text = (Coin * 10).ToString();
        }

        public void AddKill(int amount = 1)
        {
            KillCount += amount;
            Achievements.Add(Achievements.Stat.Kills, amount);
            UpdateKillLabel();
        }

        public void AddEliteKill(int amount = 1)
        {
            EliteKillCount += amount;
            Achievements.Add(Achievements.Stat.Elites, amount);
        }

        /// <summary>
        /// Dipanggil boss saat kalah (BossEnemy), setelah AddKill. Boss per hari: ksatria (5), Giant Goblin (10),
        /// golem (15), naga (20, hari terakhir).
        /// </summary>
        public void AddBossKill()
        {
            Achievements.Add(Achievements.Stat.Bosses);
            switch (DayCount)
            {
                case 5: Achievements.Add(Achievements.Stat.Knights); break;
                case 10: Achievements.Add(Achievements.Stat.Giants); break;
                case 15: Achievements.Add(Achievements.Stat.Golems); break;
                case MaxLevel: Achievements.Add(Achievements.Stat.Dragons); break;
            }
        }

        /// <summary>Dipanggil monster terbang (Enemy, ptero) saat kalah, setelah AddKill.</summary>
        public void AddFlyerKill() => Achievements.Add(Achievements.Stat.Flyers);

        void UpdateKillLabel()
        {
            if (killCountLabel)
                killCountLabel.text = KillCount.ToString();
        }
    }
}
