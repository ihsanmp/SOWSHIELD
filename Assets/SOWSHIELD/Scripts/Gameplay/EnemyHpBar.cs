using UnityEngine;

namespace SowShield
{
    /// <summary>
    /// Bar HP kecil di atas kepala musuh biasa (prajurit, elite, monster), sama dengan versi web
    /// (modifikasi/enemy_hp_bar.gd). Boss tetap memakai bar besar di tengah atas layar (BossHpBar).
    /// - Diletakkan di atas BoxCollider2D musuh, ditambah tinggi ekstra per jenis bila gambarnya lebih tinggi.
    /// - Warna isi: hijau (&gt; 50%), oranye (&gt; 25%), merah; sama dengan bar kandang (FarmBase).
    /// Dipasang dengan <see cref="Attach"/> setelah statistik musuh dihitung; perbarui dengan <see cref="Set"/>.
    /// </summary>
    public class EnemyHpBar : MonoBehaviour
    {
        const float Width = 34f, Height = 5f, Gap = 8f; // piksel; Gap = jarak dari puncak kepala ke bar
        const int Order = 60; // di atas semua musuh (40) dan koin (50)
        static readonly Color32 Border = new Color32(0x3a, 0x1a, 0x08, 0xff);
        static readonly Color32 Back = new Color32(0x2c, 0x31, 0x3a, 0xff);
        static readonly Color32 Green = new Color32(0x5f, 0xd3, 0x5a, 0xff);
        static readonly Color32 Orange = new Color32(0xf0, 0xa4, 0x3a, 0xff);
        static readonly Color32 Red = new Color32(0xe0, 0x48, 0x3e, 0xff);

        static Sprite _pixel;
        SpriteRenderer _fill, _shine;

        /// <summary>Buat bar untuk musuh; extraUpPx = tambahan tinggi (piksel) di atas collider.</summary>
        public static EnemyHpBar Attach(MonoBehaviour enemy, float extraUpPx = 0f)
        {
            var go = new GameObject("HpBar");
            go.transform.SetParent(enemy.transform, false);
            var top = Vector2.zero;
            var box = enemy.GetComponent<BoxCollider2D>();
            if (box)
                top = box.offset + new Vector2(0f, box.size.y / 2f);
            // Posisi = sudut kiri bawah bar (Unity: y ke atas).
            go.transform.localPosition = new Vector3(
                Mathf.Round(top.x * Px.PerUnit - Width / 2f) / Px.PerUnit,
                Mathf.Round(top.y * Px.PerUnit + extraUpPx + Gap) / Px.PerUnit, 0f);
            var bar = go.AddComponent<EnemyHpBar>();
            bar.Rect("Border", -1f, -1f, Width + 2f, Height + 2f, Border, Order);
            bar.Rect("Back", 0f, 0f, Width, Height, Back, Order + 1);
            bar._fill = bar.Rect("Fill", 0f, 0f, Width, Height, Green, Order + 2);
            bar._shine = bar.Rect("Shine", 0f, Height - 1f, Width, 1f, new Color(1f, 1f, 1f, 0.35f), Order + 3);
            return bar;
        }

        public void Set(int current, int max)
        {
            var ratio = Mathf.Clamp01((float)current / Mathf.Max(max, 1));
            var w = ratio > 0f ? Mathf.Max(Mathf.Round(Width * ratio), 1f) : 0f;
            _fill.enabled = _shine.enabled = w > 0f;
            _fill.transform.localScale = new Vector3(w, Height, 1f);
            _shine.transform.localScale = new Vector3(w, 1f, 1f);
            _fill.color = ratio > 0.5f ? Green : ratio > 0.25f ? Orange : (Color)Red;
        }

        SpriteRenderer Rect(string name, float x, float y, float w, float h, Color color, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(x / Px.PerUnit, y / Px.PerUnit, 0f);
            go.transform.localScale = new Vector3(w, h, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Pixel();
            sr.color = color;
            sr.sortingOrder = order;
            return sr;
        }

        /// <summary>Sprite 1x1 putih, 1 piksel = 1 piksel layar (100 piksel per unit).</summary>
        static Sprite Pixel()
        {
            if (_pixel)
                return _pixel;
            var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            tex.SetPixel(0, 0, Color.white);
            tex.Apply();
            _pixel = Sprite.Create(tex, new Rect(0, 0, 1, 1), Vector2.zero, Px.PerUnit);
            return _pixel;
        }
    }
}
