using UnityEngine;

namespace Nachtschicht
{
    /// <summary>
    /// Die Ventile im Maschinenraum (Ende 2): in der richtigen Folge schließen, sonst schlägt der Druck zurück
    /// und alle stehen wieder offen. Die Folge ergibt sich aus dem Schaltbild.
    /// </summary>
    public class ValveSet : MonoBehaviour
    {
        public string flag = "maschineAus";
        [Tooltip("Reihenfolge als Ventilnummern.")]
        public int[] order;
        public Valve[] valves;
        [Tooltip("Gedanke nach einem falschen Griff.")]
        public string wrong = "Der Druck schlägt zurück. Alle Ventile springen wieder auf.";
        public string sound = "switch";

        int step;

        public bool Done => StoryDirector.Instance != null && StoryDirector.Instance.HasFlag(flag);

        public void Turn(Valve valve)
        {
            if (Done || valve.Closed) return;
            valve.Closed = true;
            AudioManager.PlayAt(sound, valve.transform.position, 1f);
            if (System.Array.IndexOf(valves, valve) != order[step])
            {
                step = 0;
                foreach (var v in valves) v.Closed = false;
                AudioManager.PlayAt("door_lock", valve.transform.position, 1f);
                HUD.Instance.Think(wrong, 4f);
            }
            else if (++step == order.Length)
            {
                StoryDirector.Instance.SetFlag(flag);
            }
            // Krach: die Wache hört es.
            GameEvents.Raise("use", "ventil");
        }
    }
}
