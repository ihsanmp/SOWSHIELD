using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SowShield
{
    /// <summary>
    /// Panel tutorial HOW TO PLAY: tujuan, tombol keyboard, musuh, koin & upgrade, tampilan layar.
    /// Ditutup dengan tombol CLOSE atau Esc.
    /// </summary>
    public class HowToPlayPanel : MonoBehaviour
    {
        public Button closeButton;

        void Awake()
        {
            if (closeButton)
                closeButton.onClick.AddListener(Hide);
        }

        public void Show()
        {
            gameObject.SetActive(true);
            MatchColumnSizes();
        }

        bool _sized;

        /// <summary>
        /// Kedua kolom memakai auto-size TMP (16 sampai 12) supaya muat di atas CLOSE; ukuran terkecil dari
        /// keduanya lalu dipakai untuk dua-duanya agar hurufnya sama besar (sama dengan web).
        /// </summary>
        void MatchColumnSizes()
        {
            if (_sized)
                return;
            _sized = true;
            var columns = GetComponentsInChildren<TextMeshProUGUI>(true);
            var size = float.MaxValue;
            foreach (var col in columns)
            {
                if (!col.enableAutoSizing)
                    continue;
                col.ForceMeshUpdate();
                size = Mathf.Min(size, col.fontSize);
            }
            if (size == float.MaxValue)
                return;
            foreach (var col in columns)
            {
                if (!col.enableAutoSizing)
                    continue;
                col.enableAutoSizing = false;
                col.fontSize = size;
            }
        }

        public void Hide() => gameObject.SetActive(false);

        void Update()
        {
            if (GameInput.MenuPressed)
                Hide();
        }

        public const string Title = "<b>HOW TO PLAY</b>";

        public const string LeftColumn =
            "<color=#ffd257><b>GOAL</b></color>\n" +
            "Protect the farm for <b>20 days</b> (20 levels). The bar at the top shows your progress.\n" +
            "•  Each day a wave of enemies comes (3 on day 1, +2 a day until day 10, then +1 a day), arriving faster. Defeat them all to start the next day.\n" +
            "•  Between days, answer a math question correctly to restore your HP to full.\n" +
            "•  Progress is saved at the start of each day and after each upgrade: CONTINUE in the main menu carries on, START begins a new game.\n" +
            "•  If your HP runs out you fall: answer a harder math question to get up with half your HP. The game does NOT pause! After 5 wrong answers you die and replay the day.\n" +
            "•  Clear day 20 to win!\n\n" +
            "<color=#ffd257><b>CONTROLS</b></color>\n" +
            "<b>A / D</b> or <b>Left / Right Arrow</b><indent=52%>Move left / right</indent>\n" +
            "<b>W</b>, <b>Up Arrow</b>, <b>Space</b> or <b>Enter</b><indent=52%>Jump</indent>\n" +
            "<b>J</b>, <b>K</b>, <b>X</b> or <b>Left Click</b><indent=52%>Attack — hold to keep attacking</indent>\n" +
            "<b>Right Click</b> or <b>RB</b><indent=52%>Switch sword / bow (aim with the mouse)</indent>\n" +
            "<b>P</b>, <b>Esc</b> or <b>Pause button</b><indent=52%>Pause menu (continue, settings)</indent>\n" +
            "<b>F11</b><indent=52%>Toggle fullscreen</indent>\n" +
            "<b>Q</b> or <b>Y</b><indent=52%>MAGIC blast (once unlocked in STATUS)</indent>\n" +
            "<b>Gamepad</b><indent=52%>Stick: move, A: jump, X: attack, RB: bow, right stick: aim, Y: magic, Start: pause</indent>\n\n" +
            "<color=#ffd257><b>WEAPONS</b></color>\n" +
            "•  <b>Sword</b>: full Power, hits enemies right in front of you. <b>Bow</b>: 60% of your Power, but shoots far and hits flying monsters.\n" +
            "•  Casting MAGIC: you hold one hand out for a moment (no attacks), then take up your last weapon again.";

        public const string RightColumn =
            "<color=#ffd257><b>ENEMIES</b></color>\n" +
            "•  Soldiers and tougher elites attack each day and get stronger every level (DIFFICULTY in Settings).\n" +
            "•  Monsters join from day 3, flying monsters from day 11 (use the bow, or jump and slash).\n" +
            "•  Every 5th day brings a <b>boss</b>: knight (5), giant goblin (10), golem (15) and the dragon (20), which also flies and breathes fire from the air. Bosses drop 2 coins.\n" +
            "•  Enemies march to the farm: they trample the <b>garden</b> in front of the coop first (GARDEN bar), then attack the chicken coop (BASE bar). Coop at 0 = game over. The garden is replanted each new level.\n\n" +
            "<color=#ffd257><b>COINS & UPGRADES</b></color>\n" +
            "•  Defeated enemies sometimes drop a coin: walk over it to pick it up. Coins are worth more as the days go by.\n" +
            "•  STATUS (icon at the top right): +1 <b>Power</b>, +half a heart of <b>Health</b> or +1 <b>Defense</b>, each up to level 20. Each upgrade costs more.\n" +
            "•  <b>MAGIC</b> unlocks on day 10 (up to level 5): a massive blast that wipes out all enemies and hits bosses for 25 to 100 HP. 10 s cooldown.\n" +
            "•  The game pauses while STATUS is open; upgrades need no math question.\n" +
            "•  Each Defense point cuts damage taken by 5% (up to 50%) and adds 10 <b>armor</b>, which soaks up hits before your hearts. Armor refills each new level.\n\n" +
            "<color=#ffd257><b>SCREEN</b></color>\n" +
            "Top left: kills, coins, weapon and MAGIC. Above the coop: BASE and GARDEN bars. Top center: level progress. Top right: pause menu and STATUS. Main menu, top right: ACHIEVEMENTS (trophy).";
    }
}
