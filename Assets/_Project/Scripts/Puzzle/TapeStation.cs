using System;
using TMPro;
using UnityEngine;

namespace Nachtschicht
{
    /// <summary>Ein Bandgerät für mehrere Kassetten. Sie müssen in ihrer Reihenfolge gehört werden.</summary>
    public class TapeStation : Interactable
    {
        [Serializable]
        public struct Tape
        {
            public string item, flag, title;
            [TextArea(4, 20)] public string body;
        }

        public Tape[] tapes;
        public TMP_FontAsset font;

        static StoryDirector Story => StoryDirector.Instance;

        int Next
        {
            get
            {
                for (int i = 0; i < tapes.Length; i++)
                    if (!Story.HasFlag(tapes[i].flag)) return i;
                return tapes.Length;
            }
        }

        bool Carrying(int i) => Inventory.Instance != null && Inventory.Instance.Has(tapes[i].item);

        public override string Prompt
        {
            get
            {
                if (Story == null) return "";
                int next = Next;
                if (next < tapes.Length && Carrying(next)) return "Kassette einlegen";
                return next > 0 ? "Letzten Ausdruck lesen" : "Bandgerät";
            }
        }

        public override void Interact()
        {
            int next = Next;
            if (next < tapes.Length && Carrying(next))
            {
                var tape = tapes[next];
                Inventory.Instance.Remove(tape.item);
                AudioManager.PlayAt("tape", transform.position, 1f);
                Story.SetFlag(tape.flag);
                DocumentView.Show(tape.title, tape.body, font, true);
                GameEvents.Raise("use", tape.flag);
                return;
            }
            for (int i = next + 1; i < tapes.Length; i++)
                if (Carrying(i))
                {
                    HUD.Instance.Think("Das ist nicht die nächste Nacht. Davor fehlt noch eine.", 4f);
                    return;
                }
            if (next > 0) DocumentView.Show(tapes[next - 1].title, tapes[next - 1].body, font);
            else HUD.Instance.Think("Ein Bandgerät. Ohne Band.", 3f);
        }
    }
}
