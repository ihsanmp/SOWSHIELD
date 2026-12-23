using System;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace SowShield
{
    /// <summary>
    /// Daftar ACHIEVEMENTS di menu utama: tombol piala di kanan atas dan panel 12 achievement per halaman (2 kolom)
    /// dengan logo, keterangan, dan kemajuan. Halaman diganti dengan tombol &lt; dan &gt; atau panah kiri/kanan.
    /// Ditutup dengan CLOSE atau Esc. Sama dengan versi web (achievement_panel.gd).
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
        public const int PerPage = 12;

        static readonly Color TitleColor = new Color32(0xff, 0xd2, 0x57, 0xff);
        static readonly Color BodyColor = new Color32(0xff, 0xf1, 0xd0, 0xff);
        static readonly Color LockedColor = new Color32(0xc9, 0xa4, 0x6a, 0xff);
        static readonly Color FillColor = new Color32(0xe8, 0x96, 0x2c, 0xff);

        public Button openButton;
        public TMP_Text countLabel;
        public GameObject overlay;
        public Button closeButton;
        public Button prevButton, nextButton;
        public TMP_Text pageLabel;
        public TMP_Text summaryLabel;
        public Sprite frameDone, frameLocked;
        [Tooltip("Kartu satu halaman (PerPage). Logo dan logo terkunci: urutannya sama dengan Achievements.List.")]
        public Card[] cards;
        public Sprite[] icons, lockedIcons;

        int _page;

        public bool IsOpen => overlay.activeSelf;
        public int PageCount => (Achievements.List.Length + PerPage - 1) / PerPage;

        void Awake()
        {
            openButton.onClick.AddListener(Open);
            closeButton.onClick.AddListener(Close);
            prevButton.onClick.AddListener(() => TurnPage(-1));
            nextButton.onClick.AddListener(() => TurnPage(1));
            prevButton.gameObject.SetActive(PageCount > 1);
            nextButton.gameObject.SetActive(PageCount > 1);
            overlay.SetActive(false);
            countLabel.text = $"{Achievements.UnlockedCount}/{Achievements.List.Length}";
        }

        public void Open()
        {
            summaryLabel.text = $"{Achievements.UnlockedCount} / {Achievements.List.Length} unlocked";
            _page = 0;
            ShowPage();
            overlay.SetActive(true);
        }

        public void Close() => overlay.SetActive(false);

        /// <summary>Halaman berputar: &gt; di halaman terakhir kembali ke halaman pertama.</summary>
        public void TurnPage(int step)
        {
            _page = ((_page + step) % PageCount + PageCount) % PageCount;
            ShowPage();
        }

        void ShowPage()
        {
            var first = _page * PerPage;
            for (var k = 0; k < cards.Length; k++)
            {
                var i = first + k;
                var shown = i < Achievements.List.Length;
                cards[k].frame.gameObject.SetActive(shown);
                if (shown)
                    Fill(cards[k], Achievements.List[i], i);
            }
            pageLabel.text = PageCount > 1 ? $"PAGE {_page + 1} / {PageCount}" : "";
        }

        void Update()
        {
            if (!IsOpen)
                return;
            if (GameInput.MenuPressed)
                Close();
            else if (Keyboard.current != null && Keyboard.current.leftArrowKey.wasPressedThisFrame)
                TurnPage(-1);
            else if (Keyboard.current != null && Keyboard.current.rightArrowKey.wasPressedThisFrame)
                TurnPage(1);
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
