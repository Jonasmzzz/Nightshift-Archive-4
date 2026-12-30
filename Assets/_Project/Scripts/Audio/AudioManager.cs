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
            public float until;
        }

        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        readonly Dictionary<string, LoopVoice> loops = new Dictionary<string, LoopVoice>();
        AudioSource sfx2D;
        AudioClip fanClip;
        float duck = 1, duckUntil, storyStingerAt = -99;
        bool heart;

        /// <summary>So viele Fassungen gibt es je Geräusch, damit nie zweimal dasselbe kommt.</summary>
        static readonly Dictionary<string, int> Variants = new Dictionary<string, int>
        {
            { "hit", 3 }, { "screech", 3 }, { "drop", 2 }, { "scream", 4 }, { "glass", 2 }, { "whisper", 3 }, { "breath", 2 },
            { "knock", 4 }, { "steps_hall", 4 }, { "creak", 4 }, { "door_open", 3 }, { "keys", 3 }, { "sting", 2 }, { "tap", 2 }
        };

        readonly Dictionary<string, int> lastVariant = new Dictionary<string, int>();

        readonly Dictionary<string, int> recorded = new Dictionary<string, int>();

        /// <summary>
        /// Echte Aufnahmen liegen als "Resources/Sounds/&lt;id&gt;_&lt;Nummer&gt;" und gehen dem erzeugten Ton vor.
        /// </summary>
        int Recorded(string id)
        {
            if (recorded.TryGetValue(id, out int count)) return count;
            while (Resources.Load<AudioClip>("Sounds/" + id + "_" + count) != null) count++;
            return recorded[id] = count;
        }

        int Versions(string id)
        {
            if (overrides != null && Array.Exists(overrides, o => o.id == id)) return 0;
            int count = Recorded(id);
            if (count > 0) return count;
            return Variants.TryGetValue(id, out count) ? count : 0;
        }

        /// <summary>Zufällige Fassung, nie dieselbe wie beim letzten Mal.</summary>
        string Vary(string id)
        {
            int count = Versions(id);
            if (count == 0) return id;
            int last = lastVariant.TryGetValue(id, out var known) ? known : -1;
            int next = count == 1 ? 0 : UnityEngine.Random.Range(0, last < 0 ? count : count - 1);
            if (count > 1 && last >= 0 && next >= last) next++;
            lastVariant[id] = next;
            return id + "~" + next;
        }

        static readonly string[] MusicTracks = { "music_tension", "music_dread", "music_panic", "music_heart" };

        void Awake()
        {
            Instance = this;
            sfx2D = NewSource("SFX", transform.position, 0);
        }

        void Start()
        {
            SetLoop("rain", 0.42f, 2f);
            SetLoop("fan", 0.3f, 2f);
            fanClip = Get("fan");
            StartCoroutine(Prepare());
        }

        /// <summary>Musik und Schreckschläge vorab berechnen, damit es im entscheidenden Moment nicht ruckelt.</summary>
        System.Collections.IEnumerator Prepare()
        {
            var ids = new List<string> { "music_tension", "music_dread", "music_panic", "music_heart", "riser" };
            foreach (var pair in Variants)
                for (int i = 0; i < Versions(pair.Key); i++) ids.Add(pair.Key + "~" + i);
            foreach (var id in ids)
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

        static bool IsStinger(string id) => id == "hit" || id == "screech" || id == "riser" || id == "drop"
                                            || id == "scream" || id == "glass";

        static bool IsUi(string id) => id == "notify" || id == "mail" || id == "error" || id == "alarm" || id == "vibrate";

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
            var file = Resources.Load<AudioClip>("Sounds/" + id.Replace('~', '_'));
            return clips[id] = file != null ? file : ProceduralAudio.Create(id);
        }

        public static void Play(string id, float volume = 1f, float pitch = 1f)
        {
            var m = Instance;
            if (m == null) return;
            var clip = m.Get(m.Vary(id));
            if (clip == null) return;
            // Beim großen Schlag weicht alles andere zurück, dadurch wirkt er noch lauter.
            if (id == "hit" || id == "screech" || id == "scream") m.duckUntil = Time.time + 2.2f;
            if (id == "click") volume *= 0.5f;
            m.sfx2D.pitch = IsUi(id) ? pitch : pitch * UnityEngine.Random.Range(0.93f, 1.07f);
            m.sfx2D.PlayOneShot(clip, volume * m.EffectsGain(id));
        }

        Transform ears;

        Transform Ears
        {
            get
            {
                if (ears == null)
                {
                    var listener = FindAnyObjectByType<AudioListener>();
                    if (listener != null) ears = listener.transform;
                }
                return ears;
            }
        }

        public static void PlayAt(string id, Vector3 position, float volume = 1f)
        {
            var m = Instance;
            if (m == null) return;
            // Was weit weg passiert, hört man nicht, sonst klingt es wie ein Geräusch aus dem Nichts.
            if (m.Ears != null) volume *= Mathf.InverseLerp(24f, 12f, Vector3.Distance(m.Ears.position, position));
            if (volume <= 0) return;
            var clip = m.Get(m.Vary(id));
            if (clip == null) return;
            var source = m.NewSource("SFX " + id, position, 0.85f);
            source.clip = clip;
            source.pitch = UnityEngine.Random.Range(0.93f, 1.07f);
            source.volume = volume * m.EffectsGain(id);
            source.Play();
            Destroy(source.gameObject, clip.length / 0.9f + 0.2f);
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
            // Schläge aus der Geschichte mit Abstand, sonst nutzen sie sich ab.
            if (IsStinger(id))
            {
                if (Time.time - storyStingerAt < 25f) return;
                storyStingerAt = Time.time;
            }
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
            // Musik setzt jedes Mal an anderer Stelle und leicht anders gestimmt ein.
            if (voice.music && voice.level <= 0.001f && volume > 0)
            {
                voice.source.pitch = UnityEngine.Random.Range(0.92f, 1.06f);
                voice.source.time = UnityEngine.Random.Range(0, voice.source.clip.length * 0.9f);
            }
            voice.target = volume;
            voice.fadeSpeed = 1f / Mathf.Max(0.01f, fadeSeconds);
            voice.until = 0;
        }

        /// <summary>Tonhöhe einer laufenden Schleife (Motor).</summary>
        public void Tune(string id, float pitch)
        {
            if (loops.TryGetValue(id, out var voice)) voice.source.pitch = pitch;
        }

        /// <summary>Lässt ein Musikstück nach einer Weile von selbst verstummen.</summary>
        public void Expire(string id, float seconds)
        {
            if (loops.TryGetValue(id, out var voice)) voice.until = Time.time + seconds;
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
                if (v.until > 0 && Time.time > v.until)
                {
                    v.until = 0;
                    v.target = 0;
                    v.fadeSpeed = 1f / 8f;
                }
                float channel = v.music ? GameSettings.Music.Value
                    : v.tension ? tensionVolume * GameSettings.Tension.Value
                    : ambienceVolume * GameSettings.Ambience.Value;
                float goal = v.target * channel * masterVolume * GameSettings.Master.Value;
                // Der PC-Lüfter gehört in die Wohnung, nicht in den Wald oder auf das Schiff.
                if (v.source.clip == fanClip && Ears != null && Ears.position.x > 100f) goal = 0;
                // In der Pause sofort nachziehen, damit man den Regler hört.
                float step = GameState.Paused ? 1f : v.fadeSpeed * Time.deltaTime;
                v.level = Mathf.MoveTowards(v.level, goal, step);
                v.source.volume = v.level * duck;
            }
        }
    }
}
