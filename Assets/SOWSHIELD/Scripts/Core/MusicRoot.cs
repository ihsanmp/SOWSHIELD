using UnityEngine;
using UnityEngine.InputSystem;

namespace SowShield
{
    /// <summary>
    /// Padanan autoload MusicRoot di game asli: satu musik latar yang terus berputar di semua scene.
    /// Juga menangani F11 (layar penuh), seperti background_root.gd.
    /// Volume disimpan dalam persen (0-100) selama game berjalan.
    /// </summary>
    public class MusicRoot : MonoBehaviour
    {
        public static MusicRoot Instance { get; private set; }

        /// <summary>Volume musik dalam persen; 100 = volume asli (0 dB).</summary>
        public static float VolumePercent { get; private set; } = 100f;

        AudioSource _source;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Create()
        {
            if (Instance != null)
                return;
            var go = new GameObject("MusicRoot");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<MusicRoot>();
        }

        void Awake()
        {
            _source = gameObject.AddComponent<AudioSource>();
            _source.clip = Resources.Load<AudioClip>("music");
            _source.loop = true;
            _source.playOnAwake = false;
            _source.spatialBlend = 0f;
            _source.volume = VolumePercent / 100f;
            if (_source.clip != null)
                _source.Play();
            else
                Debug.LogWarning("[MusicRoot] Resources/music tidak ditemukan.");
        }

        public static void SetVolume(float percent)
        {
            VolumePercent = Mathf.Clamp(percent, 0f, 100f);
            if (Instance != null && Instance._source != null)
                Instance._source.volume = VolumePercent / 100f;
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.f11Key.wasPressedThisFrame)
            {
                Screen.fullScreenMode = Screen.fullScreenMode == FullScreenMode.Windowed
                    ? FullScreenMode.FullScreenWindow
                    : FullScreenMode.Windowed;
                if (Screen.fullScreenMode == FullScreenMode.Windowed)
                    Screen.SetResolution(1152, 648, FullScreenMode.Windowed);
            }
        }
    }
}
