using System.Collections.Generic;
using UnityEngine;

namespace SowShield
{
    /// <summary>
    /// Di jembatan, gambar pemain dan musuh diturunkan mengikuti papan jembatan yang melengkung.
    /// Lantai (collider) jembatan setinggi rumput, sedangkan papannya lebih rendah, sehingga
    /// tanpa ini karakter tampak melayang. Hanya gambar yang digeser; fisika tidak berubah.
    /// Musuh juga diturunkan sebanyak EnemyBase.footOffsetPx di mana saja, karena gambar sebagian musuh
    /// sedikit di atas rumput. Sama dengan versi web (modifikasi/GamePlayScene.gd).
    /// </summary>
    public class BridgeSag : MonoBehaviour
    {
        [Header("Jembatan (piksel Godot)")]
        public float left = 672f;
        public float right = 800f;
        [Tooltip("Lebar tanjakan di tiap ujung jembatan.")]
        public float ramp = 16f;
        [Tooltip("Seberapa jauh gambar diturunkan di tengah jembatan.")]
        public float sag = 5f;

        readonly Dictionary<Transform, float> _baseY = new Dictionary<Transform, float>();

        /// <summary>Penurunan (piksel) di posisi x (piksel Godot).</summary>
        public float OffsetAt(float xPx)
        {
            if (xPx <= left || xPx >= right)
                return 0f;
            var t = Mathf.Min(Mathf.Min((xPx - left) / ramp, (right - xPx) / ramp), 1f);
            return sag * t;
        }

        static float ToPxX(float worldX) => worldX * Px.PerUnit + Px.ScreenW / 2f;

        static float FeetX(Component body)
        {
            foreach (var col in body.GetComponents<Collider2D>())
                if (!col.isTrigger)
                    return col.bounds.center.x;
            return body.transform.position.x;
        }

        void LateUpdate()
        {
            var gm = GameManager.Instance;
            if (gm != null && gm.player != null)
            {
                var p = gm.player;
                var offset = p.IsGrounded ? OffsetAt(ToPxX(FeetX(p))) : 0f;
                if (p.sprite)
                    p.sprite.ExtraY = -Px.U(offset);
                if (p.hpBar)
                    Shift(p.hpBar.transform, offset);
                // Pemain versi memanah dan busurnya ikut turun seperti sprite asli.
                if (p.archer)
                    Shift(p.archer.transform, offset);
                if (p.bowRig)
                    Shift(p.bowRig, offset);
            }
            foreach (var enemy in FindObjectsByType<EnemyBase>(FindObjectsSortMode.None))
            {
                if (enemy.animatedSprite)
                    enemy.animatedSprite.ExtraY = -Px.U(enemy.footOffsetPx + (enemy.Airborne ? 0f : OffsetAt(ToPxX(FeetX(enemy)))));
            }
        }

        void Shift(Transform t, float offsetPx)
        {
            if (!_baseY.TryGetValue(t, out var baseY))
            {
                baseY = t.localPosition.y;
                _baseY[t] = baseY;
            }
            var pos = t.localPosition;
            pos.y = baseY - Px.U(offsetPx);
            t.localPosition = pos;
        }
    }
}
