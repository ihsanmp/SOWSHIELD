using System;
using System.Collections.Generic;
using UnityEngine;

namespace SowShield
{
    /// <summary>
    /// Meniru AnimatedSprite2D di Godot 4:
    /// - play(nama) tidak mengulang animasi yang sedang jalan, tapi mengulang animasi non-loop yang sudah selesai;
    /// - frame terakhir animasi non-loop tampil selama satu durasi penuh, lalu sinyal animation_finished;
    /// - flip_h; untuk sprite "centered = false" (berjangkar kiri-atas) posisinya tetap saat dibalik.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class SpriteAnim : MonoBehaviour
    {
        [Serializable]
        public class Clip
        {
            public string name;
            public float fps = 5f;
            public bool loop = true;
            public Sprite[] frames;
        }

        public List<Clip> clips = new List<Clip>();
        [Tooltip("Animasi yang ditampilkan saat mulai (frame pertama).")]
        public string startAnimation;
        public bool playOnStart;
        public float speedScale = 1f;
        [Tooltip("Sprite berjangkar kiri-atas (Godot centered = false).")]
        public bool topLeftAnchored;

        public event Action Finished;

        readonly HashSet<string> _missing = new HashSet<string>();
        SpriteRenderer _renderer;
        Clip _clip;
        int _frame;
        float _progress;
        bool _playing;
        bool _flip;
        Vector3 _basePos;
        float _extraY;

        public string Animation => _clip != null ? _clip.name : "";
        public bool IsPlaying => _playing;

        public bool FlipH
        {
            get => _flip;
            set
            {
                if (_flip == value)
                    return;
                _flip = value;
                Apply();
            }
        }

        /// <summary>Geser gambar ke atas/bawah (unit dunia) tanpa memindahkan objeknya, mis. di jembatan.</summary>
        public float ExtraY
        {
            get => _extraY;
            set
            {
                if (Mathf.Approximately(_extraY, value))
                    return;
                _extraY = value;
                ApplyPosition();
            }
        }

        void Awake()
        {
            _renderer = GetComponent<SpriteRenderer>();
            _basePos = transform.localPosition;
            var name = string.IsNullOrEmpty(startAnimation) && clips.Count > 0 ? clips[0].name : startAnimation;
            _clip = Find(name);
            Apply();
        }

        void Start()
        {
            if (playOnStart && _clip != null)
                Play(_clip.name);
        }

        Clip Find(string name)
        {
            foreach (var c in clips)
                if (c.name == name)
                    return c;
            return null;
        }

        public void Play(string name)
        {
            var clip = Find(name);
            if (clip == null)
            {
                // Seperti Godot: animasi yang tidak ada diabaikan. Peringatan cukup sekali per nama.
                if (_missing.Add(name))
                    Debug.LogWarning($"[SpriteAnim] Animasi '{name}' tidak ada di {gameObject.name}");
                return;
            }
            if (clip != _clip)
            {
                _clip = clip;
                _frame = 0;
                _progress = 0f;
            }
            else if (!clip.loop && _frame == clip.frames.Length - 1 && _progress >= 1f)
            {
                _frame = 0;
                _progress = 0f;
            }
            _playing = true;
            Apply();
        }

        public void Stop() => _playing = false;

        /// <summary>Mengganti gambar frame di semua clip (mis. baju zirah pemain). Animasi yang sedang berjalan,
        /// termasuk serangan, tidak terputus.</summary>
        public void SwapSprites(IReadOnlyDictionary<Sprite, Sprite> map)
        {
            foreach (var c in clips)
                for (var i = 0; i < c.frames.Length; i++)
                    if (c.frames[i] && map.TryGetValue(c.frames[i], out var s))
                        c.frames[i] = s;
            Apply();
        }

        void Update()
        {
            if (!_playing || _clip == null || _clip.frames.Length == 0)
                return;
            _progress += _clip.fps * speedScale * Time.deltaTime;
            var changed = false;
            while (_progress >= 1f)
            {
                var last = _clip.frames.Length - 1;
                if (_frame < last)
                {
                    _frame++;
                    _progress -= 1f;
                    changed = true;
                }
                else if (_clip.loop)
                {
                    _frame = 0;
                    _progress -= 1f;
                    changed = true;
                }
                else
                {
                    _progress = 1f;
                    _playing = false;
                    if (changed)
                        Apply();
                    Finished?.Invoke();
                    return;
                }
            }
            if (changed)
                Apply();
        }

        void Apply()
        {
            if (_renderer == null || _clip == null || _clip.frames.Length == 0)
                return;
            var sprite = _clip.frames[Mathf.Clamp(_frame, 0, _clip.frames.Length - 1)];
            _renderer.sprite = sprite;
            _renderer.flipX = _flip;
            if (topLeftAnchored || !Mathf.Approximately(_extraY, 0f))
                ApplyPosition();
        }

        void ApplyPosition()
        {
            var pos = _basePos + new Vector3(0f, _extraY, 0f);
            if (topLeftAnchored && _flip && _renderer != null && _renderer.sprite != null)
            {
                // flipX membalik di sekitar pivot (kiri-atas); geser selebar sprite supaya kotaknya tetap.
                pos.x += _renderer.sprite.bounds.size.x * transform.localScale.x;
            }
            transform.localPosition = pos;
        }
    }
}
