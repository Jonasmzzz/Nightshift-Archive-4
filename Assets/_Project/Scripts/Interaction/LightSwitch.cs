using UnityEngine;

namespace Nachtschicht
{
    public class LightSwitch : Interactable
    {
        public string lightName = "Licht";
        public Light[] lights;
        public Renderer[] bulbs;
        public bool isOn;

        static readonly int Emission = Shader.PropertyToID("_EmissionColor");

        public override string Prompt => isOn ? lightName + " ausschalten" : lightName + " einschalten";

        void Start() => Apply();

        public override void Interact()
        {
            isOn = !isOn;
            AudioManager.PlayAt("switch", transform.position);
            Apply();
            if (PowerController.Out) HUD.Instance.Think("Nichts. Kein Strom.", 1.8f);
            GameEvents.Raise("lightSwitch", isOn ? "on" : "off");
        }

        /// <summary>Schalten ohne Ton und Signal (Spielstand laden).</summary>
        public void Set(bool on)
        {
            isOn = on;
            Apply();
        }

        /// <summary>Nach Stromausfall oder -rückkehr neu anwenden.</summary>
        public void Refresh() => Apply();

        void Apply()
        {
            bool lit = isOn && !PowerController.Out;
            foreach (var l in lights)
                if (l != null) l.enabled = lit;

            var block = new MaterialPropertyBlock();
            block.SetColor(Emission, lit ? new Color(1.6f, 1.2f, 0.7f) : Color.black);
            foreach (var r in bulbs)
                if (r != null) r.SetPropertyBlock(block);
        }
    }
}
