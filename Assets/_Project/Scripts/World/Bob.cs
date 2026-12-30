using UnityEngine;

namespace Nachtschicht
{
    /// <summary>Etwas, das auf dem Wasser schaukelt oder im Seegang pendelt: nur Neigung, die Stelle bleibt.</summary>
    public class Bob : MonoBehaviour
    {
        public Vector3 tilt = new Vector3(3f, 0, 4f);
        public float lift, speed = 0.9f;

        Vector3 origin;
        Quaternion rest;

        void Awake()
        {
            origin = transform.localPosition;
            rest = transform.localRotation;
        }

        void Update()
        {
            float a = Mathf.Sin(Time.time * speed), b = Mathf.Sin(Time.time * speed * 0.73f + 1.7f);
            transform.localRotation = rest * Quaternion.Euler(tilt.x * a, tilt.y * b, tilt.z * b);
            transform.localPosition = origin + Vector3.up * (lift * b);
        }
    }
}
