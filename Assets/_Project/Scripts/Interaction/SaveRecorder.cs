namespace Nachtschicht
{
    /// <summary>Alter Kassettenrekorder in Haus Waldruh: hier wird gespeichert.</summary>
    public class SaveRecorder : Interactable
    {
        public override string Prompt => "Speichern";

        public override void Interact()
        {
            if (Cleaner.Instance != null && Cleaner.Instance.Alarmed)
            {
                HUD.Instance.Think("Nicht jetzt. Er ist zu nah.", 3f);
                return;
            }
            AudioManager.PlayAt("switch", transform.position);
            SaveGame.Instance.Save();
            HUD.Instance.ShowSaved();
            // Das Klacken der Taste hört man auch nebenan.
            GameEvents.Raise("use", "speichern");
        }
    }
}
