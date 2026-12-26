namespace Nachtschicht
{
    /// <summary>Die Haustür unten. Während der Schicht bleibt man drin, erst im Finale geht es hinaus.</summary>
    public class HouseDoor : Interactable
    {
        public DoorSwing swing;

        public override string Prompt => swing.IsOpen ? "" : "Haustür öffnen";

        public override void Interact()
        {
            if (swing.IsOpen) return;
            var story = StoryDirector.Instance;
            if (story == null || !story.HasFlag("act4") && !story.HasFlag("fahrtStart"))
            {
                HUD.Instance.Think("Jetzt raus, mitten in der Schicht? Vexmoor zählt die Minuten.", 3f);
                return;
            }
            swing.Set(true);
            AudioManager.PlayAt("door_open", transform.position, 0.8f);
        }
    }
}
