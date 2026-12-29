using UnityEngine;

namespace Nachtschicht
{
    /// <summary>Kurzes Aufblitzen über Dingen, die man mitnehmen kann, damit man sie im Dunkeln findet.</summary>
    public class Glint : MonoBehaviour
    {
        public float every = 2.4f, size = 0.07f;

        void LateUpdate()
        {
            var cam = Camera.main;
            if (cam == null) return;
            float t = Mathf.Repeat(Time.time + transform.position.x, every);
            float k = t < 0.6f ? Mathf.Sin(t / 0.6f * Mathf.PI) : 0;
            transform.localScale = Vector3.one * (size * k);
            transform.rotation = cam.transform.rotation * Quaternion.Euler(0, 0, t * 160f);
        }
    }
}
