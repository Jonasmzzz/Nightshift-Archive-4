using UnityEngine;

namespace Nachtschicht
{
    /// <summary>Dreht sich gleichmäßig: der Strahl des Leuchtturms.</summary>
    public class Spin : MonoBehaviour
    {
        public float degreesPerSecond = 40f;

        void Update() => transform.Rotate(0, degreesPerSecond * Time.deltaTime, 0, Space.World);
    }
}
