using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Nachtschicht
{
    /// <summary>
    /// Zentrale Steuerung: Akt, Flags, Spieluhr und Ereignisse aus story.json.
    /// Andere Systeme melden sich für Aktionstypen an (RegisterAction), der Director kennt sie nicht.
    /// </summary>
    public class StoryDirector : MonoBehaviour
    {
        public static StoryDirector Instance { get; private set; }

        public TextAsset storyJson;
        public TextAsset filesJson;
        public TextAsset mailsJson;
        public TextAsset chatsJson;

        public StoryFile Story { get; private set; }
        public FileSystemData Files { get; private set; }
        public MailFile Mails { get; private set; }
        public ChatFile Chats { get; private set; }

        public int Act { get; private set; } = 1;
        public float GameMinutes { get; private set; }
        public string TimeString => $"{(int)(GameMinutes / 60) % 24:00}:{(int)GameMinutes % 60:00}";

        public event Action FlagsChanged;

        /// <summary>Restzeit im Finale in Sekunden; 0 = kein Countdown.</summary>
        public float Countdown { get; private set; }

        /// <summary>Frist der Auktion (Aktion "auction" in story.json).</summary>
        public const float AuctionSeconds = 240;

        /// <summary>Restzeit der Auktion in Sekunden; 0 = keine läuft.</summary>
        public float Auction { get; private set; }

        /// <summary>Wirklich gespielte Zeit in Sekunden (ohne Pause).</summary>
        public float PlaySeconds { get; private set; }

        /// <summary>Flags, die ein Kapitel beenden. Wie lange jedes gedauert hat, landet in zeiten.txt.</summary>
        static readonly (string flag, string chapter)[] Chapters =
        {
            ("act2Door", "Akt 1"), ("act3", "Akt 2"), ("fahrtStart", "Akt 3, Darknet"), ("warImHaus", "Aufbruch und Fahrt"),
            ("hausStrom", "Waldruh, Ankunft und Keller"), ("regieOffen", "Waldruh, Band und Zimmer"),
            ("ausgang", "Waldruh, Auktion und Ausgang"),
            ("turmStrom", "Sendeturm, Aufstieg und Strom"), ("jagd", "Sendeturm, Bunker"), ("turmEnde", "Sendeturm, Mast und Regie"),
            ("schiffTuer", "Überfahrt, Kabine"), ("schiffUnten", "Überfahrt, Deck"), ("inMaschine", "Überfahrt, Laderaum"),
            ("inBruecke", "Überfahrt, Maschinenraum"), ("imWasser", "Überfahrt, Brücke"),
            ("kinoGarderobe", "Kino, Bühne"), ("kinoUnten", "Kino, Garderobe"), ("kinoOben", "Kino, Unterbühne"),
            ("kinoVorf", "Kino, Foyer und Büro"), ("tobiDa", "Kino, Vorführraum")
        };

        float chapterStart;

        readonly HashSet<string> flags = new HashSet<string>();
        readonly HashSet<string> fired = new HashSet<string>();
        readonly Dictionary<string, Action<StoryAction>> handlers = new Dictionary<string, Action<StoryAction>>();
        readonly List<Sequence> sequences = new List<Sequence>();
        bool running;

        /// <summary>Ein Ereignis, dessen Aktionen gerade abgearbeitet werden. Wird mitgespeichert.</summary>
        class Sequence
        {
            public StoryEvent e;
            public int next;
            public float wait;  // Rest der laufenden Pause
        }

        /// <summary>Läuft die Schicht schon (Hauptmenü verlassen, Spielstand geladen)?</summary>
        public bool Running => running;

        void Awake()
        {
            Instance = this;
            Story = Load<StoryFile>(storyJson);
            Files = Load<FileSystemData>(filesJson);
            Mails = Load<MailFile>(mailsJson);
            Chats = Load<ChatFile>(chatsJson);

            var parts = Story.startTime.Split(':');
            GameMinutes = int.Parse(parts[0]) * 60 + int.Parse(parts[1]);

            foreach (var problem in StoryValidator.Check(Story, Files, Mails, Chats))
                Debug.LogWarning("[Story] " + problem);
        }

        static T Load<T>(TextAsset asset) where T : new()
        {
            if (asset != null) return JsonUtility.FromJson<T>(asset.text);
            Debug.LogError($"[Story] JSON für {typeof(T).Name} ist nicht zugewiesen.");
            return new T();
        }

        void OnEnable() => GameEvents.Raised += OnSignal;
        void OnDisable() => GameEvents.Raised -= OnSignal;

        IEnumerator Start()
        {
            yield return null; // erst alle Systeme starten und sich anmelden lassen
            yield return new WaitUntil(() => !GameState.InMenu); // die Schicht beginnt erst nach dem Hauptmenü
            yield return null;

            var save = SaveSystem.Pending;
            SaveSystem.Pending = null;
            if (save != null) SaveGame.Instance.Restore(save);
            else
            {
                running = true;
                GameEvents.Raise("gameStart");
            }
        }

        public void Capture(StorySave save)
        {
            save.act = Act;
            save.minutes = GameMinutes;
            save.countdown = Countdown;
            save.auction = Auction;
            save.playSeconds = PlaySeconds;
            save.chapterStart = chapterStart;
            save.flags.AddRange(flags);
            save.fired.AddRange(fired);
            foreach (var s in sequences)
                save.running.Add(new RunningSave { id = s.e.id, next = s.next, wait = s.wait });
        }

        /// <summary>Setzt Flags ohne Signale (die Ereignisse dazu sind schon gelaufen) und führt Angefangenes fort.</summary>
        public void Restore(StorySave save)
        {
            Act = save.act;
            GameMinutes = save.minutes;
            Countdown = save.countdown;
            Auction = save.auction;
            PlaySeconds = save.playSeconds;
            chapterStart = save.chapterStart;
            flags.Clear();
            flags.UnionWith(save.flags);
            fired.Clear();
            fired.UnionWith(save.fired);
            FlagsChanged?.Invoke();

            running = true;
            foreach (var r in save.running)
            {
                var e = Array.Find(Story.events, x => x.id == r.id);
                if (e != null) StartCoroutine(Run(new Sequence { e = e, next = r.next, wait = r.wait }));
            }
        }

        // Restsekunden, bei denen story.json etwas tun kann (Signal "countdown").
        static readonly int[] CountdownMarks = { 180, 120, 75, 40, 15, 0 };

        void Update()
        {
            if (!running || GameState.Ended) return;
            if (!GameState.Blocked) PlaySeconds += Time.unscaledDeltaTime;
            Tick();
            if (Auction > 0)
            {
                Auction = Mathf.Max(0, Auction - Time.deltaTime);
                if (Auction <= 0) SetFlag("auktionVerstrichen");
            }
            if (Countdown <= 0) return;

            float before = Countdown;
            Countdown = Mathf.Max(0, Countdown - Time.deltaTime);
            foreach (int mark in CountdownMarks)
                if (before > mark && Countdown <= mark) GameEvents.Raise("countdown", mark.ToString());
        }

        public void RegisterAction(string type, Action<StoryAction> handler) => handlers[type] = handler;

        public bool HasFlag(string flag) => flags.Contains(flag);

        public IEnumerable<string> AllFlags => flags;

        /// <summary>
        /// Die Uhr läuft gegen Ende immer langsamer, damit die Schicht auch bei langem Spielen nicht über die
        /// angekündigten Zeiten hinausläuft: Das Finale ist um halb vier, um vier ist Schluss.
        /// </summary>
        void Tick()
        {
            float limit = flags.Contains("act4") ? 238f : 209f;
            if (GameMinutes >= limit) return;
            float pace = Mathf.Clamp((limit - GameMinutes) / 90f, 0.1f, 1f);
            GameMinutes = Mathf.Min(limit, GameMinutes + Time.deltaTime * Story.gameMinutesPerSecond * pace);
        }

        public void SetFlag(string flag, bool value = true)
        {
            if (string.IsNullOrEmpty(flag)) return;
            bool changed = value ? flags.Add(flag) : flags.Remove(flag);
            if (!changed) return;
            FlagsChanged?.Invoke();
            if (!value) return;
            MeasureChapter(flag);
            GameEvents.Raise("flag", flag);
        }

        /// <summary>Zeitmessung für die angepeilten 90 Minuten: Kapiteldauer ins Log und in zeiten.txt.</summary>
        void MeasureChapter(string flag)
        {
            int at = Array.FindIndex(Chapters, c => c.flag == flag);
            if (at < 0) return;
            string line = $"{Chapters[at].chapter}: {Clock(PlaySeconds - chapterStart)} (gesamt {Clock(PlaySeconds)})";
            chapterStart = PlaySeconds;
            Debug.Log("[Zeit] " + line);
#if UNITY_EDITOR
            if (SaveSystem.TestRun) return;
#endif
            try
            {
                System.IO.File.AppendAllText(System.IO.Path.Combine(Application.persistentDataPath, "zeiten.txt"),
                    $"{DateTime.Now:dd.MM. HH:mm}  {line}{Environment.NewLine}");
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Zeit] Nicht geschrieben: " + e.Message);
            }
        }

        static string Clock(float seconds) => $"{(int)seconds / 60}:{(int)seconds % 60:00}";

        public bool Met(string[] conditions)
        {
            if (conditions == null) return true;
            foreach (var c in conditions)
            {
                if (string.IsNullOrEmpty(c)) continue;
                bool negated = c[0] == '!';
                if (flags.Contains(negated ? c.Substring(1) : c) == negated) return false;
            }
            return true;
        }

        void OnSignal(string type, string id)
        {
            if (!running) return;
            foreach (var e in Story.events)
            {
                if (e.on != type) continue;
                if (!string.IsNullOrEmpty(e.target) && e.target != id) continue;
                if (!e.repeat && fired.Contains(e.id)) continue;
                if (!Met(e.conditions)) continue;
                fired.Add(e.id);
                StartCoroutine(Run(new Sequence { e = e }));
            }
        }

        IEnumerator Run(Sequence s)
        {
            sequences.Add(s);
            while (s.next < s.e.actions.Length && !GameState.Ended)
            {
                var a = s.e.actions[s.next];
                if (!Met(a.conditions))
                {
                    s.next++;
                    continue;
                }
                if (a.type == "wait")
                {
                    if (s.wait <= 0) s.wait = a.value;
                    while (s.wait > 0)
                    {
                        yield return null;
                        s.wait -= Time.deltaTime;
                    }
                    s.wait = 0;
                    s.next++;
                    continue;
                }

                s.next++; // vor dem Ausführen: ein Spielstand darf die Aktion nicht wiederholen
                switch (a.type)
                {
                    case "setFlag":
                        SetFlag(a.id);
                        break;
                    case "clearFlag":
                        SetFlag(a.id, false);
                        break;
                    case "setAct":
                        Act = (int)a.value;
                        break;
                    case "setTime": // Zeitsprung in Minuten seit Mitternacht, nie rückwärts
                        GameMinutes = Mathf.Max(GameMinutes, a.value);
                        break;
                    case "countdown":
                        Countdown = a.value;
                        break;
                    case "auction":
                        Auction = a.value;
                        break;
                    default:
                        if (handlers.TryGetValue(a.type, out var handler)) handler(a);
                        else Debug.LogWarning($"[Story] Keine Aktion '{a.type}' (Ereignis '{s.e.id}').");
                        break;
                }
            }
            sequences.Remove(s);
        }
    }
}
