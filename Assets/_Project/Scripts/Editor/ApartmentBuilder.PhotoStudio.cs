using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Nachtschicht.EditorTools
{
    /// <summary>
    /// "Fotos" aus dem Archiv: kleine 3D-Kulissen weit unter der Wohnung aufbauen, abfotografieren, wieder abreißen.
    /// </summary>
    public static partial class ApartmentBuilder
    {
        static void BuildPhotos()
        {
            // Zuerst die Aufnahmen aus der echten Wohnung und von der Straße, mit dem Licht der Szene.
            var real = ScenePhotos();

            // Lichter der Wohnung aus, damit sie nicht in die Kulissen scheinen.
            var moon = RenderSettings.sun;
            var fog = RenderSettings.fog;
            var ambient = (RenderSettings.ambientSkyColor, RenderSettings.ambientEquatorColor, RenderSettings.ambientGroundColor);
            moon.enabled = false;
            RenderSettings.fog = false;
            RenderSettings.ambientSkyColor = RenderSettings.ambientEquatorColor =
                RenderSettings.ambientGroundColor = new Color(0.1f, 0.11f, 0.13f);

            var door = DoorPhoto();
            var stairs = PeepholePhoto("foto_spion", false);
            var visitor = PeepholePhoto("foto_spion_besuch", true);
            var street = StreetPhoto();
            var camp = CampPhoto();

            moon.enabled = true;
            RenderSettings.fog = fog;
            (RenderSettings.ambientSkyColor, RenderSettings.ambientEquatorColor, RenderSettings.ambientGroundColor) = ambient;

            var photos = new System.Collections.Generic.List<PhotoLibrary.Photo>
            {
                new PhotoLibrary.Photo { key = "door", texture = door },
                new PhotoLibrary.Photo { key = "street", texture = street },
                new PhotoLibrary.Photo { key = "spion", texture = stairs },
                new PhotoLibrary.Photo { key = "zelt", texture = camp }
            };
            photos.AddRange(real);
            foreach (var key in new[] { "beach", "mountain", "dog", "birthday" })
                photos.Add(new PhotoLibrary.Photo { key = key, texture = Painted("foto_" + key, key, 800, 500) });
            // Der Urlaubsclip: eine kurze Schleife aus Einzelbildern (eine Wellenbewegung).
            for (int i = 0; i < 16; i++)
                photos.Add(new PhotoLibrary.Photo
                {
                    key = "beach_" + i,
                    texture = Painted("clip_" + i, "beach", 480, 300, i / 16f * Mathf.PI * 2f / 1.6f)
                });

            GameObject.Find("Game").AddComponent<PhotoLibrary>().photos = photos.ToArray();
            GameObject.Find("Game").GetComponent<HUD>().peepholeImage = stairs;
            GameObject.Find("Game").GetComponent<HUD>().peepholeVisitor = visitor;
        }

        static Texture2D Painted(string name, string key, int width, int height, float time = 0)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.SetPixels(PhotoPainter.Paint(key, width, height, time));
            var path = $"{Root}/Art/Generated/{name}.png";
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            return ImportPhoto(path);
        }

        static Texture2D ImportPhoto(string path)
        {
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>Deine Wohnungstür, vom Treppenhaus aus aufgenommen.</summary>
        static Texture2D DoorPhoto()
        {
            var set = Group("Kulisse");
            var o = new Vector3(0, -30, 0);
            var paint = Mat("Kulisse_Tuer", "#6b4f3c", 0.35f);
            Box("Boden", set, o + new Vector3(0, -0.05f, -1), new Vector3(5, 0.1f, 3), floor, false);
            Box("Wand", set, o + new Vector3(-1.55f, 1.4f, 0.1f), new Vector3(2, 2.8f, 0.1f), wall, false);
            Box("Wand", set, o + new Vector3(1.55f, 1.4f, 0.1f), new Vector3(2, 2.8f, 0.1f), wall, false);
            Box("Wand oben", set, o + new Vector3(0, 2.52f, 0.1f), new Vector3(1.1f, 0.56f, 0.1f), wall, false);
            Box("Tuer", set, o + new Vector3(0, 1.1f, 0.1f), new Vector3(1.0f, 2.16f, 0.05f), paint, false);
            foreach (var (y, h) in new[] { (1.85f, 0.3f), (0.6f, 0.7f) })
                Box("Kassette", set, o + new Vector3(0, y, 0.066f), new Vector3(0.68f, h, 0.018f), paint, false, 0.008f);
            foreach (float x in new[] { -0.55f, 0.55f })
                Box("Zarge", set, o + new Vector3(x, 1.12f, 0.03f), new Vector3(0.09f, 2.24f, 0.06f), trim, false, 0.012f);
            Box("Zarge", set, o + new Vector3(0, 2.23f, 0.03f), new Vector3(1.19f, 0.09f, 0.06f), trim, false, 0.012f);
            Box("Klinke", set, o + new Vector3(0.34f, 1.03f, 0.04f), new Vector3(0.14f, 0.025f, 0.03f), chrome, false, 0.011f);
            Box("Spion", set, o + new Vector3(0, 1.55f, 0.06f), new Vector3(0.05f, 0.05f, 0.02f), chrome, false, 0.02f);
            Box("Klingelschild", set, o + new Vector3(0.78f, 1.45f, 0.04f), new Vector3(0.14f, 0.09f, 0.02f), chrome, false, 0.008f);
            Box("Spalt", set, o + new Vector3(0, 0.022f, 0.06f), new Vector3(0.97f, 0.02f, 0.02f),
                Mat("Kulisse_Licht", "#000000", emission: new Color(1.5f, 0.9f, 0.3f)), false, 0.002f);
            Model("cardboard_box_01", set, o + new Vector3(-0.95f, 0, -0.25f), 100);
            PointLight("Spaltlicht", set, o + new Vector3(0, 0.12f, -0.3f), "#ffb255", 0.45f, 1.6f);
            SpotLight("Treppenlicht", set, o + new Vector3(0.9f, 2.6f, -1.4f), new Vector3(48, -34, 0), "#9fb6c8", 3.2f, 6f, 80, true);

            var photo = Shoot("foto_tuer", o + new Vector3(0.22f, 1.5f, -2.35f), o + new Vector3(0, 1.02f, 0), 52, 960, 600, false);
            Object.DestroyImmediate(set.gameObject);
            return photo;
        }

        /// <summary>Blick durch den Türspion ins Treppenhaus.</summary>
        static Texture2D PeepholePhoto(string name, bool occupied)
        {
            var set = Group("Kulisse");
            var o = new Vector3(0, -40, 0);
            var other = Mat("Kulisse_Nachbartuer", "#3f4a46", 0.3f);
            var concrete = Mat("Kulisse_Stufe", "#7c7a72", 0.15f);
            Box("Boden", set, o + new Vector3(-0.3f, -0.05f, 1.4f), new Vector3(2.4f, 0.1f, 3f), concrete, false);
            Box("Rueckwand", set, o + new Vector3(0, 1.5f, 3.0f), new Vector3(5, 3.4f, 0.1f), wall, false);
            Box("Linke Wand", set, o + new Vector3(-1.55f, 1.5f, 1.4f), new Vector3(0.1f, 3.4f, 3.4f), wall, false);
            Box("Nachbartuer", set, o + new Vector3(-0.7f, 1.05f, 2.93f), new Vector3(0.9f, 2.1f, 0.06f), other, false);
            Box("Nachbarklinke", set, o + new Vector3(-0.38f, 1.0f, 2.87f), new Vector3(0.1f, 0.025f, 0.03f), chrome, false);
            Box("Nachbarspion", set, o + new Vector3(-0.7f, 1.55f, 2.89f), new Vector3(0.04f, 0.04f, 0.02f),
                Mat("Kulisse_Punkt", "#000000", emission: new Color(2.4f, 1.7f, 0.7f)), false, 0.015f);
            for (int i = 0; i < 8; i++)
                Box("Stufe", set, o + new Vector3(0.95f, -0.02f - i * 0.17f, 0.7f + i * 0.27f), new Vector3(1.1f, 0.06f, 0.3f), concrete, false);
            var rail = Mat("Kulisse_Gelaender", "#1b1d20", 0.5f, metallic: 0.6f);
            for (int i = 0; i < 9; i++)
                Box("Stab", set, o + new Vector3(0.42f, 0.5f - i * 0.17f, 0.65f + i * 0.27f), new Vector3(0.025f, 0.95f, 0.025f), rail, false);
            Box("Handlauf", set, o + new Vector3(0.42f, 0.3f, 1.73f), new Vector3(0.05f, 0.05f, 2.6f), wood, false, 0.02f)
                .transform.rotation = Quaternion.Euler(32.2f, 0, 0);
            Box("Deckenlampe", set, o + new Vector3(0.1f, 2.6f, 2.2f), new Vector3(0.5f, 0.08f, 0.16f), trim, false, 0.03f);
            PointLight("Notlicht", set, o + new Vector3(0.1f, 2.35f, 1.9f), "#b9cdb8", 1.6f, 4.5f, true);

            if (occupied) // direkt vor der Tür, Kopf auf Augenhöhe
            {
                Character(set, Figur.Aussendienst, o + new Vector3(0.02f, -0.12f, 0.56f), 180, time: 2f, headRoll: 13);
                PointLight("Gesicht", set, o + new Vector3(0.28f, 1.2f, 0.05f), "#8fa6c4", 0.3f, 1.2f);
            }

            var photo = Shoot(name, o + new Vector3(0, 1.55f, -0.15f), o + new Vector3(0, occupied ? 1.3f : 1.08f, 2.2f), 88,
                1024, 1024, true);
            Object.DestroyImmediate(set.gameObject);
            return photo;
        }

        /// <summary>Aufnahme von der Straße: ein helles Fenster, darin jemand am Schreibtisch.</summary>
        static Texture2D StreetPhoto()
        {
            var set = Group("Kulisse");
            var o = new Vector3(0, -55, 0);
            var brick = Mat("Kulisse_Haus", "#ffffff", 0.05f);
            brick.SetTexture("_BaseMap", Facade("fassade_foto", 5, 5, 4, 0, new Color(0.2f, 0.19f, 0.21f)));
            Box("Strasse", set, o + new Vector3(0, -0.05f, -3), new Vector3(20, 0.1f, 12), Mat("Kulisse_Asphalt", "#16181d", 0.82f), false);
            Quad("Haus", set, o + new Vector3(0, 4, 3), new Vector2(9, 8), brick);
            Quad("Himmel", set, o + new Vector3(0, 6, 4), new Vector2(30, 18), Mat("Kulisse_Himmel", "#0a0f1c", unlit: true));
            var window = o + new Vector3(0, 5f, 2.97f);
            Quad("Licht", set, window, new Vector2(0.94f, 1.2f), Mat("Kulisse_Fenster", "#e2ad66", unlit: true));
            Quad("Gestalt", set, window + new Vector3(0.1f, -0.22f, -0.02f), new Vector2(0.56f, 0.75f), Figure());
            Box("Kreuz", set, window + new Vector3(-0.14f, 0, -0.03f), new Vector3(0.035f, 1.2f, 0.01f), black, false);
            Box("Kreuz quer", set, window + new Vector3(0, 0.2f, -0.03f), new Vector3(0.94f, 0.035f, 0.01f), black, false);
            Model("street_lamp_01", set, o + new Vector3(-2.75f, 0, 0.2f), 0);
            PointLight("Laterne", set, o + new Vector3(-2.6f, 3.4f, -0.3f), "#ffab55", 7f, 8f);
            PointLight("Fensterschein", set, window + new Vector3(0, -0.4f, -0.5f), "#ffbc6e", 1.2f, 3f);

            var photo = Shoot("foto_strasse", o + new Vector3(0.6f, 1.5f, -6.4f), o + new Vector3(-0.2f, 3.3f, 3), 44, 960, 600, false);
            Object.DestroyImmediate(set.gameObject);
            return photo;
        }

        /// <summary>Ein Zeltplatz am Abend, aus dem Nachlass von jemandem.</summary>
        static Texture2D CampPhoto()
        {
            var set = Group("Kulisse");
            var o = new Vector3(0, -70, 0);
            var grass = Mat("Kulisse_Wiese", "#2f4127", 0.05f);
            var canvas = Mat("Kulisse_Zelt", "#b9542f", 0.15f);
            Box("Wiese", set, o + new Vector3(0, -0.05f, 2), new Vector3(24, 0.1f, 14), grass, false);
            Quad("Himmel", set, o + new Vector3(0, 4, 9), new Vector2(40, 18), Mat("Kulisse_Abend", "#6a5a7c", unlit: true));
            Quad("Glut", set, o + new Vector3(0, 1.2f, 8.9f), new Vector2(40, 2.4f), Mat("Kulisse_Horizont", "#c9795a", unlit: true));
            foreach (float side in new[] { -1f, 1f })
                Box("Plane", set, o + new Vector3(side * 0.47f - 0.6f, 0.66f, 1.6f), new Vector3(0.06f, 1.65f, 1.9f), canvas, false)
                    .transform.rotation = Quaternion.Euler(0, 0, side * 36);
            Box("Eingang", set, o + new Vector3(-0.6f, 0.45f, 0.68f), new Vector3(0.42f, 0.9f, 0.04f), black, false);
            var tree = Mat("Kulisse_Baum", "#14241a", 0.05f);
            for (int i = 0; i < 14; i++)
            {
                float x = -8 + i * 1.25f + (i % 3) * 0.3f, h = 1.8f + (i * 7 % 5) * 0.35f;
                for (int k = 0; k < 9; k++) // gestufte, spitz zulaufende Äste
                    Box("Tanne", set, o + new Vector3(x, 0.3f + k * h * 0.1f, 6.5f + (i % 2)),
                        new Vector3(1.05f - k * 0.115f, h * 0.075f, 0.3f), tree, false, 0.01f);
                Box("Stamm", set, o + new Vector3(x, 0.15f, 6.5f + (i % 2)), new Vector3(0.1f, 0.3f, 0.1f), tree, false, 0.01f);
            }
            for (int i = 0; i < 5; i++)
                Box("Scheit", set, o + new Vector3(0.9f, 0.06f, 0.5f), new Vector3(0.45f, 0.06f, 0.07f), wood, false, 0.03f)
                    .transform.rotation = Quaternion.Euler(0, i * 36, 0);
            var flame = Mat("Kulisse_Glutfeuer", "#ff8a30", emission: new Color(2.2f, 0.75f, 0.12f));
            for (int i = 0; i < 3; i++)
                Box("Flamme", set, o + new Vector3(0.84f + i * 0.06f, 0.15f + (i == 1 ? 0.06f : 0), 0.5f),
                        new Vector3(0.055f, i == 1 ? 0.22f : 0.14f, 0.055f), flame, false, 0.012f)
                    .transform.rotation = Quaternion.Euler(0, 30 * i, (i - 1) * -14);
            Character(set, Figur.Rike, o + new Vector3(1.65f, -0.2f, 0.75f), -115, sitting: true);
            Box("Sitzstamm", set, o + new Vector3(1.68f, 0.13f, 0.77f), new Vector3(0.62f, 0.27f, 0.3f), wood, false, 0.1f)
                .transform.rotation = Quaternion.Euler(0, -115, 0);
            PointLight("Feuerschein", set, o + new Vector3(0.9f, 0.5f, 0.3f), "#ff9a45", 1.8f, 4f, true);
            SpotLight("Abendlicht", set, o + new Vector3(-3, 4, -3), new Vector3(38, 40, 0), "#ffd0b0", 14f, 14f, 70, true);
            PointLight("Daemmerung", set, o + new Vector3(2.4f, 1.6f, -1f), "#8fb4ff", 3f, 4f);

            var photo = Shoot("foto_zelt", o + new Vector3(0.3f, 1.35f, -3.4f), o + new Vector3(0, 0.85f, 1), 42, 800, 500, false);
            Object.DestroyImmediate(set.gameObject);
            return photo;
        }

        /// <summary>
        /// Überwachungsbilder aus der wirklichen Wohnung: vom Schrank, von gegenüber und aus dem Fenster auf die Straße.
        /// </summary>
        static System.Collections.Generic.List<PhotoLibrary.Photo> ScenePhotos()
        {
            var list = new System.Collections.Generic.List<PhotoLibrary.Photo>();
            void Add(string key, Texture2D texture) => list.Add(new PhotoLibrary.Photo { key = key, texture = texture });

            // Scheibe und Gestalt stören die Aufnahmen; die Kamera auf dem Schrank sieht sich nicht selbst.
            var hide = new System.Collections.Generic.List<Renderer> { GameObject.Find("Scheibe").GetComponent<Renderer>() };
            hide.AddRange(GameObject.Find("Gestalt").GetComponentsInChildren<Renderer>());
            foreach (var r in hide) r.enabled = false;
            var spycam = GameObject.Find("Versteckte Kamera");
            spycam.SetActive(false);

            var set = Group("Kulisse");
            var screen = Quad("Schirmbild", set, ScreenCenter + new Vector3(0, 0, -0.004f), new Vector2(0.72f, 0.405f),
                Mat("Kulisse_Schirm", "#2a3f66", unlit: true));
            var chair = new Vector3(-0.3f, 0, 1.08f);
            var behind = new Vector3(-0.62f, 0, 0.52f);
            var spy = new Vector3(1.66f, 2.16f, 0.9f);
            var desk = new Vector3(-0.5f, 0.75f, 1.35f);

            var sitting = Character(set, Figur.Verfolger, chair, 0, sitting: true);
            Add("cam_room", Shoot("cam_platz4", spy, desk, 66, 800, 500, false, true));

            // Von drüben mit dem langen Objektiv: man sitzt am Platz, dahinter steht jemand.
            var standing = Character(set, Figur.Aussendienst, behind, 12, headRoll: 10);
            // Die helle Rückwand hinter den beiden macht die Umrisse lesbar.
            PointLight("Gegenlicht", set, new Vector3(-0.2f, 1.7f, -0.9f), "#dfe6ff", 2.2f, 3.2f);
            PointLight("Gesichtslicht", set, new Vector3(0.25f, 1.5f, 1.55f), "#7f9cff", 0.5f, 1.4f);
            Add("cam_window", Shoot("cam_fenster", new Vector3(-0.3f, 2.3f, 11.6f), new Vector3(-0.4f, 1.34f, 1.7f), 9f,
                800, 500, false, true));
            foreach (var extra in set.GetComponentsInChildren<Light>()) Object.DestroyImmediate(extra.gameObject);
            Object.DestroyImmediate(standing.gameObject);
            Object.DestroyImmediate(sitting.gameObject);

            // Die Aufzeichnung von R. Winter, Bild für Bild.
            for (int i = 0; i < 24; i++)
            {
                var people = Group("Bild", set);
                if (i < 15) Character(people, Figur.Rike, chair, i % 5 == 4 ? -4 : 0, sitting: true);
                else if (i < 18) Character(people, Figur.Rike, chair + new Vector3(0.3f, 0, -0.15f), 140);
                if (i >= 9 && i < 18) Character(people, Figur.Aussendienst, behind, 14, headRoll: 10);
                Add("winter_" + i, Shoot("winter_" + i, spy, desk, 66, 480, 300, false, true));
                Object.DestroyImmediate(people.gameObject);
            }
            Object.DestroyImmediate(screen);

            // Aus dem Fenster: jemand kommt den Gehweg entlang, bleibt unter der Laterne stehen, schaut hoch.
            for (int i = 0; i < 24; i++)
            {
                float walk = Mathf.Clamp01(i / 15f);
                var feet = new Vector3(Mathf.Lerp(-7.5f, -2.1f, walk), Walk, 9.35f);
                var person = Character(set, Figur.Aussendienst, feet, i < 16 ? 90 : i < 18 ? 135 : 180,
                    i < 16 ? "m_walk_neutral" : null, i < 16 ? i % 8 * 0.133f : 1f);
                Add("strassenclip_" + i, Shoot("strassenclip_" + i, new Vector3(-0.3f, 1.9f, 2.6f),
                    new Vector3(-3.3f, Street + 1f, 9.5f), 34, 480, 300, false, true));
                Object.DestroyImmediate(person.gameObject);
            }

            Object.DestroyImmediate(set.gameObject);
            spycam.SetActive(true);
            foreach (var r in hide) r.enabled = true;
            return list;
        }

        /// <summary>Rendert eine Aufnahme und legt Körnung, Regen bzw. Fischauge darüber.</summary>
        static Texture2D Shoot(string name, Vector3 from, Vector3 at, float fov, int width, int height, bool peephole,
            bool surveillance = false)
        {
            var camera = new GameObject("Fotoapparat").AddComponent<Camera>();
            camera.transform.position = from;
            camera.transform.LookAt(at);
            camera.fieldOfView = fov;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.01f, 0.012f, 0.02f);
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 60;
            var target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            RenderPipeline.SubmitRenderRequest(camera,
                new UniversalRenderPipeline.SingleCameraRequest { destination = target });

            RenderTexture.active = target;
            var shot = new Texture2D(width, height, TextureFormat.RGBA32, false);
            shot.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            var pixels = shot.GetPixels();
            RenderTexture.active = null;

            var source = (Color[])pixels.Clone();
            int seed = 17;
            foreach (char letter in name) seed = seed * 31 + letter;
            var random = new System.Random(seed);
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                float u = x / (float)width - 0.5f, v = y / (float)height - 0.5f;
                float r2 = u * u + v * v;
                Color c;
                if (peephole)
                {
                    // Fischauge: zum Rand hin gestaucht und dunkel.
                    float bend = 0.72f + r2 * 1.5f;
                    int sx = Mathf.Clamp((int)((u * bend + 0.5f) * width), 0, width - 1);
                    int sy = Mathf.Clamp((int)((v * bend + 0.5f) * height), 0, height - 1);
                    c = source[sy * width + sx];
                    float radius = Mathf.Sqrt(r2);
                    c *= Mathf.SmoothStep(1f, 0f, (radius - 0.27f) / 0.21f);
                    c.r *= 0.95f;
                    c.b *= 0.92f;
                }
                else c = source[y * width + x] * (1f - r2 * 0.9f);

                if (surveillance)
                {
                    // Nachtbild einer billigen Kamera: aufgehellt, fast farblos, grünstichig, mit Zeilen.
                    float light = Mathf.Pow(Mathf.Clamp01(c.grayscale * 2.2f), 0.72f);
                    c = new Color(light * 0.82f, light, light * 0.9f) * (y % 3 == 0 ? 0.8f : 1f);
                    c += Color.white * ((random.Next(200) - 100) * 0.00045f);
                }

                c += Color.white * ((random.Next(200) - 100) * 0.00032f);
                c.a = 1;
                pixels[y * width + x] = c;
            }

            if (name == "foto_strasse" || name == "cam_fenster" || name.StartsWith("strassenclip")) // Regenfäden
                for (int i = 0; i < width * height / 800; i++)
                {
                    int x = random.Next(width), y = random.Next(height - 24);
                    for (int j = 0; j < 22; j++)
                    {
                        int k = (y + j) * width + Mathf.Min(width - 1, x + j / 9);
                        pixels[k] = Color.Lerp(pixels[k], new Color(0.55f, 0.65f, 0.8f), 0.22f);
                    }
                }

            shot.SetPixels(pixels);
            var path = $"{Root}/Art/Generated/{name}.png";
            File.WriteAllBytes(path, shot.EncodeToPNG());
            Object.DestroyImmediate(shot);
            Object.DestroyImmediate(camera.gameObject);
            target.Release();
            Object.DestroyImmediate(target);
            return ImportPhoto(path);
        }
    }
}
