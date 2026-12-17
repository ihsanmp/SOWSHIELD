using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SowShield
{
    /// <summary>
    /// Layar/popup Settings, sama dengan versi web (modifikasi/settings_ui.gd). Semua nilai langsung berlaku
    /// dan disimpan lewat GameSettings:
    /// - MUSIC dan SOUND FX: slider 0-100%;
    /// - DIFFICULTY: EASY / NORMAL / HARD (kekuatan musuh: HP dan serangan);
    /// - QUIZ: EASY / NORMAL / HARD (tingkat soal kuis).
    /// Layar penuh tetap lewat F11 (MusicRoot).
    /// Lobby: APPLY dan BACK kembali ke lobby, ada tombol HOW TO PLAY.
    /// Gameplay: APPLY dan BACK (di tengah) menutup popup, kembali ke menu pause; keluar ke lobby lewat EXIT di menu pause.
    /// BACK di popup dipasang sebagai <see cref="continueButton"/> (tutup popup), bukan <see cref="backButton"/> (ke lobby).
    /// </summary>
    public class SettingsPanel : MonoBehaviour
    {
        public enum Mode
        {
            Lobby,
            InGame
        }

        public Mode mode;
        public Slider musicSlider;
        public TMP_Text musicValueLabel;
        public Slider sfxSlider;
        public TMP_Text sfxValueLabel;
        [Tooltip("EASY, NORMAL, HARD")]
        public Button[] difficultyButtons = new Button[3];
        [Tooltip("EASY, NORMAL, HARD")]
        public Button[] quizButtons = new Button[3];
        public Button applyButton;
        public Button backButton;
        public Button continueButton;
        public Button howToPlayButton;
        public HowToPlayPanel howToPlay;

        static readonly Color OnTint = Color.white;
        static readonly Color OffTint = new Color(0.55f, 0.5f, 0.45f, 1f);
        static readonly Color OnText = new Color32(0xff, 0xd2, 0x57, 0xff);
        static readonly Color OffText = new Color32(0xc9, 0xa4, 0x6a, 0xff);

        void Awake()
        {
            SetupSlider(musicSlider, musicValueLabel, v => GameSettings.Music = v);
            SetupSlider(sfxSlider, sfxValueLabel, v => GameSettings.Sfx = v);
            for (var i = 0; i < difficultyButtons.Length; i++)
            {
                var level = i;
                if (difficultyButtons[i])
                    difficultyButtons[i].onClick.AddListener(() =>
                    {
                        GameSettings.Difficulty = level;
                        Refresh();
                    });
            }
            for (var i = 0; i < quizButtons.Length; i++)
            {
                var level = i;
                if (quizButtons[i])
                    quizButtons[i].onClick.AddListener(() =>
                    {
                        GameSettings.Quiz = level;
                        Refresh();
                    });
            }

            applyButton.onClick.AddListener(OnApply);
            if (backButton) // hanya Settings di lobby; BACK di popup dalam game memakai continueButton
                backButton.onClick.AddListener(OnBack);
            if (continueButton)
                continueButton.onClick.AddListener(() => gameObject.SetActive(false));
            if (howToPlayButton && howToPlay)
                howToPlayButton.onClick.AddListener(howToPlay.Show);
        }

        void OnEnable() => Refresh();

        static void SetupSlider(Slider slider, TMP_Text label, System.Action<float> onChange)
        {
            if (slider == null)
                return;
            slider.minValue = 0;
            slider.maxValue = 100;
            slider.wholeNumbers = true;
            slider.onValueChanged.AddListener(v =>
            {
                onChange(v);
                if (label)
                    label.text = $"{Mathf.RoundToInt(v)}%";
            });
        }

        static void ShowSlider(Slider slider, TMP_Text label, float value)
        {
            if (slider)
                slider.SetValueWithoutNotify(value);
            if (label)
                label.text = $"{Mathf.RoundToInt(value)}%";
        }

        void Refresh()
        {
            ShowSlider(musicSlider, musicValueLabel, GameSettings.Music);
            ShowSlider(sfxSlider, sfxValueLabel, GameSettings.Sfx);
            Highlight(difficultyButtons, GameSettings.Difficulty);
            Highlight(quizButtons, GameSettings.Quiz);
        }

        static void Highlight(Button[] buttons, int selected)
        {
            for (var i = 0; i < buttons.Length; i++)
            {
                if (!buttons[i])
                    continue;
                var on = i == selected;
                buttons[i].targetGraphic.color = on ? OnTint : OffTint;
                var label = buttons[i].GetComponentInChildren<TMP_Text>();
                if (label)
                    label.color = on ? OnText : OffText;
            }
        }

        void OnApply()
        {
            Debug.Log($"✅ Settings DIAPPLY! Music: {GameSettings.Music}%  SFX: {GameSettings.Sfx}%  Difficulty: {GameSettings.DifficultyNames[GameSettings.Difficulty]}  Quiz: {GameSettings.QuizNames[GameSettings.Quiz]}");
            if (mode == Mode.InGame)
                gameObject.SetActive(false);
            else
                SceneManager.LoadScene(SceneNames.Lobby);
        }

        void OnBack()
        {
            Debug.Log("BACK ditekan! (Balik ke Lobby)");
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneNames.Lobby);
        }
    }
}
