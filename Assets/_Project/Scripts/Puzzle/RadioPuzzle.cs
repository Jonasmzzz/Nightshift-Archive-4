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

        const float Low = 85f, High = 108f, Target = 87.4f;

        float frequency = 96.3f, locked87, lastMouse;
        bool tuning;

        protected override bool Finished => Story != null && Story.HasFlag(flag);

        protected override string HelpText => "Knopf oder Skala ziehen     Mausrad für Feinheiten";

        protected override void Update()
        {
            if (Finished && Active != this) frequency = Target;
            needle.localPosition = Vector3.Lerp(needleFrom, needleTo, Mathf.InverseLerp(Low, High, frequency));
            knob.localRotation = Quaternion.Euler(0, 0, -(frequency - Low) * 60f);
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
                Set(Mathf.Lerp(Low, High, Vector3.Dot(ray.GetPoint(distance) - from, span) / span.sqrMagnitude));
                return;
            }
            float x = Mouse.current.position.ReadValue().x;
            Set(frequency + (x - lastMouse) * 0.012f);
            lastMouse = x;
        }

        protected override void Released(PuzzlePart part) => tuning = false;

        void Set(float value) => frequency = Mathf.Clamp(value, Low, High);

        protected override void Tick(Mouse mouse)
        {
            if (Finished) return;
            float wheel = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(wheel) > 0.01f) Set(Mathf.Round(frequency * 10f + Mathf.Sign(wheel)) / 10f);
            if (KeyBinds.Down(KeyBinds.Bind.Left)) Set(Mathf.Round(frequency * 10f - 1) / 10f);
            if (KeyBinds.Down(KeyBinds.Bind.Right)) Set(Mathf.Round(frequency * 10f + 1) / 10f);

            float near = Mathf.Clamp01(1f - Mathf.Abs(frequency - Target) / 2.5f);
            var audio = AudioManager.Instance;
            audio.SetLoop("rauschen", 0.08f + 0.45f * (1f - near), 0.15f);
            audio.SetLoop("traeger", near * near * 0.55f, 0.15f);

            // Erst wenn der Sender eine Weile steht, reagiert der Spiegel.
            bool on = Mathf.Abs(frequency - Target) < 0.06f;
            locked87 = on && !tuning ? locked87 + Time.deltaTime : 0;
            if (locked87 < 0.9f) return;
            frequency = Target;
            AudioManager.PlayAt("coin", transform.position, 0.7f);
            Story.SetFlag(flag);
            GameEvents.Raise("use", "radio");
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
