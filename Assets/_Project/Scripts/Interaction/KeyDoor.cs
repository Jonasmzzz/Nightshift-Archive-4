namespace Nachtschicht
{
    /// <summary>Eine Tür, die erst mit dem Schlüssel in der Hand aufgeht. Danach steht sie offen.</summary>
    public class KeyDoor : Interactable
    {
        public DoorSwing swing;
        public string key = "schluessel";
        public string openedFlag = "hausmeisterOffen";

        bool synced;

        public override string Prompt
        {
            get
            {
                if (swing.IsOpen) return "";
                var bag = Inventory.Instance;
                return bag != null && bag.Holding(key) ? "Aufschließen" : "Tür Hausmeister";
            }
        }

        public override void Interact()
        {
            if (swing.IsOpen) return;
            var bag = Inventory.Instance;
            var story = StoryDirector.Instance;
            if (!bag.Has(key))
            {
                HUD.Instance.Think("Abgeschlossen. Darunter klebt ein alter Zettel: „Haustür nachts bitte zuziehen!“", 4f);
                return;
            }
            if (!bag.Holding(key))
            {
                HUD.Instance.Think($"Der Schlüssel steckt noch in meiner Tasche. Taste {bag.SlotOf(key)}.", 3f);
                return;
            }
            AudioManager.PlayAt("door_lock", transform.position);
            AudioManager.PlayAt("door_open", transform.position, 0.7f);
            swing.Set(true);
            story.SetFlag(openedFlag);
            GameEvents.Raise("roomOpened", "hausmeister");
        }

        void Update()
        {
            var story = StoryDirector.Instance;
            if (synced || story == null || !story.Running) return;
            synced = true;
            // Spielstand geladen: Was schon offen war, bleibt offen.
            if (story.HasFlag(openedFlag)) swing.Set(true, true);
        }
    }
}
