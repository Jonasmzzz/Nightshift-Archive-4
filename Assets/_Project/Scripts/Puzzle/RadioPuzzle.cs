using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Nachtschicht
{
    /// <summary>
    /// Das Funkradio: am Knopf drehen (ziehen, Mausrad oder links/rechts), bis das Rauschen klar wird.
    /// Auf 87,4 öffnet das Signal den Spiegel.
    /// </summary>
    public class RadioPuzzle : CloseView
    {
        public string flag = "spiegelOffen";
        public Transform needle, knob;
        public Vector3 needleFrom, needleTo;
        public TextMeshPro readout;
        public Renderer lamp;
        public Material lampOff, lampOn;

        public float low = 85f, high = 108f, target = 87.4f, start = 96.3f;
        [Tooltip("Meldet \"use:...\", sobald der Sender steht.")]
        public string signal = "radio";

        float frequency, locked87, lastMouse;
        bool tuning;

        protected override bool Finished => Story != null && Story.HasFlag(flag);

        protected override string HelpText => "Knopf oder Skala ziehen     Mausrad für Feinheiten";

        protected override void Start()
        {
            frequency = start;
            base.Start();
        }

        protected override void Update()
        {
            if (Finished && Active != this) frequency = target;
            needle.localPosition = Vector3.Lerp(needleFrom, needleTo, Mathf.InverseLerp(low, high, frequency));
            knob.localRotation = Quaternion.Euler(0, 0, -(frequency - low) * 60f);
            readout.text = (Mathf.Round(frequency * 10f) / 10f).ToString("0.0").Replace('.', ',');
            lamp.sharedMaterial = Finished ? lampOn : lampOff;
            base.Update();
        }

        protected override void Pressed(PuzzlePart part, Ray ray)
        {
            lastMouse = Mouse.current.position.ReadValue().x;
            if (part.id == "skala") Held(part, ray);
        }

        protected override void Held(PuzzlePart part, Ray ray)
        {
            if (Finished) return;
            tuning = true;
            if (part.id == "skala")
            {
                var parent = needle.parent;
                Vector3 from = parent.TransformPoint(needleFrom), to = parent.TransformPoint(needleTo);
                var plane = new Plane(parent.forward, from);
                if (!plane.Raycast(ray, out float distance)) return;
                var span = to - from;
                Set(Mathf.Lerp(low, high, Vector3.Dot(ray.GetPoint(distance) - from, span) / span.sqrMagnitude));
                return;
            }
            float x = Mouse.current.position.ReadValue().x;
            Set(frequency + (x - lastMouse) * 0.012f);
            lastMouse = x;
        }

        protected override void Released(PuzzlePart part) => tuning = false;

        float quietSince;

        void Set(float value)
        {
            // Es knackt, wenn man neu zu drehen anfängt, nicht bei jedem Rastschritt.
            if (Time.time > quietSince) AudioManager.PlayAt("funk", transform.position, 0.7f);
            quietSince = Time.time + 1.5f;
            frequency = Mathf.Clamp(value, low, high);
        }

        protected override void Tick(Mouse mouse)
        {
            if (Finished) return;
            float wheel = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(wheel) > 0.01f) Set(Mathf.Round(frequency * 10f + Mathf.Sign(wheel)) / 10f);
            if (KeyBinds.Down(KeyBinds.Bind.Left)) Set(Mathf.Round(frequency * 10f - 1) / 10f);
            if (KeyBinds.Down(KeyBinds.Bind.Right)) Set(Mathf.Round(frequency * 10f + 1) / 10f);

            float near = Mathf.Clamp01(1f - Mathf.Abs(frequency - target) / 2.5f);
            var audio = AudioManager.Instance;
            audio.SetLoop("rauschen", 0.08f + 0.45f * (1f - near), 0.15f);
            audio.SetLoop("traeger", near * near * 0.55f, 0.15f);

            // Erst wenn der Sender eine Weile steht, reagiert der Spiegel.
            bool on = Mathf.Abs(frequency - target) < 0.06f;
            locked87 = on && !tuning ? locked87 + Time.deltaTime : 0;
            if (locked87 < 0.9f) return;
            frequency = target;
            AudioManager.PlayAt("switch", transform.position, 0.7f);
            Story.SetFlag(flag);
            GameEvents.Raise("use", signal);
            CloseSoon(2f);
        }

        protected override void Closed()
        {
            tuning = false;
            var audio = AudioManager.Instance;
            if (audio == null) return;
            audio.SetLoop("rauschen", 0, 0.6f);
            audio.SetLoop("traeger", 0, 0.6f);
        }
    }
}
