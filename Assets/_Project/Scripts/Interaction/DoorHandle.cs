namespace Nachtschicht
{
    /// <summary>Die Klinke der Wohnungstür: öffnen und schließen.</summary>
    public class DoorHandle : Interactable
    {
        public FrontDoor door;

        public override string Prompt => door.IsOpen ? "Tür schließen" : "Tür öffnen";

        public override void Interact() => door.ToggleOpen();
    }
}
