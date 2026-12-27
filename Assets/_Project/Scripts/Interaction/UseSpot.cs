using UnityEngine;

namespace Nachtschicht
{
    /// <summary>
    /// Ein Punkt, an dem man etwas tut: Sicherungen einsetzen, telefonieren, losbinden. Was darauf folgt,
    /// steht in story.json (Signal "use" mit der id, dazu die gesetzten Flags).
    /// </summary>
    public class UseSpot : Interactable
    {
        public string id;
        public string prompt = "Benutzen";
        [Tooltip("Wie in story.json; \"!\" heißt: darf nicht gesetzt sein.")]
        public string[] conditions;
        [TextArea] public string locked;
        public string[] items;
        public bool consume = true;
        [TextArea] public string missing;
        public string[] sets;
        [TextArea] public string thought;
        public string sound;
        public bool once = true;

        static StoryDirector Story => StoryDirector.Instance;

        string Done => "benutzt_" + id;

        public override string Prompt => once && Story != null && Story.HasFlag(Done) ? "" : prompt;

        public override void Interact()
        {
            if (once && Story.HasFlag(Done)) return;
            if (!Story.Met(conditions))
            {
                if (!string.IsNullOrEmpty(locked)) HUD.Instance.Think(locked, 4f);
                return;
            }
            var bag = Inventory.Instance;
            if (items != null)
                foreach (var item in items)
                    if (bag == null || !bag.Has(item))
                    {
                        HUD.Instance.Think(missing, 4f);
                        return;
                    }
            if (consume && items != null)
                foreach (var item in items) bag.Remove(item);
            if (!string.IsNullOrEmpty(sound)) AudioManager.PlayAt(sound, transform.position);
            if (!string.IsNullOrEmpty(thought)) HUD.Instance.Think(thought, 5f);
            if (once) Story.SetFlag(Done);
            if (sets != null)
                foreach (var flag in sets) Story.SetFlag(flag);
            GameEvents.Raise("use", id);
        }
    }
}
