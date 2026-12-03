using TMPro;
using UnityEngine;

namespace SowShield
{
    /// <summary>
    /// Progress bar 30 level di tengah atas layar (sama dengan versi web, modifikasi/level_bar.gd).
    /// Tiap kotak = satu level: yang selesai berwarna emas, level sekarang terisi sesuai musuh yang sudah
    /// dikalahkan dan diberi bingkai putih, level boss (tiap 5 level) berbingkai merah (tanpa gambar boss).
    /// Di bawahnya: "LEVEL 3 / 10 · Enemies left: 4" (merah dengan "BOSS!" di level boss).
    /// Bagian-bagiannya dibuat oleh SowShieldBuilder; diisi GameManager lewat SetProgress().
    /// </summary>
    public class LevelBar : MonoBehaviour
    {
        [Tooltip("Isi emas tiap kotak (anchor kiri, lebarnya diatur).")]
        public RectTransform[] fills;
        [Tooltip("Bingkai putih yang mengikuti level sekarang.")]
        public RectTransform highlight;
        public TMP_Text info;
        public float segmentWidth = 38f;
        public float segmentStep = 41f;
        public int[] bossLevels = { 5, 10, 15, 20, 25, 30 };
        [Tooltip("Bingkai putih lebih lebar sekian piksel di tiap sisi kotak.")]
        public float highlightPad = 2f;

        static readonly Color TextColor = new Color32(0xff, 0xf1, 0xd0, 0xff);
        static readonly Color BossColor = new Color32(0xd8, 0x43, 0x2f, 0xff);

        int _level = -1;
        float _fraction = -1f;
        int _left = -1;
        bool _finished;

        bool IsBoss(int level) => System.Array.IndexOf(bossLevels, level) >= 0;

        public void SetProgress(int level, float fraction, int enemiesLeft, bool finished = false)
        {
            fraction = Mathf.Clamp01(fraction);
            if (level == _level && Mathf.Approximately(fraction, _fraction) && enemiesLeft == _left && finished == _finished)
                return;
            _level = level;
            _fraction = fraction;
            _left = enemiesLeft;
            _finished = finished;

            for (var i = 0; i < fills.Length; i++)
            {
                var lv = i + 1;
                var fill = lv < level ? 1f : lv == level ? fraction : 0f;
                var size = fills[i].sizeDelta;
                size.x = segmentWidth * fill;
                fills[i].sizeDelta = size;
            }
            if (highlight)
            {
                var pos = highlight.anchoredPosition;
                pos.x = (level - 1) * segmentStep - highlightPad;
                highlight.anchoredPosition = pos;
            }
            if (info)
            {
                var boss = IsBoss(level) && !finished;
                info.text = finished
                    ? $"LEVEL {level} / {fills.Length}   ·   Cleared!"
                    : $"LEVEL {level} / {fills.Length}   ·   Enemies left: {enemiesLeft}" + (boss ? "   ·   BOSS!" : "");
                info.color = boss ? BossColor : TextColor;
            }
        }
    }
}
