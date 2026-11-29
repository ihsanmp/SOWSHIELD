using UnityEngine;

namespace SowShield
{
    /// <summary>
    /// Pengaturan pemain yang disimpan (PlayerPrefs). Sama dengan versi web (modifikasi/game_settings.gd):
    /// volume musik, volume efek suara, layar penuh, tingkat kesulitan gameplay (kekuatan musuh), dan
    /// tingkat kuis (masing-masing EASY / NORMAL / HARD).
    /// </summary>
    public static class GameSettings
    {
        const string KeyMusic = "sowshield.music";
        const string KeySfx = "sowshield.sfx";
        const string KeyFullscreen = "sowshield.fullscreen";
        const string KeyQuiz = "sowshield.quiz";
        const string KeyDifficulty = "sowshield.difficulty";

        public static readonly string[] QuizNames = { "EASY", "NORMAL", "HARD" };
        public static readonly string[] DifficultyNames = { "EASY", "NORMAL", "HARD" };
        /// <summary>Pengali HP dan serangan musuh (prajurit, elite, boss) per tingkat kesulitan.</summary>
        static readonly float[] EnemyHpMult = { 0.75f, 1f, 1.4f };
        static readonly float[] EnemyDamageMult = { 0.6f, 1f, 1.5f };

        static bool _loaded;
        static float _music, _sfx;
        static bool _fullscreen;
        static int _quiz;
        static int _difficulty;

        static void Load()
        {
            if (_loaded)
                return;
            _loaded = true;
            _music = PlayerPrefs.GetFloat(KeyMusic, 70f);
            _sfx = PlayerPrefs.GetFloat(KeySfx, 80f);
            _fullscreen = PlayerPrefs.GetInt(KeyFullscreen, 1) == 1;
            _quiz = Mathf.Clamp(PlayerPrefs.GetInt(KeyQuiz, 1), 0, 2);
            _difficulty = Mathf.Clamp(PlayerPrefs.GetInt(KeyDifficulty, 1), 0, 2);
        }

        /// <summary>Volume musik 0-100.</summary>
        public static float Music
        {
            get { Load(); return _music; }
            set
            {
                Load();
                _music = Mathf.Clamp(value, 0f, 100f);
                PlayerPrefs.SetFloat(KeyMusic, _music);
                PlayerPrefs.Save();
                MusicRoot.SetVolume(_music);
            }
        }

        /// <summary>Volume efek suara 0-100 (dipakai Player.PlaySfx).</summary>
        public static float Sfx
        {
            get { Load(); return _sfx; }
            set
            {
                Load();
                _sfx = Mathf.Clamp(value, 0f, 100f);
                PlayerPrefs.SetFloat(KeySfx, _sfx);
                PlayerPrefs.Save();
            }
        }

        public static bool Fullscreen
        {
            get { Load(); return _fullscreen; }
            set
            {
                Load();
                _fullscreen = value;
                PlayerPrefs.SetInt(KeyFullscreen, value ? 1 : 0);
                PlayerPrefs.Save();
                ApplyFullscreen(value);
            }
        }

        public static void ApplyFullscreen(bool on)
        {
            if (on)
                Screen.SetResolution(Display.main.systemWidth, Display.main.systemHeight, FullScreenMode.FullScreenWindow);
            else
                Screen.SetResolution(1152, 648, FullScreenMode.Windowed);
        }

        /// <summary>Tingkat kesulitan gameplay: 0 = EASY, 1 = NORMAL, 2 = HARD.</summary>
        public static int Difficulty
        {
            get { Load(); return _difficulty; }
            set
            {
                Load();
                _difficulty = Mathf.Clamp(value, 0, 2);
                PlayerPrefs.SetInt(KeyDifficulty, _difficulty);
                PlayerPrefs.Save();
            }
        }

        /// <summary>Bulatkan .5 ke atas seperti roundi() di Godot (Mathf.RoundToInt membulatkan .5 ke bilangan genap).</summary>
        static int RoundHalfUp(float v) => Mathf.FloorToInt(v + 0.5f);

        public static int EnemyHp(int baseHp) => Mathf.Max(1, RoundHalfUp(baseHp * EnemyHpMult[Difficulty]));

        public static int EnemyDamage(int baseDamage) => Mathf.Max(1, RoundHalfUp(baseDamage * EnemyDamageMult[Difficulty]));

        /// <summary>Tingkat kuis: 0 = EASY, 1 = NORMAL, 2 = HARD.</summary>
        public static int Quiz
        {
            get { Load(); return _quiz; }
            set
            {
                Load();
                _quiz = Mathf.Clamp(value, 0, 2);
                PlayerPrefs.SetInt(KeyQuiz, _quiz);
                PlayerPrefs.Save();
            }
        }

        /// <summary>EASY turun 2 tingkat (paling sulit tingkat 4: perkalian kecil), NORMAL apa adanya, HARD naik 2.</summary>
        public static int AdjustQuizLevel(int level, int maxLevel)
        {
            switch (Quiz)
            {
                case 0: return Mathf.Clamp(level - 2, 1, 4);
                case 2: return Mathf.Clamp(level + 2, 1, maxLevel);
                default: return Mathf.Clamp(level, 1, maxLevel);
            }
        }
    }
}
