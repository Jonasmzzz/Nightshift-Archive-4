namespace Nachtschicht
{
    /// <summary>Das eigene Auto vor dem Haus und, in der Halle, der Ausgang zurück zum Auto.</summary>
    public class CarDoor : Interactable
    {
        public bool homeward;

        const string Key = "autoschluessel";

        static StoryDirector Story => StoryDirector.Instance;

        bool Ready => homeward || Story != null && Story.HasFlag("abfahrtBereit") && !Story.HasFlag("warInHalle");

        public override string Prompt => homeward ? "Zum Auto" : Ready ? "Einsteigen" : "Auto ansehen";

        public override void Interact()
        {
            if (homeward)
            {
                if (!Story.HasFlag(Pickup.Flag("festplatte"))) HUD.Instance.Think("Nicht ohne das, wofür ich gekommen bin.", 2.5f);
                else DriveSequence.Instance.Drive(true);
                return;
            }
            if (!Ready)
            {
                HUD.Instance.Think(Story.HasFlag("warInHalle")
                    ? "Genug gefahren. Ich muss rauf."
                    : "Mein Wagen. Wohin sollte ich mitten in der Schicht fahren?", 2.5f);
                return;
            }
            var bag = Inventory.Instance;
            if (!bag.Holding(Key))
            {
                HUD.Instance.Think($"Erst den Autoschlüssel in die Hand. Taste {bag.SlotOf(Key)}.", 3f);
                return;
            }
            AudioManager.PlayAt("door_lock", transform.position, 0.8f);
            DriveSequence.Instance.Drive(false);
        }
    }
}
