using UnityEngine;

namespace Nachtschicht
{
    /// <summary>Im Haus Waldruh ein anderes Grundlicht als in der Wohnung: wärmer und dunkler.</summary>
    public class HouseMood : MonoBehaviour
    {
        public Transform player;
        public Color sky, equator, ground, fog;
        public float fogDensity = 0.035f;

        Color oldSky, oldEquator, oldGround, oldFog;
        float oldDensity;
        bool inside;

        void Update()
        {
            bool now = player.position.x > 700f && !GameState.InMenu;
            if (now == inside) return;
            inside = now;
            if (now)
            {
                oldSky = RenderSettings.ambientSkyColor;
                oldEquator = RenderSettings.ambientEquatorColor;
                oldGround = RenderSettings.ambientGroundColor;
                oldFog = RenderSettings.fogColor;
                oldDensity = RenderSettings.fogDensity;
                Apply(sky, equator, ground, fog, fogDensity);
            }
            else Apply(oldSky, oldEquator, oldGround, oldFog, oldDensity);
        }

        static void Apply(Color sky, Color equator, Color ground, Color fog, float density)
        {
            RenderSettings.ambientSkyColor = sky;
            RenderSettings.ambientEquatorColor = equator;
            RenderSettings.ambientGroundColor = ground;
            RenderSettings.fogColor = fog;
            RenderSettings.fogDensity = density;
        }

        void OnDestroy()
        {
            if (inside) Apply(oldSky, oldEquator, oldGround, oldFog, oldDensity);
        }
    }
}
