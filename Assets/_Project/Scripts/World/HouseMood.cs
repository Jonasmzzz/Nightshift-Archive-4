using System;
using UnityEngine;

namespace Nachtschicht
{
    /// <summary>
    /// Jeder Schauplatz außerhalb der Wohnung hat sein eigenes Grundlicht und seinen eigenen Nebel. Die Orte
    /// liegen weit auseinander, gewählt wird nach der x-Stelle der Spielfigur.
    /// </summary>
    public class HouseMood : MonoBehaviour
    {
        [Serializable]
        public class Zone
        {
            public float minX, maxX;
            public Color sky, equator, ground, fog;
            public float fogDensity = 0.035f;
            [Tooltip("Nur an diesem Ort an (Mondlicht, Schnee).")]
            public GameObject extra;
        }

        public Transform player;
        public Camera view;
        public Zone[] zones;

        Color oldSky, oldEquator, oldGround, oldFog, oldBack;
        float oldDensity;
        int current = -1;

        void Start()
        {
            foreach (var zone in zones)
                if (zone.extra != null) zone.extra.SetActive(false);
        }

        void Update()
        {
            int now = -1;
            if (!GameState.InMenu)
                for (int i = 0; i < zones.Length; i++)
                    if (player.position.x >= zones[i].minX && player.position.x < zones[i].maxX) now = i;
            if (now == current) return;

            if (current < 0)
            {
                oldSky = RenderSettings.ambientSkyColor;
                oldEquator = RenderSettings.ambientEquatorColor;
                oldGround = RenderSettings.ambientGroundColor;
                oldFog = RenderSettings.fogColor;
                oldDensity = RenderSettings.fogDensity;
                if (view != null) oldBack = view.backgroundColor;
            }
            else if (zones[current].extra != null) zones[current].extra.SetActive(false);
            current = now;

            if (now < 0)
            {
                Apply(oldSky, oldEquator, oldGround, oldFog, oldDensity);
                if (view != null) view.backgroundColor = oldBack;
                return;
            }
            var z = zones[now];
            Apply(z.sky, z.equator, z.ground, z.fog, z.fogDensity);
            if (view != null) view.backgroundColor = z.fog;
            if (z.extra != null) z.extra.SetActive(true);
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
            if (current >= 0) Apply(oldSky, oldEquator, oldGround, oldFog, oldDensity);
        }
    }
}
