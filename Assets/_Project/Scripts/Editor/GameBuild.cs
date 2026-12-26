using System.IO;
using System.IO.Compression;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Nachtschicht.EditorTools
{
    /// <summary>Baut das Spiel für Windows und packt es als Zip zum Weitergeben (Ordner Builds, nicht in Git).</summary>
    public static class GameBuild
    {
        const string Name = "Nightshift Archive 4";
        const string Folder = "Builds/" + Name;
        const string Zip = "Builds/Nightshift-Archive-4.zip";

        const string ReadMe =
            "NIGHTSHIFT: ARCHIVE 4\r\n\r\n" +
            "Starten: \"Nightshift Archive 4.exe\" doppelklicken.\r\n" +
            "Vorher das Zip komplett entpacken, nicht direkt aus dem Zip starten.\r\n\r\n" +
            "Meldet Windows \"Der Computer wurde durch Windows geschützt\":\r\n" +
            "\"Weitere Informationen\" und dann \"Trotzdem ausführen\".\r\n\r\n" +
            "Am besten mit Kopfhörern und im Dunkeln. Achtung: plötzlich sehr laute Schreckmomente.\r\n\r\n" +
            "WASD gehen, Maus umsehen, E benutzen, Tab Handy, Esc aufstehen/Pause. Tasten in den Einstellungen änderbar.\r\n" +
            "\r\n--- English ---\r\n\r\n" +
            "Run \"Nightshift Archive 4.exe\". Unzip the whole archive first.\r\n" +
            "If Windows says it protected your PC: \"More info\", then \"Run anyway\".\r\n" +
            "Best with headphones in the dark. Warning: sudden, very loud scares.\r\n" +
            "WASD walk, mouse look, E use, Tab phone, Esc stand up/pause.\r\n" +
            "Language: bottom right in the main menu or Settings > Game.\r\n";

        [MenuItem("Nachtschicht/Windows-Spiel bauen")]
        public static void Build()
        {
            if (Directory.Exists(Folder)) Directory.Delete(Folder, true);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { "Assets/_Project/Scenes/Wohnung.unity" },
                locationPathName = Folder + "/" + Name + ".exe",
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            });
            if (report.summary.result != BuildResult.Succeeded)
            {
                Debug.LogError($"[Nachtschicht] Build fehlgeschlagen: {report.summary.totalErrors} Fehler.");
                return;
            }

            // Nur für die Fehlersuche gedacht, gehört nicht ins Paket.
            foreach (var dir in Directory.GetDirectories(Folder))
                if (dir.EndsWith("DoNotShip") || dir.EndsWith("BackUpThisFolder_ButDontShipItWithYourGame"))
                    Directory.Delete(dir, true);
            File.WriteAllText(Folder + "/LIES MICH.txt", ReadMe, System.Text.Encoding.UTF8);
            // Die Lizenzen der fremden Teile verlangen, dass ihre Texte mit weitergegeben werden.
            // Dieselbe Datei zeigt das Spiel im Hauptmenü unter "Lizenzen".
            File.Copy("Assets/_Project/Resources/Licenses.txt", Folder + "/Lizenzen.txt", true);

            if (File.Exists(Zip)) File.Delete(Zip);
            ZipFile.CreateFromDirectory(Folder, Zip, System.IO.Compression.CompressionLevel.Optimal, true);
            Debug.Log($"[Nachtschicht] Spiel gebaut: {Path.GetFullPath(Zip)} ({new FileInfo(Zip).Length / 1048576} MB)");
        }
    }
}
