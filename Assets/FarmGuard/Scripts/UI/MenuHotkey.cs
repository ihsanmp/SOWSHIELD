using UnityEngine;

namespace FarmGuard
{
    /// <summary>
    /// Esc / Start di gameplay: menutup panel yang sedang terbuka (setting atau upgrade),
    /// atau membuka popup setting kalau belum ada panel yang terbuka.
    /// </summary>
    public class MenuHotkey : MonoBehaviour
    {
        public GameObject settingsPopup;
        public GameObject[] otherPanels;

        void Update()
        {
            if (!GameInput.MenuPressed || PauseMenu.IsPaused || PauseMenu.ChangedThisFrame)
                return;
            var closedSomething = false;
            foreach (var panel in otherPanels)
            {
                if (panel != null && panel.activeSelf)
                {
                    panel.SetActive(false);
                    closedSomething = true;
                }
            }
            if (settingsPopup == null)
                return;
            if (settingsPopup.activeSelf)
                settingsPopup.SetActive(false);
            else if (!closedSomething)
                settingsPopup.SetActive(true);
        }
    }
}
