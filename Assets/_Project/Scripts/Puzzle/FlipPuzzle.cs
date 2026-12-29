using UnityEngine;

namespace Nachtschicht
{
    /// <summary>Ein Foto in die Hand nehmen und umdrehen: die Rückseite trägt die Spur.</summary>
    public class FlipPuzzle : CloseView
    {
        public string id;
        public Transform card;
        public Vector3 lift;       // so weit kommt das Foto beim Ansehen nach vorn
        [TextArea] public string front, back;

        float angle, target, raised;
        Vector3 rest;

        protected override void Start()
        {
            rest = card.localPosition;
            base.Start();
        }

        protected override string HelpText => "Foto anklicken zum Umdrehen";

        protected override void Update()
        {
            raised = Mathf.MoveTowards(raised, Active == this ? 1 : 0, Time.deltaTime * 3f);
            card.localPosition = rest + lift * Mathf.SmoothStep(0, 1, raised);
            // Erst drehen, wenn es vom Rahmen weg ist.
            angle = Mathf.MoveTowards(angle, raised > 0.8f ? target : 0, Time.deltaTime * 420f);
            card.localRotation = Quaternion.Euler(0, angle, 0);
            base.Update();
        }

        protected override void Opened() => HUD.Instance.Think(front, 4f);

        protected override void Closed() => target = 0;

        protected override void Pressed(PuzzlePart part, Ray ray)
        {
            target = target == 0 ? 180 : 0;
            AudioManager.PlayAt("tap", card.position, 0.7f);
            if (target == 0) return;
            HUD.Instance.Think(back, 6f);
            GameEvents.Raise("inspect", id);
        }
    }
}
