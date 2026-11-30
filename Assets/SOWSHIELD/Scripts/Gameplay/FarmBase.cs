using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SowShield
{
    /// <summary>
    /// Kandang ayam sebagai "base" pemain (sama dengan versi web, modifikasi/farm_base.gd):
    /// - HP kandang 100, ditampilkan sebagai bar "BASE" di atas kandang. HP tidak pulih di antara hari.
    /// - Musuh yang sampai di depan kandang memukulnya (Enemy, BossEnemy); tiap pukulan mengurangi HP sebesar
    ///   serangan musuh itu.
    /// - Saat dipukul kandang berkedip merah dan bergetar; makin rendah HP, makin gelap warnanya (rusak).
    /// - HP habis: tulisan "THE FARM HAS FALLEN!", lalu layar game over.
    /// </summary>
    public class FarmBase : MonoBehaviour
    {
        public int maxHp = 100;
        public SpriteRenderer coopRenderer;
        public SpriteRenderer chickenRenderer;
        [Header("Bar HP di HUD")]
        public RectTransform fill;
        public UnityEngine.UI.Image fillImage;
        public TMP_Text valueLabel;
        public float barWidth = 72f;
        [Header("Kalah")]
        public GameObject fallenPanel;
        public float fallDelay = 1.6f;
        [Header("Suara")]
        public AudioSource sfxSource;
        public AudioClip hitClip;

        static readonly Color Damaged = new Color(0.45f, 0.33f, 0.27f);
        static readonly Color Flash = new Color(1f, 0.35f, 0.3f);
        static readonly Color Green = new Color32(0x6f, 0xbf, 0x3f, 0xff);
        static readonly Color Orange = new Color32(0xe8, 0x96, 0x2c, 0xff);
        static readonly Color Red = new Color32(0xd8, 0x43, 0x2f, 0xff);

        public static FarmBase Instance { get; private set; }
        public int Hp { get; private set; }
        public bool Destroyed { get; private set; }

        /// <summary>Posisi x (world) sisi kanan kandang, yang dihadapi musuh dari kanan.</summary>
        public float FrontX { get; private set; }

        Vector3 _basePos;
        float _flash;
        float _shake;

        void Awake()
        {
            Instance = this;
            Hp = maxHp;
            _basePos = transform.localPosition;
            if (coopRenderer)
                FrontX = coopRenderer.bounds.max.x;
            if (fallenPanel)
                fallenPanel.SetActive(false);
            UpdateBar();
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
            // Pemain kalah di frame yang sama dan scene sudah berganti sebelum Fall selesai: jangan tinggalkan game terjeda.
            if (Destroyed && Time.timeScale == 0f)
                Time.timeScale = 1f;
        }

        public void TakeDamage(int amount)
        {
            if (Destroyed)
                return;
            Hp = Mathf.Max(Hp - Mathf.Max(amount, 1), 0);
            _flash = 1f;
            _shake = 0.25f;
            if (sfxSource && hitClip)
            {
                sfxSource.pitch = 0.75f;
                sfxSource.PlayOneShot(hitClip, 0.7f * GameSettings.Sfx / 100f);
            }
            UpdateBar();
            Debug.Log($"Kandang dipukul: -{amount} (sisa {Hp})");
            if (Hp <= 0)
                StartCoroutine(Fall());
        }

        void Update()
        {
            _flash = Mathf.Max(_flash - Time.deltaTime * 4f, 0f);
            _shake = Mathf.Max(_shake - Time.deltaTime, 0f);
            var tint = Color.Lerp(Color.white, Damaged, 1f - (float)Hp / maxHp);
            tint = Color.Lerp(tint, Flash, _flash);
            if (coopRenderer)
                coopRenderer.color = tint;
            if (chickenRenderer)
                chickenRenderer.color = tint;
            var pos = _basePos;
            if (_shake > 0f)
                pos.x += Px.U(Random.Range(-3f, 3f));
            transform.localPosition = pos;
        }

        void UpdateBar()
        {
            var ratio = maxHp > 0 ? Mathf.Clamp01((float)Hp / maxHp) : 0f;
            if (fill)
            {
                var size = fill.sizeDelta;
                size.x = barWidth * ratio;
                fill.sizeDelta = size;
            }
            if (fillImage)
                fillImage.color = ratio > 0.5f ? Green : ratio > 0.25f ? Orange : Red;
            if (valueLabel)
                valueLabel.text = $"{Hp} / {maxHp}";
        }

        IEnumerator Fall()
        {
            Destroyed = true;
            if (GameManager.Instance != null)
                GameManager.Instance.EndGame();
            else
                Time.timeScale = 0f;
            if (fallenPanel)
            {
                fallenPanel.SetActive(true);
                fallenPanel.transform.SetAsLastSibling();
            }
            yield return new WaitForSecondsRealtime(fallDelay);
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneNames.GameOver);
        }
    }
}
