using System;
using UnityEngine;

namespace Nachtschicht
{
    /// <summary>Alle Spieler-Einstellungen, dauerhaft in PlayerPrefs gespeichert.</summary>
    public static class GameSettings
    {
        public class Option
        {
            public readonly string key;
            public readonly float fallback, min, max;

            public Option(string key, float fallback, float min = 0, float max = 1)
            {
                this.key = "ns." + key;
                this.fallback = fallback;
                this.min = min;
                this.max = max;
            }

            public float Value
            {
                get => Mathf.Clamp(PlayerPrefs.GetFloat(key, fallback), min, max);
                set
                {
                    PlayerPrefs.SetFloat(key, Mathf.Clamp(value, min, max));
                    Changed?.Invoke();
                }
            }

            public bool On
            {
                get => Value > 0.5f;
                set => Value = value ? 1 : 0;
            }
        }

        public static event Action Changed;

        // Ton
        public static readonly Option Master = new Option("master", 0.8f);
        public static readonly Option Ambience = new Option("ambience", 0.8f);
        public static readonly Option Effects = new Option("effects", 1f);
        public static readonly Option Tension = new Option("tension", 0.9f);
        public static readonly Option Music = new Option("music", 0.8f);

        // Steuerung
        public static readonly Option MouseSensitivity = new Option("mouse", 1f, 0.2f, 3f);
        public static readonly Option InvertY = new Option("invertY", 0);
        public static readonly Option HeadBob = new Option("headBob", 1);
        public static readonly Option FieldOfView = new Option("fov", 68, 55, 90);

        // Grafik
        public static readonly Option Brightness = new Option("brightness", 0, -1, 1);
        public static readonly Option Quality = new Option("quality", 2, 0, 2);
        public static readonly Option FilmGrain = new Option("grain", 0.4f);
        public static readonly Option Vignette = new Option("vignette", 0.5f);
        public static readonly Option Aberration = new Option("aberration", 1);
        public static readonly Option Scanlines = new Option("scanlines", 1);
        public static readonly Option Vhs = new Option("vhs", 1);
        public static readonly Option Fullscreen = new Option("fullscreen", 1);
        public static readonly Option VSync = new Option("vsync", 1);

        static readonly Option[] All =
        {
            Master, Ambience, Effects, Tension, Music, MouseSensitivity, InvertY, HeadBob, FieldOfView,
            Brightness, Quality, FilmGrain, Vignette, Aberration, Scanlines, Vhs, Fullscreen, VSync
        };

        public static void ResetAll()
        {
            foreach (var option in All) PlayerPrefs.DeleteKey(option.key);
            Changed?.Invoke();
        }

        public static void Save() => PlayerPrefs.Save();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetListeners() => Changed = null;
    }
}
