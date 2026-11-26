using System;
using System.Collections.Generic;
using UnityEngine;

namespace FarmGuard
{
    /// <summary>
    /// Meniru Area2D berbentuk kotak di Godot: monitoring, get_overlapping_bodies() dan sinyal body_entered.
    /// Mematikan monitoring mengosongkan daftar tumpang tindih, jadi saat dinyalakan lagi
    /// body yang masih di dalam area memicu body_entered lagi (seperti di Godot).
    /// </summary>
    [Serializable]
    public class AreaBox
    {
        [Tooltip("Pusat kotak relatif terhadap pemilik, dalam piksel Godot (y ke bawah).")]
        public Vector2 centerPx;
        [Tooltip("Ukuran kotak dalam piksel Godot.")]
        public Vector2 sizePx;
        public bool monitoring = true;

        public event Action<Rigidbody2D> BodyEntered;

        readonly HashSet<Rigidbody2D> _inside = new HashSet<Rigidbody2D>();
        static readonly Collider2D[] Buffer = new Collider2D[32];

        public bool Monitoring
        {
            get => monitoring;
            set
            {
                monitoring = value;
                if (!value)
                    _inside.Clear();
            }
        }

        Vector2 Center(Transform owner) => (Vector2)owner.position + (Vector2)Px.Local(centerPx.x, centerPx.y);

        /// <summary>Semua body (Rigidbody2D) yang tumpang tindih dengan kotak saat ini, kecuali pemiliknya.</summary>
        public List<Rigidbody2D> OverlappingBodies(Transform owner, Rigidbody2D self)
        {
            var list = new List<Rigidbody2D>();
            var filter = new ContactFilter2D { useTriggers = false };
            var count = Physics2D.OverlapBox(Center(owner), Px.Size(sizePx.x, sizePx.y), 0f, filter, Buffer);
            for (var i = 0; i < count; i++)
            {
                var body = Buffer[i].attachedRigidbody;
                if (body != null && body != self && !list.Contains(body))
                    list.Add(body);
            }
            return list;
        }

        /// <summary>Dipanggil tiap FixedUpdate pemilik untuk memicu BodyEntered.</summary>
        public void Step(Transform owner, Rigidbody2D self)
        {
            if (!monitoring)
                return;
            var now = OverlappingBodies(owner, self);
            foreach (var body in now)
                if (_inside.Add(body))
                    BodyEntered?.Invoke(body);
            _inside.RemoveWhere(b => b == null || !now.Contains(b));
        }

        public void DrawGizmo(Transform owner, Color color)
        {
            Gizmos.color = color;
            Gizmos.DrawWireCube(Center(owner), Px.Size(sizePx.x, sizePx.y));
        }
    }
}
