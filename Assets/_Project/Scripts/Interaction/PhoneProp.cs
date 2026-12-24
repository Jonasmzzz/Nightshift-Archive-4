using UnityEngine;

namespace Nachtschicht
{
    /// <summary>Das Handy auf dem Schreibtisch. Verschwindet, solange man es in der Hand hat.</summary>
    public class PhoneProp : Interactable
    {
        public Renderer[] body;
        public Light screenGlow;

        public override string Prompt => GameState.PhoneOpen ? "" : "Handy nehmen";

        public override void Interact() => PhoneController.Instance.Open();

        void Update()
        {
            bool visible = !GameState.PhoneOpen;
            foreach (var r in body) r.enabled = visible;

            if (screenGlow == null) return;
            var phone = PhoneController.Instance;
            screenGlow.enabled = visible && phone != null && phone.UnreadCount > 0;
            screenGlow.intensity = 0.25f + Mathf.PingPong(Time.time, 0.6f) * 0.4f;
        }
    }
}
