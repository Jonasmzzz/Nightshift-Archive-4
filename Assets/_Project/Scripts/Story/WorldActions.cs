using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Nachtschicht
{
    /// <summary>Verbindet Story-Aktionen mit Welt, HUD und Audio.</summary>
    public class WorldActions : MonoBehaviour
    {
        public static WorldActions Instance { get; private set; }

        public FlickerLight[] flickerLights;

        // Lautstärke der Spannungs-Schleifen, damit sie nach dem Laden weiterlaufen.
        readonly Dictionary<string, float> loops = new Dictionary<string, float>();

        void Awake() => Instance = this;

        public void Capture(StorySave save)
        {
            foreach (var pair in loops)
                if (pair.Value > 0) save.loops.Add(new LoopSave { id = pair.Key, volume = pair.Value });
        }

        public void Restore(StorySave save)
        {
            foreach (var loop in save.loops) Loop(loop.id, loop.volume);
        }

        void Loop(string id, float volume)
        {
            loops[id] = volume;
            // Musik setzt schneller ein als die leisen Spannungs-Schleifen.
            bool music = id.StartsWith("music_");
            AudioManager.Instance.SetLoop(id, music ? volume * 0.75f : volume, music ? 1.5f : 4f, true);
            // Musik ist ein Akzent, kein Dauerlauf: nach einer Weile wird es wieder still.
            if (music && volume > 0)
                AudioManager.Instance.Expire(id, UnityEngine.Random.Range(22f, 34f) * (StoryDirector.Instance.HasFlag("act4") ? 3f : 1f));
        }

        void Start()
        {
            var story = StoryDirector.Instance;
            story.RegisterAction("thought", a => HUD.Instance.Think(a.text, a.value));
            story.RegisterAction("objective", a => HUD.Instance.SetObjective(a.text));
            story.RegisterAction("toast", a => HUD.Instance.Toast(a.text));
            story.RegisterAction("removeItem", a => Inventory.Instance.Remove(a.id));
            story.RegisterAction("ending", a => StartCoroutine(Ending(a.id)));
            story.RegisterAction("sysalert", a => DesktopOS.Instance.ShowAlert(a.text));
            story.RegisterAction("fade", a => StartCoroutine(a.id == "out"
                ? HUD.Instance.FadeOut(a.value) : HUD.Instance.FadeIn(a.value)));
            // Zwischensequenz: "on" sperrt die Eingaben, "off" gibt sie frei.
            story.RegisterAction("lock", a =>
            {
                GameState.Locked = a.id == "on";
                if (GameState.Locked) PhoneController.Instance.Close();
            });

            // text = Ort ("door", "hallway", "window"), leer = ohne Ortung
            story.RegisterAction("sound", a => AudioManager.Instance.PlayAtAnchor(a.id, a.text, a.value > 0 ? a.value : 1));
            // Treppenhauslicht: id = "on" oder "off" ("Jemand drückt unten den Schalter.")
            story.RegisterAction("stairlight", a =>
            {
                if (a.id == "off") StairLight.Instance.Off();
                else StairLight.Instance.Press();
            });
            // Spannungs-Schleife ein-/ausblenden: value = Lautstärke
            story.RegisterAction("loop", a => Loop(a.id, a.value));
            // Musik: id = "tension", "dread", "panic" oder "off"; es läuft immer höchstens ein Stück.
            story.RegisterAction("music", a =>
            {
                foreach (var track in new[] { "tension", "dread", "panic" })
                {
                    float volume = track == a.id ? (a.value > 0 ? a.value : 0.5f) : 0;
                    if (volume > 0 || loops.ContainsKey("music_" + track)) Loop("music_" + track, volume);
                }
            });

            story.RegisterAction("flicker", a =>
            {
                foreach (var light in flickerLights)
                    if (light != null && light.id == a.id) light.Flicker(a.value > 0 ? a.value : 1f);
            });
        }

        /// <summary>Stilles Ende: schwarz, ein paar Zeilen, zurück ins Hauptmenü. Keine große Endtafel.</summary>
        IEnumerator Ending(string id)
        {
            GameState.Ended = true;
            SaveSystem.Delete();
            HUD.Instance.HideForEnding();
            yield return HUD.Instance.FadeOut(3.5f);

            var audio = AudioManager.Instance;
            audio.SetLoop("fan", 0, 1.5f);
            audio.SetLoop("drone", 0, 4f, true);
            audio.StopMusic(3f);
            audio.SetLoop("rain", 0.16f, 4f);
            yield return new WaitForSeconds(1.5f);

            var story = StoryDirector.Instance;
            var ending = Array.Find(story.Story.endings, e => e.id == id);
            int minutes = Mathf.RoundToInt(story.PlaySeconds / 60f);
            if (ending != null)
                yield return HUD.Instance.Epilogue(ending.lines.Where(l => story.Met(l.conditions)).Select(l => l.text)
                    .Append($"<size=60%><color=#6d7380>Deine Schicht: {minutes} Minuten.</color></size>").ToArray());
            else Debug.LogWarning($"[Story] Ende '{id}' fehlt.");

            audio.SetLoop("rain", 0, 2f);
            yield return new WaitForSeconds(2f);
            GameSession.Restart();
        }
    }
}
