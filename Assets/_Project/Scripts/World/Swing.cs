using UnityEngine;

namespace Nachtschicht
{
    /// <summary>Pendel: schwingt, sobald das Flag gesetzt ist. Ohne Flag schwingt es immer (Lampe im Zug).</summary>
    public class Swing : MonoBehaviour
    {
        public string flag;
        public float angle = 8f, period = 2f;
        public bool tick;

        Quaternion rest;
        float phase;
        int beat;

        void Awake()
        {
            rest = transform.localRotation;
            phase = transform.position.x * 1.7f + transform.position.z;
        }

        void Update()
        {
            var story = StoryDirector.Instance;
            if (!string.IsNullOrEmpty(flag) && (story == null || !story.HasFlag(flag))) return;
            phase += Time.deltaTime * Mathf.PI * 2f / period;
            transform.localRotation = rest * Quaternion.Euler(0, 0, Mathf.Sin(phase) * angle);
            if (!tick) return;
            int now = Mathf.FloorToInt(phase / Mathf.PI);
            if (now != beat) AudioManager.PlayAt("click", transform.position, 0.35f);
            beat = now;
        }
    }
}
