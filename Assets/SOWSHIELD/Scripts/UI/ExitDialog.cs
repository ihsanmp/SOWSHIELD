using UnityEngine;
using UnityEngine.UI;

namespace SowShield
{
    /// <summary>
    /// Tombol keluar (ikon power) di kiri bawah menu utama dan konfirmasi "Exit the game?": CANCEL atau Esc kembali
    /// ke menu, CONFIRM menutup game. Sama dengan versi web (exit_dialog.gd).
    /// </summary>
    public class ExitDialog : MonoBehaviour
    {
        public Button openButton;
        public GameObject overlay;
        public Button cancelButton, confirmButton;

        public bool IsOpen => overlay.activeSelf;

        void Awake()
        {
            openButton.onClick.AddListener(() => overlay.SetActive(true));
            cancelButton.onClick.AddListener(Close);
            confirmButton.onClick.AddListener(Quit);
            overlay.SetActive(false);
        }

        void Update()
        {
            if (IsOpen && GameInput.MenuPressed)
                Close();
        }

        public void Close() => overlay.SetActive(false);

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
