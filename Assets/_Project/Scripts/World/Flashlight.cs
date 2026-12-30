using UnityEngine;

namespace Nachtschicht
{
    /// <summary>
    /// Die Taschenlampe aus dem Kofferraum: ab Haus Waldruh in Gebrauch, sobald man sie hat. Die Taste
    /// schaltet sie aus und ein; mit Licht sehen einen die Verfolger weiter.
    /// </summary>
    public class Flashlight : MonoBehaviour
    {
        public static Flashlight Instance { get; private set; }

        public Light beam;

        /// <summary>Selbst ausgeschaltet (wird gespeichert).</summary>
        public bool Off { get; set; }

        /// <summary>Man hat sie dabei und kann sie hier benutzen.</summary>
        public bool Usable
        {
            get
            {
                var bag = Inventory.Instance;
                // Alles jenseits von x = 700 gehört zum Haus Waldruh und den Orten danach.
                return bag != null && bag.Has("taschenlampe") && transform.position.x > 700f && !GameState.Driving;
            }
        }

        public bool Lit => beam.enabled;

        float full;

        void Awake()
        {
            Instance = this;
            full = beam.intensity;
        }

        void Update()
        {
            if (Usable && KeyBinds.Down(KeyBinds.Bind.Torch) && !GameState.Blocked && !GameState.Ended && !GameState.Locked
                && !GameState.Scare && !GameState.Puzzle && !GameState.Overlay && !GameState.TextEntry)
            {
                Off = !Off;
                AudioManager.Play("click", 0.8f);
            }
            beam.enabled = Usable && !Off;
            // Aus der Nähe (Uhr, Tastenschloss ...) würde der Strahl alles weiß überstrahlen.
            beam.intensity = full * (GameState.Puzzle ? 0.1f : 1f);
        }
    }
}
