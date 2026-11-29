using System.Collections.Generic;
using UnityEngine;

namespace SowShield
{
    /// <summary>
    /// Bar hati di atas kepala pemain (sama dengan versi web, Player1.tres.gd):
    /// - 1 hati = 10 HP, setengah hati = 5 HP. Upgrade Health (+5 HP) menambah setengah ikon hati,
    ///   jadi jumlah ikon ikut naik bersama HP maksimal (aslinya tetap).
    /// - HP yang tersisa dibulatkan ke atas per setengah hati.
    /// - Barisan hati selalu di tengah kepala pemain.
    /// Hati buatan builder (<see cref="hearts"/>) dipakai sebagai contoh posisi, ukuran, dan urutan gambar;
    /// slot hati tambahan dibuat saat dibutuhkan.
    /// </summary>
    public class HeartBar : MonoBehaviour
    {
        public int maxHp = 50; // 5 hati (asli 30)
        public int hpPerHalf = 5;
        public Sprite heartFull;
        public Sprite heartEmpty;
        public SpriteRenderer[] hearts;

        int _currentHp = 50;
        bool _ready;
        Sprite _halfFull, _halfEmpty;
        float _heartW, _gap, _centerX, _y;
        Vector3 _scale;
        readonly List<SpriteRenderer> _bases = new List<SpriteRenderer>();
        readonly List<SpriteRenderer> _overlays = new List<SpriteRenderer>();

        void Awake() => Setup();

        void Start() => UpdateHearts();

        void Setup()
        {
            if (_ready || hearts == null || hearts.Length == 0 || !heartFull || !heartEmpty)
                return;
            _ready = true;
            var first = hearts[0].transform.localPosition;
            var last = hearts[hearts.Length - 1].transform.localPosition;
            _scale = hearts[0].transform.localScale;
            _y = first.y;
            _centerX = (first.x + last.x) / 2f;
            _heartW = heartFull.bounds.size.x * _scale.x;
            var step = hearts.Length > 1 ? (last.x - first.x) / (hearts.Length - 1) : _heartW;
            _gap = step - _heartW;
            _halfFull = LeftHalf(heartFull);
            _halfEmpty = LeftHalf(heartEmpty);
            foreach (var h in hearts)
            {
                _bases.Add(h);
                _overlays.Add(NewRenderer(h, "HalfOverlay", 1));
            }
        }

        static Sprite LeftHalf(Sprite s)
        {
            var r = s.rect;
            var half = Sprite.Create(s.texture, new Rect(r.x, r.y, r.width / 2f, r.height),
                new Vector2(0.5f, 0.5f), s.pixelsPerUnit);
            half.name = s.name + " (half)";
            return half;
        }

        SpriteRenderer NewRenderer(SpriteRenderer template, string name, int orderOffset)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localScale = _scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sharedMaterial = template.sharedMaterial;
            sr.sortingLayerID = template.sortingLayerID;
            sr.sortingOrder = template.sortingOrder + orderOffset;
            sr.enabled = false;
            return sr;
        }

        void EnsureSlots(int count)
        {
            while (_bases.Count < count)
            {
                var i = _bases.Count;
                _bases.Add(NewRenderer(hearts[0], "Heart" + i, 0));
                _overlays.Add(NewRenderer(hearts[0], "HalfOverlay" + i, 1));
            }
        }

        public void SetMaxHp(int hp)
        {
            maxHp = Mathf.Max(hp, 1);
            _currentHp = Mathf.Clamp(_currentHp, 0, maxHp);
            UpdateHearts();
        }

        public void SetHp(int hp)
        {
            _currentHp = Mathf.Clamp(hp, 0, maxHp);
            UpdateHearts();
        }

        void UpdateHearts()
        {
            Setup();
            if (!_ready)
                return;
            var halvesMax = Mathf.CeilToInt(maxHp / (float)hpPerHalf);
            var halvesNow = Mathf.CeilToInt(_currentHp / (float)hpPerHalf);
            var count = Mathf.CeilToInt(halvesMax / 2f);
            EnsureSlots(count);
            var total = halvesMax * _heartW / 2f + (count - 1) * _gap;
            var x = _centerX - total / 2f;
            for (var i = 0; i < _bases.Count; i++)
            {
                var baseR = _bases[i];
                var over = _overlays[i];
                if (i >= count)
                {
                    baseR.enabled = false;
                    over.enabled = false;
                    continue;
                }
                baseR.enabled = true;
                var cap = Mathf.Min(2, halvesMax - 2 * i);
                var filled = Mathf.Clamp(halvesNow - 2 * i, 0, cap);
                if (cap == 2)
                {
                    var cx = x + _heartW / 2f;
                    baseR.sprite = filled == 2 ? heartFull : heartEmpty;
                    baseR.transform.localPosition = new Vector3(cx, _y, 0f);
                    over.enabled = filled == 1;
                    over.sprite = _halfFull;
                    over.transform.localPosition = new Vector3(cx - _heartW / 4f, _y, 0f);
                    x += _heartW + _gap;
                }
                else
                {
                    // Hati terakhir yang baru setengah (HP maksimal kelipatan ganjil 5): hanya separuh kiri.
                    baseR.sprite = filled == 1 ? _halfFull : _halfEmpty;
                    baseR.transform.localPosition = new Vector3(x + _heartW / 4f, _y, 0f);
                    over.enabled = false;
                    x += _heartW / 2f + _gap;
                }
            }
        }
    }
}
