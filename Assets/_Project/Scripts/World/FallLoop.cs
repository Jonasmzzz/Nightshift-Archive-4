using UnityEngine;

namespace Nachtschicht
{
    /// <summary>
    /// Der "Regen" vor dem Fenster in der nachgebauten Kabine: alle Tropfen fallen dieselbe Strecke und
    /// fangen gemeinsam wieder an. Genau das fällt auf.
    /// </summary>
    public class FallLoop : MonoBehaviour
    {
        public float height = 0.5f, seconds = 1.6f;

        Vector3[] start;

        void Awake()
        {
            start = new Vector3[transform.childCount];
            for (int i = 0; i < start.Length; i++) start[i] = transform.GetChild(i).localPosition;
        }

        void Update()
        {
            float drop = Mathf.Repeat(Time.time / seconds, 1f) * height;
            for (int i = 0; i < start.Length; i++)
                transform.GetChild(i).localPosition = start[i] + Vector3.down * drop;
        }
    }
}
