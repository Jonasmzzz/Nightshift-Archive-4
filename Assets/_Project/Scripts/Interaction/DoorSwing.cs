using UnityEngine;

namespace Nachtschicht
{
    /// <summary>Dreht einen Türflügel um seine Angel (das eigene Objekt sitzt auf der Angel).</summary>
    public class DoorSwing : MonoBehaviour
    {
        public float openAngle = 92f;
        [Tooltip("Kollision des Türblatts; während der Bewegung aus, damit niemand eingeklemmt wird.")]
        public Collider blocker;

        const float DegreesPerSecond = 140f;
        float current, target;

        public bool IsOpen { get; private set; }

        public void Set(bool open, bool instant = false)
        {
            IsOpen = open;
            target = open ? openAngle : 0;
            if (!instant) return;
            current = target;
            transform.localRotation = Quaternion.Euler(0, current, 0);
        }

        void Update()
        {
            if (Mathf.Approximately(current, target))
            {
                if (blocker != null) blocker.enabled = true;
                return;
            }
            if (blocker != null) blocker.enabled = false;
            current = Mathf.MoveTowards(current, target, DegreesPerSecond * Time.deltaTime);
            transform.localRotation = Quaternion.Euler(0, current, 0);
        }
    }
}
