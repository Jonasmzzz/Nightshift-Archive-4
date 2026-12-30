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

        int step;

        public bool Done => StoryDirector.Instance != null && StoryDirector.Instance.HasFlag(flag);

        public void Turn(Valve valve)
        {
            if (Done || valve.Closed) return;
            valve.Closed = true;
            AudioManager.PlayAt("switch", valve.transform.position, 1f);
            if (System.Array.IndexOf(valves, valve) != order[step])
            {
                step = 0;
                foreach (var v in valves) v.Closed = false;
                AudioManager.PlayAt("error", valve.transform.position, 1f);
                HUD.Instance.Think("Der Druck schlägt zurück. Alle Ventile springen wieder auf.", 4f);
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
