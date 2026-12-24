using System.Collections;
using System.Collections.Generic;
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
            AudioManager.Instance.SetLoop(id, volume, 4f, true);
        }

        void Start()
        {
            var story = StoryDirector.Instance;
            story.RegisterAction("thought", a => HUD.Instance.Think(a.text, a.value));
            story.RegisterAction("objective", a => HUD.Instance.SetObjective(a.text));
            story.RegisterAction("toast", a => HUD.Instance.Toast(a.text));
            story.RegisterAction("blackout", a => StartCoroutine(Blackout()));

            // text = Ort ("door", "hallway", "window"), leer = ohne Ortung
            story.RegisterAction("sound", a => AudioManager.Instance.PlayAtAnchor(a.id, a.text, a.value > 0 ? a.value : 1));
            // Spannungs-Schleife ein-/ausblenden: value = Lautstärke
            story.RegisterAction("loop", a => Loop(a.id, a.value));

            story.RegisterAction("flicker", a =>
            {
                foreach (var light in flickerLights)
                    if (light != null && light.id == a.id) light.Flicker(a.value > 0 ? a.value : 1f);
            });
        }

        /// <summary>Stilles Aktende: Strom weg, langsam schwarz, zurück ins Hauptmenü.</summary>
        IEnumerator Blackout()
        {
            GameState.Ended = true;
            SaveSystem.Delete(); // Akt 2 gibt es noch nicht: hier ist nichts fortzusetzen.
            HUD.Instance.HideForEnding();
            yield return new WaitForSeconds(0.6f);

            AudioManager.Play("switch", 0.9f, 0.6f);
            foreach (var light in FindObjectsByType<Light>())
                if (light.type != LightType.Directional) light.enabled = false;
            if (DesktopOS.Instance != null) DesktopOS.Instance.PowerOff();
            AudioManager.Instance.SetLoop("fan", 0, 0.4f);
            yield return new WaitForSeconds(3.5f);

            yield return HUD.Instance.FadeOut(4f);
            AudioManager.Instance.SetLoop("rain", 0, 2.5f);
            AudioManager.Instance.SetLoop("drone", 0, 2.5f, true);
            yield return new WaitForSeconds(3f);
            GameSession.Restart();
        }
    }
}
