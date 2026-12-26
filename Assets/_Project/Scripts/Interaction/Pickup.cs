using UnityEngine;

namespace Nachtschicht
{
    /// <summary>
    /// Etwas zum Einstecken. Liegt da, solange das Flag "hat_…" fehlt; mit "requires" erst, wenn die
    /// Geschichte so weit ist. Meldet "pickup:id" an die Story.
    /// </summary>
    public class Pickup : Interactable
    {
        public string item;
        public string prompt = "Nehmen";
        public string requires;
        [TextArea] public string thought;

        bool shown = true;

        public static string Flag(string item) => "hat_" + item;

        public override string Prompt => prompt;

        public override void Interact()
        {
            Inventory.Instance.Add(item);
            if (!string.IsNullOrEmpty(thought)) HUD.Instance.Think(thought);
            StoryDirector.Instance.SetFlag(Flag(item));
            GameEvents.Raise("pickup", item);
        }

        void Update()
        {
            var story = StoryDirector.Instance;
            if (story == null) return;
            bool show = !story.HasFlag(Flag(item)) && (string.IsNullOrEmpty(requires) || story.HasFlag(requires));
            if (show == shown) return;
            shown = show;
            foreach (var r in GetComponentsInChildren<Renderer>(true)) r.enabled = show;
            foreach (var c in GetComponentsInChildren<Collider>(true)) c.enabled = show;
        }
    }
}
