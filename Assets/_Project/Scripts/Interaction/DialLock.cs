using System.Linq;
using UnityEngine;

namespace Nachtschicht
{
    /// <summary>
    /// Mehrere Drehräder, eine richtige Stellung. Geprüft wird erst, wenn kurz nichts mehr gedreht wurde,
    /// damit man die Lösung nicht im Vorbeidrehen trifft.
    /// </summary>
    public class DialLock : MonoBehaviour
    {
        public string id;
        public Dial[] dials;
        [Tooltip("Werte aller Räder, mit \":\" getrennt.")]
        public string solution;
        public string flag;
        public string[] conditions;
        [TextArea] public string dead;

        float idle;

        public bool Solved => StoryDirector.Instance != null && StoryDirector.Instance.HasFlag(flag);

        public bool Usable => StoryDirector.Instance != null && StoryDirector.Instance.Met(conditions);

        public void Changed() => idle = 1.2f;

        void Update()
        {
            if (idle <= 0) return;
            idle -= Time.deltaTime;
            if (idle > 0 || Solved || string.Join(":", dials.Select(d => d.Value)) != solution) return;
            StoryDirector.Instance.SetFlag(flag);
            GameEvents.Raise("use", id);
        }
    }
}
