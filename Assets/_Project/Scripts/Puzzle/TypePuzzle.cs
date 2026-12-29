using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Nachtschicht
{
    /// <summary>Die letzte Tastatur: Was man auch drückt, es schreibt nur diese Sätze.</summary>
    public class TypePuzzle : CloseView
    {
        public string flag = "turmEnde";
        public string condition = "studioZu";
        public string[] lines = { "platz 4", "vor dir" };
        public TextMeshPro screen;

        int line, letters;
        float since = -1;

        protected override bool Finished => Story != null && Story.HasFlag(flag);

        protected override bool CapturesKeys => true;

        protected override string HelpText => "Tippen";

        protected override void Update()
        {
            if (screen != null)
            {
                bool on = Story != null && Story.HasFlag(condition);
                if (on && since < 0) since = Time.time;
                // Das Gebot klettert, solange der Sender läuft.
                int bid = 4900 + Mathf.Min(100, (int)((Time.time - since) * 3f) * 5);
                var text = $"{Loc.T("DEIN GEBOT")}: {bid / 1000}.{bid % 1000:000}\n\n";
                for (int i = 0; i <= line && i < lines.Length; i++)
                {
                    var full = Loc.T(lines[i]);
                    int shown = i < line ? full.Length : Mathf.Min(letters, full.Length);
                    text += "> " + full.Substring(0, shown) + (i == line && Time.time % 1f < 0.5f ? "_" : "") + "\n";
                }
                screen.text = on ? text : "";
            }
            base.Update();
        }

        protected override void Tick(Mouse mouse)
        {
            var keys = Keyboard.current;
            if (Finished || keys == null || line >= lines.Length || !keys.anyKey.wasPressedThisFrame) return;
            if (keys.escapeKey.wasPressedThisFrame) return;
            letters++;
            AudioManager.PlayAt("key", transform.position, 0.9f);
            if (letters < Loc.T(lines[line]).Length) return;
            AudioManager.Play("notify", 0.8f);
            line++;
            letters = 0;
            if (line < lines.Length) return;
            Story.SetFlag(flag);
            GameEvents.Raise("use", flag);
            CloseSoon(2.5f);
        }
    }
}
