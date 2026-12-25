using UnityEngine;
using UnityEngine.SceneManagement;

namespace Nachtschicht
{
    /// <summary>Zurück ins Hauptmenü und Beenden.</summary>
    public static class GameSession
    {
        /// <summary>Nach dem Neuladen gleich den letzten Spielstand fortsetzen (nach dem Tod).</summary>
        public static bool ContinueOnLoad;

        /// <summary>Lädt die Szene neu; dort erscheint wieder das Hauptmenü.</summary>
        public static void Restart()
        {
            // Statische Zustände überleben das Neuladen und müssen von Hand zurückgesetzt werden.
            GameState.ResetState();
            GameEvents.ResetState();
            CursorControl.ResetState();
            InputRouter.ResetHandlers();
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
