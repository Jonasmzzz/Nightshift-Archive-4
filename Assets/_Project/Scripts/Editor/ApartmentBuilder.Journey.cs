using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Nachtschicht.EditorTools
{
    /// <summary>
    /// Das Kapitel vor dem Finale: der Hausmeisterraum im Erdgeschoss, die eigene Kamera, die Fahrt durch die
    /// Nacht (Wagen von innen samt Landstraße) und die Güterhalle am Ziel. Fahrt und Halle liegen weit neben
    /// der Wohnung und sind so nie zu sehen, wenn man nicht dort ist.
    /// </summary>
    public static partial class ApartmentBuilder
    {
        const float CaretakerDoorSouth = -5.65f, CaretakerDoorNorth = -4.75f;
        static readonly Vector3 DriveOrigin = new Vector3(400, 0, 0), HallOrigin = new Vector3(600, 0, 0);
        static MonitorWall monitorWall;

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
                "„Güterhalle 3, Hafenstraße. Platte nicht vor Freitag abholen.“",
                "Darunter, eingekreist: Platz 4. 03:30.");

            var book = Box("Notizbuch", root, new Vector3(-5.45f, y + 0.775f, -6.0f), new Vector3(0.24f, 0.03f, 0.3f), leather, false, 0.006f);
            Aim(book, new Vector3(0.26f, 0.07f, 0.32f));
            Inspect(book.transform, "notizbuch", "Notizbuch aufschlagen",
                "Vier Plätze, vier Namen. Hinter jedem eine Uhrzeit.",
                "Demir, 02:10. Kurz, 03:05. Winter, durchgestrichen. Hinter meinem Platz: 03:30.",
                "Letzte Zeile: „Wohnt im Haus. Sehr praktisch.“");

            var mug = Rod("Tasse unten", root, new Vector3(-5.3f, y + 0.76f, -5.15f), 0.042f, 0.1f, mugRed);
            var grip = mug.AddComponent<BoxCollider>();
            grip.center = new Vector3(0, 0.05f, 0);
            grip.size = new Vector3(0.12f, 0.12f, 0.12f);
            Inspect(mug.transform, "tasse_unten", "Tasse anfassen", "Noch warm.");

            // Fotowand an der Südwand
            var wallOfPhotos = Group("Fotowand", root);
            var prints = new[] { "foto_tuer", "cam_platz4", "cam_fenster", "kand_tobi_0", "kand_mutter_0", "schlafclip_3" };
            var random = new System.Random(17);
            for (int i = 0; i < prints.Length; i++)
            {
                var at = new Vector3(-4.55f + i % 3 * 0.6f, y + 1.72f - i / 3 * 0.46f, z0 + 0.012f);
                float tilt = (float)random.NextDouble() * 10f - 5f;
                Quad("Abzug", wallOfPhotos, at, new Vector2(0.48f, 0.32f), Print(prints[i]), Quaternion.Euler(0, 180, tilt));
                Box("Nadel", wallOfPhotos, at + new Vector3(0, 0.14f, 0.008f), Vector3.one * 0.018f, mugRed, false, 0.008f);
            }
            var board = new GameObject("Flaeche");
            board.transform.SetParent(wallOfPhotos, true);
            board.transform.position = new Vector3(-3.95f, y + 1.49f, z0 + 0.03f);
            Aim(board, new Vector3(1.8f, 0.85f, 0.05f));
            Inspect(board.transform, "fotowand", "Fotos ansehen",
                "Meine Tür. Mein Schreibtisch. Ich, wie ich schlafe.",
                "Die sind nicht alle von den Kameras. Manche sind von ganz nah.");

            // Der Wagenschlüssel hängt neben der Tür an einem Brett.
            Block("Schluesselbrett", root, -1.775f, -1.75f, y + 1.3f, y + 1.55f, -6.7f, -6.3f, wood, false);
            var key = Group("Autoschluessel", root);
            key.position = new Vector3(-1.795f, y + 1.38f, -6.5f);
            Box("Kopf", key, key.position + Vector3.up * 0.035f, new Vector3(0.018f, 0.05f, 0.05f), black, false, 0.008f);
            Box("Bart", key, key.position + Vector3.down * 0.025f, new Vector3(0.008f, 0.075f, 0.016f), chrome, false, 0.002f);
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
            var brass = Mat("Messing", "#c89a3e", 0.7f, metallic: 0.9f);
            Box("Bart", mail, mail.position + new Vector3(-0.006f, 0.004f, 0), new Vector3(0.03f, 0.008f, 0.03f), brass, false, 0.002f);
            Box("Anhaenger", mail, mail.position + new Vector3(0.012f, -0.03f, 0.02f), new Vector3(0.006f, 0.05f, 0.032f), mugRed, false, 0.002f);
            Take(mail.gameObject, "schluessel", "Schlüssel nehmen", "fahrtStart",
                "Ein Schlüssel. Kein Umschlag, nur ein roter Anhänger: „HM“.", new Vector3(0.09f, 0.18f, 0.28f));
        }

        // ================= Alles, was nach den Fotos kommt =================

        static void BuildJourney(FirstPersonController player)
        {
            GameObject.Find("Game").AddComponent<Inventory>();
            monitorWall.player = player.transform;
            BuildOwnCamera();
            BuildParkedCar();
            var hallSpawn = BuildWarehouse(player);
            BuildDrive(player, hallSpawn);
        }

        static void BuildOwnCamera()
        {
            var root = Group("Eigene Kamera");
            root.position = new Vector3(0, -40f, 0);
            var own = root.gameObject.AddComponent<OwnCamera>();
            var at = root.position;
            Box("Gehaeuse", root, at, new Vector3(0.078f, 0.056f, 0.046f), dark, false, 0.01f);
            Box("Linse", root, at + new Vector3(0.012f, 0, 0.028f), new Vector3(0.032f, 0.032f, 0.014f), black, false, 0.012f);
            Box("Leuchte", root, at + new Vector3(-0.022f, 0.014f, 0.025f), Vector3.one * 0.008f,
                Mat("KameraLed", "#ff3a28", unlit: true), false, 0.003f);
            Box("Fuss", root, at + new Vector3(0, -0.036f, 0), new Vector3(0.05f, 0.016f, 0.05f), black, false, 0.006f);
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

        /// <summary>Das rote Auto vor der Haustür (gebaut in Outside): fest und mit [E] zu öffnen.</summary>
        static void BuildParkedCar()
        {
            var car = new GameObject("Mein Auto");
            car.transform.position = new Vector3(-2.7f, Street + 0.75f, 4.95f);
            car.AddComponent<BoxCollider>().size = new Vector3(4.2f, 1.4f, 1.75f);
            car.AddComponent<CarDoor>();
        }

        // ================= Güterhalle =================

        static Transform BuildWarehouse(FirstPersonController player)
        {
            var root = Group("Gueterhalle");
            var o = HallOrigin;
            var floorMat = AssetLibrary.Surface("Halle_Boden", "painted_concrete", 3f, "#5a5d60", 0.8f, 1f);
            var wallMat = AssetLibrary.Surface("Halle_Wand", "peeling_painted_wall", 4f, "#6c675f", 0.35f, 1.2f);
            var rust = AssetLibrary.Surface("Halle_Regal", "rusty_painted_metal", 1f, "#55595c", 0.8f, 1f);
            var green = Mat("Halle_LedGruen", "#38ff7a", emission: new Color(0.2f, 3f, 0.8f));
            var red = Mat("Halle_LedRot", "#ff3a28", emission: new Color(3f, 0.3f, 0.2f));

            void Wall(string name, float x0, float x1, float y0, float y1, float z0, float z1, Material m) =>
                Block(name, root, o.x + x0, o.x + x1, y0, y1, z0, z1, m);

            Wall("Boden", -8f, 8f, -0.2f, 0f, -0.3f, 26f, floorMat);
            Wall("Decke", -8f, 8f, 5f, 5.2f, -0.3f, 26f, wallMat);
            Wall("West", -8.3f, -8f, 0f, 5f, -0.3f, 26f, wallMat);
            Wall("Ost", 8f, 8.3f, 0f, 5f, -0.3f, 26f, wallMat);
            Wall("Sued", -8f, 8f, 0f, 5f, -0.3f, 0f, wallMat);
            Wall("Nord", -8f, 8f, 0f, 5f, 26f, 26.3f, wallMat);

            // Rolltor hinter einem: der Weg zurück zum Auto
            var gate = Box("Rolltor", root, o + new Vector3(0, 1.25f, 0.04f), new Vector3(2.2f, 2.5f, 0.08f), rust, true, 0.01f);
            for (int i = 0; i < 9; i++)
                Box("Lamelle", root, o + new Vector3(0, 0.2f + i * 0.27f, 0.09f), new Vector3(2.2f, 0.04f, 0.03f), metal, false, 0.01f);
            gate.AddComponent<CarDoor>().homeward = true;
            Label(root, "AUSGANG", o + new Vector3(0, 2.75f, 0.06f), Quaternion.Euler(0, 180, 0), 2.2f, new Color(0.35f, 0.9f, 0.5f));

            // Serverregale links und rechts vom Mittelgang
            var batch = new GeometryBatch();
            var random = new System.Random(29);
            foreach (float x in new[] { -4.6f, -2.1f, 2.1f, 4.6f })
            {
                for (float z = 7f; z < 18f; z += 1.5f)
                {
                    foreach (float side in new[] { -0.42f, 0.42f })
                    foreach (float end in new[] { -0.66f, 0.66f })
                        batch.Box(rust, o + new Vector3(x + side, 1.15f, z + end), new Vector3(0.05f, 2.3f, 0.05f));
                    for (int shelf = 0; shelf < 4; shelf++)
                    {
                        float h = 0.18f + shelf * 0.6f;
                        batch.Box(rust, o + new Vector3(x, h, z), new Vector3(0.9f, 0.04f, 1.38f));
                        for (int slot = 0; slot < 3; slot++)
                        {
                            if (random.Next(5) == 0) continue;
                            var at = o + new Vector3(x, h + 0.15f, z - 0.44f + slot * 0.44f);
                            batch.Box(black, at, new Vector3(0.74f, 0.24f, 0.36f));
                            float facing = x < 0 ? 0.375f : -0.375f;
                            batch.Box(random.Next(9) == 0 ? red : green, at + new Vector3(facing, 0.05f, 0.1f),
                                new Vector3(0.008f, 0.018f, 0.018f));
                        }
                    }
                }
                var block = new GameObject("Regalkollision").AddComponent<BoxCollider>();
                block.transform.SetParent(root, true);
                block.transform.position = o + new Vector3(x, 1.2f, 12.25f);
                block.size = new Vector3(0.95f, 2.4f, 11.9f);
            }
            batch.Build(root);

            // Hinten: ihr Stuhl
            var chair = Prop("painted_wooden_chair_01", root, o + new Vector3(-0.2f, 0, 22.4f), 180, 1.1f);
            Solid(root, chair);
            var seat = new GameObject("Stuhlflaeche");
            seat.transform.SetParent(root, true);
            seat.transform.position = o + new Vector3(-0.2f, 0.55f, 22.4f);
            Aim(seat, new Vector3(0.7f, 1.1f, 0.7f));
            Inspect(seat.transform, "halle_stuhl", "Stuhl ansehen",
                "Ihr Stuhl. Die Kette ist nicht durchgesägt. Jemand hat sie aufgeschlossen.",
                "Auf dem Boden ein Pappschild: „ich lebe noch“. Darunter, frisch: „und ich bin draußen“.");
            Shape("Kette", root, Vector3.zero, MeshFactory.Tube(MeshFactory.Bezier(o + new Vector3(-0.45f, 0.5f, 22.4f),
                o + new Vector3(-0.9f, 0.02f, 22.2f), o + new Vector3(-1.1f, 0.02f, 23f), o + new Vector3(-1.5f, 0.015f, 22.6f)), 0.016f), chrome);
            Box("Pappschild", root, o + new Vector3(0.45f, 0.008f, 22.05f), new Vector3(0.5f, 0.012f, 0.32f), cardboard, false, 0.002f)
                .transform.rotation = Quaternion.Euler(0, 17, 0);
            Label(root, "PLATZ 4", o + new Vector3(0, 2.7f, 25.97f), Quaternion.identity, 9f, new Color(0.55f, 0.06f, 0.05f), 5f);
            for (int i = 0; i < 5; i++)
                Quad("Abzug", root, o + new Vector3(-1.6f + i * 0.8f, 1.6f, 25.98f), new Vector2(0.62f, 0.42f),
                    Print(new[] { "cam_platz4", "foto_tuer", "schlafclip_8", "cam_fenster", "schlafclip_1" }[i]),
                    Quaternion.Euler(0, 0, i * 3 - 6));

            // Der Arbeitsplatz mit der Platte
            Wall("Tisch", 1.3f, 2.9f, 0.72f, 0.76f, 21.4f, 22.2f, wood);
            foreach (float x in new[] { 1.36f, 2.84f }) Wall("Bein", x - 0.03f, x + 0.03f, 0f, 0.72f, 21.77f, 21.83f, dark);
            Box("Monitor", root, o + new Vector3(2.4f, 1.05f, 22.05f), new Vector3(0.62f, 0.4f, 0.04f), black, false, 0.01f);
            Quad("Schirm", root, o + new Vector3(2.4f, 1.05f, 22.028f), new Vector2(0.58f, 0.36f), Mat("Halle_Schirm", "#0d2a1c", unlit: true));
            Label(root, "212 NÄCHTE", o + new Vector3(2.4f, 1.1f, 22.02f), Quaternion.identity, 0.7f, new Color(0.45f, 1f, 0.65f), 0.55f);
            var disk = Group("Festplatte", root);
            disk.position = o + new Vector3(1.75f, 0.785f, 21.62f);
            Box("Gehaeuse", disk, disk.position, new Vector3(0.14f, 0.038f, 0.2f), metal, false, 0.008f);
            Box("Leuchte", disk, disk.position + new Vector3(0, 0.022f, -0.07f), new Vector3(0.02f, 0.006f, 0.008f),
                Mat("Halle_LedBlau", "#3f8cff", emission: new Color(0.4f, 1.2f, 3f)), false, 0.002f);
            Take(disk.gameObject, "festplatte", "Festplatte nehmen", "",
                "Auf dem Etikett steht das Datum von heute. Und „Platz 4, Finale“.", new Vector3(0.2f, 0.1f, 0.26f));

            Solid(root, Prop("covered_car", root, o + new Vector3(5.6f, 0, 3.4f), 8, 4.3f));
            foreach (var (model, at, size) in new[]
                     {
                         ("barrel_stove", new Vector3(-6.6f, 0, 2.5f), 1.1f), ("plastic_jerrycan", new Vector3(-5.9f, 0, 3.4f), 0.5f),
                         ("old_tyre", new Vector3(-6.9f, 0, 4.6f), 0.8f), ("cardboard_box_01", new Vector3(3.6f, 0, 23.6f), 0.7f),
                         ("metal_stool_01", new Vector3(1.9f, 0, 20.8f), 0.6f), ("concrete_road_barrier", new Vector3(-5.6f, 0, 20.8f), 1.8f)
                     })
                Solid(root, Prop(model, root, o + at, 35, size));

            foreach (var (at, color, power, range) in new[]
                     {
                         (new Vector3(0, 4.3f, 3f), "#ffd9a0", 9f, 9f), (new Vector3(0, 4.3f, 12f), "#b8c8ff", 5f, 8f),
                         (new Vector3(0, 3.6f, 22.2f), "#ffcf94", 8f, 6f), (new Vector3(-6.8f, 3f, 14f), "#ff4030", 2.5f, 6f)
                     })
            {
                Prop("caged_hanging_light", root, o + at + Vector3.up * 0.1f, 0, 0.45f);
                PointLight("Hallenlicht", root, o + at, color, power, range, at.z > 20f);
            }
            PointLight("Leuchtdioden", root, o + new Vector3(0, 1.4f, 14f), "#40ff90", 0.8f, 6f);

            // Er ist nicht der Einzige: Zwischen den Regalen steht plötzlich einer.
            var spot = o + new Vector3(-3.35f, 0, 9.5f);
            var man = Character(root, Figur.Aussendienst, spot, 0);
            man.name = "Mann in der Halle";
            Breathe(man, 13);
            man.gameObject.AddComponent<AppearsUnseen>().flag = "halleMann";

            var zone = Group("Bei ihm in der Halle", root).gameObject.AddComponent<PlayerZone>();
            zone.player = player.transform;
            zone.flag = "halleNah";
            zone.requires = "halleMann";
            zone.areas = new[] { new Bounds(spot + new Vector3(0.9f, 0.9f, 0), new Vector3(3.6f, 2f, 3f)) };

            var spawn = Group("Ankunft Halle", root);
            spawn.SetPositionAndRotation(o + new Vector3(0, 0.03f, 1.6f), Quaternion.identity);
            return spawn;
        }

        // ================= Fahrt =================

        static GameObject Beam(Transform parent, Vector3 from, Vector3 to, float thickness, Material material)
        {
            var beam = Box("Holm", parent, (from + to) * 0.5f, new Vector3(thickness, thickness, Vector3.Distance(from, to)),
                material, false, thickness * 0.3f);
            beam.transform.rotation = Quaternion.LookRotation(to - from);
            return beam;
        }

        static void BuildDrive(FirstPersonController player, Transform hallSpawn)
        {
            var o = DriveOrigin;
            var control = new GameObject("Fahrt Steuerung").AddComponent<DriveSequence>();
            var stage = Group("Fahrt");
            stage.position = o;
            var car = Group("Wagen", stage);
            car.position = o;

            var paint = Mat("Wagen_Lack", "#5c1418", 0.86f, metallic: 0.55f);
            var plastic = Mat("Wagen_Kunststoff", "#101116", 0.25f);
            var cloth = Mat("Wagen_Stoff", "#17191f", 0.05f);
            Vector3 P(float x, float y, float z) => o + new Vector3(x, y, z);
            GameObject Part(Vector3 at, Vector3 size, Material m, float radius = 0.02f) =>
                Box("Teil", car, at, size, m, false, radius);

            // Armaturenbrett, Haube, Holme, Dach, Türen, Sitze
            Part(P(0, 0.86f, 0.66f), new Vector3(1.62f, 0.2f, 0.34f), plastic, 0.07f);
            Part(P(0, 0.6f, 0.74f), new Vector3(1.62f, 0.36f, 0.1f), plastic);
            Part(P(-0.36f, 0.972f, 0.6f), new Vector3(0.36f, 0.05f, 0.16f), plastic);
            Part(P(0, 0.955f, 0.85f), new Vector3(1.66f, 0.04f, 0.12f), black, 0.01f);
            Part(P(0, 0.82f, 1.55f), new Vector3(1.62f, 0.14f, 1.3f), paint, 0.06f);
            foreach (float s in new[] { -1f, 1f })
            {
                Beam(car, P(s * 0.82f, 0.95f, 0.86f), P(s * 0.7f, 1.57f, 0.2f), 0.075f, plastic);
                Part(P(s * 0.86f, 0.66f, -0.1f), new Vector3(0.09f, 0.6f, 1.95f), plastic, 0.03f);
                Part(P(s * 0.83f, 0.975f, -0.1f), new Vector3(0.07f, 0.035f, 1.9f), paint, 0.012f);
                Part(P(s * 0.8f, 1.28f, -0.62f), new Vector3(0.07f, 0.62f, 0.13f), plastic);
                Beam(car, P(s * 0.7f, 1.57f, 0.2f), P(s * 0.74f, 1.57f, -0.9f), 0.07f, plastic);
            }
            Beam(car, P(-0.7f, 1.57f, 0.2f), P(0.7f, 1.57f, 0.2f), 0.085f, plastic);
            Part(P(0, 1.615f, -0.4f), new Vector3(1.5f, 0.05f, 1.25f), cloth);
            Part(P(0, 0.28f, 0), new Vector3(1.75f, 0.05f, 2.0f), cloth);
            Part(P(0.38f, 0.56f, -0.05f), new Vector3(0.5f, 0.14f, 0.5f), cloth, 0.06f);
            Part(P(0.38f, 0.96f, -0.36f), new Vector3(0.5f, 0.74f, 0.14f), cloth, 0.06f);
            Part(P(0, 0.72f, -1.02f), new Vector3(1.55f, 0.9f, 0.2f), cloth, 0.08f);
            Part(P(0, 0.62f, 0.25f), new Vector3(0.2f, 0.16f, 0.9f), plastic, 0.05f);
            Part(P(-0.02f, 0.78f, 0.28f), new Vector3(0.035f, 0.16f, 0.035f), black);

            // Lenkrad
            var wheel = Group("Lenkrad", car);
            wheel.SetPositionAndRotation(P(-0.36f, 0.86f, 0.36f), Quaternion.Euler(18, 0, 0));
            var ring = new Vector3[29];
            for (int i = 0; i < ring.Length; i++)
            {
                float a = i / 28f * Mathf.PI * 2f;
                ring[i] = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * 0.18f;
            }
            Shape("Kranz", wheel, wheel.position, MeshFactory.Tube(ring, 0.018f, 10), plastic, wheel.rotation);
            foreach (float angle in new[] { 0f, 180f, 270f })
            {
                var spoke = Box("Speiche", wheel, wheel.position, new Vector3(0.17f, 0.032f, 0.02f), plastic, false, 0.008f).transform;
                spoke.localRotation = Quaternion.Euler(0, 0, angle);
                spoke.localPosition = spoke.localRotation * new Vector3(0.09f, 0, 0);
            }
            var hub = Box("Nabe", wheel, wheel.position, new Vector3(0.09f, 0.07f, 0.035f), plastic, false, 0.016f).transform;
            hub.localPosition = Vector3.zero;
            hub.localRotation = Quaternion.identity;

            // Anzeigen
            var amber = new Color(1f, 0.68f, 0.35f);
            control.speedo = Label(car, "0", P(-0.36f, 0.915f, 0.484f), Quaternion.identity, 0.42f, amber, 0.2f);
            control.clock = Label(car, "03:05", P(0.03f, 0.925f, 0.484f), Quaternion.identity, 0.38f, amber, 0.24f);
            control.radio = Label(car, "FM 88,4", P(0.03f, 0.865f, 0.484f), Quaternion.identity, 0.17f, amber, 0.34f);
            PointLight("Armaturenschein", car, P(-0.2f, 1.08f, 0.3f), "#ff9a50", 0.16f, 1.3f);

            // Frontscheibe mit Regen, Wischer
            var rain = Quad("Frontscheibe", car, P(0, 1.26f, 0.53f), new Vector2(1.52f, 0.9f),
                Mat("Wagen_Scheibe", "#ffffff", unlit: true, transparent: true), Quaternion.Euler(-47, 0, 0));
            rain.AddComponent<RainGlass>().speed = 0.18f;
            var wipers = new List<Transform>();
            foreach (float x in new[] { -0.42f, 0.3f })
            {
                var plane = Group("Wischerebene", car);
                plane.SetPositionAndRotation(P(x, 0.975f, 0.8f), Quaternion.Euler(-47, 0, 0));
                var arm = Group("Wischer", plane);
                arm.localPosition = Vector3.zero;
                arm.localRotation = Quaternion.identity;
                var blade = Box("Blatt", arm, arm.position, new Vector3(0.016f, 0.48f, 0.012f), black, false, 0.005f).transform;
                blade.localPosition = new Vector3(0, 0.25f, -0.015f);
                blade.localRotation = Quaternion.identity;
                wipers.Add(arm);
            }

            // Rückspiegel: eine zweite Kamera schaut nach hinten.
            Part(P(0.03f, 1.45f, 0.37f), new Vector3(0.29f, 0.092f, 0.03f), plastic, 0.012f);
            var mirrorGlass = Quad("Spiegelglas", car, P(0.03f, 1.45f, 0.352f), new Vector2(0.265f, 0.076f),
                Mat("Wagen_Spiegel", "#aab4c0", unlit: true));
            var mirror = new GameObject("Spiegelkamera").AddComponent<Camera>();
            mirror.transform.SetParent(car, true);
            mirror.transform.SetPositionAndRotation(P(0, 1.3f, -1.3f), Quaternion.Euler(2, 180, 0));
            mirror.fieldOfView = 21;
            mirror.nearClipPlane = 0.1f;
            mirror.farClipPlane = 80f;
            mirror.clearFlags = CameraClearFlags.SolidColor;
            mirror.backgroundColor = new Color(0.008f, 0.012f, 0.022f);
            mirror.enabled = false;

            var seat = Group("Fahrersitz", car);
            seat.SetPositionAndRotation(P(-0.36f, 1.25f, -0.08f), Quaternion.identity);

            foreach (float s in new[] { -1f, 1f })
                SpotLight("Scheinwerfer", car, P(s * 0.62f, 0.75f, 2.3f), new Vector3(4, s * 3, 0), "#ffe6bd", 220f, 60f, 62, false);

            // Die Landstraße
            var world = Group("Welt", stage);
            world.position = o;
            var earth = Mat("Fahrt_Erde", "#0b0f0c", 0.02f);
            var bark = Mat("Fahrt_Stamm", "#1d1713", 0.05f);
            var leaves = Mat("Fahrt_Laub", "#0d1a14", 0.02f);
            var post = Mat("Fahrt_Pfosten", "#c8cac4", 0.2f);
            var reflector = Mat("Fahrt_Reflektor", "#ffb040", emission: new Color(2.2f, 1.2f, 0.2f));
            var road = Mat("Fahrt_Asphalt", "#17191d", 0.62f);
            Box("Fahrbahn", world, P(0, -0.1f, 70), new Vector3(7.6f, 0.2f, 220f), road, false, 0.001f);
            Box("Erde", world, P(0, -0.17f, 70), new Vector3(120f, 0.2f, 220f), earth, false, 0.001f);
            foreach (float x in new[] { -3.5f, 3.5f })
                Box("Randlinie", world, P(x, 0.004f, 70), new Vector3(0.12f, 0.008f, 220f), outMarking, false, 0.001f);

            var pieces = Group("Teile", world);
            pieces.position = o;
            for (float z = -28f; z < 170f; z += 8f)
                Box("Mittelstrich", pieces, P(0, 0.006f, z), new Vector3(0.14f, 0.008f, 3f), outMarking, false, 0.001f);
            for (float z = -29f; z < 170f; z += 12.5f)
                foreach (float x in new[] { -4.5f, 4.5f })
                {
                    var holder = Group("Pfosten", pieces);
                    holder.position = P(x, 0, z);
                    Box("Stiel", holder, P(x, 0.5f, z), new Vector3(0.11f, 1f, 0.09f), post, false, 0.02f);
                    Box("Reflektor", holder, P(x, 0.82f, z - 0.05f), new Vector3(0.06f, 0.14f, 0.012f), reflector, false, 0.004f);
                }

            var random = new System.Random(53);
            var cone = MeshFactory.Lathe("fahrtbaum", new[]
            {
                new Vector2(0, 0), new Vector2(1f, 0.05f), new Vector2(0.55f, 0.9f), new Vector2(0.72f, 0.95f),
                new Vector2(0.3f, 1.8f), new Vector2(0.42f, 1.85f), new Vector2(0, 2.7f)
            }, 9);
            for (int i = 0; i < 110; i++)
            {
                float x = (i % 2 == 0 ? -1 : 1) * (6.2f + (float)random.NextDouble() * (i % 3 == 0 ? 20f : 7f));
                float z = -28f + (float)random.NextDouble() * 198f, size = 0.9f + (float)random.NextDouble() * 1.3f;
                var tree = Group("Baum", pieces);
                tree.position = P(x, 0, z);
                Rod("Stamm", tree, P(x, 0, z), 0.12f * size, 1.4f * size, bark, 7);
                var crown = Shape("Krone", tree, P(x, 1f * size, z), cone, leaves,
                    Quaternion.Euler(0, (float)random.NextDouble() * 360f, 0));
                crown.transform.localScale = Vector3.one * size * 1.25f;
            }
            for (float z = 10f; z < 170f; z += 50f)
            {
                var lamp = Group("Laterne", pieces);
                lamp.position = P(4.9f, 0, z);
                Rod("Mast", lamp, P(4.9f, 0, z), 0.07f, 5.2f, outIron, 8);
                Box("Ausleger", lamp, P(4.4f, 5.2f, z), new Vector3(1.1f, 0.08f, 0.08f), outIron, false, 0.02f);
                Box("Glas", lamp, P(3.95f, 5.12f, z), new Vector3(0.34f, 0.1f, 0.24f), outLampGlass, false, 0.04f);
                PointLight("Licht", lamp, P(3.9f, 4.9f, z), "#ffb566", 30f, 13f);
            }

            // Wer hinter einem herfährt: nur zwei Scheinwerfer.
            var follower = Group("Verfolger", stage);
            follower.position = o;
            var glare = Mat("Fahrt_Blendlicht", "#fff4d8", emission: new Color(7f, 6f, 4.5f));
            foreach (float x in new[] { -0.62f, 0.62f })
                Box("Lampe", follower, P(x, 0.72f, -13f), new Vector3(0.22f, 0.13f, 0.05f), glare, false, 0.05f);
            SpotLight("Fernlicht", follower, P(0, 0.9f, -12.8f), Vector3.zero, "#fff0d0", 90f, 24f, 50, false);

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
            control.pieces = pieces;
            control.wheel = wheel;
            control.wipers = wipers.ToArray();
            control.follower = follower;
            control.ghost = ghost;
            control.intruder = intruder;
            control.hallSpawn = hallSpawn;
            control.homeSpawn = home;
            control.mirror = mirror;
            control.mirrorGlass = mirrorGlass.GetComponent<Renderer>();
        }
    }
}
