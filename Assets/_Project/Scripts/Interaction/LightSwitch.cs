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
            GameEvents.Raise("lightSwitch", isOn ? "on" : "off");
        }

        /// <summary>Schalten ohne Ton und Signal (Spielstand laden).</summary>
        public void Set(bool on)
        {
            isOn = on;
            Apply();
        }

        void Apply()
        {
            foreach (var l in lights)
                if (l != null) l.enabled = isOn;

            var block = new MaterialPropertyBlock();
            block.SetColor(Emission, isOn ? new Color(1.6f, 1.2f, 0.7f) : Color.black);
            foreach (var r in bulbs)
                if (r != null) r.SetPropertyBlock(block);
        }
    }
}
