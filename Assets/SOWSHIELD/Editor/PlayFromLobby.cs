using UnityEditor;
using UnityEditor.SceneManagement;

namespace SowShield.EditorTools
{
    /// <summary>
    /// Supaya game bisa langsung dimainkan di Unity Editor:
    /// - tombol Play selalu memulai dari scene Lobby, apa pun scene yang sedang terbuka (seperti .exe);
    /// - saat proyek dibuka tanpa scene (Untitled), scene Lobby langsung dibuka;
    /// - menu SOWSHIELD > Play Game.
    /// </summary>
    [InitializeOnLoad]
    static class PlayFromLobby
    {
        const string LobbyPath = "Assets/SOWSHIELD/Scenes/Lobby.unity";

        static PlayFromLobby() => EditorApplication.delayCall += Setup;

        static void Setup()
        {
            var lobby = AssetDatabase.LoadAssetAtPath<SceneAsset>(LobbyPath);
            if (lobby == null)
                return;
            EditorSceneManager.playModeStartScene = lobby;
            if (UnityEngine.Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode)
                return;
            var active = EditorSceneManager.GetActiveScene();
            if (string.IsNullOrEmpty(active.path) && !active.isDirty)
                EditorSceneManager.OpenScene(LobbyPath);
        }

        [MenuItem("SOWSHIELD/Play Game", false, 0)]
        static void PlayGame()
        {
            Setup();
            EditorApplication.EnterPlaymode();
        }
    }
}
