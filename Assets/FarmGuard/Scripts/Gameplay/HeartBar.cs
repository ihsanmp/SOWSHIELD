using UnityEngine;

namespace FarmGuard
{
    /// <summary>
    /// Port dari skrip HpBar di atas kepala pemain: satu hati per 10 HP.
    /// Seperti aslinya, max_hp bar ini tetap 30 (3 hati) walau HP maksimal pemain di-upgrade.
    /// </summary>
    public class HeartBar : MonoBehaviour
    {
        public int maxHp = 50; // 5 hati (asli 30)
        public int heartValue = 10;
        public Sprite heartFull;
        public Sprite heartEmpty;
        public SpriteRenderer[] hearts;

        int _currentHp = 30;

        void Start() => UpdateHearts();

        public void SetHp(int hp)
        {
            _currentHp = Mathf.Clamp(hp, 0, maxHp);
            UpdateHearts();
        }

        void UpdateHearts()
        {
            var maxHeart = Mathf.CeilToInt(maxHp / (float)heartValue);
            var currentHeart = Mathf.CeilToInt(_currentHp / (float)heartValue);
            for (var i = 0; i < hearts.Length; i++)
            {
                hearts[i].gameObject.SetActive(i < maxHeart);
                hearts[i].sprite = i < currentHeart ? heartFull : heartEmpty;
            }
        }
    }
}
