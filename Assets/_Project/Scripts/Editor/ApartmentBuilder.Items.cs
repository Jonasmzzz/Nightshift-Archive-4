using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace Nachtschicht.EditorTools
{
    /// <summary>
    /// Die Dinge, die man einstecken kann: ihre Modelle und die Bilder für die Leiste. Die Bilder werden aus
    /// denselben Modellen gerendert, die in der Welt liegen.
    /// </summary>
    public static partial class ApartmentBuilder
    {
        static Material ItemSteel => Mat("Item_Nickel", "#b9bcc2", 0.72f, metallic: 0.85f);
        static Material ItemBrass => Mat("Item_Messing", "#c99f4c", 0.68f, metallic: 0.85f);
        static Material ItemIron => Mat("Item_Eisen", "#55504a", 0.5f, metallic: 0.8f);
        static Material ItemPlastic => Mat("Item_Kunststoff", "#2b2e36", 0.55f);
        static Material ItemDeep => Mat("Item_Dunkel", "#0e0f13", 0.8f);
        static Material ItemCream => Mat("Item_Etikett", "#e6dcc2", 0.12f);
        static Material ItemWhite => Mat("Item_Weiss", "#e9e6de", 0.45f);
        static Material ItemRed => Mat("Item_Rot", "#a3332c", 0.5f);
        static Material ItemTape => Mat("Item_Magnetband", "#4a2c1c", 0.4f);

        static readonly Color Ink = new Color(0.09f, 0.07f, 0.1f);

        /// <summary>Beschriftung, die flach oben auf einem Gegenstand liegt.</summary>
        static void Stamp(Transform item, string text, Vector3 local, float size, Color color, float width, string font)
        {
            var label = Write(item, text, local, size, color, width, FontAsset(font));
            label.transform.rotation = item.rotation * Quaternion.Euler(90, 0, 0);
        }

        static void Ring(Transform item, string name, Vector3 local, float radius, float thickness, Material m)
        {
            var points = new Vector3[25];
            for (int i = 0; i < points.Length; i++)
            {
                float a = i / 24f * Mathf.PI * 2f;
                points[i] = item.TransformPoint(local + new Vector3(Mathf.Cos(a) * radius, 0, Mathf.Sin(a) * radius));
            }
            Shape(name, item, Vector3.zero, MeshFactory.Tube(points, thickness), m);
        }

        /// <summary>Kompaktkassette mit Fenster, Spulen, Schrauben und handbeschriftetem Etikett.</summary>
        static void CassetteModel(Transform t, string number, string stripe)
        {
            Part(t, "Huelle", new Vector3(0, 0.012f, 0), new Vector3(0.15f, 0.022f, 0.096f), ItemPlastic, 0.006f);
            Part(t, "Etikett", new Vector3(0, 0.0234f, 0.007f), new Vector3(0.134f, 0.0014f, 0.07f), ItemCream, 0.0006f);
            Part(t, "Streifen", new Vector3(0, 0.0243f, -0.022f), new Vector3(0.134f, 0.0006f, 0.008f),
                Mat("Item_Streifen_" + stripe.TrimStart('#'), stripe, 0.2f), 0.0002f);
            Part(t, "Fenster", new Vector3(0, 0.0244f, 0.001f), new Vector3(0.086f, 0.0008f, 0.029f), ItemDeep, 0.0004f);
            Part(t, "Band", new Vector3(0, 0.0249f, 0.001f), new Vector3(0.022f, 0.0005f, 0.019f), ItemTape, 0.0002f);
            foreach (float x in new[] { -0.027f, 0.027f })
            {
                Pin(t, "Spule", new Vector3(x, 0.0246f, 0.001f), 0.0115f, 0.0012f, ItemWhite);
                Pin(t, "Nabe", new Vector3(x, 0.0254f, 0.001f), 0.0056f, 0.0008f, ItemDeep);
                for (int k = 0; k < 3; k++)
                {
                    var spoke = Child(t, "Zahn", new Vector3(x, 0.0266f, 0.001f));
                    spoke.localRotation = Quaternion.Euler(0, k * 60, 0);
                    Part(spoke, "Zahn", Vector3.zero, new Vector3(0.0022f, 0.0008f, 0.0108f), ItemWhite, 0.0003f);
                }
            }
            Part(t, "Kopfseite", new Vector3(0, 0.012f, -0.049f), new Vector3(0.094f, 0.019f, 0.007f), ItemDeep, 0.002f);
            foreach (float x in new[] { -0.066f, 0.066f })
                foreach (float z in new[] { -0.04f, 0.041f })
                    Pin(t, "Schraube", new Vector3(x, 0.0226f, z), 0.0032f, 0.0022f, ItemSteel, default, 10);
            Stamp(t, number, new Vector3(0, 0.0248f, 0.0295f), 0.19f, Ink, 0.13f, "PermanentMarker-Regular");
        }

        /// <summary>Alter Bartschlüssel, flach liegend; mit "tag" hängt ein Messingschild mit Zahl daran.</summary>
        static void KeyModel(Transform t, Material m, string tag = null)
        {
            const float y = 0.0055f;
            Ring(t, "Reide", new Vector3(-0.038f, y, 0), 0.0195f, 0.0052f, m);
            Ring(t, "Reide innen", new Vector3(-0.038f, y, 0), 0.0075f, 0.0028f, m);
            Part(t, "Steg", new Vector3(-0.038f, y, 0), new Vector3(0.036f, 0.0045f, 0.0045f), m, 0.002f);
            Pin(t, "Schaft", new Vector3(-0.02f, y, 0), 0.0048f, 0.07f, m, new Vector3(0, 0, -90), 14);
            foreach (float x in new[] { -0.017f, -0.008f })
                Pin(t, "Bund", new Vector3(x, y, 0), 0.0075f, 0.004f, m, new Vector3(0, 0, -90), 14);
            Part(t, "Bart", new Vector3(0.04f, y, -0.0125f), new Vector3(0.013f, 0.0062f, 0.019f), m, 0.0015f);
            Part(t, "Bart", new Vector3(0.022f, y, -0.009f), new Vector3(0.0075f, 0.0062f, 0.012f), m, 0.0015f);
            if (tag == null) return;
            Ring(t, "Ring", new Vector3(-0.062f, 0.004f, 0.006f), 0.01f, 0.0018f, ItemSteel);
            Part(t, "Schild", new Vector3(-0.086f, 0.0035f, 0.012f), new Vector3(0.034f, 0.005f, 0.044f), ItemCream, 0.004f);
            Stamp(t, tag, new Vector3(-0.086f, 0.0064f, 0.012f), 0.26f, Ink, 0.04f, "SpecialElite-Regular");
        }

        /// <summary>Moderner flacher Schlüssel mit rotem Anhänger.</summary>
        static void HouseKeyModel(Transform t)
        {
            Pin(t, "Reide", new Vector3(-0.022f, 0.001f, 0), 0.017f, 0.0045f, ItemSteel);
            Pin(t, "Loch", new Vector3(-0.03f, 0.0052f, 0), 0.0045f, 0.0008f, ItemDeep, default, 12);
            Part(t, "Blatt", new Vector3(0.019f, 0.0032f, 0), new Vector3(0.052f, 0.0038f, 0.0095f), ItemSteel, 0.0012f);
            Part(t, "Rille", new Vector3(0.019f, 0.0052f, 0.0008f), new Vector3(0.044f, 0.0006f, 0.0018f), ItemIron, 0.0002f);
            float[] teeth = { 0.004f, 0.0065f, 0.0045f, 0.0075f };
            for (int i = 0; i < teeth.Length; i++)
                Part(t, "Zacke", new Vector3(0.008f + i * 0.0095f, 0.0032f, -0.0047f - teeth[i] * 0.5f),
                    new Vector3(0.0065f, 0.0036f, teeth[i]), ItemSteel, 0.001f);
            Ring(t, "Ring", new Vector3(-0.045f, 0.0035f, 0), 0.012f, 0.0018f, ItemSteel);
            Part(t, "Anhaenger", new Vector3(-0.076f, 0.004f, 0), new Vector3(0.044f, 0.006f, 0.024f), ItemRed, 0.006f);
            Stamp(t, "HM", new Vector3(-0.076f, 0.0073f, 0), 0.19f, ItemWhite.GetColor("_BaseColor"), 0.04f, "SpecialElite-Regular");
        }

        /// <summary>Wagenschlüssel: Griff mit zwei Knöpfen und gezacktem Bart.</summary>
        static void CarKeyModel(Transform t)
        {
            Part(t, "Kopf", new Vector3(-0.022f, 0.009f, 0), new Vector3(0.058f, 0.018f, 0.038f), ItemPlastic, 0.009f);
            Part(t, "Zierring", new Vector3(0.006f, 0.009f, 0), new Vector3(0.006f, 0.014f, 0.022f), ItemSteel, 0.002f);
            foreach (float x in new[] { -0.033f, -0.011f })
                Pin(t, "Knopf", new Vector3(x, 0.0172f, 0), 0.0078f, 0.0022f, ItemIron);
            Pin(t, "Leuchte", new Vector3(-0.022f, 0.0176f, 0.012f), 0.0022f, 0.0014f, ItemRed, default, 10);
            Part(t, "Bart", new Vector3(0.036f, 0.009f, 0), new Vector3(0.056f, 0.0042f, 0.0115f), ItemSteel, 0.0012f);
            for (int i = 0; i < 3; i++)
                Part(t, "Zacke", new Vector3(0.025f + i * 0.013f, 0.009f, -0.0072f), new Vector3(0.007f, 0.004f, 0.0045f), ItemSteel, 0.001f);
            Ring(t, "Ring", new Vector3(-0.062f, 0.008f, 0), 0.0125f, 0.0018f, ItemSteel);
        }

        static void FuseModel(Transform t)
        {
            Pin(t, "Keramik", new Vector3(-0.05f, 0, 0), 0.021f, 0.1f, ItemWhite, new Vector3(0, 0, -90));
            Pin(t, "Ring", new Vector3(-0.008f, 0, 0), 0.0232f, 0.016f, ItemRed, new Vector3(0, 0, -90));
            foreach (float x in new[] { -0.07f, 0.05f })
                Pin(t, "Kappe", new Vector3(x, 0, 0), 0.0185f, 0.02f, ItemBrass, new Vector3(0, 0, -90));
            foreach (float x in new[] { -0.078f, 0.07f })
                Pin(t, "Kontakt", new Vector3(x, 0, 0), 0.007f, 0.008f, ItemSteel, new Vector3(0, 0, -90), 12);
        }

        /// <summary>Die eigene kleine Kamera; die Linse zeigt nach +Z.</summary>
        static void CameraModel(Transform t)
        {
            Part(t, "Gehaeuse", Vector3.zero, new Vector3(0.078f, 0.056f, 0.046f), ItemPlastic, 0.01f);
            Part(t, "Griffleiste", new Vector3(-0.027f, -0.002f, 0.001f), new Vector3(0.02f, 0.052f, 0.05f), ItemDeep, 0.008f);
            Pin(t, "Fassung", new Vector3(0.012f, 0, 0.022f), 0.019f, 0.011f, ItemSteel, new Vector3(90, 0, 0));
            Pin(t, "Linse", new Vector3(0.012f, 0, 0.033f), 0.0135f, 0.003f, ItemDeep, new Vector3(90, 0, 0));
            Pin(t, "Glanz", new Vector3(0.017f, 0.005f, 0.0362f), 0.0024f, 0.0006f, ItemWhite, new Vector3(90, 0, 0), 10);
            Part(t, "Leuchte", new Vector3(-0.022f, 0.014f, 0.0265f), Vector3.one * 0.008f, Mat("KameraLed", "#ff3a28", unlit: true), 0.003f);
            Part(t, "Ausloeser", new Vector3(-0.018f, 0.031f, 0), new Vector3(0.016f, 0.007f, 0.016f), ItemRed, 0.003f);
            Part(t, "Fuss", new Vector3(0, -0.036f, 0), new Vector3(0.05f, 0.016f, 0.05f), ItemDeep, 0.006f);
        }

        static void DriveModel(Transform t)
        {
            Part(t, "Gehaeuse", new Vector3(0, 0.012f, 0), new Vector3(0.12f, 0.022f, 0.08f), ItemSteel, 0.006f);
            Part(t, "Kappe", new Vector3(0.058f, 0.012f, 0), new Vector3(0.012f, 0.024f, 0.082f), ItemPlastic, 0.004f);
            Part(t, "Etikett", new Vector3(-0.008f, 0.0236f, 0), new Vector3(0.07f, 0.0012f, 0.04f), ItemCream, 0.0004f);
            Stamp(t, "A4", new Vector3(-0.008f, 0.0246f, 0), 0.22f, Ink, 0.06f, "PermanentMarker-Regular");
        }

        /// <summary>Ein Modell flach hinlegen: seine dünne Seite nach oben, Unterkante auf "floorPoint".</summary>
        static void LayFlat(GameObject model, Vector3 floorPoint, float yaw)
        {
            var size = BoundsOf(model).size;
            if (size.y > Mathf.Min(size.x, size.z))
                model.transform.RotateAround(BoundsOf(model).center, size.x <= size.z ? Vector3.forward : Vector3.right, 90);
            model.transform.RotateAround(BoundsOf(model).center, Vector3.up, yaw);
            var bounds = BoundsOf(model);
            model.transform.position += floorPoint - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        }

        // ================= Bilder für die Leiste =================

        static void BuildItemIcons()
        {
            const string folder = Root + "/Resources/Items";
            EnsureFolder(folder);

            var stage = new GameObject("Bilderbuehne").transform;
            stage.position = new Vector3(0, -500, 0);
            var sun = Object.FindObjectsByType<Light>().Where(l => l.enabled && l.type == LightType.Directional).ToArray();
            foreach (var l in sun) l.enabled = false;
            void Lamp(Vector3 euler, float intensity, Color color)
            {
                var lamp = Group("Licht", stage).gameObject.AddComponent<Light>();
                lamp.type = LightType.Directional;
                lamp.shadows = LightShadows.None;
                lamp.transform.rotation = Quaternion.Euler(euler);
                lamp.intensity = intensity;
                lamp.color = color;
            }
            Lamp(new Vector3(50, 40, 0), 1.25f, new Color(1f, 0.93f, 0.82f));
            Lamp(new Vector3(25, -65, 0), 0.6f, new Color(0.72f, 0.82f, 1f));
            Lamp(new Vector3(20, 180, 0), 0.9f, new Color(0.8f, 0.86f, 1f));

            var mode = RenderSettings.ambientMode;
            var ambient = RenderSettings.ambientLight;
            var sky = RenderSettings.ambientSkyColor;
            var equator = RenderSettings.ambientEquatorColor;
            var ground = RenderSettings.ambientGroundColor;
            bool fog = RenderSettings.fog;
            var reflectionMode = RenderSettings.defaultReflectionMode;
            var reflection = RenderSettings.customReflectionTexture;
            // Ohne etwas zum Spiegeln wäre Metall schwarz.
            var room = new Cubemap(16, TextureFormat.RGBA32, false);
            foreach (CubemapFace face in new[] { CubemapFace.PositiveX, CubemapFace.NegativeX, CubemapFace.PositiveY,
                         CubemapFace.NegativeY, CubemapFace.PositiveZ, CubemapFace.NegativeZ })
            {
                float level = face == CubemapFace.PositiveY ? 0.85f : face == CubemapFace.NegativeY ? 0.2f : 0.48f;
                room.SetPixels(Enumerable.Repeat(new Color(level, level, level * 1.04f), 16 * 16).ToArray(), face);
            }
            room.Apply();
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.4f, 0.4f, 0.44f);
            RenderSettings.fog = false;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = room;

            var camera = Group("Objektiv", stage).gameObject.AddComponent<Camera>();
            camera.enabled = false;
            camera.orthographic = true;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 5f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.allowHDR = false;
            camera.gameObject.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = false;

            void Icon(string name, float pitch, float yaw, Action<Transform> model)
            {
                var set = Group("Stueck", stage);
                set.localPosition = Vector3.zero;
                model(set);
                set.RotateAround(set.position, Vector3.up, yaw);
                Render(camera, set, pitch, $"{folder}/{name}.png");
                Object.DestroyImmediate(set.gameObject);
            }
            void Flat(Transform set, string id, float size) => LayFlat(Prop(id, set, set.position, 0, size), set.position, 0);

            Icon("schluessel", 90, 35, HouseKeyModel);
            Icon("autoschluessel", 68, 35, CarKeyModel);
            Icon("kellerschluessel", 90, 40, t => KeyModel(t, ItemIron));
            Icon("zimmerschluessel", 90, 25, t => KeyModel(t, ItemBrass, "5"));
            Icon("kamera", 18, 150, CameraModel);
            Icon("festplatte", 55, 25, DriveModel);
            Icon("sicherung", 35, 35, FuseModel);
            Icon("kassette", 72, -8, t => CassetteModel(t, "187", "#a3332c"));
            Icon("band188", 72, -8, t => CassetteModel(t, "188", "#c98a2c"));
            Icon("band199", 72, -8, t => CassetteModel(t, "199", "#3d7a52"));
            Icon("band212", 72, -8, t => CassetteModel(t, "212", "#35619c"));
            Icon("handrad", 60, 25, HandwheelModel);
            Icon("filmrolle", 62, 20, ReelModel);
            Icon("bolzenschneider", 80, 45, t => Flat(t, "bolt_cutters_01", 0.6f));
            Icon("brecheisen", 80, 45, t => Flat(t, "crowbar_01", 0.75f));
            Icon("taschenlampe", 30, 55, t => Prop("vintage_flashlight", t, t.position, 0, 0.28f));
            Icon("kanister", 16, 35, t => Prop("plastic_jerrycan", t, t.position, 0, 0.6f));

            Object.DestroyImmediate(stage.gameObject);
            Object.DestroyImmediate(room);
            foreach (var l in sun) l.enabled = true;
            RenderSettings.ambientMode = mode;
            RenderSettings.ambientLight = ambient;
            RenderSettings.ambientSkyColor = sky;
            RenderSettings.ambientEquatorColor = equator;
            RenderSettings.ambientGroundColor = ground;
            RenderSettings.fog = fog;
            RenderSettings.defaultReflectionMode = reflectionMode;
            RenderSettings.customReflectionTexture = reflection;
        }

        /// <summary>Freigestellt rendern: einmal vor Schwarz, einmal vor Weiß, daraus folgt die Deckkraft.</summary>
        static void Render(Camera camera, Transform set, float pitch, string path)
        {
            const int big = 512, small = 256;
            var rotation = Quaternion.Euler(pitch, 0, 0);
            // Erst weit gefasst, dann auf das zugeschnitten, was wirklich im Bild ist. So stimmt der Ausschnitt
            // auch bei Modellen mit Knochen, deren Ecken man nicht einfach ablesen kann.
            var bounds = BoundsOf(set.gameObject);
            var middle = bounds.center;
            float half = bounds.extents.magnitude * 1.1f;

            var target = new RenderTexture(big, big, 24) { antiAliasing = 4 };
            Color[] Shoot(Color background)
            {
                camera.transform.SetPositionAndRotation(middle - rotation * Vector3.forward * 2f, rotation);
                camera.orthographicSize = half;
                camera.backgroundColor = background;
                RenderPipeline.SubmitRenderRequest(camera, new RenderPipeline.StandardRequest { destination = target });
                RenderTexture.active = target;
                var read = new Texture2D(big, big, TextureFormat.RGBA32, false);
                read.ReadPixels(new Rect(0, 0, big, big), 0, 0);
                RenderTexture.active = null;
                var pixels = read.GetPixels();
                Object.DestroyImmediate(read);
                return pixels;
            }
            float Cover(Color onBlack, Color onWhite) =>
                Mathf.Clamp01(1f - ((onWhite.r - onBlack.r) + (onWhite.g - onBlack.g) + (onWhite.b - onBlack.b)) / 3f);

            var dark = Shoot(Color.black);
            var light = Shoot(Color.white);
            int left = big, right = -1, low = big, high = -1;
            for (int i = 0; i < dark.Length; i++)
            {
                if (Cover(dark[i], light[i]) < 0.1f) continue;
                left = Mathf.Min(left, i % big);
                right = Mathf.Max(right, i % big);
                low = Mathf.Min(low, i / big);
                high = Mathf.Max(high, i / big);
            }
            if (right < 0)
            {
                Debug.LogError("[Gegenstände] Leeres Bild: " + path);
            }
            else
            {
                float unit = 2f * half / big;
                middle += rotation * new Vector3((left + right + 1 - big) * 0.5f * unit, (low + high + 1 - big) * 0.5f * unit, 0);
                half = Mathf.Max(right - left + 1, high - low + 1) * unit * 0.53f;
                dark = Shoot(Color.black);
                light = Shoot(Color.white);
            }
            Object.DestroyImmediate(target);

            var result = new Color[small * small];
            for (int y = 0; y < small; y++)
                for (int x = 0; x < small; x++)
                {
                    float r = 0, g = 0, b = 0, a = 0;
                    for (int k = 0; k < 4; k++)
                    {
                        int i = (y * 2 + k / 2) * big + x * 2 + k % 2;
                        float cover = Cover(dark[i], light[i]);
                        r += dark[i].r;
                        g += dark[i].g;
                        b += dark[i].b;
                        a += cover;
                    }
                    // Die Tiefen etwas anheben, sonst verschwindet Eisen auf dem dunklen Fach.
                    float Lift(float v) => Mathf.Pow(Mathf.Clamp01(v / a), 0.78f);
                    result[y * small + x] = a < 0.01f ? Color.clear : new Color(Lift(r), Lift(g), Lift(b), a * 0.25f);
                }
            var texture = new Texture2D(small, small, TextureFormat.RGBA32, false);
            texture.SetPixels(result);
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);

            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer.textureType == TextureImporterType.Sprite && !importer.mipmapEnabled) return;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }
    }
}
