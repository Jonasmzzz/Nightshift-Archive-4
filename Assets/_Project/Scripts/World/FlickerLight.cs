using System.Collections;
using UnityEngine;

namespace Nachtschicht
{
    [RequireComponent(typeof(Light))]
    public class FlickerLight : MonoBehaviour
    {
        public string id;

        Light source;
        float baseIntensity;
        Coroutine routine;

        void Awake()
        {
            source = GetComponent<Light>();
            baseIntensity = source.intensity;
        }

        public void Flicker(float seconds)
        {
            if (routine != null) StopCoroutine(routine);
            routine = StartCoroutine(Run(seconds));
        }

        IEnumerator Run(float seconds)
        {
            for (float t = 0; t < seconds;)
            {
                if (GameSettings.CalmLight.On)
                {
                    // Schonend: nur ein weiches Schwanken, kein hartes Blitzen.
                    source.intensity = baseIntensity * (0.7f + 0.3f * Mathf.PerlinNoise(t * 3f, 0));
                    t += Time.deltaTime;
                    yield return null;
                    continue;
                }
                source.intensity = Random.value < 0.45f ? baseIntensity * Random.Range(0.02f, 0.3f) : baseIntensity;
                float step = Random.Range(0.03f, 0.12f);
                t += step;
                yield return new WaitForSeconds(step);
            }
            source.intensity = baseIntensity;
        }
    }
}
