using UnityEngine;

namespace Nachtschicht
{
    /// <summary>Die versteckte Kamera auf dem Schrank. Wer sie gefunden hat, kann sie abkleben.</summary>
    [RequireComponent(typeof(Collider))]
    public class CameraProp : Interactable
    {
        public GameObject tape;
        public GameObject led;

        Collider area;

        static bool Has(string flag) => StoryDirector.Instance != null && StoryDirector.Instance.HasFlag(flag);

        static bool Possible => Has("backupOpen") && !Has("cameraCovered");

        public override string Prompt => Possible ? "Kamera abkleben" : "";

        void Awake() => area = GetComponent<Collider>();

        void Update()
        {
            area.enabled = Possible;
            bool covered = Has("cameraCovered");
            tape.SetActive(covered);
            led.SetActive(!covered && !PowerController.Out);
        }

        public override void Interact()
        {
            if (!Possible) return;
            AudioManager.PlayAt("switch", transform.position, 0.5f);
            StoryDirector.Instance.SetFlag("cameraCovered");
            HUD.Instance.Think("Klebeband drüber. Jetzt wissen sie, dass ich es weiß.");
            GameEvents.Raise("cameraCovered");
        }
    }
}
