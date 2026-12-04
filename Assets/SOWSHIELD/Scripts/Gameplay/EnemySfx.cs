using System.Collections.Generic;
using UnityEngine;

namespace SowShield
{
    /// <summary>
    /// Efek suara musuh (sama dengan web, enemy_sfx.gd). Tiap jenis musuh punya dua suara buatan sendiri
    /// (alat/buat_sfx_musuh.py di proyek web): "&lt;jenis&gt;_serang" saat ia memberi damage dan "&lt;jenis&gt;_sakit"
    /// saat ia terkena; dipasang ke EnemyBase.attackClip / hurtClip oleh SowShieldBuilder.
    /// Suara yang sama tidak diputar berulang dalam jeda pendek (mis. banyak goblin dipukul sekaligus),
    /// dan paling banyak PoolSize suara musuh berbunyi bersamaan.
    /// </summary>
    public static class EnemySfx
    {
        const int PoolSize = 6;
        /// <summary>-5 dB, sama dengan web.</summary>
        const float Volume = 0.56f;
        const float AttackGap = 0.15f;
        const float HurtGap = 0.09f;

        static readonly Dictionary<AudioClip, float> Last = new Dictionary<AudioClip, float>();
        static AudioSource[] _pool;

        public static void Attack(AudioClip clip) => Play(clip, AttackGap);
        public static void Hurt(AudioClip clip) => Play(clip, HurtGap);

        static void Play(AudioClip clip, float gap)
        {
            if (clip == null)
                return;
            var now = Time.unscaledTime;
            if (Last.TryGetValue(clip, out var last) && now - last < gap && now >= last)
                return;
            var source = FreeSource();
            if (source == null)
                return;
            Last[clip] = now;
            source.clip = clip;
            source.pitch = Random.Range(0.92f, 1.08f);
            source.volume = Volume * GameSettings.Sfx / 100f;
            source.Play();
        }

        /// <summary>Kumpulan AudioSource di scene yang sedang berjalan; ikut hilang saat scene berganti.</summary>
        static AudioSource FreeSource()
        {
            if (_pool == null || _pool.Length == 0 || _pool[0] == null)
            {
                var go = new GameObject("EnemySfx");
                _pool = new AudioSource[PoolSize];
                for (var i = 0; i < PoolSize; i++)
                {
                    var s = go.AddComponent<AudioSource>();
                    s.playOnAwake = false;
                    s.spatialBlend = 0f;
                    s.ignoreListenerPause = true;
                    _pool[i] = s;
                }
            }
            foreach (var s in _pool)
                if (!s.isPlaying)
                    return s;
            return null;
        }
    }
}
