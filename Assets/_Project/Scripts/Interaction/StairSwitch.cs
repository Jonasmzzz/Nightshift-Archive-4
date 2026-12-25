namespace Nachtschicht
{
    /// <summary>Der Taster mit dem orangen Glimmlämpchen.</summary>
    public class StairSwitch : Interactable
    {
        public override string Prompt => "Treppenhauslicht";

        public override void Interact() => StairLight.Instance.Press();
    }
}
