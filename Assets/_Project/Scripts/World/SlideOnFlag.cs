using UnityEngine;

namespace Nachtschicht
{
    /// <summary>Schiebt oder dreht sich, sobald ein Flag gesetzt ist (Lade, Klappe, Hebel).</summary>
    public class SlideOnFlag : MonoBehaviour
    {
        public string flag;
        public Vector3 offset, turn;
        public float seconds = 1.2f;

        Vector3 origin;
        Quaternion rest;
        float amount;
        bool synced;

        void Awake()
        {
            origin = transform.localPosition;
            rest = transform.localRotation;
        }

        void Update()
        {
            var story = StoryDirector.Instance;
            if (story == null || !story.Running) return;
            float target = story.HasFlag(flag) ? 1 : 0;
            // Beim Laden eines Spielstands steht es sofort richtig.
            amount = synced ? Mathf.MoveTowards(amount, target, Time.deltaTime / seconds) : target;
            synced = true;
            float k = Mathf.SmoothStep(0, 1, amount);
            transform.localPosition = origin + offset * k;
            transform.localRotation = rest * Quaternion.Euler(turn * k);
        }
    }
}
