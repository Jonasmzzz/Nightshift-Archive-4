using UnityEngine;

namespace Nachtschicht
{
    /// <summary>Setzt ein Story-Flag, solange der Spieler in einem der Bereiche steht.</summary>
    public class PlayerZone : MonoBehaviour
    {
        public Transform player;
        public Bounds[] areas;
        public string flag;
        [Tooltip("Nur wirksam, solange dieses Flag gesetzt ist.")]
        public string requires;
        [Tooltip("Signal beim Betreten.")]
        public string signal;
        [Tooltip("Flag bleibt nach dem Verlassen gesetzt.")]
        public bool stays;

        bool inside;

        void Update()
        {
            var story = StoryDirector.Instance;
            if (story == null || !story.Running) return;

            bool now = false;
            if (string.IsNullOrEmpty(requires) || story.HasFlag(requires))
            {
                var at = player.position + Vector3.up * 0.5f;
                foreach (var area in areas) now |= area.Contains(at);
            }

            if (now || !stays) story.SetFlag(flag, now);
            if (now && !inside && !string.IsNullOrEmpty(signal)) GameEvents.Raise(signal);
            inside = now;
        }
    }
}
