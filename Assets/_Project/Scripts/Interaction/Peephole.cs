namespace Nachtschicht
{
    public class Peephole : Interactable
    {
        public FrontDoor door;

        public override string Prompt => door != null && door.IsOpen ? "" : "Durch den Spion schauen";

        public override void Interact()
        {
            if (door != null && door.IsOpen) return;
            HUD.Instance.OpenPeephole();
            GameEvents.Raise("peephole");
        }
    }
}
