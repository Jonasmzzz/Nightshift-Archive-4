using System.Collections;
using UnityEngine;

namespace Nachtschicht
{
    /// <summary>
    /// Draußen geht die Nacht weiter: Fenster gegenüber gehen an und aus, irgendwo läuft ein Fernseher,
    /// manchmal steht jemand hinter einer Scheibe, ein Auto fährt durch, eine Laterne flackert.
    /// </summary>
    public class StreetLife : MonoBehaviour
    {
        [Header("Fenster gegenüber")]
        public Renderer[] panes;
        public Light[] glows;          // gleiche Reihenfolge wie panes
        public Material warm, figure, television;

        [Header("Straße")]
        public Transform car;          // fährt in seiner x-Richtung
        public Light[] lamps;

        const int MaxLit = 4;
        const float Start = -46f, End = 46f;

        float windowAt, carAt, lampAt;
        bool[] lit;

        static bool Knocked => StoryDirector.Instance != null && StoryDirector.Instance.HasFlag("knocked");

        void Awake()
        {
            lit = new bool[panes.Length];
            for (int i = 0; i < panes.Length; i++) Set(i, null);
            if (car != null) car.gameObject.SetActive(false);
        }

        void Begin()
        {
            windowAt = Time.time + 4f;
            carAt = Time.time + Random.Range(15f, 30f);
            lampAt = Time.time + Random.Range(20f, 45f);
            // Die Straße ist schon vorher wach: ein, zwei Fenster brennen gleich.
            for (int i = 0; i < 2 && panes.Length > 0; i++) StartCoroutine(Window(Free(), 0));
        }

        void OnEnable() => Begin();

        void Set(int window, Material material)
        {
            panes[window].enabled = material != null;
            if (material != null) panes[window].sharedMaterial = material;
            glows[window].enabled = material != null;
        }

        int Free()
        {
            int pick = Random.Range(0, panes.Length);
            for (int i = 0; i < panes.Length; i++)
                if (!lit[(pick + i) % panes.Length]) return (pick + i) % panes.Length;
            return pick;
        }

        int Lit()
        {
            int count = 0;
            foreach (var on in lit)
                if (on) count++;
            return count;
        }

        /// <summary>Ein Fenster von "an" bis "aus". kind: 0 Lampe, 1 Fernseher, 2 jemand am Fenster.</summary>
        IEnumerator Window(int i, int kind)
        {
            if (lit[i]) yield break;
            lit[i] = true;
            var glow = glows[i];
            var colour = kind == 1 ? new Color(0.45f, 0.6f, 1f) : new Color(1f, 0.7f, 0.42f);
            glow.color = colour;
            glow.intensity = 1.1f;
            Set(i, kind == 1 ? television : warm);

            if (kind == 1)
            {
                for (float left = Random.Range(20f, 50f); left > 0;)
                {
                    float step = Random.Range(0.08f, 0.5f);
                    float shade = Random.Range(0.35f, 1f);
                    glow.intensity = shade * 1.3f;
                    var block = new MaterialPropertyBlock();
                    block.SetColor("_BaseColor", new Color(shade, shade, shade, 1));
                    panes[i].SetPropertyBlock(block);
                    left -= step;
                    yield return new WaitForSeconds(step);
                }
                panes[i].SetPropertyBlock(null);
            }
            else if (kind == 2)
            {
                // Erst ist nur Licht an. Dann steht da einer. Dann ist es dunkel.
                yield return new WaitForSeconds(Random.Range(5f, 9f));
                Set(i, figure);
                yield return new WaitForSeconds(Random.Range(7f, 14f));
            }
            else yield return new WaitForSeconds(Random.Range(14f, 55f));

            Set(i, null);
            lit[i] = false;
        }

        IEnumerator Drive()
        {
            bool back = Random.value < 0.5f;
            var position = car.localPosition;
            position.x = back ? End : Start;
            car.localPosition = position;
            car.localRotation = Quaternion.Euler(0, back ? 180 : 0, 0);
            car.gameObject.SetActive(true);
            if (AudioManager.Instance != null) AudioManager.Instance.PlayAtAnchor("car_pass", "window", 0.6f);

            // Nach dem Klopfen wird er manchmal langsam, genau vor dem Haus.
            bool slows = Knocked && Random.value < 0.35f;
            float travelled = 0, length = End - Start;
            while (travelled < length)
            {
                float x = back ? End - travelled : Start + travelled;
                float speed = 12f;
                if (slows) speed = Mathf.Lerp(1.6f, 12f, Mathf.Clamp01((Mathf.Abs(x) - 2f) / 12f));
                travelled += speed * Time.deltaTime;
                position.x = back ? End - travelled : Start + travelled;
                car.localPosition = position;
                yield return null;
            }
            car.gameObject.SetActive(false);
        }

        IEnumerator Flicker(Light lamp)
        {
            float intensity = lamp.intensity;
            for (float left = Random.Range(0.5f, 1.8f); left > 0;)
            {
                float step = Random.Range(0.04f, 0.14f);
                lamp.intensity = Random.value < 0.5f ? intensity * 0.05f : intensity;
                left -= step;
                yield return new WaitForSeconds(step);
            }
            lamp.intensity = intensity;
        }

        void Update()
        {
            if (panes.Length > 0 && Time.time >= windowAt)
            {
                windowAt = Time.time + Random.Range(7f, 20f);
                if (Lit() < MaxLit)
                {
                    float roll = Random.value;
                    StartCoroutine(Window(Free(), Knocked && roll < 0.18f ? 2 : roll < 0.4f ? 1 : 0));
                }
            }

            if (car != null && !car.gameObject.activeSelf && Time.time >= carAt)
            {
                carAt = Time.time + Random.Range(35f, 95f);
                // Nicht durch ihn hindurch, wenn er unten auf der Straße steht.
                if (Stalker.Instance == null || Stalker.Instance.Stage != 1) StartCoroutine(Drive());
            }

            if (lamps.Length > 0 && Time.time >= lampAt)
            {
                lampAt = Time.time + Random.Range(25f, 70f);
                StartCoroutine(Flicker(lamps[Random.Range(0, lamps.Length)]));
            }
        }
    }
}
