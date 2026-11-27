using TMPro;
using UnityEngine;

namespace FarmGuard
{
    /// <summary>
    /// Bar HP boss di tengah atas layar, di bawah progress bar level ("BOSS ███ 95 / 120").
    /// Muncul selama boss hidup (dipanggil BossEnemy). Sama dengan versi web (modifikasi/enemy_3.gd).
    /// </summary>
    public class BossHpBar : MonoBehaviour
    {
        public GameObject panel;
        public RectTransform fill;
        public TMP_Text valueLabel;
        public float width = 300f;

        static BossHpBar _instance;

        void Awake()
        {
            _instance = this;
            if (panel)
                panel.SetActive(false);
        }

        void OnDestroy()
        {
            if (_instance == this)
                _instance = null;
        }

        public static void Show(int current, int max)
        {
            if (_instance == null || _instance.panel == null)
                return;
            _instance.panel.SetActive(true);
            var ratio = max > 0 ? Mathf.Clamp01((float)current / max) : 0f;
            var size = _instance.fill.sizeDelta;
            size.x = _instance.width * ratio;
            _instance.fill.sizeDelta = size;
            if (_instance.valueLabel)
                _instance.valueLabel.text = $"{current} / {max}";
        }

        public static void Hide()
        {
            if (_instance != null && _instance.panel != null)
                _instance.panel.SetActive(false);
        }
    }
}
