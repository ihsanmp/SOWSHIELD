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
    /// Bar armor (upgrade Defense) tampil tepat di atas hati, selebar barisan hati, dengan ikon perisai kecil.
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
        int _armorNow, _armorMax;
        float _left, _total;
        static Sprite _pixel;
        SpriteRenderer _barBorder, _barBack, _barFill, _barShine;
        readonly List<SpriteRenderer> _shieldEdge = new List<SpriteRenderer>();
        readonly List<SpriteRenderer> _shieldFill = new List<SpriteRenderer>();
        static readonly Color32 Dark = new Color32(0x3a, 0x1a, 0x08, 0xff);
        static readonly Color32 Empty = new Color32(0x2c, 0x31, 0x3a, 0xff);
        static readonly Color32 Steel = new Color32(0x9f, 0xc3, 0xe6, 0xff);
        static readonly Color32 Shine = new Color32(0xe2, 0xee, 0xf8, 0xff);
        static readonly int[,] ShieldEdgeRows = { { 0, 5 }, { 0, 5 }, { 0, 5 }, { 1, 3 }, { 1, 3 }, { 2, 1 } };
        static readonly int[,] ShieldFillRows = { { 1, 3 }, { 1, 3 }, { 2, 1 } };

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
            _left = x;
            _total = total;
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
            UpdateArmor();
        }

        public void SetArmor(int now, int max)
        {
            _armorMax = Mathf.Max(max, 0);
            _armorNow = Mathf.Clamp(now, 0, _armorMax);
            UpdateArmor();
        }

        static Sprite Pixel()
        {
            if (_pixel)
                return _pixel;
            var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            tex.SetPixel(0, 0, Color.white);
            tex.Apply();
            _pixel = Sprite.Create(tex, new Rect(0, 0, 1, 1), Vector2.zero, 1f);
            return _pixel;
        }

        SpriteRenderer Block(string name, int orderOffset, Color color)
        {
            var sr = NewRenderer(hearts[0], name, orderOffset);
            sr.sprite = Pixel();
            sr.color = color;
            return sr;
        }

        /// <summary>Kotak dengan kiri-bawah (x, y) dan ukuran (w, h) dalam satuan lokal bar hati.</summary>
        static void Place(SpriteRenderer sr, float x, float y, float w, float h, bool on)
        {
            sr.transform.localPosition = new Vector3(x, y, 0f);
            sr.transform.localScale = new Vector3(w, h, 1f);
            sr.enabled = on && w > 0f && h > 0f;
        }

        void UpdateArmor()
        {
            Setup();
            if (!_ready)
                return;
            if (_barBorder == null)
            {
                _barBorder = Block("ArmorBorder", 2, Dark);
                _barBack = Block("ArmorBack", 3, Empty);
                _barFill = Block("ArmorFill", 4, Steel);
                _barShine = Block("ArmorShine", 5, Shine);
                for (var r = 0; r < ShieldEdgeRows.GetLength(0); r++)
                    _shieldEdge.Add(Block("ShieldEdge" + r, 2, Dark));
                for (var r = 0; r < ShieldFillRows.GetLength(0); r++)
                    _shieldFill.Add(Block("ShieldFill" + r, 3, Steel));
            }
            var show = _armorMax > 0;
            var heartH = heartFull.bounds.size.y * _scale.y;
            var barH = Px.U(3f);
            var y = _y + heartH / 2f + Px.U(2f); // bawah bar, 2 px di atas hati
            Place(_barBorder, _left - Px.U(1f), y - Px.U(1f), _total + Px.U(2f), barH + Px.U(2f), show);
            Place(_barBack, _left, y, _total, barH, show);
            var fill = show ? _total * _armorNow / _armorMax : 0f;
            Place(_barFill, _left, y, fill, barH, show);
            Place(_barShine, _left, y + barH - Px.U(1f), fill, Px.U(1f), show);
            // Perisai 5x6 di kiri bar: garis tepi gelap, isi baja (gelap bila armor habis).
            var sx = _left - Px.U(8f);
            var top = y + barH / 2f + Px.U(3f);
            for (var r = 0; r < _shieldEdge.Count; r++)
                Place(_shieldEdge[r], sx + Px.U(ShieldEdgeRows[r, 0]), top - Px.U(r + 1), Px.U(ShieldEdgeRows[r, 1]), Px.U(1f), show);
            top -= Px.U(1f);
            for (var r = 0; r < _shieldFill.Count; r++)
            {
                _shieldFill[r].color = _armorNow > 0 ? Steel : Empty;
                Place(_shieldFill[r], sx + Px.U(ShieldFillRows[r, 0]), top - Px.U(r + 1), Px.U(ShieldFillRows[r, 1]), Px.U(1f), show);
            }
        }
    }
}
