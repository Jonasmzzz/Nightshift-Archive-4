using UnityEngine;

namespace Nachtschicht
{
    /// <summary>Das Handy auf dem Schreibtisch. Verschwindet, solange man es in der Hand hat.</summary>
    public class PhoneProp : Interactable
    {
        public Renderer[] body;
        public Light screenGlow;
        [Tooltip("Leuchtet auf dem Schreibtisch, solange etwas Ungelesenes da ist.")]
        public GameObject lockScreen;
        public TMPro.TextMeshPro lockClock;

        public override string Prompt => GameState.PhoneOpen ? "" : "Handy nehmen";

        public override void Interact() => PhoneController.Instance.Open();

        void Update()
        {
            bool visible = !GameState.PhoneOpen;
            foreach (var r in body) r.enabled = visible;

            var phone = PhoneController.Instance;
            bool news = visible && phone != null && phone.UnreadCount > 0;
            if (lockScreen != null) lockScreen.SetActive(news);
            if (news && lockClock != null) lockClock.text = StoryDirector.Instance.TimeString;

            if (screenGlow == null) return;
            screenGlow.enabled = news;
            screenGlow.intensity = 0.1f + Mathf.PingPong(Time.time, 0.6f) * 0.25f;
        }
    }
}
