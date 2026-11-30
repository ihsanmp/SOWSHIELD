using UnityEngine;

namespace SowShield
{
    /// <summary>
    /// Panah dari busur pemain (Player), sama dengan versi web (modifikasi/arrow.gd).
    /// Terbang lurus; setiap langkah fisika memakai raycast dari posisi lama ke posisi baru supaya tidak menembus musuh.
    /// Mengenai musuh: damage lalu hilang. Mengenai tanah/dinding atau keluar layar: hilang. Collider trigger (koin) dilewati.
    /// </summary>
    public class Arrow : MonoBehaviour
    {
        /// <summary>Kecepatan dalam satuan dunia per detik.</summary>
        public Vector2 velocity;
        public int damage = 1;
        public Player shooter;

        float _life = 1.6f;
        static readonly RaycastHit2D[] Hits = new RaycastHit2D[8];

        void Start() => transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg);

        void FixedUpdate()
        {
            _life -= Time.fixedDeltaTime;
            if (_life <= 0f)
            {
                Destroy(gameObject);
                return;
            }
            var from = (Vector2)transform.position;
            var step = velocity * Time.fixedDeltaTime;
            var filter = new ContactFilter2D { useTriggers = false };
            var count = Physics2D.Raycast(from, step.normalized, filter, Hits, step.magnitude);
            RaycastHit2D best = default;
            var bestDistance = float.MaxValue;
            for (var i = 0; i < count; i++)
            {
                var hit = Hits[i];
                if (shooter != null && hit.collider.GetComponentInParent<Player>() == shooter)
                    continue;
                if (hit.distance < bestDistance)
                {
                    best = hit;
                    bestDistance = hit.distance;
                }
            }
            if (best.collider != null)
            {
                var enemy = best.collider.GetComponentInParent<EnemyBase>();
                if (enemy != null)
                {
                    enemy.TakeDamage(damage);
                    if (shooter != null)
                        shooter.OnArrowHit(enemy);
                }
                Destroy(gameObject);
                return;
            }
            var to = from + step;
            transform.position = to;
            var halfW = (Px.ScreenW / 2f + 60f) / Px.PerUnit;
            var halfH = (Px.ScreenH / 2f + 120f) / Px.PerUnit;
            if (Mathf.Abs(to.x) > halfW || Mathf.Abs(to.y) > halfH)
                Destroy(gameObject);
        }
    }
}
