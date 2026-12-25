using UnityEngine;

namespace Nachtschicht
{
    /// <summary>
    /// Die Wohnungstür: von innen lässt sie sich abschließen, an der Klinke geht sie auf.
    /// Von draußen (Treppenhaus) öffnet und schließt man sie nur.
    /// </summary>
    public class FrontDoor : Interactable
    {
        public Transform lockKnob;
        public DoorSwing swing;
        public bool locked;

        /// <summary>Alles südlich davon ist das Treppenhaus.</summary>
        const float OutsideZ = -4.08f;

        public bool IsOpen => swing.IsOpen;

        static bool Outside => Camera.main != null && Camera.main.transform.position.z < OutsideZ;

        public override string Prompt => IsOpen ? "Tür schließen" : Outside ? "Tür öffnen"
            : locked ? "Tür aufschließen" : "Tür abschließen";

        /// <summary>Riegel setzen ohne Ton und Signal (Spielstand laden).</summary>
        public void Set(bool value)
        {
            locked = value;
            if (lockKnob != null) lockKnob.localRotation = Quaternion.Euler(0, 0, locked ? 90 : 0);
        }

        public override void Interact()
        {
            if (IsOpen || Outside)
            {
                ToggleOpen();
                return;
            }
            Set(!locked);
            AudioManager.PlayAt("door_lock", lockKnob.position);
            HUD.Instance.Think(locked ? "Abgeschlossen." : "Aufgeschlossen.", 1.5f);
            var story = StoryDirector.Instance;
            if (story != null) story.SetFlag("doorLocked", locked);
            GameEvents.Raise(locked ? "doorLocked" : "doorUnlocked");
        }

        public void ToggleOpen()
        {
            var story = StoryDirector.Instance;
            if (!IsOpen)
            {
                if (locked)
                {
                    HUD.Instance.Think("Abgeschlossen. Erst den Riegel zurück.", 2f);
                    return;
                }
                if (!Outside && story != null && story.HasFlag("visitor"))
                {
                    HUD.Instance.Think("Nein. Da steht jemand davor.", 2.5f);
                    return;
                }
            }
            swing.Set(!IsOpen);
            if (IsOpen) AudioManager.PlayAt("door_open", lockKnob.position, 0.35f);
            else AudioManager.PlayAt("door_lock", lockKnob.position, 0.6f);
            GameEvents.Raise(IsOpen ? "doorOpened" : "doorClosed");
        }
    }
}
