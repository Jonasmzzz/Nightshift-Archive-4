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
        public static readonly Option BackgroundPause = new Option("bgPause", 1);

        // Spiel
        public static readonly Option Language = new Option("lang", -1, -1, 1);          // -1 = wie der Rechner, 0 Deutsch, 1 Englisch
        public static readonly Option MouseSensitivity = new Option("mouse", 1f, 0.2f, 3f);
        public static readonly Option InvertY = new Option("invertY", 0);
        public static readonly Option HeadBob = new Option("headBob", 1);
        public static readonly Option FieldOfView = new Option("fov", 68, 55, 90);
        public static readonly Option RunToggle = new Option("runToggle", 0);
        public static readonly Option Crosshair = new Option("crosshair", 1);
        public static readonly Option Hints = new Option("hints", 1);
        public static readonly Option Objective = new Option("objective", 1);
        public static readonly Option CalmLight = new Option("calmLight", 0);

        // Anzeige
        public static readonly Option WindowMode = new Option("windowMode", 0, 0, 2);   // randlos, Vollbild, Fenster
        public static readonly Option Width = new Option("resW", 0, 0, 16000);          // 0 = wie der Bildschirm
        public static readonly Option Height = new Option("resH", 0, 0, 16000);
        public static readonly Option RefreshRate = new Option("hz", 0, 0, 1000);       // 0 = höchste
        public static readonly Option VSync = new Option("vsync", 1);
        public static readonly Option FrameCap = new Option("fpsCap", 0, -1, 1000);     // 0 = wie der Bildschirm, -1 = frei
        public static readonly Option ShowFps = new Option("showFps", 0);
        public static readonly Option Hdr = new Option("hdr", 0);
        public static readonly Option HdrPeak = new Option("hdrPeak", 0, 0, 4000);      // 0 = was der Bildschirm meldet
        public static readonly Option HdrGame = new Option("hdrGame", 203, 80, 500);     // Nits von Weiß im Spiel
        public static readonly Option HdrUi = new Option("hdrUi", 203, 80, 400);         // Nits von Weiß in Menüs und Anzeigen

        // Grafik
        public static readonly Option Upscaling = new Option("upscaler", 0, 0, 2);        // 0 aus, 2 FSR
        public static readonly Option UpscaleLevel = new Option("upscaleLevel", 0, 0, 3); // voll, Qualität, Mittel, Schnell
        public static readonly Option RenderScale = new Option("renderScale", 1, 0.5f, 1);
        public static readonly Option AntiAliasing = new Option("aa", 2, 0, 2);           // aus, FXAA, SMAA
        public static readonly Option Shadows = new Option("shadows", 2, 0, 2);           // aus, hart, weich
        public static readonly Option AmbientOcclusion = new Option("ao", 1);
        public static readonly Option Bloom = new Option("bloom", 1);
        public static readonly Option Anisotropic = new Option("aniso", 1);
        public static readonly Option MotionBlur = new Option("motionBlur", 0);

        // Bild
        public static readonly Option Brightness = new Option("brightness", 0, -1, 1);
        public static readonly Option Contrast = new Option("contrast", 0, -1, 1);
        public static readonly Option Retro = new Option("retro", 1, 0, 2);               // aus, Kassette, Pixel
        public static readonly Option Vhs = new Option("vhs", 1);
        public static readonly Option FilmGrain = new Option("grain", 0.4f);
        public static readonly Option Vignette = new Option("vignette", 0.5f);
        public static readonly Option Aberration = new Option("aberration", 1);
        public static readonly Option Scanlines = new Option("scanlines", 1);

        static readonly Option[] All =
        {
            Master, Ambience, Effects, Tension, Music, BackgroundPause,
            Language, MouseSensitivity, InvertY, HeadBob, FieldOfView, RunToggle, Crosshair, Hints, Objective, CalmLight,
            WindowMode, Width, Height, RefreshRate, VSync, FrameCap, ShowFps, Hdr, HdrPeak, HdrGame, HdrUi,
            Upscaling, UpscaleLevel, RenderScale, AntiAliasing, Shadows, AmbientOcclusion, Bloom, Anisotropic, MotionBlur,
            Brightness, Contrast, Retro, Vhs, FilmGrain, Vignette, Aberration, Scanlines
        };

        public static void ResetAll()
        {
            foreach (var option in All) PlayerPrefs.DeleteKey(option.key);
            KeyBinds.ResetAll();
            Changed?.Invoke();
        }

        public static void Save() => PlayerPrefs.Save();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetListeners() => Changed = null;
    }
}
