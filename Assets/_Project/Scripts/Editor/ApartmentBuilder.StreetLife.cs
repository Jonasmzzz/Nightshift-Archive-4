using System.Collections.Generic;
using UnityEngine;

namespace Nachtschicht.EditorTools
{
    /// <summary>Was sich draußen bewegt: schaltbare Fenster gegenüber, ein fahrendes Auto, flackernde Laternen.</summary>
    public static partial class ApartmentBuilder
    {
        const int LifeWindows = 16;
        const float LifeLane = 7.4f; // Fahrbahn zwischen den parkenden Autos und dem Gehweg gegenüber

        /// <summary>Dunkle Fenster gegenüber (x, Mitte, z, Breite), beim Häuserbau gesammelt.</summary>
        static readonly List<Vector4> outDark = new List<Vector4>();

        static void BuildStreetLife(Transform outside, List<Vector4> windows)
        {
            var root = Group("Leben", outside);

            // Nur was man vom Fenster aus gut sieht, ohne Erdgeschoss.
            var random = new System.Random(7);
            var near = windows.FindAll(w => Mathf.Abs(w.x) < 13f && w.y > Street + 3f);
            for (int i = near.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (near[i], near[j]) = (near[j], near[i]);
            }

            var warm = LifeMaterial("Aussen_Fenster_Warm", 0);
            var figure = LifeMaterial("Aussen_Fenster_Gestalt", 1);
            var television = LifeMaterial("Aussen_Fenster_TV", 2);

            var panes = new List<Renderer>();
            var glows = new List<Light>();
            for (int i = 0; i < Mathf.Min(LifeWindows, near.Count); i++)
            {
                var w = near[i];
                var pane = Quad("Licht gegenueber " + i, root, new Vector3(w.x, w.y, w.z + 0.19f),
                    new Vector2(w.w - 0.08f, 1.32f), warm).GetComponent<Renderer>();
                pane.enabled = false;
                panes.Add(pane);
                var glow = PointLight("Schein " + i, root, new Vector3(w.x, w.y, w.z - 0.35f), "#ffb468", 1.1f, 2.6f);
                glow.enabled = false;
                glows.Add(glow);
            }

            var car = Group("Auto unterwegs", root);
            var batch = new GeometryBatch();
            Car(batch, Mat("Aussen_Lack_Fahrt", "#20242c", 0.86f, metallic: 0.55f), 0, 0, false);
            var headlight = Mat("Aussen_Scheinwerfer", "#fff3d6", emission: new Color(5f, 4.4f, 3.2f));
            var taillight = Mat("Aussen_Schlusslicht", "#ff2a20", emission: new Color(3f, 0.15f, 0.1f));
            foreach (float side in new[] { -0.6f, 0.6f })
            {
                batch.Box(headlight, new Vector3(2.19f, Street + 0.6f, side), new Vector3(0.04f, 0.11f, 0.28f));
                batch.Box(taillight, new Vector3(-2.21f, Street + 0.72f, side), new Vector3(0.04f, 0.11f, 0.2f));
            }
            batch.Build(car);
            foreach (float side in new[] { -0.6f, 0.6f })
                SpotLight("Scheinwerfer", car, new Vector3(2.3f, Street + 0.65f, side), new Vector3(8, 90, 0),
                    "#fff0cf", 14f, 16f, 55f, false);
            car.localPosition = new Vector3(-46f, 0, LifeLane);

            var life = root.gameObject.AddComponent<StreetLife>();
            life.panes = panes.ToArray();
            life.glows = glows.ToArray();
            life.warm = warm;
            life.figure = figure;
            life.television = television;
            life.car = car;
            var lamps = new List<Light>();
            foreach (var light in outside.GetComponentsInChildren<Light>())
                if (light.name == "Laternenlicht") lamps.Add(light);
            life.lamps = lamps.ToArray();
        }

        /// <summary>Ein erleuchtetes Fenster: 0 Zimmerlampe, 1 mit jemandem davor, 2 Fernseher.</summary>
        static Material LifeMaterial(string name, int kind)
        {
            var material = Mat(name, "#ffffff", unlit: true);
            material.SetTexture("_BaseMap", Generated(name.ToLowerInvariant(), 160, 128, (u, v) =>
            {
                Color c;
                if (kind == 2)
                    c = Color.Lerp(new Color(0.03f, 0.04f, 0.08f), new Color(0.3f, 0.43f, 0.72f),
                        Mathf.Exp(-((u - 0.7f) * (u - 0.7f) * 4f + (v - 0.25f) * (v - 0.25f) * 5f)));
                else
                    c = Color.Lerp(new Color(0.24f, 0.13f, 0.06f), new Color(0.86f, 0.6f, 0.3f),
                        Mathf.Exp(-((u - 0.28f) * (u - 0.28f) * 3f + (v - 0.7f) * (v - 0.7f) * 4f)));

                // Vorhänge an den Seiten, mit Falten
                if (u < 0.14f || u > 0.87f) c *= 0.45f + 0.18f * Mathf.Sin(u * 160f);
                if (v < 0.22f && u > 0.45f) c *= 0.6f; // Möbel

                if (kind == 1)
                {
                    // Kopf und Schultern, unbeweglich, dem Betrachter zugewandt
                    float x = (u - 0.6f) * 1.25f;
                    bool head = x * x / (0.085f * 0.085f) + (v - 0.6f) * (v - 0.6f) / (0.12f * 0.12f) < 1;
                    bool body = v < 0.49f && Mathf.Abs(x) < 0.19f - Mathf.Max(0, v - 0.38f) * 0.9f;
                    bool neck = v >= 0.45f && v < 0.52f && Mathf.Abs(x) < 0.04f;
                    if (head || body || neck) c = new Color(0.025f, 0.018f, 0.015f);
                }
                c *= 0.93f + 0.14f * Mathf.PerlinNoise(u * 40f, v * 40f);
                c.a = 1;
                return c;
            }));
            return material;
        }
    }
}
