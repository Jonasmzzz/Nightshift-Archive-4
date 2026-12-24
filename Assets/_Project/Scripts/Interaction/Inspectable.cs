using UnityEngine;

namespace Nachtschicht
{
    /// <summary>Anschauen/prüfen: zeigt nacheinander Gedanken und meldet "inspect:id" an die Story.</summary>
    public class Inspectable : Interactable
    {
        public string id;
        public string prompt = "Ansehen";
        [TextArea] public string[] thoughts;

        int index;

        /// <summary>Wie oft schon angesehen (für den Spielstand).</summary>
        public int Index
        {
            get => index;
            set => index = value;
        }

        public override string Prompt => prompt;

        public override void Interact()
        {
            if (thoughts != null && thoughts.Length > 0)
            {
                HUD.Instance.Think(thoughts[Mathf.Min(index, thoughts.Length - 1)]);
                index++;
            }
            GameEvents.Raise("inspect", id);
        }
    }
}
