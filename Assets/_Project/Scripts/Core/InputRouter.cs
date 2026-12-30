using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Nachtschicht
{
    /// <summary>
    /// Verteilt "Zurück" (ESC / Rechtsklick) an das oberste offene Element:
    /// höhere Priorität zuerst, der erste Handler, der true liefert, gewinnt.
    /// Greift keiner, öffnet ESC die Pause.
    /// </summary>
    public class InputRouter : MonoBehaviour
    {
        static readonly List<(int priority, Func<bool> handler)> Handlers = new List<(int, Func<bool>)>();

        public static Action Unhandled;

        public static void RegisterBack(int priority, Func<bool> handler)
        {
            Handlers.Add((priority, handler));
            Handlers.Sort((a, b) => b.priority.CompareTo(a.priority));
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ResetHandlers() // "Reset" wäre eine Unity-Nachricht
        {
            Handlers.Clear();
            Unhandled = null;
        }

        void Update()
        {
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            bool escape = kb != null && kb.escapeKey.wasPressedThisFrame;
            bool rightClick = mouse != null && mouse.rightButton.wasPressedThisFrame;
            if (!escape && !rightClick) return;
            if (!escape && GameState.Seated && RightClickArea.Covers(mouse.position.ReadValue())) return;

            foreach (var entry in Handlers)
                if (entry.handler()) return;

            if (escape) Unhandled?.Invoke();
        }

        void OnApplicationFocus(bool focus)
        {
            if (focus) CursorControl.Apply();
        }
    }
}
