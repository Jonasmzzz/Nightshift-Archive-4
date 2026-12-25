using UnityEngine;

namespace Nachtschicht
{
    /// <summary>
    /// Treppenhauslicht mit Zeitschalter: brennt eine Weile, flackert kurz und geht mit einem Klacken aus.
    /// Schimmert auch unter der Wohnungstür durch.
    /// </summary>
    public class StairLight : MonoBehaviour
    {
        public static StairLight Instance { get; private set; }

        public Light[] lights;
        public Renderer[] lamps;
        public Light doorShimmer;
        public Renderer doorGap;
        public float seconds = 45f;

        static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        float left;
        bool lit;

        void Awake()
        {
            Instance = this;
            Apply(false);
        }

        public void Press()
        {
            if (left <= 0) AudioManager.PlayAt("switch", doorGap.transform.position, 0.8f);
            left = seconds;
            Apply(true);
        }

        public void Off()
        {
            if (left <= 0) return;
            left = 0;
            Apply(false);
            AudioManager.Play("switch", 0.6f, 0.6f);
        }

        void Update()
        {
            if (left <= 0) return;
            if (left - Time.deltaTime <= 0)
            {
                Off();
                return;
            }
            left -= Time.deltaTime;
            bool on = left > 3f || Mathf.PerlinNoise(Time.time * 14f, 0.3f) > 0.34f;
            if (on != lit) Apply(on);
        }

        void Apply(bool on)
        {
            lit = on;
            foreach (var l in lights) l.enabled = on;
            var block = new MaterialPropertyBlock();
            block.SetColor(Emission, on ? new Color(2.2f, 1.6f, 0.9f) : Color.black);
            foreach (var r in lamps) r.SetPropertyBlock(block);

            var gap = new MaterialPropertyBlock();
            gap.SetColor(Emission, on ? new Color(1.3f, 0.85f, 0.4f) : new Color(0.05f, 0.06f, 0.08f));
            doorGap.SetPropertyBlock(gap);
            doorShimmer.intensity = on ? 0.55f : 0.07f;
        }
    }
}
