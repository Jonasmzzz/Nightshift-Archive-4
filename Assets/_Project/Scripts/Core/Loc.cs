using System.Collections.Generic;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Nachtschicht
{
    /// <summary>
    /// Sprache. Deutsch ist die Quelle: Story, Spielstände und Logik bleiben deutsch, Englisch wird erst
    /// beim Anzeigen eingesetzt (als Vorstufe jedes TextMeshPro-Textes). Die Übersetzungen stehen in
    /// Resources/Lang/en.txt, je Zeile "deutsch TAB englisch".
    /// Ein zusammengesetzter Text wird an Tags, Zeilenumbrüchen, doppelten Leerzeichen und · › ● zerlegt,
    /// jedes Stück für sich übersetzt. {0}, {1} stehen für eingesetzte Werte.
    /// </summary>
    public class Loc : ITextPreprocessor
    {
        public static readonly Loc Filter = new Loc();

        static readonly Regex Breaks = new Regex(@"(<[^>]*>|\r?\n|\s{2,}|\s*[·›●]\s*)");
        static readonly Regex Slot = new Regex(@"\{(\d)\}");

        static Dictionary<string, string> exact, anyCase;
        static List<(Regex match, string english)> patterns;
        static readonly Dictionary<string, string> Done = new Dictionary<string, string>();
        static bool wasEnglish;

#if UNITY_EDITOR
        /// <summary>Deutsche Stücke, für die beim Spielen auf Englisch nichts da war.</summary>
        public static readonly HashSet<string> Missing = new HashSet<string>();
#endif

        public static bool English
        {
            get
            {
                float chosen = GameSettings.Language.Value;
                // Ohne eigene Wahl: die Sprache des Rechners.
                return chosen < 0 ? Application.systemLanguage != SystemLanguage.German : chosen > 0.5f;
            }
        }

        public string PreprocessText(string text) => T(text);

        public static string T(string text)
        {
            if (string.IsNullOrEmpty(text) || !English) return text;
            if (Done.TryGetValue(text, out var done)) return done;
            Load();

            var result = Find(text);
            if (result == null)
            {
                var parts = Breaks.Split(text);
                for (int i = 0; i < parts.Length; i += 2) parts[i] = Piece(parts[i]); // ungerade: Trenner
                result = string.Concat(parts);
            }
            // Laufende Zähler ergeben immer neue Texte.
            if (Done.Count > 4000) Done.Clear();
            Done[text] = result;
            return result;
        }

        /// <summary>Für die Prüfung der Story-Daten: die Stücke, zu denen keine englische Zeile da ist.</summary>
        public static IEnumerable<string> Untranslated(string text)
        {
            if (string.IsNullOrEmpty(text)) yield break;
            Load();
            if (Find(text) != null) yield break;
            var parts = Breaks.Split(text);
            for (int i = 0; i < parts.Length; i += 2)
            {
                var core = parts[i].Trim();
                if (Regex.IsMatch(core, @"\p{L}{2}") && Find(core) == null) yield return core;
            }
        }

        static string Piece(string piece)
        {
            var core = piece.Trim();
            if (core.Length == 0) return piece;
            var found = Find(core);
            if (found == null)
            {
#if UNITY_EDITOR
                if (Regex.IsMatch(core, "[äöüÄÖÜß]")) Missing.Add(core);
#endif
                return piece;
            }
            int at = piece.IndexOf(core, System.StringComparison.Ordinal);
            return piece.Substring(0, at) + found + piece.Substring(at + core.Length);
        }

        static string Find(string text)
        {
            if (exact.TryGetValue(text, out var english)) return english;
            // "TON" auf den Reitern ist dasselbe Wort wie "Ton".
            if (text == text.ToUpperInvariant() && anyCase.TryGetValue(text, out english)) return english.ToUpperInvariant();
            if (text.IndexOf('\n') >= 0) return null;
            foreach (var pattern in patterns)
            {
                var match = pattern.match.Match(text);
                if (!match.Success) continue;
                return Slot.Replace(pattern.english, slot =>
                {
                    var value = match.Groups["p" + slot.Groups[1].Value].Value;
                    return Find(value) ?? value;
                });
            }
            return null;
        }

        static void Load()
        {
            if (exact != null) return;
            exact = new Dictionary<string, string>();
            anyCase = new Dictionary<string, string>(System.StringComparer.OrdinalIgnoreCase);
            patterns = new List<(Regex, string)>();

            var asset = Resources.Load<TextAsset>("Lang/en");
            if (asset == null) return;
            foreach (var line in asset.text.Split('\n'))
            {
                var pair = line.TrimEnd('\r').Split('\t');
                if (pair.Length != 2) continue;
                if (Slot.IsMatch(pair[0]))
                {
                    var expression = Regex.Replace(Regex.Escape(pair[0]), @"\\\{(\d)}", "(?<p$1>.+?)");
                    patterns.Add((new Regex("^" + expression + "$"), pair[1]));
                }
                else
                {
                    exact[pair[0]] = pair[1];
                    anyCase[pair[0]] = pair[1];
                }
            }
            // Die genaueren Muster zuerst.
            patterns.Sort((a, b) => b.match.ToString().Length.CompareTo(a.match.ToString().Length));
        }

        // ---- Texte in der Szene (Schilder, Kassetten, Sperrbildschirm) ----

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Hook()
        {
            Done.Clear();
            exact = null;
            wasEnglish = English;
            SceneManager.sceneLoaded -= OnScene;
            SceneManager.sceneLoaded += OnScene;
            GameSettings.Changed -= OnSettings;
            GameSettings.Changed += OnSettings;
        }

        static void OnScene(Scene scene, LoadSceneMode mode) => Refresh();

        static void OnSettings()
        {
            if (wasEnglish == English) return;
            wasEnglish = English;
            Refresh();
        }

        /// <summary>Alle vorhandenen Texte neu aufbauen (nach dem Umschalten der Sprache).</summary>
        static void Refresh()
        {
            Done.Clear();
            foreach (var text in Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include))
            {
                // In Eingabefelder wird getippt, das bleibt, wie es ist.
                var field = text.GetComponentInParent<TMP_InputField>(true);
                if (field != null && field.textComponent == text) continue;
                text.textPreprocessor = Filter;
                text.ForceMeshUpdate(true, true);
            }
        }
    }
}
