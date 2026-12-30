using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Nachtschicht.EditorTools
{
    /// <summary>
    /// Der Aufbruch: der Hausmeisterraum im Erdgeschoss, die eigene Kamera und die Fahrt durch die Nacht
    /// (Wagen von innen samt Landstraße). Fahrt und Haus Waldruh liegen weit neben der Wohnung und sind so
    /// nie zu sehen, wenn man nicht dort ist.
    /// </summary>
    public static partial class ApartmentBuilder
    {
        const float CaretakerDoorSouth = -5.65f, CaretakerDoorNorth = -4.75f;
        static readonly Vector3 DriveOrigin = new Vector3(400, 0, 0);
        static MonitorWall monitorWall;
        static PhotoWall photoWall;

        static TextMeshPro Label(Transform parent, string content, Vector3 position, Quaternion rotation, float size,
            Color color, float width = 1.2f)
        {
            var text = new GameObject("Text " + content).AddComponent<TextMeshPro>();
            text.transform.SetParent(parent, true);
            text.rectTransform.sizeDelta = new Vector2(width, size * 0.3f);
            text.transform.SetPositionAndRotation(position, rotation);
            text.text = content;
            text.fontSize = size;
            text.color = color;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            return text;
        }

        /// <summary>Ein schon gerendertes Archivfoto als Bild an der Wand.</summary>
        static Material Print(string texture)
        {
            var m = Mat("Abzug_" + texture, "#8c887f", unlit: true);
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{Root}/Art/Generated/{texture}.png"));
            return m;
        }

        static void Aim(GameObject target, Vector3 size)
        {
            var box = target.GetComponent<BoxCollider>();
            if (box == null) box = target.AddComponent<BoxCollider>();
            var scale = target.transform.lossyScale;
            box.center = Vector3.zero;
            box.size = new Vector3(size.x / scale.x, size.y / scale.y, size.z / scale.z);
        }

        static void Take(GameObject target, string item, string prompt, string requires, string thought, Vector3 size)
        {
            Aim(target, size);
            var pickup = target.AddComponent<Pickup>();
            pickup.item = item;
            pickup.prompt = prompt;
            pickup.requires = requires;
            pickup.thought = thought;
        }

        // ================= Hausmeisterraum =================

        static void BuildCaretaker(Transform root)
        {
            const float x0 = -6f, x1 = -1.75f, z0 = -7.4f, z1 = -3.4f, y = Ground, top = Ground + 2.6f;

            Block("Boden", root, x0, x1, y - 0.1f, y, z0, z1, stairStone);
            Block("Schwelle", root, x1, -1.6f, y - 0.1f, y, CaretakerDoorSouth, CaretakerDoorNorth, stairWood);
            Block("Wand West", root, x0 - 0.15f, x0, y, top, z0, z1, stairWall);
            Block("Wand Sued", root, x0, x1, y, top, z0 - 0.15f, z0, stairWall);
            Block("Wand Nord", root, x0, x1, y, top, z1, z1 + 0.15f, stairWall);
            Block("Wand Ost", root, x1, x1 + 0.15f, y, top, z0, LandingSouth, stairWall);
            Block("Wand Ost", root, x1, x1 + 0.15f, y, top, LandingNorth, z1, stairWall);
            Block("Decke", root, x0, x1, top, top + 0.1f, z0, z1, ceiling);

            // Die Tür: Angel im Süden, geht nach innen auf.
            var hinge = Group("Hausmeistertuer", root);
            hinge.position = new Vector3(-1.675f, y, CaretakerDoorSouth);
            var slab = Block("Blatt", hinge, -1.7f, -1.65f, y + 0.01f, y + 2.14f, CaretakerDoorSouth + 0.005f,
                CaretakerDoorNorth - 0.005f, neighbourPaint);
            Block("Klinke", hinge, -1.645f, -1.6f, y + 1.0f, y + 1.025f, -4.98f, -4.85f, chrome, false);
            Block("Zylinder", hinge, -1.65f, -1.638f, y + 0.91f, y + 0.935f, -4.89f, -4.865f, chrome, false);
            Sign(hinge, "HAUSMEISTER", new Vector3(-1.646f, y + 1.55f, -5.2f), Vector3.right, 0.55f, new Color(0.75f, 0.72f, 0.64f));
            var swing = hinge.gameObject.AddComponent<DoorSwing>();
            swing.openAngle = -95f;
            swing.blocker = slab.GetComponent<Collider>();
            slab.AddComponent<KeyDoor>().swing = swing;
            foreach (float z in new[] { CaretakerDoorSouth - 0.04f, CaretakerDoorNorth + 0.04f })
                Block("Zarge", root, -1.62f, -1.585f, y, y + 2.2f, z - 0.045f, z + 0.045f, trim, false);
            Block("Zarge", root, -1.62f, -1.585f, y + 2.15f, y + 2.24f, CaretakerDoorSouth - 0.085f, CaretakerDoorNorth + 0.085f, trim, false);

            // Ein Notlicht über der Tür, sonst findet man sie im dunklen Flur nicht.
            PointLight("Notlicht Flur", root, new Vector3(-1.15f, y + 2.35f, -5.2f), "#ffa860", 0.35f, 2.4f);

            // Schreibtisch vor der Bildschirmwand
            Block("Tischplatte", root, -5.98f, -5.15f, y + 0.72f, y + 0.76f, -6.3f, -4.3f, wood);
            foreach (float z in new[] { -6.24f, -4.36f })
                Block("Tischbein", root, -5.25f, -5.19f, y, y + 0.72f, z - 0.03f, z + 0.03f, dark, false);
            Solid(root, Prop("painted_wooden_chair_01", root, new Vector3(-4.6f, y, -5.3f), -90, 1.1f));
            Box("Jacke", root, new Vector3(-4.38f, y + 0.72f, -5.3f), new Vector3(0.1f, 0.52f, 0.46f),
                Mat("Hausmeister_Jacke", "#1f2b22", 0.1f), false, 0.05f);

            // Vier Bildschirme: zweimal mein Zimmer, meine Etage, Hausflur
            var screens = new List<Renderer>();
            var labels = new[] { "PLATZ 4 · A", "PLATZ 4 · B", "2. OG", "HAUSFLUR" };
            for (int i = 0; i < 4; i++)
            {
                var at = new Vector3(-5.955f, y + (i < 2 ? 1.62f : 1.1f), i % 2 == 0 ? -5.72f : -4.88f);
                Box("Monitorgehaeuse", root, at - new Vector3(0.015f, 0, 0), new Vector3(0.025f, 0.47f, 0.8f), black, false, 0.008f);
                var picture = Quad("Monitorbild " + i, root, at, new Vector2(0.75f, 0.42f),
                    Mat("Monitorbild", "#a6c4ae", unlit: true), Quaternion.Euler(0, -90, 0));
                screens.Add(picture.GetComponent<Renderer>());
                Label(root, labels[i], at + new Vector3(0.004f, -0.18f, -0.22f), Quaternion.Euler(0, -90, 0), 0.4f,
                    new Color(0.9f, 0.95f, 0.9f), 0.32f);
            }
            monitorWall = root.gameObject.AddComponent<MonitorWall>();
            monitorWall.screens = screens.ToArray();
            var room = new Bounds();
            room.SetMinMax(new Vector3(x0, y - 0.3f, z0), new Vector3(x1, top, z1));
            monitorWall.room = room;

            var note = Box("Adresszettel", root, new Vector3(-5.35f, y + 0.764f, -4.55f), new Vector3(0.21f, 0.004f, 0.3f), paper, false, 0.001f);
            Aim(note, new Vector3(0.24f, 0.07f, 0.33f));
            Inspect(note.transform, "adresse", "Zettel lesen",
                "„Haus Waldruh, Forststraße. Nachtgäste bitte nicht vor Freitag abholen.“",
                "Darunter, eingekreist: Platz 4. 03:30.");

            var book = Box("Notizbuch", root, new Vector3(-5.45f, y + 0.775f, -6.0f), new Vector3(0.24f, 0.03f, 0.3f), leather, false, 0.006f);
            Aim(book, new Vector3(0.26f, 0.07f, 0.32f));
            Inspect(book.transform, "notizbuch", "Notizbuch aufschlagen",
                "Vier Plätze, vier Namen. Hinter jedem eine Uhrzeit.",
                "Demir, 02:10. Kurz, 03:05. Winter, durchgestrichen. Hinter meinem Platz: 03:30.",
                "Letzte Zeile: „Wohnt im Haus. Sehr praktisch.“");

            var mug = Mug(root, new Vector3(-5.3f, y + 0.76f, -5.15f), -30);
            var grip = mug.AddComponent<BoxCollider>();
            grip.center = new Vector3(0, 0.05f, 0);
            grip.size = new Vector3(0.12f, 0.12f, 0.12f);
            Inspect(mug.transform, "tasse_unten", "Tasse anfassen", "Noch warm.");

            // Fotowand an der Südwand
            var wallOfPhotos = Group("Fotowand", root);
            var prints = new[] { "foto_tuer", "cam_platz4", "cam_fenster", "kand_tobi_0", "kand_mutter_0", "schlafclip_3" };
            var random = new System.Random(17);
            var spots = new Vector3[prints.Length];
            for (int i = 0; i < prints.Length; i++)
            {
                var at = new Vector3(-4.55f + i % 3 * 0.6f, y + 1.72f - i / 3 * 0.46f, z0 + 0.012f);
                float tilt = (float)random.NextDouble() * 10f - 5f;
                Quad("Abzug", wallOfPhotos, at, new Vector2(0.48f, 0.32f), Print(prints[i]), Quaternion.Euler(0, 180, tilt));
                Box("Nadel", wallOfPhotos, at + new Vector3(0, 0.14f, 0.008f), Vector3.one * 0.018f, mugRed, false, 0.008f);
                spots[i] = at;
            }
            var board = new GameObject("Flaeche");
            board.transform.SetParent(wallOfPhotos, true);
            board.transform.position = new Vector3(-3.95f, y + 1.49f, z0 + 0.03f);
            Aim(board, new Vector3(1.8f, 0.85f, 0.05f));
            var eye = Child(board.transform, "Blick", new Vector3(0, 0, 1.45f));
            eye.rotation = Quaternion.Euler(0, 180, 0);
            photoWall = board.AddComponent<PhotoWall>();
            photoWall.eye = eye;
            photoWall.fov = 40;
            photoWall.prompt = "Fotos ansehen";
            photoWall.thoughts = new[]
            {
                "Meine Tür. Mein Schreibtisch. Ich, wie ich schlafe.",
                "Die sind nicht alle von den Kameras. Manche sind von ganz nah."
            };
            for (int i = 0; i < spots.Length; i++)
                Hit(board.transform, photoWall, "foto" + i, spots[i] - board.transform.position + new Vector3(0, 0, 0.03f),
                    new Vector3(0.48f, 0.32f, 0.02f));

            // Der Wagenschlüssel hängt neben der Tür an einem Brett.
            Block("Schluesselbrett", root, -1.775f, -1.75f, y + 1.3f, y + 1.55f, -6.7f, -6.3f, wood, false);
            var key = Group("Autoschluessel", root);
            key.position = new Vector3(-1.777f, y + 1.38f, -6.5f); // liegt am Brett an
            // Er hängt: der Ring oben, der Bart nach unten, die Knöpfe zum Raum.
            var hanging = Child(key, "Haengt", Vector3.zero);
            CarKeyModel(hanging);
            hanging.rotation = Quaternion.LookRotation(Vector3.back, Vector3.left);
            Take(key.gameObject, "autoschluessel", "Schlüssel nehmen", "",
                "Mein Wagenschlüssel. Der hing heute Abend noch an meiner Garderobe.", new Vector3(0.09f, 0.17f, 0.14f));

            // Kram, der nichts Gutes verspricht
            Block("Regal", root, -3.4f, -2.0f, y + 1.45f, y + 1.49f, z1 - 0.3f, z1, wood, false);
            Prop("old_gas_mask", root, new Vector3(-3.1f, y + 1.49f, z1 - 0.16f), 180, 0.3f);
            Prop("medical_box", root, new Vector3(-2.4f, y + 1.49f, z1 - 0.16f), 180, 0.4f);
            Prop("crowbar_01", root, new Vector3(-5.7f, y, z1 - 0.3f), 30, 0.8f);
            Solid(root, Prop("metal_tool_chest", root, new Vector3(-4.6f, y, z1 - 0.35f), 180, 0.9f));
            Prop("cardboard_box_01", root, new Vector3(-5.5f, y, -6.9f), 25, 0.55f);
            Prop("rubber_boots", root, new Vector3(-2.05f, y, -4.2f), -100, 0.4f);

            Prop("caged_hanging_light", root, new Vector3(-3.8f, top - 0.34f, -5.3f), 0, 0.42f);
            PointLight("Lampe", root, new Vector3(-3.8f, top - 0.45f, -5.3f), "#ffb066", 1.3f, 4.8f, true);
            PointLight("Bildschirmschein", root, new Vector3(-5.4f, y + 1.35f, -5.3f), "#7fb6a0", 0.7f, 2.4f);

            // Im Briefkasten (der ohne Namen ist deiner): der Schlüssel
            var mail = Group("Schluessel im Briefkasten", root);
            mail.position = new Vector3(0.705f, Ground + 1.29f, -0.88f);
            var lying = Child(mail, "Haengt", new Vector3(0, 0.02f, 0));
            HouseKeyModel(lying);
            lying.rotation = Quaternion.LookRotation(Vector3.forward, Vector3.right);
            Take(mail.gameObject, "schluessel", "Schlüssel nehmen", "fahrtStart",
                "Ein Schlüssel. Kein Umschlag, nur ein roter Anhänger: „HM“.", new Vector3(0.09f, 0.18f, 0.28f));
        }

        // ================= Alles, was nach den Fotos kommt =================

        static void BuildJourney(FirstPersonController player)
        {
            GameObject.Find("Game").AddComponent<Inventory>();
            monitorWall.player = player.transform;
            photoWall.player = player;
            BuildOwnCamera();
            BuildParkedCar();
            var arrival = BuildWaldruh(player);
            BuildDrive(player, arrival);
        }

        static void BuildOwnCamera()
        {
            var root = Group("Eigene Kamera");
            root.position = new Vector3(0, -40f, 0);
            var own = root.gameObject.AddComponent<OwnCamera>();
            var at = root.position;
            CameraModel(root);
            Aim(root.gameObject, new Vector3(0.12f, 0.1f, 0.1f));

            var lens = new GameObject("Bild").AddComponent<Camera>();
            lens.transform.SetParent(root, false);
            lens.transform.localPosition = new Vector3(0.012f, 0, 0.05f);
            lens.fieldOfView = 74;
            lens.nearClipPlane = 0.04f;
            lens.farClipPlane = 20f;
            lens.clearFlags = CameraClearFlags.SolidColor;
            lens.backgroundColor = Color.black;
            lens.enabled = false;
            own.lens = lens;
            var infrared = PointLight("Infrarot", root, at + new Vector3(0, 0.05f, 0.08f), "#b8d8c4", 0.7f, 4.5f);
            infrared.enabled = false;
            own.infrared = infrared;
        }

        /// <summary>Ein Becher mit Henkel und kaltem Kaffee; liefert den Körper.</summary>
        static GameObject Mug(Transform parent, Vector3 bottom, float yaw)
        {
            var body = Rod("Tasse", parent, bottom, 0.042f, 0.1f, mugRed);
            var turn = Quaternion.Euler(0, yaw, 0);
            Shape("Henkel", body.transform, Vector3.zero, MeshFactory.Tube(new[]
            {
                bottom + turn * new Vector3(0.04f, 0.078f, 0), bottom + turn * new Vector3(0.064f, 0.072f, 0),
                bottom + turn * new Vector3(0.07f, 0.052f, 0), bottom + turn * new Vector3(0.062f, 0.031f, 0),
                bottom + turn * new Vector3(0.04f, 0.024f, 0)
            }, 0.0065f), mugRed);
            Rod("Kaffee", body.transform, bottom + Vector3.up * 0.094f, 0.035f, 0.0068f, Mat("Item_Kaffee", "#241308", 0.85f));
            return body;
        }

        /// <summary>Das rote Auto vor der Haustür (gebaut in Outside): fest und mit [E] zu öffnen.</summary>
        static void BuildParkedCar()
        {
            var car = new GameObject("Mein Auto");
            car.transform.position = new Vector3(-2.7f, Street + 0.75f, 4.95f);
            car.AddComponent<BoxCollider>().size = new Vector3(4.75f, 1.5f, 1.75f);
            car.AddComponent<CarDoor>();
        }

        // ================= Fahrt =================

        static GameObject Beam(Transform parent, Vector3 from, Vector3 to, float thickness, Material material)
        {
            var beam = Box("Holm", parent, (from + to) * 0.5f, new Vector3(thickness, thickness, Vector3.Distance(from, to)),
                material, false, thickness * 0.3f);
            beam.transform.rotation = Quaternion.LookRotation(to - from);
            return beam;
        }

        /// <summary>Wer einem unterwegs begegnet. Negatives Tempo: Er kommt entgegen.</summary>
        static DriveSequence.Vehicle[] BuildTraffic(Transform world, Vector3 o, Material glare)
        {
            var tail = Mat("Fahrt_Ruecklicht", "#ff2a1c", emission: new Color(3.5f, 0.25f, 0.18f));
            var list = new List<DriveSequence.Vehicle>();

            DriveSequence.Vehicle Add(float trigger, float speed, string model, string skin, float ahead = 150f)
            {
                var car = model == "Limousine"
                    ? RetroCar(world, o, 0, skin, true, false)
                    : PsxCar(world, o, 0, model, skin);
                car.name = "Verkehr " + list.Count;
                var size = BoundsOf(car.gameObject); // Bug und Heck am Modell abgemessen
                float front = size.max.z - o.z - 0.03f, back = size.min.z - o.z + 0.03f;
                if (model == "Car8") (front, back) = (2.57f, -2.555f); // die Stoßstangen stehen weiter vor
                float side = model == "Car8" ? 0.82f : 0.62f, height = model == "Car8" ? 0.9f : 0.72f;
                var lights = CarLamps(car, side, height, front, glare);
                var beam = SpotLight("Fernlicht", lights.transform, o + new Vector3(0, 0.9f, front + 0.15f), new Vector3(5, 0, 0),
                    "#fff0d0", 60f, 30f, 70, false);
                CarLamps(car, side, height, back, tail, "Ruecklicht");
                var vehicle = new DriveSequence.Vehicle
                {
                    body = car, trigger = trigger, speed = speed, ahead = ahead, lights = lights, thought = ""
                };
                car.gameObject.SetActive(false);
                list.Add(vehicle);
                return vehicle;
            }

            Add(70, -13f, "Car3", "car3_red", 130f);
            Add(250, -18f, "Car", "car_gray");
            Add(520, -17f, "Car4", "car4_grey");
            // Ein Langsamer vor einem, der irgendwann rechts ranfährt.
            Add(720, 11f, "Car8", "Car8_grey", 70f);
            Add(880, -20f, "Limousine", "Blue");
            var dark = Add(1120, -14f, "Car8", "Car8", 140f);
            dark.dark = true;
            dark.thought = "Ein weißer Transporter. Ohne Licht.";
            Add(1290, -16f, "Car3", "car3");
            Add(1560, -17f, "Car8", "Car8_mail");
            Add(1900, -19f, "Car", "car_blue");
            return list.ToArray();
        }

        static void BuildDrive(FirstPersonController player, Transform arrival)
        {
            var o = DriveOrigin;
            var control = new GameObject("Fahrt Steuerung").AddComponent<DriveSequence>();
            var stage = Group("Fahrt");
            stage.position = o;
            var car = Group("Wagen", stage);
            car.position = o;

            var plastic = Mat("Wagen_Kunststoff", "#101116", 0.25f);
            Vector3 P(float x, float y, float z) => o + new Vector3(x, y, z);
            GameObject Part(Vector3 at, Vector3 size, Material m, float radius = 0.02f) =>
                Box("Teil", car, at, size, m, false, radius);

            // Die Limousine steht so, dass ihr Lenkrad vor dem Fahrersitz liegt (Wagenmitte bei x 0,09).
            var sedan = RetroCar(car, P(0.09f, 0, -0.25f), 0, "Red", true, false);
            var rim = CarPart(sedan, "Steering_wheel");
            var wheel = Group("Lenkrad", car);
            wheel.SetPositionAndRotation(rim.position, Quaternion.Euler(25, 0, 0)); // Achse der Lenksäule
            rim.SetParent(wheel, true);

            // Anzeigen
            var amber = new Color(1f, 0.68f, 0.35f);
            control.speedo = Label(car, "0", P(-0.36f, 1.003f, 0.43f), Quaternion.identity, 0.42f, amber, 0.2f);
            control.clock = Label(car, "03:05", P(0.1f, 0.94f, 0.43f), Quaternion.identity, 0.38f, amber, 0.24f);
            control.radio = Label(car, "FM 88,4", P(0.1f, 0.875f, 0.43f), Quaternion.identity, 0.17f, amber, 0.34f);
            PointLight("Armaturenschein", car, P(-0.2f, 1.08f, 0.3f), "#ff9a50", 0.16f, 1.3f);

            // Frontscheibe mit Regen, Wischer
            var rain = Quad("Frontscheibe", car, P(0.09f, 1.225f, 0.462f), new Vector2(1.34f, 0.58f),
                Mat("Wagen_Scheibe", "#ffffff", unlit: true, transparent: true), Quaternion.Euler(-44, 0, 0));
            rain.AddComponent<RainGlass>().speed = 0.18f;
            var wipers = new List<Transform>();
            foreach (float x in new[] { -0.33f, 0.37f })
            {
                var plane = Group("Wischerebene", car);
                plane.SetPositionAndRotation(P(x, 1.02f, 0.69f), Quaternion.Euler(-44, 0, 0));
                var arm = Group("Wischer", plane);
                arm.localPosition = Vector3.zero;
                arm.localRotation = Quaternion.identity;
                var blade = Box("Blatt", arm, arm.position, new Vector3(0.016f, 0.4f, 0.012f), black, false, 0.005f).transform;
                blade.localPosition = new Vector3(0, 0.21f, -0.015f);
                blade.localRotation = Quaternion.identity;
                wipers.Add(arm);
            }

            // Rückspiegel: eine zweite Kamera schaut nach hinten.
            Part(P(-0.02f, 1.375f, 0.285f), new Vector3(0.27f, 0.088f, 0.03f), plastic, 0.012f);
            var mirrorGlass = Quad("Spiegelglas", car, P(-0.02f, 1.375f, 0.268f), new Vector2(0.245f, 0.072f),
                Mat("Wagen_Spiegel", "#aab4c0", unlit: true));
            var mirror = new GameObject("Spiegelkamera").AddComponent<Camera>();
            mirror.transform.SetParent(car, true);
            mirror.transform.SetPositionAndRotation(P(0.09f, 1.3f, -2.9f), Quaternion.Euler(2, 180, 0));
            mirror.fieldOfView = 21;
            mirror.nearClipPlane = 0.1f;
            mirror.farClipPlane = 80f;
            mirror.clearFlags = CameraClearFlags.SolidColor;
            mirror.backgroundColor = new Color(0.008f, 0.012f, 0.022f);
            mirror.enabled = false;

            var seat = Group("Fahrersitz", car);
            seat.SetPositionAndRotation(P(-0.36f, 1.24f, -0.14f), Quaternion.identity);

            foreach (float s in new[] { -1f, 1f })
                SpotLight("Scheinwerfer", car, P(0.09f + s * 0.62f, 0.75f, 2.2f), new Vector3(4, s * 3, 0), "#ffe6bd", 220f, 60f, 62, false);
            // Breit und schwach, damit man am Rand Bäume und Häuser erkennt.
            SpotLight("Randlicht", car, P(0.09f, 1.6f, 2.3f), new Vector3(-2, 0, 0), "#d8ddf0", 90f, 38f, 130, false);

            // Die Landstraße
            var world = Group("Welt", stage);
            world.position = o;
            var road = BuildRoad(world, o);

            // Wer hinter einem herfährt: nur zwei Scheinwerfer.
            var follower = Group("Verfolger", world);
            follower.position = o;
            var glare = Mat("Fahrt_Blendlicht", "#fff4d8", emission: new Color(7f, 6f, 4.5f));
            foreach (float x in new[] { -0.62f, 0.62f })
                Box("Lampe", follower, P(x, 0.72f, 0), new Vector3(0.22f, 0.13f, 0.05f), glare, false, 0.05f);
            SpotLight("Fernlicht", follower, P(0, 0.9f, 0.2f), Vector3.zero, "#fff0d0", 90f, 24f, 50, false);

            var traffic = BuildTraffic(world, o, glare);

            var ghost = Character(world, Figur.Aussendienst, P(1.75f, 0, 60f), 180);
            ghost.name = "Mann auf der Strasse";
            Breathe(ghost, 16);
            var intruder = Character(null, Figur.Aussendienst, new Vector3(0, -60f, 0), 0);
            intruder.name = "Mann im Zimmer";
            Breathe(intruder, 15);

            var home = Group("Ankunft Zuhause", null);
            home.SetPositionAndRotation(new Vector3(-2.7f, Walk + 0.03f, 3.3f), Quaternion.Euler(0, 105, 0));

            control.player = player;
            control.stage = stage;
            control.seat = seat;
            control.world = world;
            control.chunks = road.chunks;
            control.blinkers = road.blinkers.ToArray();
            control.obstacles = road.obstacles.ToArray();
            control.vehicles = traffic;
            control.wheel = wheel;
            control.wipers = wipers.ToArray();
            control.follower = follower;
            control.ghost = ghost;
            control.intruder = intruder;
            control.arrivalSpawn = arrival;
            control.homeSpawn = home;
            control.mirror = mirror;
            control.mirrorGlass = mirrorGlass.GetComponent<Renderer>();
        }
    }
}
