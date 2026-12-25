namespace Nachtschicht
{
    /// <summary>Sicherungskasten im Treppenhaus: holt den Strom zurück.</summary>
    public class FuseBox : Interactable
    {
        public override string Prompt => PowerController.Out ? "Sicherung reindrücken" : "Sicherungskasten ansehen";

        public override void Interact()
        {
            if (!PowerController.Out)
            {
                HUD.Instance.Think("Alle Sicherungen sind drin.", 2f);
                return;
            }
            AudioManager.PlayAt("switch", transform.position);
            StoryDirector.Instance.SetFlag("powerOut", false);
            GameEvents.Raise("fuse");
        }
    }
}
