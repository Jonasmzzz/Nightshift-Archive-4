using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Nachtschicht.EditorTools
{
    /// <summary>Die Geräte auf dem Schreibtisch: Monitor, Tastatur, Maus und Handy.</summary>
    public static partial class ApartmentBuilder
    {
        const float DeskTop = 0.755f;

        // ---- Monitor ----

        /// <summary>
        /// Die Bildfläche (das Canvas) liegt bei ScreenCenter.z - 0.001 und misst 0.72 x 0.405. Alles, was davor
        /// steht, muss außerhalb davon bleiben.
        /// </summary>
        static void BuildMonitor(Transform station)
        {
            var at = ScreenCenter;
            var glossy = Mat("Monitor_Glas", "#05060a", 0.9f);
            var frame = Mat("Monitor_Rahmen", "#15171c", 0.5f, metallic: 0.3f);

            var body = Box("Monitor", station, at + new Vector3(0, -0.008f, 0.019f), new Vector3(0.736f, 0.44f, 0.02f), black, true, 0.008f);
            body.GetComponent<BoxCollider>().size = new Vector3(0.744f, 0.45f, 0.03f);
            Box("Glas", station, at + new Vector3(0, 0, 0.007f), new Vector3(0.724f, 0.409f, 0.004f), glossy, false, 0.001f);

            // Schmaler Rahmen rundum, unten ein Kinn: so liegt das Bild sichtbar vertieft.
            Box("Rahmen oben", station, at + new Vector3(0, 0.208f, 0.006f), new Vector3(0.736f, 0.01f, 0.012f), frame, false, 0.003f);
            Box("Rahmen links", station, at + new Vector3(-0.3645f, -0.001f, 0.006f), new Vector3(0.008f, 0.41f, 0.012f), frame, false, 0.003f);
            Box("Rahmen rechts", station, at + new Vector3(0.3645f, -0.001f, 0.006f), new Vector3(0.008f, 0.41f, 0.012f), frame, false, 0.003f);
            Box("Kinn", station, at + new Vector3(0, -0.2175f, 0.006f), new Vector3(0.736f, 0.029f, 0.012f), frame, false, 0.004f);

            Print(station, "Marke", "V E X M O O R", at + new Vector3(0, -0.2175f, -0.0004f), Quaternion.identity,
                0.085f, new Vector2(0.14f, 0.014f), "#9298a6");
            Box("Power", station, at + new Vector3(0.335f, -0.2175f, -0.0004f), new Vector3(0.007f, 0.003f, 0.001f), led, false, 0.0005f);
            for (int i = 0; i < 3; i++)
                Box("Knopf", station, at + new Vector3(0.24f + i * 0.022f, -0.2335f, 0.006f), new Vector3(0.011f, 0.004f, 0.007f), dark, false, 0.0015f);

            // Webcam obendrauf. Tobi hatte recht.
            var cam = at + new Vector3(0, 0.224f, 0.008f);
            var forward = Quaternion.Euler(-90, 0, 0);
            Box("Webcam", station, cam, new Vector3(0.072f, 0.024f, 0.026f), black, false, 0.009f);
            Box("Webcam Halter", station, cam + new Vector3(0, -0.012f, 0.014f), new Vector3(0.03f, 0.008f, 0.03f), dark, false, 0.002f);
            Rod("Linsenring", station, cam + new Vector3(0, 0, -0.012f), 0.0085f, 0.0026f, chrome).transform.rotation = forward;
            Rod("Linse", station, cam + new Vector3(0, 0, -0.0135f), 0.0058f, 0.002f, glossy).transform.rotation = forward;
            Rod("Lichtpunkt", station, cam + new Vector3(0.0018f, 0.0018f, -0.0155f), 0.0009f, 0.0002f, chrome).transform.rotation = forward;
            foreach (float x in new[] { -0.023f, 0.023f })
                Rod("Mikrofon", station, cam + new Vector3(x, 0, -0.0125f), 0.0018f, 0.001f, dark).transform.rotation = forward;

            // Rücken mit Wölbung, Halterplatte, Lüftungsschlitzen und Anschlüssen
            Box("Ruecken", station, at + new Vector3(0, -0.02f, 0.045f), new Vector3(0.48f, 0.28f, 0.034f), dark, false, 0.016f);
            Box("Halterplatte", station, at + new Vector3(0, -0.04f, 0.065f), new Vector3(0.11f, 0.11f, 0.007f), metal, false, 0.003f);
            foreach (float x in new[] { -0.04f, 0.04f })
            foreach (float y in new[] { -0.08f, 0f })
                Rod("Schraube", station, at + new Vector3(x, y, 0.069f), 0.0045f, 0.002f, chrome).transform.rotation = Quaternion.Euler(90, 0, 0);
            for (int i = 0; i < 12; i++)
                Box("Schlitz", station, at + new Vector3(-0.165f + i * 0.03f, 0.085f, 0.0625f), new Vector3(0.012f, 0.045f, 0.002f), black, false, 0.0008f);
            Box("Anschluesse", station, at + new Vector3(0.12f, -0.14f, 0.052f), new Vector3(0.14f, 0.024f, 0.024f), black, false, 0.003f);

            // Fuß: flache Platte, Säule und Gelenk
            Box("Hals", station, new Vector3(-0.3f, 0.868f, 1.992f), new Vector3(0.058f, 0.215f, 0.018f), metal, false, 0.008f);
            Box("Hals Rille", station, new Vector3(-0.3f, 0.86f, 1.982f), new Vector3(0.008f, 0.17f, 0.003f), dark, false, 0.001f);
            Rod("Gelenk", station, new Vector3(-0.255f, 0.975f, 1.985f), 0.017f, 0.09f, dark).transform.rotation = Quaternion.Euler(0, 0, 90);
            foreach (float x in new[] { -0.346f, -0.254f })
                Rod("Gelenkkappe", station, new Vector3(x, 0.975f, 1.985f), 0.012f, 0.002f, chrome).transform.rotation = Quaternion.Euler(0, 0, 90);
            Shape("Standfuss", station, new Vector3(-0.3f, DeskTop, 1.965f),
                MeshFactory.Slab(new Vector2(0.28f, 0.2f), new Vector2(0.272f, 0.192f), 0.009f, 0.035f, 0.002f), metal);
            Shape("Standfuss Gummi", station, new Vector3(-0.3f, DeskTop + 0.009f, 1.99f),
                MeshFactory.Slab(new Vector2(0.09f, 0.07f), new Vector2(0.086f, 0.066f), 0.0018f, 0.014f, 0.0005f), dark);
        }

        // ---- Tastatur ----

        struct Key
        {
            public string label;
            public float width, gap;
            public Key(string label, float width = 1, float gap = 0)
            {
                this.label = label;
                this.width = width;
                this.gap = gap;
            }
        }

        static Key[] Keys(string letters)
        {
            var keys = new List<Key>();
            foreach (char c in letters) keys.Add(new Key(c.ToString()));
            return keys.ToArray();
        }

        static Key[] Row(params object[] parts)
        {
            var row = new List<Key>();
            foreach (var part in parts)
                if (part is Key key) row.Add(key);
                else if (part is Key[] keys) row.AddRange(keys);
            return row.ToArray();
        }

        static void BuildKeyboard(Transform station)
        {
            var board = Group("Tastatur Gruppe", station);
            board.position = new Vector3(-0.34f, DeskTop + 0.008f, 1.575f);

            var shell = Mat("Tastatur_Gehaeuse", "#23262e", 0.55f, metallic: 0.55f);
            var deck = Mat("Tastatur_Bett", "#0b0c10", 0.2f);
            var cap = Mat("Tasten", "#30343e", 0.3f);
            var side = Mat("Tasten_Dunkel", "#1f2229", 0.3f);
            var accent = Mat("TastenAkzent", "#8a3b34", 0.35f);

            var body = Shape("Tastatur", board, board.position + new Vector3(0, -0.009f, 0),
                MeshFactory.Slab(new Vector2(0.448f, 0.2f), new Vector2(0.442f, 0.194f), 0.017f, 0.012f, 0.003f), shell);
            var collider = body.AddComponent<BoxCollider>();
            collider.center = new Vector3(0, 0.02f, 0);
            collider.size = new Vector3(0.46f, 0.05f, 0.21f);
            Shape("Tastenbett", board, board.position + new Vector3(0, 0.0072f, -0.002f),
                MeshFactory.Slab(new Vector2(0.43f, 0.18f), new Vector2(0.43f, 0.18f), 0.0012f, 0.006f, 0.0003f), deck);

            // Deutsche Belegung, Breiten in Tasteneinheiten
            var rows = new[]
            {
                Row(new Key("Esc"), new Key("F1", gap: 0.25f), new Key("F2"), new Key("F3"), new Key("F4"),
                    new Key("F5", gap: 0.25f), new Key("F6"), new Key("F7"), new Key("F8"),
                    new Key("F9", gap: 0.25f), new Key("F10"), new Key("F11"), new Key("F12"), new Key("Entf", gap: 0.25f)),
                Row(Keys("^1234567890ß´"), new Key("←", 2)),
                Row(new Key("Tab", 1.5f), Keys("QWERTZUIOPÜ+"), new Key("#", 1.5f)),
                Row(new Key("Feststell", 1.75f), Keys("ASDFGHJKLÖÄ"), new Key("Enter", 2.25f)),
                Row(new Key("Umschalt", 2.25f), Keys("YXCVBNM,.-"), new Key("Umschalt", 2.75f)),
                Row(new Key("Strg", 1.25f), new Key("Win", 1.25f), new Key("Alt", 1.25f), new Key("", 6.25f),
                    new Key("Alt Gr", 1.25f), new Key("Fn", 1.25f), new Key("Menü", 1.25f), new Key("Strg", 1.25f))
            };

            const float unit = 0.0283f, pitch = 0.0288f;
            for (int r = 0; r < rows.Length; r++)
            {
                float z = 0.074f - r * pitch - (r > 0 ? 0.004f : 0);
                float x = -unit * 7.5f;
                foreach (var key in rows[r])
                {
                    x += key.gap * unit;
                    float w = key.width * unit;
                    var size = new Vector2(w - 0.0036f, pitch - 0.0042f);
                    bool special = key.label == "Esc" || key.label == "Enter";
                    var material = special ? accent : key.width > 1 && key.label != "" || r == 0 ? side : cap;
                    var place = board.position + new Vector3(x + w * 0.5f, 0.0084f, z);
                    Shape("Taste", board, place,
                        MeshFactory.Slab(size, size - new Vector2(0.0046f, 0.0052f), 0.0092f, 0.0034f, 0.0008f), material);
                    if (key.label.Length > 0)
                        Print(board, "Beschriftung", key.label, place + new Vector3(0, 0.0095f, 0), Quaternion.Euler(90, 0, 0),
                            key.label.Length == 1 ? 0.11f : 0.058f, size - new Vector2(0.005f, 0.006f), "#d2d6e0");
                    x += w;
                }
            }
            foreach (float x in new[] { 0.172f, 0.188f })
                Box("Anzeige", board, board.position + new Vector3(x, 0.0085f, 0.0915f), new Vector3(0.006f, 0.0015f, 0.003f), led, false, 0.0006f);

            board.rotation = Quaternion.Euler(-3.5f, 0, 0); // hinten etwas höher
        }

        // ---- Maus ----

        static void BuildMouse(Transform station, Transform desk)
        {
            var pad = new Vector3(0.03f, DeskTop, 1.57f);
            Shape("Mauspad Naht", desk, pad, MeshFactory.Slab(new Vector2(0.25f, 0.22f), new Vector2(0.25f, 0.22f), 0.0032f, 0.016f, 0.001f), leather);
            Shape("Mauspad", desk, pad, MeshFactory.Slab(new Vector2(0.238f, 0.208f), new Vector2(0.238f, 0.208f), 0.0042f, 0.012f, 0.0006f),
                Mat("Mauspad_Stoff", "#15161a", 0.08f));

            var at = pad + new Vector3(0, 0.0045f, 0);
            var shell = Mat("Maus_Schale", "#262932", 0.55f);
            var mouse = Shape("Maus", station, at, MeshFactory.Mouse(), shell);
            var collider = mouse.AddComponent<BoxCollider>();
            collider.center = new Vector3(0, 0.02f, 0);
            collider.size = new Vector3(0.1f, 0.05f, 0.14f);

            Vector3 On(float t, float angle, float lift) => at + MeshFactory.MousePoint(t, angle) + Vector3.up * lift;

            // Fuge zwischen den Tasten und quer über den Rücken
            var split = new Vector3[16];
            for (int i = 0; i < split.Length; i++) split[i] = On(Mathf.Lerp(0.57f, 0.985f, i / 15f), Mathf.PI * 0.5f, 0.0001f);
            Shape("Tastenfuge", station, Vector3.zero, MeshFactory.Tube(split, 0.0008f, 6), black);
            var across = new Vector3[25];
            for (int i = 0; i < across.Length; i++) across[i] = On(0.57f, Mathf.Lerp(0.06f, 0.94f, i / 24f) * Mathf.PI, 0.0001f);
            Shape("Querfuge", station, Vector3.zero, MeshFactory.Tube(across, 0.0008f, 6), black);

            var wheel = On(0.74f, Mathf.PI * 0.5f, -0.0038f);
            var sideways = Quaternion.Euler(0, 0, 90);
            Box("Radschacht", station, wheel + new Vector3(0, 0.0025f, 0), new Vector3(0.012f, 0.0035f, 0.024f), black, false, 0.0012f);
            Rod("Mausrad", station, wheel + new Vector3(0.0038f, 0, 0), 0.0085f, 0.0076f, metal).transform.rotation = sideways;
            Rod("Radring", station, wheel + new Vector3(0.0008f, 0, 0), 0.0089f, 0.0016f, led).transform.rotation = sideways;

            foreach (float t in new[] { 0.44f, 0.6f })
                Box("Seitentaste", station, On(t, Mathf.PI * 0.87f, 0), new Vector3(0.004f, 0.0075f, 0.017f), metal, false, 0.0018f);
        }

        // ---- Handy ----

        static void BuildPhoneProp()
        {
            var phone = Group("Handy");
            var at = new Vector3(0.3f, DeskTop, 1.58f);
            phone.position = at;

            var frame = Mat("Handy_Rahmen", "#596070", 0.7f, metallic: 0.85f);
            var glass = Mat("HandyGlas", "#06080e", 0.93f);
            var size = new Vector2(0.077f, 0.159f);
            var body = Shape("Gehaeuse", phone, at,
                MeshFactory.Slab(size - new Vector2(0.001f, 0.001f), size - new Vector2(0.001f, 0.001f), 0.0088f, 0.012f, 0.0022f), frame);
            var collider = body.AddComponent<BoxCollider>();
            collider.center = new Vector3(0, 0.005f, 0);
            collider.size = new Vector3(0.12f, 0.06f, 0.2f);
            var screen = size - new Vector2(0.004f, 0.004f);
            Shape("Glas", phone, at + new Vector3(0, 0.0086f, 0), MeshFactory.Slab(screen, screen, 0.0008f, 0.0105f, 0.0003f), glass);

            Box("Hoermuschel", phone, at + new Vector3(0, 0.0093f, 0.0723f), new Vector3(0.015f, 0.0004f, 0.0016f), metal, false, 0.0002f);
            Rod("Frontkamera", phone, at + new Vector3(0.014f, 0.0092f, 0.0723f), 0.0019f, 0.0004f, black);
            Box("Einschalter", phone, at + new Vector3(0.0388f, 0.0046f, 0.028f), new Vector3(0.0018f, 0.0036f, 0.024f), frame, false, 0.0008f);
            foreach (float z in new[] { 0.046f, 0.018f })
                Box("Lauter", phone, at + new Vector3(-0.0388f, 0.0046f, z), new Vector3(0.0018f, 0.0036f, 0.022f), frame, false, 0.0008f);
            Box("Ladebuchse", phone, at + new Vector3(0, 0.0044f, -0.0793f), new Vector3(0.01f, 0.003f, 0.001f), black, false, 0.0004f);
            foreach (float x in new[] { -0.019f, -0.015f, -0.011f, 0.011f, 0.015f, 0.019f })
                Rod("Lautsprecherloch", phone, at + new Vector3(x, 0.0044f, -0.0788f), 0.0009f, 0.001f, black).transform.rotation =
                    Quaternion.Euler(-90, 0, 0);

            // Sperrbildschirm: leuchtet nur, wenn etwas Neues da ist.
            var locked = Group("Sperrbildschirm", phone);
            locked.position = at;
            var picture = Mat("Handy_Sperrbild", "#c8ccd8", unlit: true);
            picture.SetTexture("_BaseMap", UiArt.Wallpaper("handy"));
            var flat = Quaternion.Euler(90, 0, 0);
            Quad("Bild", locked, at + new Vector3(0, 0.00955f, -0.002f), new Vector2(0.066f, 0.139f), picture, flat);
            var clock = Print(locked, "Uhr", "00:00", at + new Vector3(0, 0.0098f, 0.038f), flat,
                0.22f, new Vector2(0.066f, 0.03f), "#ffffff");
            Quad("Karte", locked, at + new Vector3(0, 0.0097f, -0.012f), new Vector2(0.06f, 0.024f),
                Mat("Handy_Karte", "#141d30", unlit: true), flat);
            Print(locked, "Meldung", "Neue Nachricht", at + new Vector3(0, 0.0099f, -0.012f), flat,
                0.062f, new Vector2(0.056f, 0.012f), "#e8edf6");

            var prop = phone.gameObject.AddComponent<PhoneProp>();
            var renderers = new List<Renderer>();
            foreach (var r in phone.GetComponentsInChildren<Renderer>())
                if (!r.transform.IsChildOf(locked)) renderers.Add(r);
            prop.body = renderers.ToArray();
            prop.lockScreen = locked.gameObject;
            prop.lockClock = clock;
            prop.screenGlow = PointLight("Handy Licht", phone, at + new Vector3(0, 0.09f, 0), "#8fc4ff", 0.4f, 0.6f);
            prop.screenGlow.enabled = false;
            locked.gameObject.SetActive(false);
            phone.rotation = Quaternion.Euler(0, -9, 0);
        }

        // ---- Staub im Lampenlicht ----

        static void BuildDust(Light lamp)
        {
            string path = $"{MaterialDir}/Staub.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetTexture("_BaseMap", AssetDatabase.GetBuiltinExtraResource<Texture2D>("Default-Particle.psd"));
            material.SetColor("_BaseColor", new Color(1f, 0.82f, 0.62f, 1f));
            material.SetFloat("_Surface", 1);
            material.SetFloat("_Blend", 2); // addierend
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.One);
            material.SetFloat("_ZWrite", 0);
            material.SetOverrideTag("RenderType", "Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(material);

            var dust = new GameObject("Staub", typeof(ParticleSystem));
            dust.transform.position = lamp.transform.position + lamp.transform.forward * 0.3f;
            var particles = dust.GetComponent<ParticleSystem>();

            var main = particles.main;
            main.loop = true;
            main.prewarm = true;
            main.maxParticles = 140;
            main.startLifetime = new ParticleSystem.MinMaxCurve(8, 15);
            main.startSpeed = 0;
            main.startSize = new ParticleSystem.MinMaxCurve(0.006f, 0.012f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = particles.emission;
            emission.rateOverTime = 11;
            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(0.55f, 0.4f, 0.45f);
            var noise = particles.noise;
            noise.enabled = true;
            noise.strength = 0.012f;
            noise.frequency = 0.6f;
            noise.scrollSpeed = 0.05f;

            var fade = particles.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.25f), new GradientAlphaKey(1, 0.7f), new GradientAlphaKey(0, 1) });
            fade.color = gradient;

            var renderer = dust.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            dust.AddComponent<DustMotes>().source = lamp;
        }

        /// <summary>Aufgedruckte Schrift auf einem Gerät.</summary>
        static TextMeshPro Print(Transform parent, string name, string content, Vector3 position, Quaternion rotation,
            float size, Vector2 area, string color)
        {
            var text = new GameObject(name).AddComponent<TextMeshPro>();
            text.transform.SetParent(parent, true);
            text.transform.SetPositionAndRotation(position, rotation);
            text.rectTransform.sizeDelta = area;
            text.font = UiArt.Font;
            text.text = content;
            text.fontSize = size;
            text.color = UIFactory.Hex(color);
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            return text;
        }
    }
}
