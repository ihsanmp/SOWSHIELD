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
    /// Ladang kebun di depan kandang (gambar alat/buat_kebun.py di proyek web) punya HP sendiri (bar "GARDEN"):
    /// - Selama kebun masih ada, musuh berhenti dan memukul kebun dulu; FrontX adalah sisi kanan kebun.
    /// - Makin rendah HP kebun, makin rusak gambarnya (4 tahap). HP 0: kebun hancur, musuh lanjut ke kandang.
    /// - Kebun pulih penuh di awal tiap level baru (RestoreGarden, dipanggil GameManager). Kalah tetap hanya bila
    ///   kandang runtuh.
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
        [Header("Kebun di depan kandang")]
        public int gardenMaxHp = 60;
        public SpriteRenderer gardenRenderer;
        [Tooltip("Sehat, sedikit rusak, rusak berat, hancur.")]
        public Sprite[] gardenSprites;
        public RectTransform gardenFill;
        public UnityEngine.UI.Image gardenFillImage;
        public TMP_Text gardenValueLabel;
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

        public int GardenHp { get; private set; }

        bool HasGarden => gardenRenderer != null;

        /// <summary>
        /// Posisi x (world) sisi yang dihadapi musuh dari kanan: sisi kanan kebun selama kebun masih ada,
        /// lalu sisi kanan kandang.
        /// </summary>
        public float FrontX => HasGarden && GardenHp > 0 ? _gardenFront : _coopFront;

        float _coopFront;
        float _gardenFront;
        Vector3 _basePos;
        Vector3 _gardenPos;
        float _flash;
        float _shake;
        float _gardenFlash;
        float _gardenShake;

        void Awake()
        {
            Instance = this;
            Hp = maxHp;
            GardenHp = gardenMaxHp;
            _basePos = transform.localPosition;
            if (coopRenderer)
                _coopFront = coopRenderer.bounds.max.x;
            if (HasGarden)
            {
                _gardenPos = gardenRenderer.transform.localPosition;
                _gardenFront = gardenRenderer.bounds.max.x;
            }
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
            if (HasGarden && GardenHp > 0)
            {
                DamageGarden(amount);
                return;
            }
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
            if (HasGarden)
            {
                _gardenFlash = Mathf.Max(_gardenFlash - Time.deltaTime * 4f, 0f);
                _gardenShake = Mathf.Max(_gardenShake - Time.deltaTime, 0f);
                gardenRenderer.color = Color.Lerp(Color.white, Flash, _gardenFlash);
                var gpos = _gardenPos;
                if (_gardenShake > 0f)
                    gpos.x += Px.U(Random.Range(-2f, 2f));
                gardenRenderer.transform.localPosition = gpos;
            }
        }

        void DamageGarden(int amount)
        {
            GardenHp = Mathf.Max(GardenHp - Mathf.Max(amount, 1), 0);
            _gardenFlash = 1f;
            _gardenShake = 0.2f;
            if (sfxSource && hitClip)
            {
                sfxSource.pitch = 1f;
                sfxSource.PlayOneShot(hitClip, 0.7f * GameSettings.Sfx / 100f);
            }
            UpdateBar();
            Debug.Log($"Kebun dipukul: -{amount} (sisa {GardenHp})");
        }

        /// <summary>Level baru: kebun ditanami lagi dan HP-nya penuh.</summary>
        public void RestoreGarden()
        {
            GardenHp = gardenMaxHp;
            UpdateBar();
        }

        int GardenStage()
        {
            if (GardenHp <= 0)
                return 3;
            var ratio = (float)GardenHp / gardenMaxHp;
            return ratio > 2f / 3f ? 0 : ratio > 1f / 3f ? 1 : 2;
        }

        void UpdateBar()
        {
            SetBar(fill, fillImage, valueLabel, Hp, maxHp);
            SetBar(gardenFill, gardenFillImage, gardenValueLabel, GardenHp, gardenMaxHp);
            if (HasGarden && gardenSprites != null && gardenSprites.Length == 4)
                gardenRenderer.sprite = gardenSprites[GardenStage()];
        }

        void SetBar(RectTransform barFill, UnityEngine.UI.Image barImage, TMP_Text label, int cur, int most)
        {
            var ratio = most > 0 ? Mathf.Clamp01((float)cur / most) : 0f;
            if (barFill)
            {
                var size = barFill.sizeDelta;
                size.x = barWidth * ratio;
                barFill.sizeDelta = size;
            }
            if (barImage)
                barImage.color = ratio > 0.5f ? Green : ratio > 0.25f ? Orange : Red;
            if (label)
                label.text = $"{cur} / {most}";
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
