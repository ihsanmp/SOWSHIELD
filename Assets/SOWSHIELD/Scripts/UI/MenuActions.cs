using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SowShield
{
    /// <summary>
    /// Tombol menu sederhana: pindah scene (lobby START/SETTINGS, game over RESTART/MENU)
    /// atau membuka panel (ikon gerigi dan upgrade di gameplay). NewGame: hapus simpanan progres lalu pindah scene
    /// (START di lobby).
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class MenuActions : MonoBehaviour
    {
        public enum Kind
        {
            LoadScene,
            ShowPanel,
            NewGame
        }

        public Kind kind;
        public string sceneName;
        public GameObject panel;

        void Awake() => GetComponent<Button>().onClick.AddListener(Run);

        void Run()
        {
            switch (kind)
            {
                case Kind.LoadScene:
                    Time.timeScale = 1f;
                    SceneManager.LoadScene(sceneName);
                    break;
                case Kind.NewGame:
                    SaveGame.Clear();
                    Time.timeScale = 1f;
                    SceneManager.LoadScene(sceneName);
                    break;
                case Kind.ShowPanel:
                    if (panel)
                        panel.SetActive(true);
                    break;
            }
        }
    }
}
