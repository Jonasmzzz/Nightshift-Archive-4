using UnityEngine;

namespace Nachtschicht
{
    /// <summary>
    /// Regen, der mit dem Spieler wandert, hört unter Deck auf: die Kollision der Tropfen allein lässt
    /// durch dünne Decken manches durch.
    /// </summary>
    public class Shelter : MonoBehaviour
    {
        public Transform target;
        public ParticleSystem rain;
        public float floor = -10f;

        void Update()
        {
            bool open = target.position.y > floor;
            var emission = rain.emission;
            if (emission.enabled == open) return;
            emission.enabled = open;
            if (!open) rain.Clear();
        }
    }
}
