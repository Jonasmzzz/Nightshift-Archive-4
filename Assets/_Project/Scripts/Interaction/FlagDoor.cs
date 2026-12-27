using UnityEngine;

namespace Nachtschicht
{
    /// <summary>
    /// Tür in Haus Waldruh. "free": geht einfach auf. Sonst braucht sie einen Gegenstand (dabeihaben reicht)
    /// oder wartet, bis jemand anderes ihr Flag setzt (Rätsel gelöst). Das Flag merkt sich, dass sie offen ist.
    /// </summary>
    public class FlagDoor : Interactable
    {
        public DoorSwing[] swings;
        public string openFlag;
        public bool free;
        public string item;
        public bool consume;
        public string prompt = "Öffnen";
        [TextArea] public string locked = "Abgeschlossen.";

        bool synced;

        bool IsOpen => swings[0].IsOpen;

        public override string Prompt => IsOpen ? "" : prompt;

        public override void Interact()
        {
            if (IsOpen) return;
            if (!free)
            {
                var bag = Inventory.Instance;
                if (string.IsNullOrEmpty(item) || bag == null || !bag.Has(item))
                {
                    AudioManager.PlayAt("door_lock", transform.position, 0.5f);
                    HUD.Instance.Think(locked, 4f);
                    return;
                }
                if (consume) bag.Remove(item);
            }
            Open(false);
            StoryDirector.Instance.SetFlag(openFlag);
            GameEvents.Raise("use", openFlag);
        }

        void Open(bool instant)
        {
            if (!instant) AudioManager.PlayAt("door_open", transform.position, 0.7f);
            foreach (var swing in swings) swing.Set(true, instant);
        }

        void Update()
        {
            var story = StoryDirector.Instance;
            if (story == null || !story.Running) return;
            // Beim ersten Mal (Spielstand geladen) steht sie sofort offen, später schwingt sie auf.
            if (!IsOpen && !string.IsNullOrEmpty(openFlag) && story.HasFlag(openFlag)) Open(!synced);
            synced = true;
        }
    }
}
