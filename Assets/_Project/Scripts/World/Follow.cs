using UnityEngine;

namespace Nachtschicht
{
    /// <summary>Bleibt über der Spielfigur (Schneefall) oder in festem Abstand zu ihr.</summary>
    public class Follow : MonoBehaviour
    {
        public Transform target;
        public Vector3 offset;

        void LateUpdate() => transform.position = target.position + offset;
    }
}
