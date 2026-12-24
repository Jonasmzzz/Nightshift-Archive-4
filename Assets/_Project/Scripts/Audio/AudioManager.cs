using System;
using System.Collections.Generic;
using UnityEngine;

namespace Nachtschicht
{
    /// <summary>Drei getrennte Kanäle: Ambience (Schleifen), SFX (einmalig), Tension (Spannung).</summary>
    public class AudioManager : MonoBehaviour
    {
        [Serializable]
        public struct Override
        {
            public string id;
            public AudioClip clip;
        }

        [Serializable]
        public struct Anchor
        {
            public string name;
            public Transform transform;
        }

        public static AudioManager Instance { get; private set; }

        [Range(0, 1)] public float masterVolume = 0.9f;
        [Range(0, 1)] public float ambienceVolume = 0.6f;
        [Range(0, 1)] public float sfxVolume = 1f;
        [Range(0, 1)] public float tensionVolume = 0.8f;
        public Override[] overrides;
        public Anchor[] anchors;

        class LoopVoice
        {
            public AudioSource source;
            public float target;
            public float fadeSpeed;
            public bool tension;
        }

        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        readonly Dictionary<string, LoopVoice> loops = new Dictionary<string, LoopVoice>();
        AudioSource sfx2D;

        void Awake()
        {
            Instance = this;
            sfx2D = NewSource("SFX", transform.position, 0);
        }

        void Start()
        {
            SetLoop("rain", 0.75f, 2f);
            SetLoop("fan", 0.3f, 2f);
        }

        AudioSource NewSource(string name, Vector3 position, float spatial)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform);
            go.transform.position = position;
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = spatial;
            source.minDistance = 1.2f;
            source.maxDistance = 14f;
            return source;
        }

        AudioClip Get(string id)
        {
            if (clips.TryGetValue(id, out var clip)) return clip;
            if (overrides != null)
                foreach (var o in overrides)
                    if (o.id == id && o.clip != null)
                        return clips[id] = o.clip;
            return clips[id] = ProceduralAudio.Create(id);
        }

        public static void Play(string id, float volume = 1f, float pitch = 1f)
        {
            var m = Instance;
            if (m == null) return;
            var clip = m.Get(id);
            if (clip == null) return;
            m.sfx2D.pitch = pitch;
            m.sfx2D.PlayOneShot(clip, volume * m.EffectsGain(id));
        }

        public static void PlayAt(string id, Vector3 position, float volume = 1f)
        {
            var m = Instance;
            if (m == null) return;
            var clip = m.Get(id);
            if (clip == null) return;
            var source = m.NewSource("SFX " + id, position, 0.85f);
            source.clip = clip;
            source.volume = volume * m.EffectsGain(id);
            source.Play();
            Destroy(source.gameObject, clip.length + 0.2f);
        }

        /// <summary>Gruselgeräusche hängen am Spannungs-Regler, alles andere am Effekt-Regler.</summary>
        float EffectsGain(string id)
        {
            bool scary = id == "knock" || id == "sting" || id == "steps_hall" || id == "keys" || id == "tap"
                         || id == "door_open" || id == "siren" || id == "alarm";
            float channel = scary ? tensionVolume * GameSettings.Tension.Value : sfxVolume * GameSettings.Effects.Value;
            return channel * masterVolume * GameSettings.Master.Value;
        }

        /// <summary>Spielt an einem benannten Ort ("door", "window" ...), sonst ohne Ortung.</summary>
        public void PlayAtAnchor(string id, string anchorName, float volume = 1f)
        {
            if (anchors != null)
                foreach (var a in anchors)
                    if (a.name == anchorName && a.transform != null)
                    {
                        PlayAt(id, a.transform.position, volume);
                        return;
                    }
            Play(id, volume);
        }

        public void SetLoop(string id, float volume, float fadeSeconds, bool tension = false)
        {
            if (!loops.TryGetValue(id, out var voice))
            {
                var clip = Get(id);
                if (clip == null) return;
                var source = NewSource((tension ? "Tension " : "Ambience ") + id, transform.position, 0);
                source.clip = clip;
                source.loop = true;
                source.volume = 0;
                source.Play();
                loops[id] = voice = new LoopVoice { source = source, tension = tension };
            }
            voice.target = volume;
            voice.fadeSpeed = 1f / Mathf.Max(0.01f, fadeSeconds);
        }

        void Update()
        {
            foreach (var v in loops.Values)
            {
                float channel = v.tension
                    ? tensionVolume * GameSettings.Tension.Value
                    : ambienceVolume * GameSettings.Ambience.Value;
                float goal = v.target * channel * masterVolume * GameSettings.Master.Value;
                // In der Pause sofort nachziehen, damit man den Regler hört.
                float step = GameState.Paused ? 1f : v.fadeSpeed * Time.deltaTime;
                v.source.volume = Mathf.MoveTowards(v.source.volume, goal, step);
            }
        }
    }
}
