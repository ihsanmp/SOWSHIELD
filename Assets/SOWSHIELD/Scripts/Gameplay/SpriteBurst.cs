using UnityEngine;

namespace SowShield
{
    /// <summary>
    /// Animasi sekali jalan (ledakan) lalu objeknya dihapus: dipakai ulti MAGIC dan ledakan bola api naga.
    /// Gambar ledakan dibuat alat/buat_magic.py di proyek web.
    /// </summary>
    public class SpriteBurst : MonoBehaviour
    {
        public Sprite[] frames;
        public float fps = 13f;
        public float delay;

        SpriteRenderer _sr;
        float _t;

        public static SpriteBurst Spawn(Sprite[] frames, Vector3 position, float scale, float fps, float delay, int order)
        {
            if (frames == null || frames.Length == 0)
                return null;
            var go = new GameObject("Explosion");
            go.transform.position = position;
            go.transform.localScale = new Vector3(scale, scale, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = order;
            sr.enabled = false;
            var burst = go.AddComponent<SpriteBurst>();
            burst.frames = frames;
            burst.fps = fps;
            burst.delay = delay;
            burst._sr = sr;
            return burst;
        }

        void Update()
        {
            if (delay > 0f)
            {
                delay -= Time.unscaledDeltaTime;
                return;
            }
            // Waktu nyata: ledakan selesai walau game dijeda / menang tepat setelah MAGIC.
            _t += Time.unscaledDeltaTime;
            var i = (int)(_t * fps);
            if (i >= frames.Length)
            {
                Destroy(gameObject);
                return;
            }
            _sr.enabled = true;
            _sr.sprite = frames[i];
        }
    }
}
