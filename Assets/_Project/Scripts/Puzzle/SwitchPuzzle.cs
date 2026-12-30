using UnityEngine;

namespace Nachtschicht
{
    /// <summary>Eine Schalttafel: die Hebel in der richtigen Reihenfolge umlegen, sonst fliegt alles zurück.</summary>
    public class SwitchPuzzle : CloseView
    {
        public string flag = "turmStrom";
        public Transform[] levers;
        [Tooltip("Reihenfolge als Hebelnummern.")]
        public int[] order;
        public Renderer lamp;
        public Material lampRed, lampGreen;

        bool[] down;
        float[] angle;
        int step;
        float resetAt;
        bool wrong;

        protected override bool Finished => Story != null && Story.HasFlag(flag);

        protected override string HelpText => "Hebel anklicken. Die Reihenfolge zählt.";

        protected override void Update()
        {
            if (down == null)
            {
                down = new bool[levers.Length];
                angle = new float[levers.Length];
            }
            if (resetAt > 0 && Time.time >= resetAt)
            {
                resetAt = 0;
                step = 0;
                System.Array.Clear(down, 0, down.Length);
                AudioManager.PlayAt("switch", transform.position, 0.9f);
            }
            for (int i = 0; i < levers.Length; i++)
            {
                angle[i] = Mathf.MoveTowards(angle[i], down[i] || Finished ? 100f : 0f, Time.deltaTime * 360f);
                levers[i].localRotation = Quaternion.Euler(-40f - angle[i], 0, 0); // oben schräg nach vorn, dann nach unten
            }
            lamp.sharedMaterial = Finished ? lampGreen : lampRed;
            base.Update();
        }

        protected override void Pressed(PuzzlePart part, Ray ray)
        {
            int i = int.Parse(part.id);
            if (Finished || resetAt > 0 || down[i]) return;
            down[i] = true;
            AudioManager.PlayAt("switch", levers[i].position, 1f);
            // Ob es falsch war, merkt man erst, wenn alle unten sind: sonst rät man Hebel für Hebel.
            if (order[step] != i) wrong = true;
            step++;
            if (step < order.Length) return;
            if (wrong)
            {
                wrong = false;
                AudioManager.PlayAt("generator", transform.position, 1f);
                HUD.Instance.Think("Er läuft an, hustet und säuft wieder ab. Falsche Reihenfolge.", 4f);
                resetAt = Time.time + 1.2f;
                return;
            }
            AudioManager.PlayAt("engine", transform.position, 1f);
            Story.SetFlag(flag);
            GameEvents.Raise("use", "notstrom");
            CloseSoon(1.5f);
        }
    }
}
