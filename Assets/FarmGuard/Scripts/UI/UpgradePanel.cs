using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FarmGuard
{
    /// <summary>
    /// Port dari upgrade_panel.gd: setiap upgrade (Power/Health/Defense) berharga 1 koin dan menambah +1.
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

        const int UpgradeCost = 1;
        const int BaseAtk = 10, BaseHp = 30, BaseArmor = 5;
        const int MaxAtk = 100, MaxHp = 100, MaxArmor = 10;
        const int AtkUpValue = 1, HpUpValue = 1, ArmorUpValue = 1;

        int _atkPoint, _hpPoint, _armorPoint;
        readonly int _atkPointMax = (MaxAtk - BaseAtk) / AtkUpValue;
        readonly int _hpPointMax = (MaxHp - BaseHp) / HpUpValue;
        readonly int _armorPointMax = (MaxArmor - BaseArmor) / ArmorUpValue;

        void Awake()
        {
            atkButton.onClick.AddListener(() => TryUpgrade("atk"));
            healthButton.onClick.AddListener(() => TryUpgrade("max_hp"));
            armorButton.onClick.AddListener(() => TryUpgrade("armor"));
            backButton.onClick.AddListener(() => gameObject.SetActive(false));
            UpdateInfo();
        }

        void TryUpgrade(string statName)
        {
            var main = GameManager.Instance;
            if (main == null)
                return;
            if (main.Coin < UpgradeCost)
            {
                Debug.Log("Coin Kurang!");
                return;
            }
            var canUpgrade = statName switch
            {
                "atk" => _atkPoint < _atkPointMax,
                "max_hp" => _hpPoint < _hpPointMax,
                "armor" => _armorPoint < _armorPointMax,
                _ => true
            };
            if (!canUpgrade)
            {
                Debug.Log("Stat sudah maksimal!");
                return;
            }
            main.Coin -= UpgradeCost;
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
        }
    }
}
