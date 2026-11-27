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
            "Protect the farm for <b>10 days</b> (10 levels). The bar at the top shows your progress.\n" +
            "•  Each day a wave of enemies comes: 3 on day 1 and one more every day. Defeat them all to start the next day.\n" +
            "•  Between days, answer a math question correctly to restore your HP to full.\n" +
            "•  Clear day 10 to win!\n\n" +
            "<color=#ffd257><b>CONTROLS</b></color>\n" +
            "<b>A / D</b> or <b>Left / Right Arrow</b><pos=52%>Move left / right\n" +
            "<b>W</b>, <b>Up Arrow</b> or <b>Space</b><pos=52%>Jump\n" +
            "<b>J</b>, <b>X</b> or <b>Left Click</b><pos=52%>Attack — hold to keep attacking\n" +
            "<b>P</b>, <b>Esc</b> or <b>Pause button</b><pos=52%>Pause menu (continue, settings)\n" +
            "<b>F11</b><pos=52%>Toggle fullscreen\n" +
            "<b>Gamepad</b><pos=52%>Stick: move, A: jump, X: attack";

        public const string RightColumn =
            "<color=#ffd257><b>ENEMIES</b></color>\n" +
            "•  Regular soldiers and tougher elites attack each day.\n" +
            "•  On day 5 and day 10 a <b>boss</b> joins the battle (marked on the top bar). It hits hard but drops 2 coins.\n" +
            "•  If your HP reaches 0 it's game over — choose Restart or go back to the menu.\n\n" +
            "<color=#ffd257><b>COINS & UPGRADES</b></color>\n" +
            "•  Defeated enemies sometimes drop a coin. Walk over it to pick it up. Coins are worth 10 at first and more as the days go by.\n" +
            "•  Open the STATUS menu with the icon at the top right. An upgrade adds +1 to <b>Power</b> (attack), <b>Health</b> (max HP) or <b>Defense</b>. The price is shown under each button and rises over time.\n" +
            "•  Health only goes up after you answer a math question correctly. A wrong answer adds nothing: press REFRESH for a new question or EXIT to end the game. Questions get harder over time.\n" +
            "•  Each point of Defense reduces the damage you take by 5% (up to 50%).\n\n" +
            "<color=#ffd257><b>SCREEN</b></color>\n" +
            "Top left: enemies defeated and coins. Top center: level progress and enemies left. Top right: pause menu (with settings) and upgrades.";
    }
}
