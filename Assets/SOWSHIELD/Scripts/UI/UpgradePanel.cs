using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SowShield
{
    /// <summary>
    /// Port dari upgrade_panel.gd, dengan perubahan (sama dengan versi web):
    /// - Judul panel "STATUS" (gambar status_panel.png, aslinya bertuliskan "SETTINGS").
    /// - Biaya upgrade ditampilkan di bawah tiap tombol dan naik seiring hari (GameManager.UpgradeCost);
    ///   nilai koin saat ini ditampilkan di bawah BACK.
    /// - Upgrade Health harus didahului kuis matematika (MathQuiz); koin hanya terpakai kalau jawabannya benar.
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
        [Tooltip("Label biaya di bawah tombol Power, Health, Defense.")]
        public TMP_Text[] costLabels = new TMP_Text[3];
        public TMP_Text infoLabel;

        const int BaseAtk = 10, BaseHp = 50, BaseArmor = 5; // BaseHp = HP awal pemain (asli 30)
        const int MaxAtk = 100, MaxHp = 100, MaxArmor = 10;
        const int AtkUpValue = 1, HpUpValue = 1, ArmorUpValue = 1;

        static readonly string[] Stats = { "atk", "max_hp", "armor" };
        static readonly Color InfoColor = new Color32(0xff, 0xf1, 0xd0, 0xff);
        static readonly Color WarnColor = new Color32(0xff, 0x7a, 0x6b, 0xff);

        int _atkPoint, _hpPoint, _armorPoint;
        readonly int _atkPointMax = (MaxAtk - BaseAtk) / AtkUpValue;
        readonly int _hpPointMax = (MaxHp - BaseHp) / HpUpValue;
        readonly int _armorPointMax = (MaxArmor - BaseArmor) / ArmorUpValue;
        float _messageUntil;

        void Awake()
        {
            atkButton.onClick.AddListener(() => TryUpgrade("atk"));
            healthButton.onClick.AddListener(() => TryUpgrade("max_hp"));
            armorButton.onClick.AddListener(() => TryUpgrade("armor"));
            backButton.onClick.AddListener(() => gameObject.SetActive(false));
            UpdateInfo();
        }

        void Update() => UpdateInfo();

        bool CanUpgrade(string statName) => statName switch
        {
            "atk" => _atkPoint < _atkPointMax,
            "max_hp" => _hpPoint < _hpPointMax,
            "armor" => _armorPoint < _armorPointMax,
            _ => true
        };

        void Flash(string text)
        {
            if (!infoLabel)
                return;
            infoLabel.text = text;
            infoLabel.color = WarnColor;
            _messageUntil = Time.unscaledTime + 2f;
        }

        void TryUpgrade(string statName)
        {
            var main = GameManager.Instance;
            if (main == null)
                return;
            var cost = main.UpgradeCost();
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
            if (statName == "max_hp" && main.quiz != null)
            {
                main.quiz.Ask("UPGRADE HEALTH",
                    $"Answer correctly to buy +1 Health for {cost * 10} coins.  (Esc: cancel)",
                    true, () => ApplyUpgrade(statName));
                return;
            }
            ApplyUpgrade(statName);
        }

        void ApplyUpgrade(string statName)
        {
            var main = GameManager.Instance;
            if (main == null)
                return;
            var cost = main.UpgradeCost();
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
            }
            main.player.UpgradeStat(statName, value);
            UpdateInfo();
            Debug.Log("Upgrade berhasil!");
        }

        void UpdateInfo()
        {
            atkLabel.text = $"{_atkPoint}/{_atkPointMax}";
            hpLabel.text = $"{_hpPoint}/{_hpPointMax}";
            armorLabel.text = $"{_armorPoint}/{_armorPointMax}";
            var main = GameManager.Instance;
            if (main == null)
                return;
            var cost = main.UpgradeCost();
            for (var i = 0; i < Stats.Length && i < costLabels.Length; i++)
                if (costLabels[i])
                    costLabels[i].text = CanUpgrade(Stats[i]) ? $"Cost: {cost * 10}" : "MAX";
            if (infoLabel && Time.unscaledTime >= _messageUntil)
            {
                infoLabel.text = $"Coin value now: +{main.CoinReward() * 10}\nPrices rise over time";
                infoLabel.color = InfoColor;
            }
        }
    }
}
