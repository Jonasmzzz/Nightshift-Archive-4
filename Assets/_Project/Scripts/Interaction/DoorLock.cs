namespace Nachtschicht
{
    /// <summary>Der Drehknauf über der Klinke: schließt die Wohnungstür ab und wieder auf.</summary>
    public class DoorLock : Interactable
    {
        public FrontDoor door;

        public override string Prompt => door.IsOpen ? "Tür schließen" : door.locked ? "Tür aufschließen" : "Tür abschließen";

        public override void Interact()
        {
            if (door.IsOpen) door.ToggleOpen();
            else door.ToggleLock();
        }
    }
}
