using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace FarmGuard
{
    /// <summary>
    /// Layar/popup Settings (versi yang sudah dimodifikasi di build web):
    /// slider volume musik 0-100% yang langsung berlaku, tanpa pengaturan brightness.
    /// - Lobby (SettingLobby.gd): APPLY dan BACK kembali ke lobby; ada tombol HOW TO PLAY.
    /// - Gameplay (setting_pop_up.gd): APPLY dan CONTINUE menutup popup; BACK ke lobby.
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
        public Button applyButton;
        public Button backButton;
        public Button continueButton;
        public Button howToPlayButton;
        public HowToPlayPanel howToPlay;

        void Awake()
        {
            musicSlider.minValue = 0;
            musicSlider.maxValue = 100;
            musicSlider.wholeNumbers = true;
            musicSlider.SetValueWithoutNotify(MusicRoot.VolumePercent);
            UpdateLabel(MusicRoot.VolumePercent);
            musicSlider.onValueChanged.AddListener(v =>
            {
                MusicRoot.SetVolume(v);
                UpdateLabel(v);
            });

            applyButton.onClick.AddListener(OnApply);
            backButton.onClick.AddListener(OnBack);
            if (continueButton)
                continueButton.onClick.AddListener(() => gameObject.SetActive(false));
            if (howToPlayButton && howToPlay)
                howToPlayButton.onClick.AddListener(howToPlay.Show);
        }

        void OnEnable()
        {
            if (musicSlider)
            {
                musicSlider.SetValueWithoutNotify(MusicRoot.VolumePercent);
                UpdateLabel(MusicRoot.VolumePercent);
            }
        }

        void UpdateLabel(float v)
        {
            if (musicValueLabel)
                musicValueLabel.text = $"{Mathf.RoundToInt(v)}%";
        }

        void OnApply()
        {
            Debug.Log($"✅ Settings DIAPPLY! Music: {MusicRoot.VolumePercent}%");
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
