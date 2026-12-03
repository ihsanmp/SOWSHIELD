using UnityEngine;

namespace SowShield
{
    /// <summary>
    /// Bola api naga (boss level 30), sama dengan versi web (modifikasi/fireball.gd). Ditembakkan ke arah pemain
    /// (atau depan kandang) saat naga menyerang, di darat maupun dari udara. Meledak saat mengenai pemain, kandang,
    /// atau tanah; ledakan di tanah juga melukai pemain yang dekat.
    /// </summary>
    public class Fireball : MonoBehaviour
    {
        const float HitRadiusPx = 24f, BlastRadiusPx = 44f, Life = 3.5f, Fps = 10f;

        public Sprite[] frames;
        public Sprite[] explosionFrames;
        [Tooltip("Kecepatan (piksel/detik).")]
        public Vector2 velocityPx;
        public int damage = 10;
        [Tooltip("y tanah (satuan dunia).")]
        public float groundY;
        public Player player;
        public int sortingOrder = 60;

        SpriteRenderer _sr;
        float _t;

        void Start()
        {
            _sr = gameObject.AddComponent<SpriteRenderer>();
            _sr.sortingOrder = sortingOrder;
            transform.localScale = new Vector3(2.5f, 2.5f, 1f);
            transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(velocityPx.y, velocityPx.x) * Mathf.Rad2Deg);
        }

        static Vector2 BodyCenter(Component body)
        {
            foreach (var col in body.GetComponents<Collider2D>())
                if (!col.isTrigger)
                    return col.bounds.center;
            return body.transform.position;
        }

        void Update()
        {
            var dt = Time.deltaTime;
            _t += dt;
            if (frames != null && frames.Length > 0)
                _sr.sprite = frames[(int)(_t * Fps) % frames.Length];
            transform.position += (Vector3)(velocityPx * (dt / Px.PerUnit));
            var pos = (Vector2)transform.position;
            var hasPlayer = player != null && !player.Downed;
            if (hasPlayer && Vector2.Distance(pos, BodyCenter(player)) * Px.PerUnit <= HitRadiusPx)
            {
                player.TakeDamage(damage);
                Explode();
                return;
            }
            var farm = FarmBase.Instance;
            if (farm != null && !farm.Destroyed && pos.x <= farm.FrontX && pos.y <= groundY + Px.U(140f))
            {
                farm.TakeDamage(damage);
                Explode();
                return;
            }
            if (pos.y <= groundY + Px.U(4f))
            {
                // Ledakan di tanah melukai pemain yang berdiri dekat.
                if (hasPlayer)
                {
                    var pc = BodyCenter(player);
                    if (Mathf.Abs(pc.x - pos.x) * Px.PerUnit <= BlastRadiusPx && pc.y <= groundY + Px.U(60f))
                        player.TakeDamage(damage);
                }
                Explode();
                return;
            }
            if (_t >= Life || Mathf.Abs(pos.x) > Px.U(Px.ScreenW))
                Destroy(gameObject);
        }

        void Explode()
        {
            SpriteBurst.Spawn(explosionFrames, transform.position, 0.9f, 16f, 0f, sortingOrder);
            Destroy(gameObject);
        }
    }
}
