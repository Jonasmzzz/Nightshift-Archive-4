using UnityEngine;

namespace Nachtschicht
{
    /// <summary>Ein Handrad an der Leitung; zusammen mit den anderen verwaltet von ValveSet.</summary>
    public class Valve : Interactable
    {
        public ValveSet set;
        public Transform wheel;
        public string prompt = "Ventil schließen";

        float turned;

        public bool Closed { get; set; }

        public override string Prompt => set.Done || Closed ? "" : prompt;

        public override void Interact() => set.Turn(this);

        void Update()
        {
            turned = Mathf.MoveTowards(turned, Closed || set.Done ? 540f : 0f, Time.deltaTime * 600f);
            wheel.localRotation = Quaternion.Euler(0, 0, turned);
        }
    }
}
