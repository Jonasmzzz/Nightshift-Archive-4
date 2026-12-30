using TMPro;
using UnityEngine;

namespace Nachtschicht
{
    /// <summary>Das Tastenschloss an der Regie: drei Ziffern.</summary>
    public class KeypadPuzzle : CloseView
    {
        public string flag = "regieOffen";
        public string solution = "187";
        public TextMeshPro display;
        public Renderer lamp;
        public Material lampRed, lampGreen;

        string typed = "";
        float clearAt;

        protected override bool Finished => Story != null && Story.HasFlag(flag);

        protected override string HelpText => "Ziffern anklicken";

        protected override void Update()
        {
            if (clearAt > 0 && Time.time >= clearAt)
            {
                typed = "";
                clearAt = 0;
            }
            string shown = Finished ? solution : typed;
            display.text = shown.PadRight(solution.Length, '-');
            lamp.sharedMaterial = Finished ? lampGreen : lampRed;
            base.Update();
        }

        protected override void Pressed(PuzzlePart part, Ray ray)
        {
            if (clearAt > 0 || Finished) return;
            AudioManager.PlayAt("key", part.transform.position, 0.8f);
            if (part.id == "C")
            {
                typed = "";
                return;
            }
            typed += part.id;
            if (typed.Length < solution.Length) return;
            if (typed != solution)
            {
                AudioManager.PlayAt("error", part.transform.position, 0.8f);
                clearAt = Time.time + 0.7f;
                return;
            }
            AudioManager.PlayAt("door_lock", part.transform.position, 0.8f);
            Story.SetFlag(flag);
            GameEvents.Raise("use", "zahlenschloss");
            CloseSoon(1.1f);
        }
    }
}
