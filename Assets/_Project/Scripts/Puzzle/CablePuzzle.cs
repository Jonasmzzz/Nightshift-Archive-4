using System;
using UnityEngine;

namespace Nachtschicht
{
    /// <summary>Ein Verteiler am Mast: genau ein Kabel darf durch. Jeder falsche Schnitt holt sie näher heran.</summary>
    public class CablePuzzle : CloseView
    {
        public string flag;
        public string solution;
        public GameObject[] whole, cut;
        public string[] colors;

        protected override bool Finished => Story != null && Story.HasFlag(flag);

        protected override string HelpText => "Welches Kabel? Anklicken zum Durchtrennen.";

        protected override void Update()
        {
            int right = Array.IndexOf(colors, solution);
            bool done = Finished;
            if (whole[right].activeSelf == done)
            {
                whole[right].SetActive(!done);
                cut[right].SetActive(done);
            }
            base.Update();
        }

        protected override void Pressed(PuzzlePart part, Ray ray)
        {
            if (Finished) return;
            int i = Array.IndexOf(colors, part.id);
            if (!whole[i].activeSelf) return;
            AudioManager.PlayAt("switch", part.transform.position, 1f);
            if (part.id != solution)
            {
                AudioManager.PlayAt("switch", part.transform.position, 0.6f);
                HUD.Instance.Think("Falsches Kabel. Unten hat sie es gehört.", 3f);
                if (Pursuer.Instance != null) Pursuer.Instance.Boost(3.5f);
                return;
            }
            Story.SetFlag(flag);
            GameEvents.Raise("use", flag);
            CloseSoon(0.8f);
        }
    }
}
