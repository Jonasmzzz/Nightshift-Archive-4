using System;
using System.Collections.Generic;
using UnityEngine;

namespace Nachtschicht
{
    /// <summary>Vier getrennte Kanäle: Ambience (Schleifen), SFX (einmalig), Tension (Spannung) und Musik.</summary>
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
            public float level;
            public bool tension;
            public bool music;
        }

        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        readonly Dictionary<string, LoopVoice> loops = new Dictionary<string, LoopVoice>();
        AudioSource sfx2D;
        float duck = 1, duckUntil;
        bool heart;

        static readonly string[] MusicTracks = { "music_tension", "music_dread", "music_panic", "music_heart" };

        void Awake()
        {
            Instance = this;
            sfx2D = NewSource("SFX", transform.position, 0);
        }

        void Start()
        {
            SetLoop("rain", 0.75f, 2f);
            SetLoop("fan", 0.3f, 2f);
            StartCoroutine(Prepare());
        }

        /// <summary>Musik und Schreckschläge vorab berechnen, damit es im entscheidenden Moment nicht ruckelt.</summary>
        System.Collections.IEnumerator Prepare()
        {
            foreach (var id in new[] { "music_tension", "music_dread", "music_panic", "music_heart", "hit", "screech", "riser", "drop" })
            {
                Get(id);
                yield return null;
            }
        }

        public void StopMusic(float fadeSeconds)
        {
            foreach (var id in MusicTracks)
                if (loops.ContainsKey(id)) SetLoop(id, 0, fadeSeconds);
        }

        static bool IsStinger(string id) => id == "hit" || id == "screech" || id == "riser" || id == "drop";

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
            // Beim großen Schlag weicht alles andere zurück, dadurch wirkt er noch lauter.
            if (id == "hit" || id == "screech") m.duckUntil = Time.time + 2.2f;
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
            // Schreckschläge ohne zusätzliche Dämpfung: nur die Regler des Spielers gelten.
            if (IsStinger(id)) return GameSettings.Tension.Value * GameSettings.Master.Value;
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
                loops[id] = voice = new LoopVoice { source = source, tension = tension, music = id.StartsWith("music_") };
            }
            voice.target = volume;
            voice.fadeSpeed = 1f / Mathf.Max(0.01f, fadeSeconds);
        }

        void Update()
        {
            // Versteckt hört man nur noch sein Herz.
            bool hiding = GameState.Hidden && !GameState.Ended;
            if (hiding != heart)
            {
                heart = hiding;
                SetLoop("music_heart", hiding ? 0.9f : 0, 0.8f);
            }

            float low = Time.time < duckUntil ? 0.2f : 1f;
            duck = Mathf.MoveTowards(duck, low, Time.deltaTime * (low < duck ? 20f : 0.6f));

            foreach (var v in loops.Values)
            {
                float channel = v.music ? GameSettings.Music.Value
                    : v.tension ? tensionVolume * GameSettings.Tension.Value
                    : ambienceVolume * GameSettings.Ambience.Value;
                float goal = v.target * channel * masterVolume * GameSettings.Master.Value;
                // In der Pause sofort nachziehen, damit man den Regler hört.
                float step = GameState.Paused ? 1f : v.fadeSpeed * Time.deltaTime;
                v.level = Mathf.MoveTowards(v.level, goal, step);
                v.source.volume = v.level * duck;
            }
        }
    }
}
