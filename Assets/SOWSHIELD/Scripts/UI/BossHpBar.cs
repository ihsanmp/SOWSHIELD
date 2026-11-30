using TMPro;
using UnityEngine;

namespace SowShield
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
        [Tooltip("Judul di kiri bar (\"BOSS\" atau \"GIANT GOBLIN\"); lebar bar menyesuaikan.")]
        public TMP_Text title;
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

        /// <summary>Ganti judul; kotak bar dilebarkan dan tetap di tengah layar.</summary>
        public static void SetTitle(string text)
        {
            if (_instance == null || _instance.title == null || _instance.panel == null)
                return;
            var t = _instance.title;
            t.text = text;
            t.ForceMeshUpdate();
            var titleW = Mathf.Ceil(t.preferredWidth) + 4f;
            var titleRt = t.rectTransform;
            titleRt.sizeDelta = new Vector2(titleW, titleRt.sizeDelta.y);
            var back = (RectTransform)_instance.fill.parent;
            back.anchoredPosition = new Vector2(6f + titleW + 6f, back.anchoredPosition.y);
            var boxW = 6f + titleW + 6f + _instance.width + 8f;
            var panelRt = (RectTransform)_instance.panel.transform;
            panelRt.sizeDelta = new Vector2(boxW, panelRt.sizeDelta.y);
            var root = (RectTransform)_instance.transform;
            root.sizeDelta = new Vector2(boxW, root.sizeDelta.y);
            root.anchoredPosition = new Vector2(Mathf.Round((Px.ScreenW - boxW) / 2f), root.anchoredPosition.y);
        }

        public static void Hide()
        {
            if (_instance != null && _instance.panel != null)
                _instance.panel.SetActive(false);
        }
    }
}
