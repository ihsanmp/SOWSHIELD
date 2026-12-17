using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SowShield
{
    /// <summary>
    /// Tombol PAUSE di kanan atas gameplay dan menu pause berisi CONTINUE, RESTART, SETTINGS, EXIT
    /// (atas ke bawah; hanya CONTINUE yang terang). RESTART memulai permainan baru dari hari 1, EXIT kembali ke lobby.
    /// Saat dijeda, waktu game berhenti (musuh, siklus hari, animasi); musik tetap berputar.
    /// SETTINGS membuka popup setting di atas menu pause (game tetap dijeda);
    /// APPLY/BACK di popup kembali ke menu pause (keluar ke lobby lewat EXIT).
    /// Pintasan: P atau Esc (Start/Select gamepad) membuka/menutup menu pause;
    /// Esc lebih dulu menutup popup setting atau panel upgrade yang sedang terbuka.
    /// </summary>
    public class PauseMenu : MonoBehaviour
    {
        public Button pauseButton;
        public Button continueButton;
        public Button settingsButton;
        public Button restartButton;
        public Button exitButton;
        [Tooltip("Menu pause (gelap + PAUSED + CONTINUE + SETTINGS), tidak aktif saat bermain.")]
        public GameObject overlay;
        [Tooltip("Popup setting yang dibuka dari menu pause.")]
        public GameObject settingsPopup;
        [Tooltip("Panel lain yang ditutup saat dijeda (upgrade).")]
        public GameObject[] panelsToClose;

        public static bool IsPaused { get; private set; }

        void Awake()
        {
            IsPaused = false;
            if (pauseButton)
                pauseButton.onClick.AddListener(Pause);
            if (continueButton)
                continueButton.onClick.AddListener(Continue);
            if (settingsButton)
                settingsButton.onClick.AddListener(OpenSettings);
            if (restartButton)
                restartButton.onClick.AddListener(Restart);
            if (exitButton)
                exitButton.onClick.AddListener(() => LoadScene(SceneNames.Lobby));
            if (overlay)
                overlay.SetActive(false);
            if (settingsPopup)
                settingsPopup.SetActive(false);
        }

        void OnDestroy()
        {
            // Jangan biarkan scene berikutnya tetap beku.
            if (IsPaused)
                Time.timeScale = 1f;
            IsPaused = false;
        }

        void Update()
        {
            // Selama popup setting terbuka, sembunyikan isi menu pause (layar tetap gelap) supaya tidak menyembul.
            if (overlay && settingsPopup)
            {
                var showMenu = !settingsPopup.activeSelf;
                foreach (Transform child in overlay.transform)
                    if (child.gameObject.activeSelf != showMenu)
                        child.gameObject.SetActive(showMenu);
            }

            // Kuis matematika sedang terbuka: biarkan kuis yang menangani tombol.
            if (MathQuiz.BlocksInput || GameManager.GameEnded)
                return;
            if (GameInput.PausePressed)
            {
                Toggle();
                return;
            }
            if (!GameInput.MenuPressed)
                return;
            // Esc: tutup popup/panel yang terbuka dulu, baru buka/tutup menu pause.
            if (settingsPopup && settingsPopup.activeSelf)
            {
                settingsPopup.SetActive(false);
                return;
            }
            foreach (var panel in panelsToClose)
            {
                if (panel && panel.activeSelf)
                {
                    panel.SetActive(false);
                    return;
                }
            }
            Toggle();
        }

        void Toggle()
        {
            if (IsPaused)
                Continue();
            else
                Pause();
        }

        public void Pause()
        {
            // Saat kuis terbuka atau permainan selesai (VICTORY / kandang hancur) tombol PAUSE tidak berlaku: bila
            // tidak, CONTINUE akan menjalankan lagi waktu game di belakang kuis/layar akhir. Sama dengan web, di mana
            // layar kuis dan layar akhir menutupi tombol pause.
            if (IsPaused || MathQuiz.IsOpen || GameManager.GameEnded)
                return;
            foreach (var panel in panelsToClose)
                if (panel)
                    panel.SetActive(false);
            IsPaused = true;
            Time.timeScale = 0f;
            if (overlay)
                overlay.SetActive(true);
        }

        public void Continue()
        {
            if (!IsPaused)
                return;
            if (settingsPopup)
                settingsPopup.SetActive(false);
            IsPaused = false;
            Time.timeScale = 1f;
            if (overlay)
                overlay.SetActive(false);
        }

        /// <summary>
        /// RESTART memulai permainan baru dari hari 1: simpanan progres dihapus dulu, karena gameplay selalu memuat
        /// simpanan bila ada (SaveGame). Untuk melanjutkan progres, pakai CONTINUE di lobby.
        /// </summary>
        static void Restart()
        {
            SaveGame.Clear();
            LoadScene(SceneNames.Gameplay);
        }

        static void LoadScene(string scene)
        {
            IsPaused = false;
            Time.timeScale = 1f;
            SceneManager.LoadScene(scene);
        }

        void OpenSettings()
        {
            if (settingsPopup)
                settingsPopup.SetActive(true);
        }
    }
}
