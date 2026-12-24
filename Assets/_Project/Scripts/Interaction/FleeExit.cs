using UnityEngine;

namespace Nachtschicht
{
    /// <summary>Die Klinke der Wohnungstür: im Finale kann man durch sie fliehen.</summary>
    [RequireComponent(typeof(Collider))]
    public class FleeExit : Interactable
    {
        public FrontDoor door;

        Collider area;

        static bool Possible => StoryDirector.Instance != null && StoryDirector.Instance.HasFlag("act4")
                                && !StoryDirector.Instance.HasFlag("fled");

        public override string Prompt => Possible ? "Wohnung verlassen (fliehen)" : "";

        void Awake() => area = GetComponent<Collider>();

        // Außerhalb des Finales nicht im Weg: sonst verdeckt die Klinke das Türschloss.
        void Update() => area.enabled = Possible;

        public override void Interact()
        {
            if (!Possible) return;
            if (door.locked)
            {
                HUD.Instance.Think("Erst den Riegel zurück.", 2f);
                return;
            }
            StoryDirector.Instance.SetFlag("fled");
            GameEvents.Raise("flee");
        }
    }
}
