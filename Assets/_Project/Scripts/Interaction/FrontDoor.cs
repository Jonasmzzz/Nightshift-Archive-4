using UnityEngine;

namespace Nachtschicht
{
    public class FrontDoor : Interactable
    {
        public Transform lockKnob;
        public bool locked;

        public override string Prompt => locked ? "Tür aufschließen" : "Tür abschließen";

        /// <summary>Riegel setzen ohne Ton und Signal (Spielstand laden).</summary>
        public void Set(bool value)
        {
            locked = value;
            if (lockKnob != null) lockKnob.localRotation = Quaternion.Euler(0, 0, locked ? 90 : 0);
        }

        public override void Interact()
        {
            Set(!locked);
            AudioManager.PlayAt("door_lock", transform.position);
            HUD.Instance.Think(locked ? "Abgeschlossen." : "Aufgeschlossen.", 1.5f);
            var story = StoryDirector.Instance;
            if (story != null) story.SetFlag("doorLocked", locked);
            GameEvents.Raise(locked ? "doorLocked" : "doorUnlocked");
        }
    }
}
