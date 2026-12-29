using UnityEngine;

namespace Nachtschicht
{
    /// <summary>Ein anklickbares Teil in einer Nahansicht (Zeiger, Sockel, Taste ...).</summary>
    public class PuzzlePart : MonoBehaviour
    {
        public CloseView owner;
        public string id;
    }
}
