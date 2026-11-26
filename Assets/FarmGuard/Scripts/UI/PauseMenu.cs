using UnityEngine;
using UnityEngine.UI;

namespace FarmGuard
{
    /// <summary>
    /// Tombol PAUSE di kanan atas gameplay dan layar jeda dengan tombol CONTINUE.
    /// Saat dijeda, waktu game berhenti (musuh, siklus hari, animasi); musik tetap berputar.
    /// Pintasan: P / Select gamepad untuk pause dan continue; Esc juga melanjutkan saat dijeda.
    /// </summary>
    public class PauseMenu : MonoBehaviour
    {
        public Button pauseButton;
        public Button continueButton;
        [Tooltip("Layar jeda (gelap + PAUSED + CONTINUE), tidak aktif saat bermain.")]
        public GameObject overlay;
        [Tooltip("Panel lain yang ditutup saat dijeda (popup setting, upgrade).")]
        public GameObject[] panelsToClose;

        public static bool IsPaused { get; private set; }

        static int _lastChangeFrame = -1;

        /// <summary>Jeda baru saja dibuka/ditutup di frame ini (supaya Esc yang sama tidak dipakai dua kali).</summary>
        public static bool ChangedThisFrame => _lastChangeFrame == Time.frameCount;

        void Awake()
        {
            IsPaused = false;
            if (pauseButton)
                pauseButton.onClick.AddListener(Pause);
            if (continueButton)
                continueButton.onClick.AddListener(Continue);
            if (overlay)
                overlay.SetActive(false);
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
            if (GameInput.PausePressed || (IsPaused && GameInput.MenuPressed))
            {
                if (IsPaused)
                    Continue();
                else
                    Pause();
            }
        }

        public void Pause()
        {
            if (IsPaused)
                return;
            foreach (var panel in panelsToClose)
                if (panel)
                    panel.SetActive(false);
            IsPaused = true;
            _lastChangeFrame = Time.frameCount;
            Time.timeScale = 0f;
            if (overlay)
                overlay.SetActive(true);
        }

        public void Continue()
        {
            if (!IsPaused)
                return;
            IsPaused = false;
            _lastChangeFrame = Time.frameCount;
            Time.timeScale = 1f;
            if (overlay)
                overlay.SetActive(false);
        }
    }
}
