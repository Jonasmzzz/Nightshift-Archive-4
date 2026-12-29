using TMPro;
using UnityEngine;

namespace Nachtschicht
{
    /// <summary>Etwas zum Lesen. Meldet "inspect:id" wie jede andere Ansicht.</summary>
    public class Document : Interactable
    {
        public string id;
        public string prompt = "Lesen";
        public string title;
        [TextArea(4, 20)] public string body;
        public TMP_FontAsset font;

        public override string Prompt => prompt;

        public override void Interact()
        {
            DocumentView.Show(title, body, font);
            GameEvents.Raise("inspect", id);
        }
    }
}
