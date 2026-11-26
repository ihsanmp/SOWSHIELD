using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace FarmGuard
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
            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame)
                Hide();
        }

        public const string Title = "<b>HOW TO PLAY</b>";

        public const string LeftColumn =
            "<color=#ffd257><b>GOAL</b></color>\n" +
            "Protect the farm and survive as many days as you can. Every day has two phases:\n" +
            "•  <b>Battle (daytime)</b> — enemies come at you. It lasts 30 seconds on day 1 and gets 10 seconds longer each day, up to 3 minutes.\n" +
            "•  <b>Rest (night, 60 seconds)</b> — all enemies disappear and your HP is fully restored.\n\n" +
            "<color=#ffd257><b>KEYBOARD CONTROLS</b></color>\n" +
            "<b>Left / Right Arrow</b><pos=48%>Move left / right\n" +
            "<b>Space</b> or <b>Enter</b><pos=48%>Jump\n" +
            "<b>X</b><pos=48%>Attack\n" +
            "<b>F11</b><pos=48%>Toggle fullscreen\n" +
            "<b>Esc</b><pos=48%>Close this help panel\n" +
            "<b>Mouse</b><pos=48%>Click buttons and icons";

        public const string RightColumn =
            "<color=#ffd257><b>ENEMIES</b></color>\n" +
            "•  Up to 5 enemies attack each day — regular soldiers and tougher elites.\n" +
            "•  Every 7th day a <b>boss</b> joins the battle. It hits hard but drops 2 coins.\n" +
            "•  If your HP reaches 0 it's game over — choose Restart or go back to the menu.\n\n" +
            "<color=#ffd257><b>COINS & UPGRADES</b></color>\n" +
            "•  Defeated enemies sometimes drop a coin. Walk over it to pick it up (each coin adds 10 to the coin counter).\n" +
            "•  Open the upgrade menu with the icon at the top right. Each upgrade costs 1 coin and adds +1 to <b>Power</b> (attack), <b>Health</b> (max HP) or <b>Defense</b>.\n" +
            "•  Each point of Defense reduces the damage you take by 5% (up to 50%).\n\n" +
            "<color=#ffd257><b>SCREEN</b></color>\n" +
            "Top left: enemies defeated, coins and the current day. Top right: game settings (gear) and upgrades.";
    }
}
