using UnityEngine;

namespace Nachtschicht
{
    /// <summary>Die Taschenlampe aus dem Kofferraum: leuchtet am Haus Waldruh von selbst, sobald man sie hat.</summary>
    public class Flashlight : MonoBehaviour
    {
        public Light beam;

        void Update()
        {
            var bag = Inventory.Instance;
            // Alles jenseits von x = 700 gehört zum Haus Waldruh.
            beam.enabled = bag != null && bag.Has("taschenlampe") && transform.position.x > 700f && !GameState.Driving;
        }
    }
}
