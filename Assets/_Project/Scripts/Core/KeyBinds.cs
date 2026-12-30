using UnityEngine;
using UnityEngine.InputSystem;

namespace Nachtschicht
{
    /// <summary>Die frei belegbaren Tasten, in PlayerPrefs gespeichert. ESC, 1–4 und die Maus sind fest.</summary>
    public static class KeyBinds
    {
        public enum Bind { Forward, Back, Left, Right, Run, Interact, Phone, LookBack, Sneak, Torch }

        public static readonly string[] Labels =
            { "Vorwärts", "Rückwärts", "Nach links", "Nach rechts", "Rennen", "Benutzen", "Handy", "Über die Schulter schauen (PC)", "Schleichen", "Taschenlampe" };

        // Tastenpositionen, nicht Buchstaben: WASD liegt so auch auf anderen Tastaturen richtig.
        static readonly Key[] Defaults = { Key.W, Key.S, Key.A, Key.D, Key.LeftShift, Key.E, Key.Tab, Key.Q, Key.C, Key.F };

        static string Pref(Bind bind) => "ns.key." + bind;

        public static Key Get(Bind bind) => (Key)PlayerPrefs.GetInt(Pref(bind), (int)Defaults[(int)bind]);

        public static bool Allowed(Key key) =>
            key != Key.None && key != Key.Escape && key != Key.Digit1 && key != Key.Digit2 && key != Key.Digit3 && key != Key.Digit4;

        /// <summary>Ist die Taste schon vergeben, tauschen die beiden.</summary>
        public static void Set(Bind bind, Key key)
        {
            var before = Get(bind);
            for (int i = 0; i < Defaults.Length; i++)
                if (i != (int)bind && Get((Bind)i) == key) PlayerPrefs.SetInt(Pref((Bind)i), (int)before);
            PlayerPrefs.SetInt(Pref(bind), (int)key);
        }

        public static void ResetAll()
        {
            for (int i = 0; i < Defaults.Length; i++) PlayerPrefs.DeleteKey(Pref((Bind)i));
        }

        public static bool Down(Bind bind) => Keyboard.current != null && Keyboard.current[Get(bind)].wasPressedThisFrame;

        public static bool Held(Bind bind) => Keyboard.current != null && Keyboard.current[Get(bind)].isPressed;

        /// <summary>So, wie die Taste auf der Tastatur des Spielers heißt.</summary>
        public static string Name(Bind bind)
        {
            var key = Get(bind);
            switch (key)
            {
                case Key.LeftShift: return "SHIFT";
                case Key.RightShift: return "SHIFT RECHTS";
                case Key.LeftCtrl: return "STRG";
                case Key.RightCtrl: return "STRG RECHTS";
                case Key.LeftAlt: return "ALT";
                case Key.RightAlt: return "ALT GR";
                case Key.Space: return "LEERTASTE";
                case Key.Tab: return "TAB";
                case Key.Enter: return "ENTER";
                case Key.Backspace: return "RÜCKTASTE";
                case Key.CapsLock: return "FESTSTELL";
                case Key.UpArrow: return "PFEIL HOCH";
                case Key.DownArrow: return "PFEIL RUNTER";
                case Key.LeftArrow: return "PFEIL LINKS";
                case Key.RightArrow: return "PFEIL RECHTS";
            }
            return Keyboard.current != null ? Keyboard.current[key].displayName.ToUpper() : key.ToString().ToUpper();
        }

        /// <summary>"WASD", solange jede Richtung auf einer Buchstabentaste liegt.</summary>
        public static string Walk()
        {
            string f = Name(Bind.Forward), l = Name(Bind.Left), b = Name(Bind.Back), r = Name(Bind.Right);
            return f.Length + l.Length + b.Length + r.Length == 4 ? f + l + b + r : $"{f} / {l} / {b} / {r}";
        }
    }
}
