using UnityEngine;
using UnityEngine.UI;

namespace SowShield
{
    /// <summary>
    /// Layar Game Over: bila ada simpanan progres (SaveGame), tombol RESTART tampil sebagai CONTINUE. Aksinya sama
    /// (memuat gameplay) dan gameplay melanjutkan dari awal level terakhir yang tersimpan. Sama dengan web
    /// (background_root.gd).
    /// </summary>
    public class GameOverMenu : MonoBehaviour
    {
        public Image restartImage;
        public Sprite continueSprite;

        void Awake()
        {
            if (!SaveGame.HasSave || restartImage == null || continueSprite == null)
                return;
            restartImage.sprite = continueSprite;
            restartImage.preserveAspect = true; // gambar CONTINUE sedikit lebih pendek dari RESTART
        }
    }
}
