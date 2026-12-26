namespace Nachtschicht
{
    public class Peephole : Interactable
    {
        public FrontDoor door;

        public override string Prompt => door != null && door.IsOpen ? "" : "Durch den Spion schauen";

        public override void Interact()
        {
            if (door != null && door.IsOpen) return;
            if (GameState.Overlay) return;
            // Das Signal erst, wenn man wirklich hindurchsieht.
            HUD.Instance.OpenPeephole(transform, () => GameEvents.Raise("peephole"));
        }
    }
}
