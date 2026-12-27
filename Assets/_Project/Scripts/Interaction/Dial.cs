using TMPro;
using UnityEngine;

namespace Nachtschicht
{
    /// <summary>Ein Drehrad mit festen Werten (Uhrzeiger, Zahlenschloss, Senderwahl). Jeder Druck dreht eins weiter.</summary>
    public class Dial : Interactable
    {
        public DialLock owner;
        public string[] values;
        public int index;
        public TextMeshPro label;
        public string prompt = "Drehen";

        public string Value => values[index];

        public override string Prompt => owner.Solved ? "" : prompt;

        void Awake() => label.text = Value;

        public override void Interact()
        {
            if (owner.Solved) return;
            if (!owner.Usable)
            {
                HUD.Instance.Think(owner.dead, 3f);
                return;
            }
            index = (index + 1) % values.Length;
            label.text = Value;
            AudioManager.PlayAt("switch", transform.position, 0.5f);
            owner.Changed();
        }
    }
}
