using System;
using System.IO;
using UnityEngine;

namespace Nachtschicht
{
    /// <summary>Liest und schreibt den einen Spielstand. Was darin steht, sammelt SaveGame.</summary>
    public static class SaveSystem
    {
        public const int Version = 1;

        /// <summary>Vom Hauptmenü gesetzt ("Fortsetzen"); der StoryDirector holt ihn beim Start ab.</summary>
        public static SaveData Pending;

#if UNITY_EDITOR
        /// <summary>Testlauf aus dem Editor-Menü: der echte Spielstand bleibt unangetastet.</summary>
        public static bool TestRun;
#endif

        static string FilePath => Path.Combine(Application.persistentDataPath, "spielstand.json");

        public static bool HasSave => Load() != null;

        public static SaveData Load()
        {
            try
            {
                if (!File.Exists(FilePath)) return null;
                var data = JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath));
                return data != null && data.version == Version ? data : null;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Speichern] Spielstand nicht lesbar: " + e.Message);
                return null;
            }
        }

        public static bool Write(SaveData data)
        {
#if UNITY_EDITOR
            if (TestRun) return false;
#endif
            try
            {
                data.savedAt = DateTime.Now.ToString("dd.MM.  HH:mm");
                // Erst daneben schreiben, dann tauschen: ein Absturz zerstört so nicht den alten Stand.
                var temp = FilePath + ".tmp";
                File.WriteAllText(temp, JsonUtility.ToJson(data, true));
                if (File.Exists(FilePath)) File.Replace(temp, FilePath, null);
                else File.Move(temp, FilePath);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Speichern] Fehlgeschlagen: " + e.Message);
                return false;
            }
        }

        public static void Delete()
        {
            Pending = null;
#if UNITY_EDITOR
            if (TestRun) return;
#endif
            try
            {
                if (File.Exists(FilePath)) File.Delete(FilePath);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Speichern] Löschen fehlgeschlagen: " + e.Message);
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Pending = null;
#if UNITY_EDITOR
            TestRun = false;
#endif
        }
    }
}
