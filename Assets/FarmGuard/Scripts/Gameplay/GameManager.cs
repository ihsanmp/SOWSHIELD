using TMPro;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace FarmGuard
{
    /// <summary>
    /// Port dari GamePlayScene.gd (node "Main"): siklus hari perang/damai, warna langit,
    /// koin, jumlah kill, dan label HUD.
    /// Siang = waktu perang (musuh muncul); malam = istirahat (musuh dihapus).
    /// Perubahan: saat malam HP hanya pulih penuh kalau kuis matematika dijawab benar (MathQuiz);
    /// nilai koin dan biaya upgrade naik seiring hari (CoinReward, UpgradeCost).
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Siklus hari (detik)")]
        public float initialWarTime = 30f;
        public float peaceTime = 60f;
        public float warTimeIncrement = 10f;
        public float maxWarTime = 180f;

        [Header("Referensi")]
        public Player player;
        [Tooltip("Pengganti CanvasModulate: Light2D global yang mewarnai dunia.")]
        public Light2D globalLight;
        public TMP_Text dayLabel;
        public TMP_Text killCountLabel;
        public TMP_Text scoreLabel;
        public MathQuiz quiz;
        [Tooltip("Panel upgrade, ditutup saat kuis malam muncul.")]
        public GameObject upgradePanel;

        static readonly Color ColorNight = new Color(0.24f, 0.27f, 0.32f);
        static readonly Color ColorSunrise = new Color(1f, 0.93f, 0.8f);
        static readonly Color ColorDay = new Color(1f, 1f, 1f);
        static readonly Color ColorSunset = new Color(1f, 0.65f, 0.45f);

        float _currentWarTime;
        float _dayLength;
        float _nightStart;
        float _time;
        bool _lastIsDaytime = true;

        public int DayCount { get; private set; } = 1;
        public bool IsDaytime { get; private set; } = true;
        public int Coin { get; set; }
        public int KillCount { get; private set; }
        public int EliteKillCount { get; private set; }

        void Awake() => Instance = this;

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        void Start()
        {
            _currentWarTime = initialWarTime;
            UpdateDayCycle();
            if (globalLight == null)
                Debug.LogError("⚠️ Light2D global tidak ditemukan di Main!");
            UpdateScoreLabel();
            UpdateKillLabel();
            if (dayLabel)
                dayLabel.text = DayCount.ToString();
        }

        void UpdateDayCycle()
        {
            _dayLength = _currentWarTime + peaceTime;
            _nightStart = _currentWarTime;
        }

        void Update()
        {
            _time += Time.deltaTime;
            if (_time >= _dayLength)
            {
                _time = 0f;
                DayCount += 1;
                _currentWarTime = Mathf.Min(_currentWarTime + warTimeIncrement, maxWarTime);
                UpdateDayCycle();
                if (dayLabel)
                    dayLabel.text = DayCount.ToString();
            }
            IsDaytime = _time < _nightStart;

            if (globalLight)
                globalLight.color = CalculateDayColor(_time);

            if (_lastIsDaytime && !IsDaytime)
            {
                CleanEnemies();
                AskHeal();
            }
            _lastIsDaytime = IsDaytime;
        }

        /// <summary>Nilai satu koin (dalam koin): hari 1-3 x1, hari 4-6 x2, dst.</summary>
        public int CoinReward() => 1 + (DayCount - 1) / 3;

        /// <summary>Biaya satu upgrade (dalam koin): hari 1-2: 1, hari 3-4: 2, dst.</summary>
        public int UpgradeCost() => 1 + (DayCount - 1) / 2;

        void AskHeal()
        {
            if (player == null || player.CurrentHp >= player.maxHp)
                return;
            if (quiz == null)
            {
                player.HealFull();
                return;
            }
            if (upgradePanel)
                upgradePanel.SetActive(false);
            quiz.Ask("NIGHT HAS FALLEN", "Answer correctly to restore your HP to full.", false, player.HealFull);
        }

        static void CleanEnemies()
        {
            foreach (var enemy in FindObjectsByType<EnemyBase>(FindObjectsSortMode.None))
                Destroy(enemy.gameObject);
        }

        Color CalculateDayColor(float time)
        {
            var sunriseDuration = Mathf.Min(6f, _currentWarTime * 0.15f);
            var dayDuration = _currentWarTime - sunriseDuration - 4f;
            var sunsetStart = sunriseDuration + dayDuration;
            var sunsetDuration = Mathf.Min(4f, _currentWarTime * 0.1f);
            var nightStartTime = sunsetStart + sunsetDuration;
            if (time < sunriseDuration)
                return Color.LerpUnclamped(ColorNight, ColorSunrise, time / sunriseDuration);
            if (time < sunriseDuration + dayDuration)
                return Color.LerpUnclamped(ColorSunrise, ColorDay, (time - sunriseDuration) / dayDuration);
            if (time < sunsetStart + sunsetDuration)
                return Color.LerpUnclamped(ColorDay, ColorSunset, (time - sunsetStart) / sunsetDuration);
            return Color.LerpUnclamped(ColorSunset, ColorNight, (time - nightStartTime) / peaceTime);
        }

        public void AddCoin(int amount)
        {
            Coin += amount * CoinReward();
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
            UpdateKillLabel();
        }

        public void AddEliteKill(int amount = 1) => EliteKillCount += amount;

        void UpdateKillLabel()
        {
            if (killCountLabel)
                killCountLabel.text = KillCount.ToString();
        }
    }
}
