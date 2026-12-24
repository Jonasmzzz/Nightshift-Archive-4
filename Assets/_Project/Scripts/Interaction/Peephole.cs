namespace Nachtschicht
{
    public class Peephole : Interactable
    {
        public override string Prompt => "Durch den Spion schauen";

        public override void Interact()
        {
            HUD.Instance.OpenPeephole();
            GameEvents.Raise("peephole");
        }
    }
}
