using System;
using System.Collections.Generic;
using UnityEngine;

namespace Nachtschicht
{
    /// <summary>Globaler Spielzustand, den mehrere Systeme lesen. Schreiben darf nur das zuständige System.</summary>
    public static class GameState
    {
        public static bool Seated;
        public static bool PhoneOpen;
        public static bool Overlay;          // Vollbild-Ansicht wie der Türspion
        public static bool Ended;
        public static bool TextEntry;        // Tippt der Spieler gerade in ein Eingabefeld?
        public static bool InMenu;           // Hauptmenü ist offen, die Schicht läuft noch nicht
        public static bool Paused;
        public static bool Locked;           // Zwischensequenz: der Spieler kann nichts tun
        public static bool Hidden;           // hockt im Schrank
        public static bool Scare;            // ein Jumpscare läuft
        public static bool Driving;          // sitzt im Auto
        public static bool Puzzle;           // Nahansicht eines Rätsels oder ein Blatt vor den Augen

        /// <summary>Menü oder Pause: Spielwelt nimmt keine Eingaben an.</summary>
        public static bool Blocked => InMenu || Paused;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ResetState()
        {
            Seated = PhoneOpen = Overlay = Ended = TextEntry = InMenu = Paused = Locked = Hidden = Scare = Driving = Puzzle = false;
            Time.timeScale = 1f;
        }
    }

    /// <summary>Signale aus der Welt ("Datei geöffnet", "hingesetzt" ...). Der StoryDirector hört zu.</summary>
    public static class GameEvents
    {
        public static event Action<string, string> Raised;

        public static void Raise(string type, string id = "") => Raised?.Invoke(type, id ?? "");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ResetState() => Raised = null;
    }

    /// <summary>Gibt den Mauszeiger frei, solange mindestens ein System ihn braucht.</summary>
    public static class CursorControl
    {
        static readonly HashSet<string> Owners = new HashSet<string>();

        public static bool IsFree => Owners.Count > 0;

        public static void Set(string owner, bool wantsCursor)
        {
            if (wantsCursor) Owners.Add(owner);
            else Owners.Remove(owner);
            Apply();
        }

        public static void Apply()
        {
            Cursor.lockState = IsFree ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = IsFree;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ResetState() => Owners.Clear();
    }
}
