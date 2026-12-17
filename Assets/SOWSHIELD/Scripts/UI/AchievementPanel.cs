using System;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SowShield
{
    /// <summary>
    /// Daftar ACHIEVEMENTS di menu utama: tombol piala di kanan atas dan panel 12 achievement (2 kolom) dengan logo,
    /// keterangan, dan kemajuan. Ditutup dengan CLOSE atau Esc. Sama dengan versi web (achievement_panel.gd).
    /// </summary>
    public class AchievementPanel : MonoBehaviour
    {
        [Serializable]
        public class Card
        {
            public Image frame;
            public Image icon;
            public TMP_Text title, description, state;
            public Image fill;
        }

        public const float FillWidth = 422f;

        static readonly Color TitleColor = new Color32(0xff, 0xd2, 0x57, 0xff);
        static readonly Color BodyColor = new Color32(0xff, 0xf1, 0xd0, 0xff);
        static readonly Color LockedColor = new Color32(0xc9, 0xa4, 0x6a, 0xff);
        static readonly Color FillColor = new Color32(0xe8, 0x96, 0x2c, 0xff);

        public Button openButton;
        public TMP_Text countLabel;
        public GameObject overlay;
        public Button closeButton;
        public TMP_Text summaryLabel;
        public Sprite frameDone, frameLocked;
        [Tooltip("Kartu, logo, dan logo terkunci; urutannya sama dengan Achievements.List.")]
        public Card[] cards;
        public Sprite[] icons, lockedIcons;

        public bool IsOpen => overlay.activeSelf;

        void Awake()
        {
            openButton.onClick.AddListener(Open);
            closeButton.onClick.AddListener(Close);
            overlay.SetActive(false);
            countLabel.text = $"{Achievements.UnlockedCount}/{Achievements.List.Length}";
        }

        public void Open()
        {
            summaryLabel.text = $"{Achievements.UnlockedCount} / {Achievements.List.Length} unlocked";
            for (var i = 0; i < cards.Length; i++)
                Fill(cards[i], Achievements.List[i], i);
            overlay.SetActive(true);
        }

        public void Close() => overlay.SetActive(false);

        void Update()
        {
            if (IsOpen && GameInput.MenuPressed)
                Close();
        }

        void Fill(Card card, Achievements.Item item, int index)
        {
            var done = item.Unlocked;
            card.frame.sprite = done ? frameDone : frameLocked;
            card.icon.sprite = done ? icons[index] : lockedIcons[index];
            card.title.text = item.title;
            card.title.color = done ? TitleColor : LockedColor;
            card.description.text = item.description;
            card.description.color = done ? BodyColor : LockedColor;
            card.state.text = done ? "UNLOCKED" : $"{Number(item.Progress)} / {Number(item.target)}";
            card.state.color = done ? TitleColor : BodyColor;
            var w = Mathf.Round(FillWidth * item.Progress / item.target);
            card.fill.enabled = w > 0f;
            card.fill.color = done ? TitleColor : FillColor;
            card.fill.rectTransform.sizeDelta = new Vector2(Mathf.Max(w, 2f), 8f);
        }

        static string Number(int n) => n.ToString("N0", CultureInfo.InvariantCulture);
    }
}
