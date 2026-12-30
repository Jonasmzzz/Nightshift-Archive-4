using UnityEngine;

namespace Nachtschicht
{
    /// <summary>
    /// Ladung, die im Seegang verrutscht (Ende 2): Ein Container schiebt sich zwischen zwei Stellen hin und
    /// her und gibt mal den einen, mal den anderen Durchgang frei. Er hält an, bevor er jemanden einklemmt.
    /// </summary>
    public class RollingCargo : MonoBehaviour
    {
        public Transform player;
        public Vector3 offset = new Vector3(4f, 0, 0);
        public float wait = 7f, move = 2.6f;
        [Tooltip("Halbe Größe der Kiste, für den Sicherheitsabstand.")]
        public Vector3 half = new Vector3(3f, 1.3f, 1.2f);

        Vector3 origin;
        float timer, amount;
        int direction = 1;

        void Awake() => origin = transform.position;

        void Update()
        {
            if (GameState.Blocked || GameState.Locked || GameState.Ended) return;
            if (timer < wait)
            {
                timer += Time.deltaTime;
                return;
            }
            float next = Mathf.Clamp01(amount + direction * Time.deltaTime / move);
            var at = origin + offset * Mathf.SmoothStep(0, 1, next);
            var d = player.position - at;
            // Steht man in ihrer Bahn, bleibt die Kiste stehen; daneben warten stört sie nicht.
            if (Mathf.Abs(d.y) < 3f && Mathf.Abs(d.x) < half.x + 0.7f && Mathf.Abs(d.z) < half.z + 0.15f) return;
            if (amount == 0 || amount == 1) AudioManager.PlayAt("creak", at, 1f);
            amount = next;
            transform.position = at;
            if (amount > 0 && amount < 1) return;
            direction = -direction;
            timer = 0;
            AudioManager.PlayAt("door_lock", at, 1f);
        }
    }
}
