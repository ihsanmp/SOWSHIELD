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

        public void Show() => gameObject.SetActive(true);

        public void Hide() => gameObject.SetActive(false);

        void Update()
        {
            if (GameInput.MenuPressed)
                Hide();
        }

        public const string Title = "<b>HOW TO PLAY</b>";

        public const string LeftColumn =
            "<color=#ffd257><b>GOAL</b></color>\n" +
            "Protect the farm for <b>30 days</b> (30 levels). The bar at the top shows your progress.\n" +
            "•  Each day a wave of enemies comes: 3 on day 1, two more every day until day 10 and one more after that, arriving faster. Defeat them all to start the next day.\n" +
            "•  Between days, answer a math question correctly to restore your HP to full.\n" +
            "•  Progress is saved at the start of each day and after each upgrade: press CONTINUE in the main menu to carry on. START begins a new game.\n" +
            "•  If your HP runs out you fall: answer a harder math question to get back up with half your HP. The game does NOT pause while you think!\n" +
            "•  Clear day 30 to win!\n\n" +
            "<color=#ffd257><b>CONTROLS</b></color>\n" +
            "<b>A / D</b> or <b>Left / Right Arrow</b><pos=52%>Move left / right\n" +
            "<b>W</b>, <b>Up Arrow</b> or <b>Space</b><pos=52%>Jump\n" +
            "<b>J</b>, <b>X</b> or <b>Left Click</b><pos=52%>Attack — hold to keep attacking\n" +
            "<b>Right Click</b> or <b>RB</b><pos=52%>Switch sword / bow (aim with the mouse)\n" +
            "<b>P</b>, <b>Esc</b> or <b>Pause button</b><pos=52%>Pause menu (continue, settings)\n" +
            "<b>F11</b><pos=52%>Toggle fullscreen\n" +
            "<b>Q</b> or <b>Y</b><pos=52%>MAGIC blast (once unlocked in STATUS)\n" +
            "<b>Gamepad</b><pos=52%>Stick: move, A: jump, X: attack, RB: bow, right stick: aim, Y: magic";

        public const string RightColumn =
            "<color=#ffd257><b>ENEMIES</b></color>\n" +
            "•  Soldiers and tougher elites attack each day and get stronger every level (DIFFICULTY in Settings).\n" +
            "•  Monsters join from day 3, flying monsters from day 11 (use the bow, or jump and slash).\n" +
            "•  Every 5th day brings a <b>boss</b>: knight (5), giant goblin (10), golem (15), fenrir (20), minotaur (25) and the dragon (30), which also flies and breathes fire from the air. Bosses drop 2 coins.\n" +
            "•  Enemies march to your chicken coop (BASE bar). If the coop drops to 0, it's game over.\n\n" +
            "<color=#ffd257><b>COINS & UPGRADES</b></color>\n" +
            "•  Defeated enemies sometimes drop a coin: walk over it to pick it up. Coins are worth more as the days go by.\n" +
            "•  STATUS (icon at the top right): +1 <b>Power</b>, +half a heart of <b>Health</b> or +1 <b>Defense</b>, each up to level 20. Each upgrade costs more.\n" +
            "•  <b>MAGIC</b> unlocks on day 10 (up to level 5): a massive blast that wipes out all enemies and hits bosses for 25 to 100 HP. 5 s cooldown.\n" +
            "•  The game is paused while STATUS is open; upgrades need no math question.\n" +
            "•  Each Defense point cuts the damage you take by 5% (up to 50%) and gives <b>armor</b> (+10): enemy hits wear the armor down before your hearts. Armor is full again at each new level.\n\n" +
            "<color=#ffd257><b>SCREEN</b></color>\n" +
            "Top left: kills and coins. Top center: level progress. Top right: pause menu and STATUS.";
    }
}
