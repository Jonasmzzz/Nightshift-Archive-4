using UnityEngine;

namespace Nachtschicht
{
    /// <summary>Lebendiges Licht: Flamme und Schein zittern.</summary>
    public class Candle : MonoBehaviour
    {
        public Light glow;
        public Transform flame;
        public float speed = 7f, amount = 0.22f;

        float rest, seed;
        Vector3 size;

        void Awake()
        {
            rest = glow != null ? glow.intensity : 0;
            size = flame != null ? flame.localScale : Vector3.one;
            seed = Random.value * 100f;
        }

        void Update()
        {
            float n = Mathf.PerlinNoise(seed, Time.time * speed) - 0.5f;
            if (glow != null) glow.intensity = rest * (1f + n * 2f * amount);
            if (flame != null) flame.localScale = new Vector3(size.x, size.y * (1f + n * 0.7f), size.z);
        }
    }
}
