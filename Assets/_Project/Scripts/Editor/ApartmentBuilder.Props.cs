using UnityEngine;

namespace Nachtschicht.EditorTools
{
    public static partial class ApartmentBuilder
    {
        static readonly Vector3 ScreenCenter = new Vector3(-0.3f, 1.06f, 1.92f);

        static Light lampLight, lampFill;
        static GameObject lampRoot;
        static Renderer[] lampBulbs;

        // ================= Rohbau =================

        static void BuildShell()
        {
            var room = Group("Raum");
            Box("Boden", room, new Vector3(0, -0.05f, 0.2f), new Vector3(4.7f, 0.1f, 4.3f), floor, true, 0.001f);
            Box("Decke", room, new Vector3(0, 2.65f, 0.2f), new Vector3(4.7f, 0.1f, 4.3f), ceiling, true, 0.001f);
            void Wall(string name, Vector3 center, Vector3 size) => Box(name, room, center, size, wall, true, 0.004f);
            Wall("Wand West", new Vector3(-2.275f, 1.3f, 0.2f), new Vector3(0.15f, 2.6f, 4.3f));
            Wall("Wand Ost", new Vector3(2.275f, 1.3f, 0.2f), new Vector3(0.15f, 2.6f, 4.3f));
            Wall("Wand Nord links", new Vector3(-1.875f, 1.3f, 2.275f), new Vector3(0.95f, 2.6f, 0.15f));
            Wall("Wand Nord rechts", new Vector3(1.575f, 1.3f, 2.275f), new Vector3(1.55f, 2.6f, 0.15f));
            Wall("Bruestung", new Vector3(-0.3f, 0.45f, 2.275f), new Vector3(2.2f, 0.9f, 0.15f));
            Wall("Sturz Fenster", new Vector3(-0.3f, 2.4f, 2.275f), new Vector3(2.2f, 0.4f, 0.15f));
            Wall("Wand Sued links", new Vector3(-0.775f, 1.3f, -1.875f), new Vector3(3.15f, 2.6f, 0.15f));
            Wall("Wand Sued rechts", new Vector3(2.175f, 1.3f, -1.875f), new Vector3(0.35f, 2.6f, 0.15f));
            Wall("Sturz Flur", new Vector3(1.4f, 2.4f, -1.875f), new Vector3(1.2f, 0.4f, 0.15f));

            void Skirting(Vector3 center, Vector3 size) => Box("Fussleiste", room, center, size, trim, false, 0.005f);
            Skirting(new Vector3(-2.19f, 0.035f, 0.2f), new Vector3(0.022f, 0.07f, 4f));
            Skirting(new Vector3(2.19f, 0.035f, 0.2f), new Vector3(0.022f, 0.07f, 4f));
            Skirting(new Vector3(0, 0.035f, 2.19f), new Vector3(4.4f, 0.07f, 0.022f));
            Skirting(new Vector3(-0.7f, 0.035f, -1.79f), new Vector3(3f, 0.07f, 0.022f));

            var hall = Group("Flur");
            Box("Boden", hall, new Vector3(1.4f, -0.05f, -3.025f), new Vector3(1.5f, 0.1f, 2.15f), floor, true, 0.001f);
            Box("Decke", hall, new Vector3(1.4f, 2.65f, -3.025f), new Vector3(1.5f, 0.1f, 2.15f), ceiling, true, 0.001f);
            Box("Wand West", hall, new Vector3(0.725f, 1.3f, -3.025f), new Vector3(0.15f, 2.6f, 2.15f), wall, true, 0.004f);
            Box("Wand Ost", hall, new Vector3(2.075f, 1.3f, -3.025f), new Vector3(0.15f, 2.6f, 2.15f), wall, true, 0.004f);
            Box("Wand Ende", hall, new Vector3(1.4f, 1.3f, -4.075f), new Vector3(1.5f, 2.6f, 0.15f), wall, true, 0.004f);
            Box("Fussleiste", hall, new Vector3(0.81f, 0.035f, -2.95f), new Vector3(0.022f, 0.07f, 2f), trim, false, 0.005f);
            Box("Fussleiste", hall, new Vector3(1.99f, 0.035f, -2.95f), new Vector3(0.022f, 0.07f, 2f), trim, false, 0.005f);
        }

        // ================= Wohnungstür =================

        static void BuildFrontDoor()
        {
            var root = Group("Wohnungstuer");
            var doorPaint = Mat("Tuerlack", "#6d5646", 0.4f);
            Box("Rahmen links", root, new Vector3(0.885f, 1.09f, -3.965f), new Vector3(0.08f, 2.18f, 0.09f), trim, true, 0.012f);
            Box("Rahmen rechts", root, new Vector3(1.915f, 1.09f, -3.965f), new Vector3(0.08f, 2.18f, 0.09f), trim, true, 0.012f);
            Box("Rahmen oben", root, new Vector3(1.4f, 2.16f, -3.965f), new Vector3(1.11f, 0.08f, 0.09f), trim, true, 0.012f);
            var slab = Box("Tuerblatt", root, new Vector3(1.4f, 1.065f, -3.975f), new Vector3(0.95f, 2.09f, 0.05f), doorPaint);
            var frontDoor = slab.AddComponent<FrontDoor>();
            // An der Klinke geht es im Finale nach draußen.
            var handle = Group("Klinkengriff", root);
            handle.position = new Vector3(1.09f, 1.02f, -3.89f);
            handle.gameObject.AddComponent<BoxCollider>().size = new Vector3(0.22f, 0.14f, 0.07f);
            handle.gameObject.AddComponent<FleeExit>().door = frontDoor;

            // Kassetten
            foreach (var (y, h) in new[] { (1.82f, 0.26f), (0.55f, 0.66f) })
            {
                Box("Kassette", root, new Vector3(1.4f, y, -3.95f), new Vector3(0.66f, h, 0.012f), doorPaint, false, 0.006f);
                Box("Fuellung", root, new Vector3(1.4f, y, -3.944f), new Vector3(0.58f, h - 0.08f, 0.012f), doorPaint, false, 0.006f);
            }

            var upright = Quaternion.Euler(90, 0, 0);
            Rod("Rosette", root, new Vector3(1.04f, 1.02f, -3.951f), 0.032f, 0.008f, chrome).transform.rotation = upright;
            Rod("Hals", root, new Vector3(1.04f, 1.02f, -3.951f), 0.011f, 0.05f, chrome).transform.rotation = upright;
            Box("Klinke", root, new Vector3(1.09f, 1.02f, -3.9f), new Vector3(0.13f, 0.024f, 0.022f), chrome, false, 0.011f);
            Rod("Schloss", root, new Vector3(1.04f, 1.2f, -3.951f), 0.03f, 0.008f, chrome).transform.rotation = upright;
            var knob = Group("Riegel", root);
            knob.position = new Vector3(1.04f, 1.2f, -3.935f);
            Box("Drehknauf", knob, knob.position, new Vector3(0.016f, 0.062f, 0.022f), metal, false, 0.007f);
            frontDoor.lockKnob = knob;

            var peephole = Group("Spion", root);
            peephole.position = new Vector3(1.4f, 1.55f, -3.943f);
            Rod("Ring", peephole, new Vector3(1.4f, 1.55f, -3.952f), 0.028f, 0.012f, chrome).transform.rotation = upright;
            Rod("Linse", peephole, new Vector3(1.4f, 1.55f, -3.946f), 0.013f, 0.01f, black).transform.rotation = upright;
            peephole.gameObject.AddComponent<BoxCollider>().size = new Vector3(0.1f, 0.1f, 0.04f);
            peephole.gameObject.AddComponent<Peephole>();

            Box("Lichtspalt", root, new Vector3(1.4f, 0.012f, -3.945f), new Vector3(0.93f, 0.012f, 0.01f),
                Mat("Tuerspalt", "#000000", emission: new Color(0.12f, 0.14f, 0.18f)), false, 0.001f);
        }

        // ================= Arbeitsplatz =================

        static void BuildDesk()
        {
            var desk = Group("Schreibtisch");
            Box("Platte", desk, new Vector3(-0.3f, 0.732f, 1.79f), new Vector3(1.66f, 0.046f, 0.72f), wood, true, 0.012f);
            Box("Zarge", desk, new Vector3(-0.3f, 0.68f, 2.08f), new Vector3(1.5f, 0.07f, 0.03f), dark, false);
            foreach (float x in new[] { -1.08f, 0.48f })
            {
                foreach (float z in new[] { 1.49f, 2.09f })
                    Box("Bein", desk, new Vector3(x, 0.355f, z), new Vector3(0.045f, 0.71f, 0.045f), dark, false, 0.008f);
                Box("Strebe", desk, new Vector3(x, 0.69f, 1.79f), new Vector3(0.045f, 0.045f, 0.6f), dark, false, 0.008f);
                Box("Kufe", desk, new Vector3(x, 0.1f, 1.79f), new Vector3(0.035f, 0.035f, 0.6f), dark, false, 0.008f);
            }

            var station = Group("Arbeitsplatz PC");
            station.gameObject.AddComponent<PcStation>();
            BuildMonitor(station);
            BuildKeyboard(station);

            var mouseBody = Box("Maus", station, new Vector3(0.03f, 0.773f, 1.57f), new Vector3(0.064f, 0.036f, 0.11f), dark, true, 0.018f);
            Box("Mausrad", station, new Vector3(0.03f, 0.791f, 1.595f), new Vector3(0.008f, 0.012f, 0.022f), metal, false, 0.004f);
            Box("Mauspad", desk, new Vector3(0.03f, 0.757f, 1.57f), new Vector3(0.24f, 0.004f, 0.21f), leather, false, 0.002f);
            mouseBody.GetComponent<BoxCollider>().size = new Vector3(0.1f, 0.05f, 0.14f);

            BuildTower(desk);
            BuildDeskProps(desk);
            BuildPhoneProp();
            BuildChair(station);
            BuildLamp();
        }

        static void BuildMonitor(Transform station)
        {
            // Gehäuse liegt knapp hinter der Bildfläche (z = ScreenCenter.z), Kinn unten etwas breiter.
            Box("Monitor", station, ScreenCenter + new Vector3(0, -0.006f, 0.016f), new Vector3(0.744f, 0.445f, 0.028f), black, true, 0.01f);
            Box("Ruecken", station, ScreenCenter + new Vector3(0, -0.02f, 0.042f), new Vector3(0.46f, 0.26f, 0.036f), dark, false, 0.016f);
            Box("Logo", station, ScreenCenter + new Vector3(0, -0.216f, 0.001f), new Vector3(0.05f, 0.006f, 0.002f), metal, false, 0.001f);
            Box("Power", station, ScreenCenter + new Vector3(0.33f, -0.216f, 0.001f), new Vector3(0.006f, 0.006f, 0.002f), led, false, 0.001f);
            Box("Hals", station, new Vector3(-0.3f, 0.86f, 1.995f), new Vector3(0.07f, 0.22f, 0.024f), metal, false, 0.01f);
            Box("Standfuss", station, new Vector3(-0.3f, 0.761f, 1.97f), new Vector3(0.26f, 0.012f, 0.19f), metal, false, 0.005f);
        }

        static void BuildKeyboard(Transform station)
        {
            var origin = new Vector3(-0.34f, 0.766f, 1.57f);
            var body = Box("Tastatur", station, origin, new Vector3(0.45f, 0.02f, 0.165f), black, true, 0.008f);
            body.GetComponent<BoxCollider>().size = new Vector3(0.46f, 0.05f, 0.18f);
            var key = Mat("Tasten", "#2d3038", 0.35f);
            var accent = Mat("TastenAkzent", "#8a3b34", 0.35f);

            const float unit = 0.0283f;
            for (int row = 0; row < 5; row++)
            {
                float z = origin.z - 0.06f + row * 0.0295f;
                float x = origin.x - 0.212f;
                // Breiten in Tasteneinheiten; die untere Reihe hat die Leertaste.
                float[] widths = row == 0
                    ? new[] { 1.3f, 1.3f, 1.3f, 6.1f, 1.3f, 1.3f, 1.3f, 1.1f }
                    : row == 1 ? new[] { 2.3f, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 2.7f }
                    : row == 2 ? new[] { 1.8f, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 2.2f }
                    : row == 3 ? new[] { 1.5f, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1.5f }
                    : new[] { 1.1f, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1.9f };
                for (int i = 0; i < widths.Length; i++)
                {
                    float w = widths[i] * unit;
                    bool special = row == 4 && i == 0 || row == 2 && i == widths.Length - 1;
                    Box("Taste", station, new Vector3(x + w * 0.5f, 0.7785f, z), new Vector3(w - 0.0045f, 0.011f, 0.0248f),
                        special ? accent : key, false, 0.0042f);
                    x += w;
                }
            }
        }

        static void BuildTower(Transform desk)
        {
            var at = new Vector3(0.3f, 0.245f, 1.91f);
            Box("PC Tower", desk, at, new Vector3(0.21f, 0.47f, 0.43f), black, true, 0.012f);
            Box("Front", desk, at + new Vector3(0, 0, -0.217f), new Vector3(0.19f, 0.45f, 0.008f), dark, false, 0.004f);
            for (int i = 0; i < 9; i++)
                Box("Schlitz", desk, at + new Vector3(0, -0.17f + i * 0.022f, -0.2215f), new Vector3(0.14f, 0.006f, 0.003f), black, false, 0.001f);
            Box("PC LED", desk, at + new Vector3(-0.07f, 0.16f, -0.222f), new Vector3(0.006f, 0.09f, 0.003f), led, false, 0.001f);
            Rod("Schalter", desk, at + new Vector3(0.05f, 0.235f, -0.15f), 0.016f, 0.006f, chrome);
        }

        static void BuildDeskProps(Transform desk)
        {
            var mug = MeshFactory.Lathe("mug", new[]
            {
                new Vector2(0, 0), new Vector2(0.036f, 0), new Vector2(0.041f, 0.006f), new Vector2(0.043f, 0.096f),
                new Vector2(0.0405f, 0.1f), new Vector2(0.037f, 0.096f), new Vector2(0.035f, 0.012f), new Vector2(0, 0.01f)
            });
            var cup = new Vector3(-0.8f, 0.755f, 1.58f);
            Shape("Tasse", desk, cup, mug, mugRed);
            Rod("Kaffee", desk, cup + new Vector3(0, 0.07f, 0), 0.036f, 0.004f, coffee);
            var h = cup + new Vector3(-0.042f, 0, 0);
            Shape("Henkel", desk, Vector3.zero, MeshFactory.Tube(MeshFactory.Bezier(h + Vector3.up * 0.078f,
                h + new Vector3(-0.038f, 0.085f, 0), h + new Vector3(-0.038f, 0.018f, 0), h + Vector3.up * 0.025f), 0.0065f), mugRed);

            var note = Quaternion.Euler(0, 14, 0);
            Box("Notizblock", desk, new Vector3(-0.66f, 0.761f, 1.73f), new Vector3(0.15f, 0.012f, 0.205f), paper, false, 0.003f)
                .transform.rotation = note;
            Box("Stift", desk, new Vector3(-0.57f, 0.761f, 1.71f), new Vector3(0.008f, 0.008f, 0.14f), dark, false, 0.004f)
                .transform.rotation = Quaternion.Euler(0, 27, 0);

            // Dose und Zettel: Spuren der Nachtschicht.
            Rod("Dose", desk, new Vector3(0.43f, 0.755f, 1.86f), 0.031f, 0.115f, Mat("Dose", "#2f6f66", 0.75f, metallic: 0.7f));
            Rod("Deckel", desk, new Vector3(0.43f, 0.869f, 1.86f), 0.027f, 0.004f, chrome);
            Box("Haftzettel", desk, new Vector3(0.05f, 0.84f, 1.9185f), new Vector3(0.055f, 0.055f, 0.002f),
                Mat("Haftzettel", "#d9c65c"), false, 0.001f).transform.rotation = Quaternion.Euler(0, 0, -5);

            Cable(desk, new Vector3(-0.3f, 0.77f, 2.04f), new Vector3(-0.28f, 0.76f, 2.18f),
                new Vector3(-0.05f, 0.2f, 2.16f), new Vector3(0.24f, 0.3f, 2.12f));
            Cable(desk, new Vector3(-0.34f, 0.766f, 1.655f), new Vector3(-0.36f, 0.758f, 1.86f),
                new Vector3(0.05f, 0.757f, 2.02f), new Vector3(0.14f, 0.757f, 2.16f), 0.003f);
            Cable(desk, new Vector3(0.14f, 0.757f, 2.16f), new Vector3(0.16f, 0.5f, 2.18f),
                new Vector3(0.2f, 0.45f, 2.16f), new Vector3(0.26f, 0.38f, 2.13f), 0.003f);
            Cable(desk, new Vector3(0.3f, 0.05f, 2.12f), new Vector3(0.5f, 0.0f, 2.17f),
                new Vector3(0.9f, 0.0f, 2.1f), new Vector3(1.0f, 0.2f, 2.2f), 0.005f);
        }

        static void BuildPhoneProp()
        {
            var phone = Group("Handy");
            phone.position = new Vector3(0.3f, 0.763f, 1.58f);
            var body = Box("Gehaeuse", phone, phone.position, new Vector3(0.076f, 0.01f, 0.156f), metal, true, 0.005f);
            body.GetComponent<BoxCollider>().size = new Vector3(0.12f, 0.06f, 0.2f);
            var glass = Box("Glas", phone, phone.position + new Vector3(0, 0.0052f, 0), new Vector3(0.069f, 0.0015f, 0.148f),
                Mat("HandyGlas", "#070a11", 0.92f), false, 0.0007f);
            var prop = phone.gameObject.AddComponent<PhoneProp>();
            prop.body = new[] { body.GetComponent<Renderer>(), glass.GetComponent<Renderer>() };
            prop.screenGlow = PointLight("Handy Licht", phone, phone.position + Vector3.up * 0.08f, "#8fc4ff", 0.4f, 0.6f);
            prop.screenGlow.enabled = false;
        }

        static void BuildChair(Transform station)
        {
            var chair = Group("Stuhl", station);
            // Das Modell schaut ab Werk nach +Z: die Sitzfläche zeigt zum Schreibtisch, die Lehne nach hinten.
            var model = Model("painted_wooden_chair_01", chair, new Vector3(-0.3f, 0, 1.06f), 0);
            Box("Sitzkissen", chair, new Vector3(-0.3f, 0.488f, 1.09f), new Vector3(0.38f, 0.045f, 0.36f), wool, false, 0.022f);
            Solid(chair, model);
        }

        static void BuildLamp()
        {
            var lamp = Group("Schreibtischlampe");
            lampRoot = lamp.gameObject;
            var foot = new Vector3(-0.97f, 0.755f, 1.98f);
            var model = Model("desk_lamp_arm_01", lamp, foot, 0, 0.6f);

            // Den Kopf der Lampe über das Teil mit dem Leuchtmittel finden und zur Tastatur drehen.
            Renderer bulb = null;
            foreach (var r in model.GetComponentsInChildren<Renderer>())
                foreach (var m in r.sharedMaterials)
                    if (m.name.EndsWith("light")) bulb = r;
            var pivot = model.transform.position;
            Vector3 head = bulb != null ? bulb.bounds.center : BoundsOf(model).center + Vector3.up * 0.2f;
            var facing = Vector3.ProjectOnPlane(head - pivot, Vector3.up);
            var wanted = new Vector3(0.75f, 0, -0.66f);
            model.transform.RotateAround(pivot, Vector3.up, Vector3.SignedAngle(facing, wanted, Vector3.up));
            var bounds = BoundsOf(model);
            head = bulb != null ? bulb.bounds.center : bounds.center + Vector3.up * 0.2f;

            var aim = new Vector3(-0.5f, 0.755f, 1.66f);
            var from = head + Vector3.down * 0.03f;
            lampLight = SpotLight("Lampenlicht", lamp, from, Quaternion.LookRotation(aim - from).eulerAngles,
                "#ffb46a", 3.2f, 3.5f, 132, true);
            lampFill = PointLight("Lampenschein", lamp, head + new Vector3(0.06f, -0.09f, -0.08f), "#ff9d52", 0.3f, 2.6f);
            lampLight.gameObject.AddComponent<FlickerLight>().id = "desk";
            lampFill.gameObject.AddComponent<FlickerLight>().id = "desk";
            lampBulbs = bulb != null ? new[] { bulb } : new Renderer[0];

            var hit = lamp.gameObject.AddComponent<BoxCollider>();
            hit.center = lamp.InverseTransformPoint(head);
            hit.size = new Vector3(0.18f, 0.16f, 0.18f);
            var toggle = lamp.gameObject.AddComponent<LightSwitch>();
            toggle.lightName = "Lampe";
            toggle.isOn = true;
            toggle.lights = new[] { lampLight, lampFill };
            toggle.bulbs = lampBulbs;
        }

        // ================= Möbel =================

        static void BuildFurniture()
        {
            var furniture = Group("Moebel");

            var bed = Group("Bett", furniture);
            var frame = Model("vintage_day_bed", bed, new Vector3(-1.75f, 0, -0.76f), 90);
            foreach (var r in frame.GetComponentsInChildren<Renderer>())
                foreach (var m in r.sharedMaterials) m.SetColor("_BaseColor", new Color(0.62f, 0.62f, 0.68f));
            Shape("Decke", bed, new Vector3(-1.66f, 0.5f, -0.55f),
                MeshFactory.RoundedBox(new Vector3(0.64f, 0.1f, 0.95f), 0.045f, 4, 14, 0.045f), wool,
                Quaternion.Euler(0, 4, 1.5f));
            Solid(bed, frame);
            Inspect(bed, "bed", "Bett ansehen", "Nach der Schicht. Noch vier Stunden.");

            var kitchen = Group("Kuechenecke", furniture);
            var sideboard = Model("painted_wooden_cabinet", kitchen, new Vector3(-1.94f, 0, 1.52f), 90, 0.8f);
            foreach (var r in sideboard.GetComponentsInChildren<Renderer>())
                foreach (var m in r.sharedMaterials) m.SetColor("_BaseColor", new Color(0.7f, 0.72f, 0.72f));
            float top = BoundsOf(sideboard).max.y;
            Model("vintage_electric_kettle", kitchen, new Vector3(-1.96f, top, 1.78f), 40, 0.82f);
            Shape("Glas", kitchen, new Vector3(-1.85f, top, 1.3f), MeshFactory.Lathe("glass", new[]
            {
                new Vector2(0, 0.003f), new Vector2(0.03f, 0.003f), new Vector2(0.036f, 0.11f), new Vector2(0.034f, 0.11f),
                new Vector2(0.028f, 0.012f), new Vector2(0, 0.012f)
            }), Mat("Trinkglas", "#a9c4d440", 0.95f, transparent: true));
            Solid(kitchen, sideboard);
            Inspect(kitchen, "kitchen", "Küchenzeile ansehen", "Der Kaffee ist leer. Natürlich.");

            var night = Group("Nachttisch", furniture);
            Box("Platte", night, new Vector3(-1.97f, 0.46f, 0.6f), new Vector3(0.4f, 0.035f, 0.4f), wood, true, 0.01f);
            foreach (float x in new[] { -2.12f, -1.82f })
            foreach (float z in new[] { 0.45f, 0.75f })
                Box("Bein", night, new Vector3(x, 0.22f, z), new Vector3(0.03f, 0.45f, 0.03f), wood, false, 0.008f);
            Model("alarm_clock_01", night, new Vector3(-1.94f, 0.478f, 0.54f), 72);
            Box("Buch", night, new Vector3(-1.95f, 0.492f, 0.69f), new Vector3(0.14f, 0.028f, 0.19f),
                Mat("Buchdeckel", "#3d5a4a", 0.2f), false, 0.004f).transform.rotation = Quaternion.Euler(0, -18, 0);

            BuildWardrobe(furniture);

            var chest = Group("Kommode", furniture);
            var drawer = Model("vintage_wooden_drawer_01", chest, new Vector3(1.88f, 0, -0.66f), -90, 0.62f);
            float chestTop = BoundsOf(drawer).max.y;
            Model("cardboard_box_01", chest, new Vector3(1.9f, chestTop, -0.95f), 8, 0.75f);
            Model("book_encyclopedia_set_01", chest, new Vector3(1.9f, chestTop, -0.45f), -90, 0.75f);
            Solid(chest, drawer);

            var shelf = Group("Regal", furniture);
            var rack = Model("wooden_bookshelf_worn", shelf, new Vector3(1.96f, 0, 1.66f), -90, 0.8f);
            Model("book_encyclopedia_set_01", shelf, new Vector3(1.94f, 1.0f, 1.6f), -90, 0.9f);
            var folders = new[] { "#3b4f6e", "#6e3b3b", "#4d5e44", "#3b4f6e", "#8a7444" };
            for (int i = 0; i < folders.Length; i++)
                Box("Ordner", shelf, new Vector3(1.95f, 0.83f, 1.32f + i * 0.062f), new Vector3(0.24f, 0.27f, 0.052f),
                    Mat("Ordner" + i, folders[i], 0.2f), false, 0.008f);
            Solid(shelf, rack);

            Box("Teppich", furniture, new Vector3(-0.28f, 0.008f, 0.42f), new Vector3(1.95f, 0.014f, 1.45f), rug, false, 0.006f);
            BuildRadiator(furniture);
            BuildCurtains(furniture);
            BuildWallDecor(furniture);
        }

        static void BuildWardrobe(Transform furniture)
        {
            var wardrobe = Group("Schrank", furniture);
            var body = Box("Korpus", wardrobe, new Vector3(1.94f, 1.03f, 0.48f), new Vector3(0.52f, 2.06f, 1.14f), wood, true, 0.014f);
            Box("Kranz", wardrobe, new Vector3(1.93f, 2.085f, 0.48f), new Vector3(0.56f, 0.05f, 1.2f), wood, false, 0.014f);
            Box("Fuge", wardrobe, new Vector3(1.681f, 1.04f, 0.48f), new Vector3(0.004f, 1.9f, 0.008f), black, false, 0.001f);
            foreach (float z in new[] { 0.2f, 0.76f })
            {
                Box("Tuer", wardrobe, new Vector3(1.672f, 1.04f, z), new Vector3(0.018f, 1.9f, 0.53f), wood, false, 0.006f);
                Box("Feld", wardrobe, new Vector3(1.661f, 1.48f, z), new Vector3(0.012f, 0.82f, 0.38f), wood, false, 0.005f);
                Box("Feld", wardrobe, new Vector3(1.661f, 0.55f, z), new Vector3(0.012f, 0.72f, 0.38f), wood, false, 0.005f);
            }
            foreach (float z in new[] { 0.43f, 0.53f })
                Box("Griff", wardrobe, new Vector3(1.645f, 1.08f, z), new Vector3(0.018f, 0.15f, 0.018f), chrome, false, 0.008f);
            body.GetComponent<BoxCollider>().size += new Vector3(0.04f, 0, 0);
            var hide = wardrobe.gameObject.AddComponent<HideSpot>();
            hide.id = "wardrobe";
            hide.prompt = "Schrank öffnen";
            hide.thoughts = new[]
            {
                "Jacken, ein Koffer, sonst viel Platz.",
                "Genug Platz, um sich zu verstecken. Warum denke ich das?"
            };
            var view = Group("Blick aus dem Schrank", wardrobe);
            view.SetPositionAndRotation(new Vector3(1.6f, 1.45f, 0.48f), Quaternion.Euler(5, -90, 0));
            hide.view = view;
            BuildHiddenCamera(wardrobe);
        }

        /// <summary>Die Kamera, von der niemand etwas gesagt hat, oben auf dem Schrank.</summary>
        static void BuildHiddenCamera(Transform parent)
        {
            var root = Group("Versteckte Kamera", parent);
            var at = new Vector3(1.668f, 2.168f, 0.93f); // an der Vorderkante, damit man das Lämpchen von unten sieht
            root.position = at;
            var aim = Quaternion.LookRotation(new Vector3(-0.45f, 0.9f, 1.4f) - at);
            Box("Fuss", root, new Vector3(1.69f, 2.128f, 0.93f), new Vector3(0.03f, 0.036f, 0.03f), black, false, 0.006f);
            Box("Gehaeuse", root, at, new Vector3(0.055f, 0.045f, 0.07f), black, false, 0.008f).transform.rotation = aim;
            Box("Linse", root, at + aim * new Vector3(0, 0, 0.038f), new Vector3(0.022f, 0.022f, 0.008f), chrome, false, 0.01f)
                .transform.rotation = aim;
            var led = Box("Leuchte", root, at + aim * new Vector3(0.018f, 0.012f, 0.038f), Vector3.one * 0.011f,
                Mat("KameraLed", "#ff3a28", unlit: true), false, 0.003f);
            var tape = Box("Klebeband", root, at + aim * new Vector3(0, 0.004f, 0.045f), new Vector3(0.07f, 0.042f, 0.004f),
                Mat("Klebeband", "#8d8a7c", 0.3f), false, 0.001f);
            tape.transform.rotation = aim * Quaternion.Euler(0, 0, 8);
            tape.SetActive(false);

            root.gameObject.AddComponent<BoxCollider>().size = Vector3.one * 0.2f;
            var prop = root.gameObject.AddComponent<CameraProp>();
            prop.tape = tape;
            prop.led = led;
        }

        static void BuildFuseBox(Transform parent)
        {
            var box = Group("Sicherungskasten", parent);
            var paint = Mat("Sicherungskasten", "#9a9890", 0.4f);
            var at = new Vector3(0.815f, 1.5f, -3.22f);
            box.position = at;
            Box("Kasten", box, at, new Vector3(0.035f, 0.44f, 0.34f), paint, false, 0.01f);
            Box("Klappe", box, at + new Vector3(0.022f, 0, 0), new Vector3(0.008f, 0.39f, 0.29f), paint, false, 0.004f);
            for (int i = 0; i < 6; i++)
                Box("Sicherung", box, at + new Vector3(0.028f, 0.05f, -0.1f + i * 0.04f), new Vector3(0.012f, 0.07f, 0.026f),
                    black, false, 0.003f);
            Box("Schild", box, at + new Vector3(0.028f, -0.08f, 0), new Vector3(0.003f, 0.04f, 0.2f), paper, false, 0.001f);
            box.gameObject.AddComponent<BoxCollider>().size = new Vector3(0.1f, 0.46f, 0.36f);
            box.gameObject.AddComponent<FuseBox>();
        }

        // ================= Menschen (nur Umrisse) =================

        /// <summary>Eine schlichte Gestalt mit Kapuze; bei Drehung 0 schaut sie nach +Z.</summary>
        static Transform Person(Transform parent, Vector3 feet, float yaw, bool sitting, Material material)
        {
            var person = Group("Person", parent);
            person.position = feet;
            void Part(Vector3 center, Vector3 size, float radius, float tilt = 0) =>
                Box("Teil", person, feet + center, size, material, false, radius).transform.rotation = Quaternion.Euler(tilt, 0, 0);

            float hip = sitting ? 0.52f : 0.9f;
            foreach (float x in new[] { -0.1f, 0.1f })
            {
                if (sitting)
                {
                    Part(new Vector3(x, hip, 0.2f), new Vector3(0.15f, 0.15f, 0.46f), 0.07f);
                    Part(new Vector3(x, 0.26f, 0.42f), new Vector3(0.13f, 0.52f, 0.13f), 0.06f);
                }
                else Part(new Vector3(x, 0.45f, 0), new Vector3(0.15f, 0.92f, 0.16f), 0.07f);
                Part(new Vector3(x * 2.6f, hip + 0.3f, sitting ? 0.08f : 0), new Vector3(0.1f, 0.58f, 0.12f), 0.05f, sitting ? -24f : 0);
            }
            Part(new Vector3(0, hip + 0.33f, 0), new Vector3(0.42f, 0.64f, 0.24f), 0.11f);
            Part(new Vector3(0, hip + 0.66f, 0), new Vector3(0.36f, 0.16f, 0.2f), 0.078f);
            Part(new Vector3(0, hip + 0.84f, 0.02f), new Vector3(0.2f, 0.25f, 0.22f), 0.098f);
            Part(new Vector3(0, hip + 0.87f, -0.03f), new Vector3(0.25f, 0.27f, 0.22f), 0.105f);
            person.RotateAround(feet, Vector3.up, yaw);
            return person;
        }

        static void BuildRadiator(Transform parent)
        {
            var radiator = Group("Heizung", parent);
            var paint = Mat("Heizkoerper", "#b8b7b0", 0.5f);
            for (int i = 0; i < 9; i++)
                Box("Rippe", radiator, new Vector3(0.6f + i * 0.062f, 0.43f, 2.13f), new Vector3(0.042f, 0.56f, 0.085f), paint, false, 0.019f);
            Box("Rohr oben", radiator, new Vector3(0.85f, 0.66f, 2.13f), new Vector3(0.54f, 0.032f, 0.032f), paint, false, 0.015f);
            Box("Rohr unten", radiator, new Vector3(0.85f, 0.2f, 2.13f), new Vector3(0.54f, 0.032f, 0.032f), paint, false, 0.015f);
            Rod("Thermostat", radiator, new Vector3(1.15f, 0.66f, 2.13f), 0.024f, 0.05f, trim);
        }

        static void BuildCurtains(Transform parent)
        {
            var curtains = Group("Vorhaenge", parent);
            Rod("Stange", curtains, new Vector3(-1.75f, 2.3f, 2.12f), 0.012f, 2.9f, metal).transform.rotation = Quaternion.Euler(0, 0, -90);
            Shape("Vorhang links", curtains, new Vector3(-1.48f, 0.05f, 2.12f), MeshFactory.Curtain(0.42f, 2.25f, 4, 0.04f, 1), curtainCloth);
            Shape("Vorhang rechts", curtains, new Vector3(0.99f, 0.74f, 2.12f), MeshFactory.Curtain(0.36f, 1.56f, 4, 0.036f, 7), curtainCloth);
        }

        static void BuildWallDecor(Transform parent)
        {
            var decor = Group("Wandschmuck", parent);

            Picture(decor, "mountain", new Vector3(1.38f, 1.55f, 2.19f), new Vector2(0.48f, 0.3f), Quaternion.identity);
            Picture(decor, "beach", new Vector3(-2.19f, 1.55f, -1.05f), new Vector2(0.56f, 0.35f), Quaternion.Euler(0, -90, 0));
            Picture(decor, "dog", new Vector3(-2.19f, 1.62f, -0.35f), new Vector2(0.34f, 0.215f), Quaternion.Euler(0, -90, 0));

            // Wanduhr, bleibt auf kurz nach Mitternacht.
            var clock = new Vector3(1.42f, 2.05f, 2.195f);
            var flat = Quaternion.Euler(-90, 0, 0);
            Rod("Uhrrand", decor, clock, 0.145f, 0.028f, black, 40).transform.rotation = flat;
            Rod("Zifferblatt", decor, clock + new Vector3(0, 0, -0.022f), 0.128f, 0.01f, paper, 40).transform.rotation = flat;
            Box("Stunde", decor, clock + new Vector3(0.004f, 0.03f, -0.035f), new Vector3(0.011f, 0.07f, 0.003f), black, false, 0.001f);
            Box("Minute", decor, clock + new Vector3(0.026f, 0.042f, -0.037f), new Vector3(0.007f, 0.11f, 0.003f), black, false, 0.001f)
                .transform.rotation = Quaternion.Euler(0, 0, -32);

            // Steckdosen
            foreach (var x in new[] { 1.02f, 1.12f })
                Box("Steckdose", decor, new Vector3(x, 0.24f, 2.195f), new Vector3(0.078f, 0.078f, 0.012f), trim, false, 0.008f);
        }

        /// <summary>Gerahmtes Bild; "rotation" dreht die Vorderseite (Standard: nach -Z).</summary>
        static void Picture(Transform parent, string key, Vector3 position, Vector2 size, Quaternion rotation)
        {
            var group = Group("Bild " + key, parent);
            var frame = Box("Rahmen", group, position, new Vector3(size.x + 0.05f, size.y + 0.05f, 0.022f), black, false, 0.006f);
            frame.transform.rotation = rotation;

            var material = Mat("Bild_" + key, "#8c8c8c", 0.3f);
            material.SetTexture("_BaseMap", Painted("foto_" + key, key, 800, 500));
            Quad("Foto", group, position + rotation * new Vector3(0, 0, -0.012f), size, material, rotation);
        }

        static void BuildHallwayProps()
        {
            var hall = Group("Flurkram");

            // Garderobe mit Jacke
            Box("Leiste", hall, new Vector3(1.985f, 1.72f, -2.75f), new Vector3(0.025f, 0.07f, 0.6f), wood, false, 0.008f);
            foreach (float z in new[] { -2.95f, -2.75f, -2.55f })
                Box("Haken", hall, new Vector3(1.955f, 1.7f, z), new Vector3(0.05f, 0.016f, 0.016f), chrome, false, 0.007f);
            var jacket = Mat("Jacke", "#33463a", 0.12f);
            var hang = new Vector3(1.9f, 0, -2.74f);
            Shape("Jacke", hall, hang, MeshFactory.Loft("jacke", new[]
            {
                new Vector4(0, 0.9f, 0.005f, 0.01f), new Vector4(0, 0.91f, 0.06f, 0.17f), new Vector4(0, 1.05f, 0.065f, 0.165f),
                new Vector4(0, 1.3f, 0.06f, 0.15f), new Vector4(0, 1.5f, 0.065f, 0.19f), new Vector4(0.005f, 1.58f, 0.055f, 0.18f),
                new Vector4(0.02f, 1.64f, 0.04f, 0.08f), new Vector4(0.035f, 1.69f, 0.012f, 0.02f)
            }, 0.09f), jacket);
            var sleeve = MeshFactory.Loft("aermel", new[]
            {
                new Vector4(0, -0.66f, 0.002f, 0.002f), new Vector4(0, -0.65f, 0.035f, 0.04f), new Vector4(-0.005f, -0.45f, 0.04f, 0.045f),
                new Vector4(0, -0.2f, 0.048f, 0.055f), new Vector4(0, -0.03f, 0.048f, 0.055f), new Vector4(0.005f, 0.02f, 0.01f, 0.01f)
            }, 0.1f, 20);
            foreach (float side in new[] { -1f, 1f })
                Shape("Aermel", hall, new Vector3(1.875f, 1.57f, -2.74f + side * 0.165f), sleeve, jacket,
                    Quaternion.Euler(-side * 7f, 0, 0));
            Shape("Kapuze", hall, new Vector3(1.875f, 1.52f, -2.74f),
                MeshFactory.RoundedBox(new Vector3(0.09f, 0.2f, 0.2f), 0.044f, 4, 8, 0.03f), jacket, Quaternion.Euler(0, 0, -8));
            Box("Reissverschluss", hall, new Vector3(1.832f, 1.22f, -2.74f), new Vector3(0.004f, 0.56f, 0.008f), metal, false, 0.001f);

            // Schuhe
            foreach (var (x, z, yaw) in new[] { (0.93f, -2.86f, 8f), (1.07f, -2.9f, -6f) })
            {
                var turn = Quaternion.Euler(0, yaw, 0);
                var at = new Vector3(x, 0.042f, z);
                Box("Schuh", hall, at, new Vector3(0.11f, 0.075f, 0.29f), leather, false, 0.036f).transform.rotation = turn;
                Box("Sohle", hall, at + Vector3.down * 0.03f, new Vector3(0.115f, 0.024f, 0.3f), paper, false, 0.011f).transform.rotation = turn;
            }

            BuildFuseBox(hall);
            Box("Fussmatte", hall, new Vector3(1.4f, 0.008f, -3.66f), new Vector3(0.7f, 0.014f, 0.42f), rug, false, 0.006f);
            Model("cardboard_box_01", hall, new Vector3(1.8f, 0, -3.55f), 96);
            Model("cardboard_box_01", hall, new Vector3(1.8f, 0.342f, -3.56f), 78, 0.8f);
        }
    }
}
