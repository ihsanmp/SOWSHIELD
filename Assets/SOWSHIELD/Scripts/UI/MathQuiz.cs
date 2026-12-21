using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SowShield
{
    /// <summary>
    /// Kuis matematika pilihan ganda yang harus dijawab sebelum nyawa (HP) bertambah:
    /// di antara hari (pemulihan HP). Upgrade di panel STATUS tidak memakai kuis.
    /// - Soal makin sulit seiring hari dan jumlah jawaban benar (7 tingkat). Setiap soal hanya satu operasi,
    ///   paling sulit sampai perkalian dan pembagian (tanpa operasi campuran atau kuadrat).
    /// - Benar: aksi dijalankan. Salah: nyawa tidak bertambah, muncul TRY AGAIN (ikon panah melingkar, soal baru)
    ///   dan EXIT (akhiri permainan).
    /// - Kuis saat nyawa habis (Player): satu tingkat lebih sulit dan waktu game TIDAK berhenti; musuh terus berjalan
    ///   selama pemain berpikir. Kuis ditutup sendiri bila kandang hancur atau permainan menang.
    ///   Kesempatannya terbatas (maxWrong): bila habis, pemain mati ("YOU DIED!") lalu layar Game Over, dan CONTINUE
    ///   mengulang hari yang sama. Hitungannya mulai lagi setiap kali pemain jatuh.
    /// - Kuis lain: selama terbuka, waktu game berhenti. Tombol 1-4 memilih jawaban, R = refresh,
    ///   Esc = batal (hanya untuk upgrade).
    /// Sama dengan versi web (modifikasi/math_quiz.gd).
    /// </summary>
    public class MathQuiz : MonoBehaviour
    {
        public const int MaxLevel = 7;
        const float DeathDelay = 2.5f; // detik "YOU DIED!" terlihat sebelum layar Game Over

        public GameObject overlay;
        public TMP_Text titleLabel;
        public TMP_Text subtitleLabel;
        public TMP_Text levelLabel;
        public TMP_Text questionLabel;
        public TMP_Text feedbackLabel;
        public Button[] choices = new Button[4];
        public Button refreshButton;
        public Button exitButton;

        static readonly Color Good = new Color32(0x8c, 0xff, 0x7a, 0xff);
        static readonly Color Bad = new Color32(0xff, 0x7a, 0x6b, 0xff);
        static readonly Color Body = new Color32(0xff, 0xf1, 0xd0, 0xff);

        public static bool IsOpen { get; private set; }

        /// <summary>Frame saat kuis terakhir ditutup, supaya Esc yang sama tidak ikut membuka menu pause.</summary>
        public static int LastClosedFrame { get; private set; } = -1;

        /// <summary>True selama kuis terbuka atau baru saja ditutup di frame ini.</summary>
        public static bool BlocksInput => IsOpen || LastClosedFrame == Time.frameCount;

        /// <summary>Jumlah jawaban benar selama permainan.</summary>
        public int Solved { get; private set; }

        /// <summary>Dari simpanan progres.</summary>
        public void SetSolved(int solved) => Solved = Mathf.Max(0, solved);

        readonly int[] _values = new int[4];
        Action _onCorrect;
        bool _pauseGame = true; // false: game tetap berjalan selama kuis terbuka
        int _levelBonus; // tambahan tingkat kesulitan (kuis nyawa habis: +1)
        string _wrongNote = "No HP added.";
        int _triesLeft; // sisa kesempatan salah; 0 = tidak dibatasi
        bool _dying; // kesempatan habis: "YOU DIED!" sedang ditampilkan
        bool _canCancel;
        bool _locked;
        int _answer;

        /// <summary>Permintaan kuis yang datang saat kuis lain masih terbuka; ditampilkan sesudahnya.</summary>
        readonly Queue<Action> _queue = new Queue<Action>();

        void Awake()
        {
            IsOpen = false;
            for (var i = 0; i < choices.Length; i++)
            {
                var index = i;
                choices[i].onClick.AddListener(() => Choose(index));
            }
            refreshButton.onClick.AddListener(NewQuestion);
            exitButton.onClick.AddListener(ExitGame);
            overlay.SetActive(false);
        }

        void OnDestroy()
        {
            if (IsOpen)
                Time.timeScale = 1f;
            IsOpen = false;
        }

        public void Ask(string title, string subtitle, bool canCancel, Action onCorrect,
            bool pauseGame = true, int levelBonus = 0, string wrongNote = "No HP added.", int maxWrong = 0)
        {
            if (IsOpen)
            {
                // Kuis lain masih terbuka (mis. kuis bangkit saat level selesai): tampilkan sesudahnya.
                _queue.Enqueue(() => Ask(title, subtitle, canCancel, onCorrect, pauseGame, levelBonus, wrongNote, maxWrong));
                return;
            }
            _onCorrect = onCorrect;
            _canCancel = canCancel;
            _pauseGame = pauseGame;
            _levelBonus = levelBonus;
            _wrongNote = wrongNote;
            _triesLeft = maxWrong;
            titleLabel.text = title;
            subtitleLabel.text = subtitle;
            IsOpen = true;
            if (pauseGame)
                Time.timeScale = 0f;
            overlay.SetActive(true);
            overlay.transform.SetAsLastSibling();
            NewQuestion();
        }

        public int CurrentLevel()
        {
            var day = GameManager.Instance != null ? GameManager.Instance.DayCount : 1;
            var level = Mathf.Clamp(1 + (day - 1) / 2 + Solved / 3, 1, MaxLevel);
            // Pilihan QUIZ di Settings: EASY / NORMAL / HARD.
            return Mathf.Clamp(GameSettings.AdjustQuizLevel(level, MaxLevel) + _levelBonus, 1, MaxLevel);
        }

        static int R(int min, int maxInclusive) => UnityEngine.Random.Range(min, maxInclusive + 1);
        static bool Coin() => UnityEngine.Random.value < 0.5f;

        /// <summary>Teks soal dan jawabannya (bilangan bulat >= 0).</summary>
        public static (string text, int answer) MakeQuestion(int level)
        {
            switch (level)
            {
                case 1:
                {
                    int a = R(1, 9), b = R(1, 9);
                    return ($"{a} + {b}", a + b);
                }
                case 2:
                {
                    if (Coin())
                    {
                        int a = R(10, 30), b = R(2, 9);
                        return ($"{a} + {b}", a + b);
                    }
                    int c = R(10, 20), d = R(2, 9);
                    return ($"{c} - {d}", c - d);
                }
                case 3:
                {
                    int a = R(10, 60), b = R(10, 40);
                    if (Coin())
                        return ($"{a} + {b}", a + b);
                    return ($"{Mathf.Max(a, b)} - {Mathf.Min(a, b)}", Mathf.Abs(a - b));
                }
                case 4:
                {
                    int a = R(2, 9), b = R(2, 9);
                    return ($"{a} × {b}", a * b);
                }
                case 5:
                {
                    if (Coin())
                    {
                        int a = R(3, 12), b = R(3, 12);
                        return ($"{a} × {b}", a * b);
                    }
                    int q = R(2, 10), dv = R(2, 9);
                    return ($"{q * dv} ÷ {dv}", q);
                }
                case 6:
                {
                    if (Coin())
                    {
                        int a = R(6, 12), b = R(6, 12);
                        return ($"{a} × {b}", a * b);
                    }
                    int q = R(3, 12), dv = R(3, 12);
                    return ($"{q * dv} ÷ {dv}", q);
                }
                default:
                {
                    if (Coin())
                    {
                        int a = R(11, 25), b = R(3, 9);
                        return ($"{a} × {b}", a * b);
                    }
                    int q = R(5, 15), dv = R(3, 12);
                    return ($"{q * dv} ÷ {dv}", q);
                }
            }
        }

        static List<int> OptionsFor(int answer)
        {
            var opts = new List<int> { answer };
            var deltas = new List<int> { 1, -1, 2, -2, 3, -3, 5, -5, 10, -10 };
            Shuffle(deltas);
            foreach (var delta in deltas)
            {
                var v = answer + delta;
                if (v >= 0 && !opts.Contains(v))
                    opts.Add(v);
                if (opts.Count == 4)
                    break;
            }
            Shuffle(opts);
            return opts;
        }

        static void Shuffle<T>(IList<T> list)
        {
            for (var i = list.Count - 1; i > 0; i--)
            {
                var j = UnityEngine.Random.Range(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }

        void NewQuestion()
        {
            var level = CurrentLevel();
            var (text, answer) = MakeQuestion(level);
            _answer = answer;
            questionLabel.text = $"{text} = ?";
            levelLabel.text = $"Difficulty {level}";
            var opts = OptionsFor(answer);
            for (var i = 0; i < choices.Length; i++)
            {
                _values[i] = opts[i];
                choices[i].GetComponentInChildren<TMP_Text>().text = $"{i + 1})  {opts[i]}";
                choices[i].interactable = true;
                choices[i].targetGraphic.color = Color.white;
            }
            feedbackLabel.text = "Pick the right answer (keys 1-4)." + (_triesLeft > 0 ? " " + TriesText : "");
            feedbackLabel.color = Body;
            refreshButton.gameObject.SetActive(false);
            exitButton.gameObject.SetActive(false);
            _locked = false;
        }

        void Choose(int index)
        {
            if (_locked || index < 0 || index >= choices.Length)
                return;
            _locked = true;
            for (var i = 0; i < choices.Length; i++)
            {
                choices[i].interactable = false;
                if (_values[i] == _answer)
                    choices[i].targetGraphic.color = Good;
            }
            if (_values[index] == _answer)
            {
                Solved++;
                Achievements.Add(Achievements.Stat.Quiz);
                feedbackLabel.text = "Correct!";
                feedbackLabel.color = Good;
                StartCoroutine(CloseAfter(0.8f));
            }
            else
            {
                choices[index].targetGraphic.color = Bad;
                feedbackLabel.text = $"Wrong! The answer is {_answer}. {_wrongNote}";
                feedbackLabel.color = Bad;
                if (_triesLeft > 0)
                {
                    _triesLeft--;
                    if (_triesLeft == 0)
                    {
                        StartCoroutine(Die());
                        return;
                    }
                    feedbackLabel.text += " " + TriesText;
                }
                refreshButton.gameObject.SetActive(true);
                exitButton.gameObject.SetActive(true);
            }
        }

        string TriesText => _triesLeft == 1 ? "1 try left." : $"{_triesLeft} tries left.";

        /// <summary>
        /// Kesempatan habis: permainan berhenti, "YOU DIED!" tampil sebentar, lalu layar Game Over. Hari yang sama
        /// disimpan dengan HP penuh, jadi CONTINUE mengulang dari awal hari ini.
        /// </summary>
        IEnumerator Die()
        {
            _dying = true;
            _queue.Clear();
            var manager = GameManager.Instance;
            titleLabel.text = "YOU DIED!";
            titleLabel.color = Bad;
            subtitleLabel.text = $"You ran out of tries.\nCONTINUE replays day {manager.DayCount} with full HP.";
            feedbackLabel.text = $"Wrong! The answer is {_answer}. No tries left.";
            manager.EndGame();
            manager.SaveForRetry();
            yield return new WaitForSecondsRealtime(DeathDelay);
            ExitGame();
        }

        IEnumerator CloseAfter(float seconds)
        {
            yield return new WaitForSecondsRealtime(seconds);
            Close(true);
        }

        void Close(bool success)
        {
            if (!IsOpen)
                return;
            IsOpen = false;
            LastClosedFrame = Time.frameCount;
            overlay.SetActive(false);
            if (_pauseGame)
                Time.timeScale = PauseMenu.IsPaused ? 0f : 1f;
            if (success)
                _onCorrect?.Invoke();
            if (GameManager.GameEnded)
                _queue.Clear();
            if (!IsOpen && _queue.Count > 0)
                _queue.Dequeue()();
        }

        void ExitGame()
        {
            _queue.Clear();
            IsOpen = false;
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneNames.GameOver);
        }

        void Update()
        {
            if (!IsOpen)
                return;
            // Kuis tanpa jeda: bila permainan berakhir (kandang hancur / menang) selama kuis terbuka, kuis ditutup
            // tanpa melanjutkan game di balik layar akhir.
            if (!_pauseGame && !_dying && GameManager.GameEnded)
            {
                IsOpen = false;
                LastClosedFrame = Time.frameCount;
                overlay.SetActive(false);
                _queue.Clear();
                return;
            }
            var kb = Keyboard.current;
            if (kb == null)
                return;
            Key[] digits = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4 };
            Key[] numpad = { Key.Numpad1, Key.Numpad2, Key.Numpad3, Key.Numpad4 };
            for (var i = 0; i < 4; i++)
                if (kb[digits[i]].wasPressedThisFrame || kb[numpad[i]].wasPressedThisFrame)
                    Choose(i);
            if (kb.rKey.wasPressedThisFrame && refreshButton.gameObject.activeSelf)
                NewQuestion();
            // Esc membatalkan kuis upgrade (tidak saat jawaban benar sedang ditampilkan).
            if (kb.escapeKey.wasPressedThisFrame && _canCancel && (!_locked || refreshButton.gameObject.activeSelf))
                Close(false);
        }
    }
}
