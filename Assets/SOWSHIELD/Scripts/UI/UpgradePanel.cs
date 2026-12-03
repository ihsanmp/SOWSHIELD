using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SowShield
{
    /// <summary>
    /// Port dari upgrade_panel.gd, dengan perubahan (sama dengan versi web):
    /// - Judul panel "STATUS" (gambar status_panel.png, aslinya bertuliskan "SETTINGS").
    /// - Biaya upgrade ditampilkan di bawah tiap tombol dan naik per status setiap kali status itu di-upgrade
    ///   (StatCost: 1 koin + 1 per upgrade sebelumnya, tampil x10), bukan berdasarkan hari;
    ///   nilai koin saat ini ditampilkan di bawah BACK.
    /// - Semua upgrade (termasuk Health) langsung berlaku tanpa kuis matematika; kuis hanya muncul
    ///   di antara hari untuk memulihkan HP (GameManager.AskHeal).
    /// - Tiap status (Power, Health, Defense) bisa dinaikkan sampai level 20 (MaxPoints).
    /// - Baris ke-4 MAGIC: terkunci sampai hari ke-10 (ikon gembok), lalu bisa dibeli sampai level 5.
    ///   Biaya 5 koin x level berikutnya (tampil x10).
    /// - Selama panel STATUS terbuka, game dijeda (Time.timeScale = 0). Menutup panel (BACK / Esc)
    ///   melanjutkan game, kecuali kuis atau menu pause sedang terbuka.
    /// </summary>
    public class UpgradePanel : MonoBehaviour
    {
        public TMP_Text atkLabel;
        public TMP_Text hpLabel;
        public TMP_Text armorLabel;
        public Button atkButton;
        public Button healthButton;
        public Button armorButton;
        public Button backButton;
        [Header("MAGIC")]
        public TMP_Text magicLabel;
        public Button magicButton;
        public Image lockIcon;
        [Tooltip("Label biaya di bawah tombol Power, Health, Defense, Magic.")]
        public TMP_Text[] costLabels = new TMP_Text[4];
        public TMP_Text infoLabel;

        const int AtkUpValue = 1, HpUpValue = 5, ArmorUpValue = 1; // Health +5 HP = setengah ikon hati (asli +1)
        /// <summary>Tiap status bisa dinaikkan sampai level 20.</summary>
        public const int MaxPoints = 20;
        public const int MagicMax = 5, MagicUnlockDay = 10, MagicCostStep = 5;

        static readonly string[] Stats = { "atk", "max_hp", "armor", "magic" };
        static readonly Color InfoColor = new Color32(0xff, 0xf1, 0xd0, 0xff);
        static readonly Color WarnColor = new Color32(0xff, 0x7a, 0x6b, 0xff);

        int _atkPoint, _hpPoint, _armorPoint, _magicPoint;
        readonly int _atkPointMax = MaxPoints;
        readonly int _hpPointMax = MaxPoints;
        readonly int _armorPointMax = MaxPoints;
        float _messageUntil;
        bool _pausedByPanel;

        /// <summary>Panel STATUS sedang terbuka (game dijeda).</summary>
        public static bool IsOpen { get; private set; }
        static int _lastClosedFrame = -1;

        /// <summary>Input gameplay diabaikan selama panel terbuka dan pada frame panel ditutup.</summary>
        public static bool BlocksInput => IsOpen || _lastClosedFrame == Time.frameCount;

        void Awake()
        {
            atkButton.onClick.AddListener(() => TryUpgrade("atk"));
            healthButton.onClick.AddListener(() => TryUpgrade("max_hp"));
            armorButton.onClick.AddListener(() => TryUpgrade("armor"));
            if (magicButton)
                magicButton.onClick.AddListener(() => TryUpgrade("magic"));
            backButton.onClick.AddListener(() => gameObject.SetActive(false));
            UpdateInfo();
        }

        void OnEnable()
        {
            IsOpen = true;
            if (Time.timeScale > 0f && !PauseMenu.IsPaused && !MathQuiz.IsOpen)
            {
                Time.timeScale = 0f;
                _pausedByPanel = true;
            }
        }

        void OnDisable()
        {
            IsOpen = false;
            _lastClosedFrame = Time.frameCount;
            if (!_pausedByPanel)
                return;
            _pausedByPanel = false;
            if (!PauseMenu.IsPaused && !MathQuiz.IsOpen && !GameManager.GameEnded)
                Time.timeScale = 1f;
        }

        void Update() => UpdateInfo();

        bool CanUpgrade(string statName) => statName switch
        {
            "atk" => _atkPoint < _atkPointMax,
            "max_hp" => _hpPoint < _hpPointMax,
            "armor" => _armorPoint < _armorPointMax,
            "magic" => MagicUnlocked && _magicPoint < MagicMax,
            _ => true
        };

        /// <summary>MAGIC terbuka mulai hari ke-10 (atau sudah pernah dibeli).</summary>
        public bool MagicUnlocked =>
            _magicPoint > 0 || (GameManager.Instance != null && GameManager.Instance.DayCount >= MagicUnlockDay);

        void Flash(string text)
        {
            if (!infoLabel)
                return;
            infoLabel.text = text;
            infoLabel.color = WarnColor;
            _messageUntil = Time.unscaledTime + 2f;
        }

        /// <summary>
        /// Biaya (dalam koin) status itu: 1 koin untuk upgrade pertama, naik 1 koin setiap kali status yang sama
        /// di-upgrade (tampil 10, 20, 30, ...). Tiap status dihitung terpisah (sama dengan web, stat_cost).
        /// </summary>
        public int StatCost(string statName) => statName == "magic" ? MagicCostStep * (1 + _magicPoint) : 1 + statName switch
        {
            "atk" => _atkPoint,
            "max_hp" => _hpPoint,
            "armor" => _armorPoint,
            _ => 0
        };

        void TryUpgrade(string statName)
        {
            var main = GameManager.Instance;
            if (main == null)
                return;
            var cost = StatCost(statName);
            if (statName == "magic" && !MagicUnlocked)
            {
                Flash($"MAGIC unlocks on day {MagicUnlockDay}!");
                return;
            }
            if (!CanUpgrade(statName))
            {
                Flash("Already at max!");
                Debug.Log("Stat sudah maksimal!");
                return;
            }
            if (main.Coin < cost)
            {
                Flash($"Not enough coins!\nNeed {cost * 10}.");
                Debug.Log("Coin Kurang!");
                return;
            }
            ApplyUpgrade(statName);
        }

        void ApplyUpgrade(string statName)
        {
            var main = GameManager.Instance;
            if (main == null)
                return;
            var cost = StatCost(statName);
            if (main.Coin < cost || !CanUpgrade(statName))
                return;
            main.Coin -= cost;
            main.UpdateScoreLabel();
            var value = 0;
            switch (statName)
            {
                case "atk":
                    value = AtkUpValue;
                    _atkPoint++;
                    break;
                case "max_hp":
                    value = HpUpValue;
                    _hpPoint++;
                    break;
                case "armor":
                    value = ArmorUpValue;
                    _armorPoint++;
                    break;
                case "magic":
                    _magicPoint++;
                    break;
            }
            if (statName == "magic")
                main.player.SetMagicLevel(_magicPoint);
            else
                main.player.UpgradeStat(statName, value);
            UpdateInfo();
            main.SaveProgress();
            Debug.Log("Upgrade berhasil!");
        }

        /// <summary>Jumlah upgrade tiap status (untuk simpanan progres).</summary>
        public (int atk, int hp, int armor, int magic) Points => (_atkPoint, _hpPoint, _armorPoint, _magicPoint);

        public void SetPoints(int atk, int hp, int armor, int magic = 0)
        {
            _atkPoint = Mathf.Clamp(atk, 0, _atkPointMax);
            _hpPoint = Mathf.Clamp(hp, 0, _hpPointMax);
            _armorPoint = Mathf.Clamp(armor, 0, _armorPointMax);
            _magicPoint = Mathf.Clamp(magic, 0, MagicMax);
            UpdateInfo();
        }

        void UpdateInfo()
        {
            atkLabel.text = $"{_atkPoint}/{_atkPointMax}";
            hpLabel.text = $"{_hpPoint}/{_hpPointMax}";
            armorLabel.text = $"{_armorPoint}/{_armorPointMax}";
            var main = GameManager.Instance;
            if (main == null)
                return;
            var locked = !MagicUnlocked;
            if (magicLabel)
                magicLabel.text = locked ? "LOCKED" : $"{_magicPoint}/{MagicMax}";
            if (lockIcon)
                lockIcon.enabled = locked;
            if (magicButton && magicButton.targetGraphic)
                magicButton.targetGraphic.color = locked ? new Color(0.55f, 0.55f, 0.55f, 1f) : Color.white;
            for (var i = 0; i < Stats.Length && i < costLabels.Length; i++)
                if (costLabels[i])
                    costLabels[i].text = Stats[i] == "magic" && locked ? $"Day {MagicUnlockDay}"
                        : CanUpgrade(Stats[i]) ? $"Cost: {StatCost(Stats[i]) * 10}" : "MAX";
            if (infoLabel && Time.unscaledTime >= _messageUntil)
            {
                infoLabel.text = $"Coin value now: +{main.CoinReward() * 10}\nEach upgrade costs more";
                infoLabel.color = InfoColor;
            }
        }
    }
}
