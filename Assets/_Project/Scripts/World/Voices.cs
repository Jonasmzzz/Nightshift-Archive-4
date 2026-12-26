using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Nachtschicht
{
    /// <summary>
    /// Stimmen, die reden: Nachbarn hinter der Wand, ein Telefonat im Treppenhaus, ein Flüstern und er vor
    /// der Tür. Selten, jede Zeile erst wieder, wenn alle anderen ihrer Gruppe dran waren, mit Untertitel.
    /// Zeilen und Aufnahmen liegen unter Resources/Stimmen (erzeugt von Tools/stimmen.py).
    /// Aktion in story.json: "voice", id = Zeile.
    /// </summary>
    public class Voices : MonoBehaviour
    {
        [Serializable] public class Part { public string voice, text; }
        [Serializable] public class Line { public string id, group, klang, quelle; public Part[] parts; }
        [Serializable] class Table { public Line[] lines; }

        public static Voices Instance { get; private set; }

        public FirstPersonController player;

        Line[] lines = new Line[0];
        readonly HashSet<string> used = new HashSet<string>();
        float ambientAt = -1, quietUntil;
        bool wasAtDoor, doorSpoken;

        static StoryDirector Story => StoryDirector.Instance;

        public static Line[] Load()
        {
            var text = Resources.Load<TextAsset>("Stimmen/stimmen");
            return text != null ? JsonUtility.FromJson<Table>(text.text).lines : new Line[0];
        }

        void Awake()
        {
            Instance = this;
            lines = Load();
        }

        void Start() => Story.RegisterAction("voice", a => Say(a.id));

        public void Say(string id)
        {
            var line = Array.Find(lines, l => l.id == id);
            if (line == null)
            {
                Debug.LogWarning($"[Stimmen] Zeile '{id}' fehlt.");
                return;
            }

            used.Add(id);
            float volume = line.group == "nebenan" ? 0.95f : line.group == "fluestern" ? 0.8f : 1f;
            float length = AudioManager.Instance.PlayVoice(id, Place(line.group), volume);
            if (length <= 0) return;
            quietUntil = Time.time + length + 20f;
            var said = Array.ConvertAll(line.parts, p => "»" + p.text + "«");
            HUD.Instance.Subtitle(line.quelle + ": " + string.Join("  –  ", said), length + 1.2f);
        }

        Vector3 Place(string group)
        {
            var eyes = player.playerCamera.transform;
            switch (group)
            {
                case "nebenan": return new Vector3(-3.4f, 1.3f, -0.8f); // hinter der Seitenwand
                case "treppe": return AudioManager.Instance.AnchorPosition("stairs", eyes.position);
                case "fluestern": return eyes.position - eyes.forward * 1.1f + eyes.right * 0.4f; // hinter einem
                default: return AudioManager.Instance.AnchorPosition("door", eyes.position);
            }
        }

        /// <summary>Irgendeine Zeile der Gruppe, die noch nicht dran war; sind alle durch, von vorn.</summary>
        void SayOne(string group)
        {
            var fresh = Array.FindAll(lines, l => l.group == group && !used.Contains(l.id));
            if (fresh.Length == 0)
            {
                foreach (var l in lines)
                    if (l.group == group) used.Remove(l.id);
                fresh = Array.FindAll(lines, l => l.group == group);
            }
            if (fresh.Length > 0) Say(fresh[UnityEngine.Random.Range(0, fresh.Length)].id);
        }

        static bool Busy =>
            Story == null || !Story.Running || GameState.Blocked || GameState.Ended || GameState.Locked
            || GameState.Scare || GameState.Hidden;

        void Update()
        {
            if (Busy) return;
            bool atDoor = Stalker.Instance != null && Stalker.Instance.IsAtDoor;
            if (atDoor && !wasAtDoor) StartCoroutine(AtDoor());
            wasAtDoor = atDoor;
            Ambient(atDoor);
        }

        /// <summary>Er steht vor der Tür und redet: beim ersten Mal sicher, danach meistens.</summary>
        IEnumerator AtDoor()
        {
            yield return new WaitForSeconds(UnityEngine.Random.Range(4f, 9f));
            if (Busy || !Stalker.Instance.IsAtDoor) yield break;
            if (doorSpoken && UnityEngine.Random.value > 0.65f) yield break;
            doorSpoken = true;
            SayOne("tuer");
        }

        /// <summary>Alle paar Minuten etwas Gemurmel – nie, während gerade etwas anderes passiert.</summary>
        void Ambient(bool atDoor)
        {
            if (ambientAt < 0) ambientAt = Time.time + UnityEngine.Random.Range(90f, 160f);
            if (Time.time < ambientAt || Time.time < quietUntil) return;
            bool stalking = Stalker.Instance != null && Stalker.Instance.Stage > 0;
            if (atDoor || stalking || GameState.PhoneOpen || GameState.Overlay || Story.Countdown > 0 || Story.Auction > 0
                || Story.HasFlag("visitor") || Story.HasFlag("powerOut") || Story.HasFlag("fled") || Story.Act >= 4)
            {
                ambientAt = Time.time + 30f;
                return;
            }

            ambientAt = Time.time + UnityEngine.Random.Range(170f, 320f);
            string[] groups = Story.Act <= 1 ? new[] { "nebenan" }
                : Story.Act == 2 ? new[] { "nebenan", "treppe" }
                : new[] { "treppe", "fluestern" };
            SayOne(groups[UnityEngine.Random.Range(0, groups.Length)]);
        }
    }
}
