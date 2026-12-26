using UnityEngine;

namespace Nachtschicht
{
    /// <summary>Staub, den man nur im Lichtkegel sieht: verschwindet, sobald das Licht aus ist.</summary>
    public class DustMotes : MonoBehaviour
    {
        public Light source;

        ParticleSystemRenderer motes;

        void Awake() => motes = GetComponent<ParticleSystemRenderer>();

        void LateUpdate() => motes.enabled = source != null && source.isActiveAndEnabled && source.intensity > 0.3f;
    }
}
