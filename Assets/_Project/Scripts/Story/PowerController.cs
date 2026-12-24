using UnityEngine;

namespace Nachtschicht
{
    /// <summary>
    /// Stromausfall in der Wohnung, gesteuert über das Flag "powerOut": Lampen, Monitor und Lüfter gehen aus.
    /// Weil es nur ein Flag ist, stimmt der Zustand auch nach dem Laden.
    /// </summary>
    public class PowerController : MonoBehaviour
    {
        [Tooltip("Lichter ohne Schalter, die am Netz hängen (Monitor).")]
        public Light[] mainsLights;

        bool off;

        public static bool Out => StoryDirector.Instance != null && StoryDirector.Instance.HasFlag("powerOut");

        void Start() => StoryDirector.Instance.FlagsChanged += Apply;

        void Apply()
        {
            if (Out == off) return;
            off = Out;

            foreach (var light in mainsLights)
                if (light != null) light.enabled = !off;
            foreach (var s in FindObjectsByType<LightSwitch>()) s.Refresh();

            if (off) DesktopOS.Instance.PowerOff();
            else DesktopOS.Instance.PowerOn();
            AudioManager.Instance.SetLoop("fan", off ? 0f : 0.3f, off ? 0.4f : 2f);
            if (off) AudioManager.Play("switch", 0.9f, 0.55f);
        }
    }
}
