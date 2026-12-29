using TMPro;
using UnityEngine;

namespace Nachtschicht
{
    /// <summary>Der Rekorder im Speisesaal: mit Rikes Kassette tippt er ihr Protokoll, man kann es wieder lesen.</summary>
    public class TapeDeck : Interactable
    {
        public string flag = "bandGehoert";
        public string condition = "hausStrom";
        public string item = "kassette";
        public string title;
        [TextArea(4, 20)] public string body;
        public TMP_FontAsset font;

        bool Played => StoryDirector.Instance != null && StoryDirector.Instance.HasFlag(flag);

        public override string Prompt => Played ? "Ausdruck lesen" : "Kassette einlegen";

        public override void Interact()
        {
            var story = StoryDirector.Instance;
            if (Played)
            {
                DocumentView.Show(title, body, font);
                return;
            }
            if (!story.HasFlag(condition))
            {
                HUD.Instance.Think("Ohne Strom läuft hier nichts.", 4f);
                return;
            }
            if (Inventory.Instance == null || !Inventory.Instance.Has(item))
            {
                HUD.Instance.Think("Ein Rekorder ohne Kassette.", 4f);
                return;
            }
            Inventory.Instance.Remove(item);
            AudioManager.PlayAt("tape", transform.position, 1f);
            story.SetFlag(flag);
            DocumentView.Show(title, body, font, true);
            GameEvents.Raise("use", "rekorder");
        }
    }
}
