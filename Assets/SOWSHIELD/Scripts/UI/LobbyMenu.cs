using UnityEngine;
using UnityEngine.UI;

namespace SowShield
{
    /// <summary>
    /// Lobby: tombol CONTINUE hanya tampil bila ada simpanan progres (SaveGame). Saat tampil, CONTINUE menjadi tombol
    /// utama (terang) di atas START dan SETTINGS, ketiganya tetap di tengah layar; START diredupkan dan memulai
    /// permainan baru. Sama dengan versi web (main_lobby.gd).
    /// </summary>
    public class LobbyMenu : MonoBehaviour
    {
        public RectTransform continueButton;
        public RectTransform startButton;
        public RectTransform settingButton;
        [Tooltip("Jarak antartombol (piksel layar); START dan SETTINGS turun setengahnya saat CONTINUE tampil.")]
        public float spacing = 68f;
        public float startDim = 0.8f;

        void Awake()
        {
            var hasSave = SaveGame.HasSave;
            if (continueButton)
                continueButton.gameObject.SetActive(hasSave);
            if (!hasSave)
                return;
            var shift = new Vector2(0f, -spacing / 2f);
            if (startButton)
            {
                startButton.anchoredPosition += shift;
                var b = startButton.GetComponent<Button>();
                if (b && b.targetGraphic)
                    b.targetGraphic.color = new Color(startDim, startDim, startDim, 1f);
            }
            if (settingButton)
                settingButton.anchoredPosition += shift;
            if (continueButton && startButton)
                continueButton.anchoredPosition = startButton.anchoredPosition + new Vector2(0f, spacing);
        }
    }
}
