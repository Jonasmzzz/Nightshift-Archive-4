namespace Nachtschicht
{
    public class PcStation : Interactable
    {
        public SeatController seat;

        public override string Prompt => "An PC setzen";

        public override void Interact() => seat.Sit();
    }
}
