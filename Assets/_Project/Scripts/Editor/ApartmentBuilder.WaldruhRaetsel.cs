using System.Linq;
using TMPro;
using UnityEngine;

namespace Nachtschicht.EditorTools
{
    /// <summary>
    /// Haus Waldruh, die Rätsel: Standuhr, Sicherungskasten, Rekorder, Radio, Foto und Tastenschloss, jeweils zum
    /// Herangehen und selbst Bedienen, dazu die Zettel mit den Spuren und die Dinge zum Mitnehmen.
    /// </summary>
    public static partial class ApartmentBuilder
    {
        static void BuildPuzzles(FirstPersonController player)
        {
            GuestBook();
            Clock(player);
            FuseBox(player);
            Fuse("sicherung1", new Vector3(5.55f, 0.797f, 2.72f), 25, "Eine Sicherung. Eine von dreien.");
            Fuse("sicherung2", new Vector3(4.55f, 0.582f, 12.69f), -15, "Noch eine Sicherung. Sie lag auf der Wanne.");
            Fuse("sicherung3", new Vector3(-7.2f, Cellar + 0.022f, 9.9f), 60,
                "Die dritte Sicherung lag neben dem Notstromer. Jemand hat sie herausgedreht.");
            Cassette(new Vector3(0.4f, Cellar + 0.3f, 1.4f));
            Recorder();
            Radio(player);
            Photo(player);
            Keypad(player);
        }

        /// <summary>Gemeinsames aller Nahansichten: Blickpunkt, Spieler, Öffnungswinkel.</summary>
        static void SetUp(CloseView view, FirstPersonController player, Transform eye, float fov, string prompt)
        {
            view.player = player;
            view.eye = eye;
            view.fov = fov;
            view.prompt = prompt;
        }

        static void Box3(GameObject target, Vector3 center, Vector3 size)
        {
            var box = target.AddComponent<BoxCollider>();
            box.center = center;
            box.size = size;
        }

        // ---- Gästebuch: die Spur zur Uhr ----

        static void GuestBook()
        {
            var book = Anchor("Gaestebuch", new Vector3(-1.56f, 1.05f, 4.9f), 8);
            Part(book, "Einband", new Vector3(0, 0.008f, 0), new Vector3(0.42f, 0.016f, 0.29f), leather, 0.006f);
            foreach (float x in new[] { -0.1f, 0.1f })
            {
                Part(book, "Seiten", new Vector3(x, 0.024f, 0), new Vector3(0.19f, 0.018f, 0.265f), paper, 0.004f);
                for (int i = 0; i < 9; i++)
                    Part(book, "Zeile", new Vector3(x - 0.012f * (i % 3), 0.0335f, 0.1f - i * 0.024f),
                        new Vector3(0.14f - 0.02f * (i % 3), 0.001f, 0.0035f), black, 0.0004f);
            }
            Box3(book.gameObject, new Vector3(0, 0.03f, 0), new Vector3(0.43f, 0.07f, 0.3f));
            var doc = book.gameObject.AddComponent<Document>();
            doc.id = "gaestebuch";
            doc.prompt = "Gästebuch lesen";
            doc.title = "Gästebuch";
            doc.font = wrHand;
            doc.body = "12.03.  M. Arndt, Zimmer 2: „Sehr ruhig.“\n\n04.06.  H. Wenzel, Zimmer 3: „Nachts Schritte.“\n\n" +
                       "21.09.  S. Kurz, Zimmer 1: „Die Uhr geht falsch.“\n\n02.11.  R. Winter, Zimmer 4: „Nicht schlafen.“\n\n\n" +
                       "Vorn eingeklebt:\n„Unsere Gäste bleiben bis 03:58. Stellt die Uhr, bevor ihr geht.“";
        }

        // ---- Standuhr ----

        static void Clock(FirstPersonController player)
        {
            var model = Prop("vintage_grandfather_clock_01", house, W(2.3f, 0, 6.65f), 180, 2.2f);
            var body = Solid(house, model);
            float handZ = 0;
            foreach (var renderer in model.GetComponentsInChildren<Renderer>())
                if (renderer.name.EndsWith("Hand"))
                {
                    handZ = renderer.bounds.center.z;
                    renderer.enabled = false; // eigene Zeiger, die man ziehen kann
                }

            var face = Anchor("Zifferblatt", new Vector3(2.3f, 1.732f, handZ - WaldruhOrigin.z - 0.003f), 0);
            var minute = Child(face, "Minutenzeiger", new Vector3(0, 0, -0.005f));
            Part(minute, "Zeiger", new Vector3(0, 0.055f, 0), new Vector3(0.009f, 0.15f, 0.002f), black, 0.001f);
            Part(minute, "Spitze", new Vector3(0, 0.133f, 0), new Vector3(0.017f, 0.017f, 0.002f), black, 0.001f)
                .transform.rotation = Quaternion.Euler(0, 0, 45);
            var hour = Child(face, "Stundenzeiger", new Vector3(0, 0, -0.002f));
            Part(hour, "Zeiger", new Vector3(0, 0.038f, 0), new Vector3(0.016f, 0.1f, 0.002f), black, 0.001f);
            Part(hour, "Spitze", new Vector3(0, 0.085f, 0), new Vector3(0.03f, 0.03f, 0.002f), black, 0.001f)
                .transform.rotation = Quaternion.Euler(0, 0, 45);
            Pin(face, "Achse", new Vector3(0, 0, -0.004f), 0.014f, 0.008f, wrBrass, new Vector3(-90, 0, 0), 16);

            var view = body.gameObject.AddComponent<ClockPuzzle>();
            SetUp(view, player, Child(face, "Blick", new Vector3(0, 0, -0.56f)), 40, "Standuhr ansehen");
            view.face = face;
            view.hourHand = hour;
            view.minuteHand = minute;
            view.flag = "uhrGestellt";
            Hit(face, view, "blatt", new Vector3(0, 0, -0.01f), new Vector3(0.38f, 0.38f, 0.01f));

            // Unten im Sockel springt die Lade auf.
            var drawer = Anchor("Uhrenlade", new Vector3(2.3f, 0.24f, 6.45f), 0);
            Part(drawer, "Front", new Vector3(0, 0, 0), new Vector3(0.25f, 0.11f, 0.02f), wrDado, 0.008f);
            Part(drawer, "Boden", new Vector3(0, -0.042f, 0.09f), new Vector3(0.22f, 0.012f, 0.17f), wrTrim, 0.003f);
            Part(drawer, "Knopf", new Vector3(0, 0, -0.018f), Vector3.one * 0.028f, wrBrass, 0.014f);
            var slide = drawer.gameObject.AddComponent<SlideOnFlag>();
            slide.flag = "uhrGestellt";
            slide.offset = new Vector3(0, 0, -0.2f);
            KeyItem("kellerschluessel", new Vector3(2.3f, 0.21f, 6.34f), "Ein Schlüssel, alt und kalt. Er war lange nicht in Gebrauch.", "uhrGestellt");
        }

        // ---- Sicherungskasten ----

        static void FuseBox(FirstPersonController player)
        {
            // Lokal: +X ist rechts vom Betrachter, -Z zeigt in den Raum.
            var box = Anchor("Sicherungskasten", new Vector3(-8.855f, Cellar + 1.45f, 7f), -90);
            var paint = Mat("Waldruh_Kastenlack", "#3c453c", 0.4f, metallic: 0.3f);
            Part(box, "Rueckwand", new Vector3(0, 0, 0.02f), new Vector3(0.66f, 0.76f, 0.04f), paint, 0.012f);
            foreach (float y in new[] { -0.38f, 0.38f })
                Part(box, "Rand", new Vector3(0, y, -0.02f), new Vector3(0.69f, 0.03f, 0.07f), paint, 0.008f);
            foreach (float x in new[] { -0.33f, 0.33f })
                Part(box, "Rand", new Vector3(x, 0, -0.02f), new Vector3(0.03f, 0.76f, 0.07f), paint, 0.008f);
            Part(box, "Tuer", new Vector3(-0.362f, 0, -0.19f), new Vector3(0.022f, 0.74f, 0.34f), paint, 0.008f);
            Write(box, "STROM", new Vector3(0, 0.3f, -0.003f), 0.8f, new Color(0.9f, 0.78f, 0.35f), 0.4f, wrTyped);
            Part(box, "Schiene", new Vector3(-0.04f, 0.02f, -0.002f), new Vector3(0.48f, 0.2f, 0.008f), wrIron, 0.003f);

            var off = Mat("Waldruh_KastenRot", "#4a0c08", emission: new Color(1.6f, 0.12f, 0.08f));
            var on = Mat("Waldruh_KastenGruen", "#0c4a1a", emission: new Color(0.15f, 2.4f, 0.5f));
            var fuses = new GameObject[3];
            var lamps = new Renderer[3];
            var parts = new Vector3[3];
            for (int i = 0; i < 3; i++)
            {
                float x = -0.19f + i * 0.15f;
                parts[i] = new Vector3(x, 0.02f, -0.06f);
                Pin(box, "Fassung", new Vector3(x, 0.02f, 0), 0.05f, 0.022f, wrWhite, new Vector3(-90, 0, 0));
                Pin(box, "Loch", new Vector3(x, 0.02f, -0.022f), 0.031f, 0.004f, black, new Vector3(-90, 0, 0));
                var fuse = Child(box, "Sicherung " + (i + 1), new Vector3(x, 0.02f, -0.024f));
                Pin(fuse, "Keramik", Vector3.zero, 0.029f, 0.07f, wrWhite, new Vector3(-90, 0, 0));
                Pin(fuse, "Ring", new Vector3(0, 0, -0.03f), 0.031f, 0.012f, mugRed, new Vector3(-90, 0, 0));
                Pin(fuse, "Kappe", new Vector3(0, 0, -0.07f), 0.022f, 0.016f, wrBrass, new Vector3(-90, 0, 0));
                fuse.gameObject.SetActive(false);
                fuses[i] = fuse.gameObject;
                lamps[i] = Part(box, "Lampe", new Vector3(x, 0.15f, -0.012f), Vector3.one * 0.032f, off, 0.016f).GetComponent<Renderer>();
                Write(box, (i + 1).ToString(), new Vector3(x, -0.085f, -0.01f), 0.55f, new Color(0.92f, 0.9f, 0.82f), 0.1f);
            }

            var lever = Child(box, "Hebel", new Vector3(0.24f, -0.19f, -0.025f));
            Part(lever, "Stange", new Vector3(0, 0.08f, -0.02f), new Vector3(0.026f, 0.17f, 0.026f), chrome, 0.008f);
            Part(lever, "Griff", new Vector3(0, 0.17f, -0.02f), new Vector3(0.09f, 0.045f, 0.045f), mugRed, 0.022f);
            Part(box, "Lager", new Vector3(0.24f, -0.19f, -0.01f), new Vector3(0.09f, 0.07f, 0.03f), wrIron, 0.008f);
            Write(box, "EIN  ↓", new Vector3(0.13f, -0.27f, -0.003f), 0.42f, new Color(0.92f, 0.9f, 0.82f), 0.2f);

            var view = box.gameObject.AddComponent<FusePuzzle>();
            SetUp(view, player, Child(box, "Blick", new Vector3(0, 0, -0.8f)), 50, "Sicherungskasten öffnen");
            view.flag = "hausStrom";
            view.items = new[] { "sicherung1", "sicherung2", "sicherung3" };
            view.fuses = fuses;
            view.lamps = lamps;
            view.lampOff = off;
            view.lampOn = on;
            view.lever = lever;
            Box3(box.gameObject, new Vector3(0, 0, -0.02f), new Vector3(0.69f, 0.79f, 0.08f));
            for (int i = 0; i < 3; i++) Hit(box, view, i.ToString(), parts[i], new Vector3(0.12f, 0.14f, 0.03f));
            Hit(box, view, "hebel", new Vector3(0.24f, -0.07f, -0.07f), new Vector3(0.13f, 0.26f, 0.05f));

            Note("zettel_sicherung", new Vector3(-8.883f, Cellar + 1.5f, 6.38f), new Vector3(0, -90, 5), "Zettel lesen",
                "Am Kasten",
                "Er hat die Sicherungen verteilt, damit niemand Licht macht.\n\nEr ist nicht gründlich. Er legt Dinge dort ab, wo er gerade war:\nbeim Kochen, beim Waschen, beim Diesel.\n\nR.",
                wrHand);
        }

        // ---- Dinge zum Mitnehmen ----

        static Transform Carry(string item, Vector3 at, float yaw, Vector3 size, string thought, string requires)
        {
            var holder = Anchor("Gegenstand " + item, at, yaw);
            Take(holder.gameObject, item, "Nehmen", requires, thought, size);
            return holder;
        }

        static void Fuse(string item, Vector3 at, float yaw, string thought)
        {
            var fuse = Carry(item, at, yaw, new Vector3(0.18f, 0.12f, 0.14f), thought, "");
            Pin(fuse, "Keramik", new Vector3(-0.05f, 0, 0), 0.021f, 0.1f, wrWhite, new Vector3(0, 0, -90));
            Pin(fuse, "Ring", new Vector3(-0.006f, 0, 0), 0.023f, 0.014f, mugRed, new Vector3(0, 0, -90));
            foreach (float x in new[] { -0.066f, 0.05f })
                Pin(fuse, "Kappe", new Vector3(x, 0, 0), 0.017f, 0.016f, wrBrass, new Vector3(0, 0, -90));
            Sparkle(fuse, fuse.position + Vector3.up * 0.07f);
        }

        static void KeyItem(string item, Vector3 at, string thought, string requires)
        {
            var key = Carry(item, at, -35, new Vector3(0.14f, 0.07f, 0.14f), thought, requires);
            var ring = new Vector3[17];
            for (int i = 0; i < ring.Length; i++)
            {
                float a = i / 16f * Mathf.PI * 2f;
                ring[i] = key.TransformPoint(new Vector3(-0.038f + Mathf.Cos(a) * 0.019f, 0.005f, Mathf.Sin(a) * 0.019f));
            }
            Shape("Reide", key, Vector3.zero, MeshFactory.Tube(ring, 0.0045f), wrBrass);
            Part(key, "Schaft", new Vector3(0.012f, 0.005f, 0), new Vector3(0.066f, 0.008f, 0.008f), wrBrass, 0.004f);
            Part(key, "Bart", new Vector3(0.038f, 0.005f, -0.012f), new Vector3(0.012f, 0.006f, 0.018f), wrBrass, 0.002f);
            Part(key, "Bart", new Vector3(0.02f, 0.005f, -0.008f), new Vector3(0.007f, 0.006f, 0.011f), wrBrass, 0.002f);
            Sparkle(key, key.position + Vector3.up * 0.05f);
        }

        static void Cassette(Vector3 at)
        {
            var tape = Carry("kassette", at, 20, new Vector3(0.14f, 0.07f, 0.11f),
                "Eine Kassette. Mit Edding darauf: „Nacht 187“.", "");
            Part(tape, "Huelle", new Vector3(0, 0.009f, 0), new Vector3(0.104f, 0.016f, 0.066f), black, 0.005f);
            Part(tape, "Etikett", new Vector3(0, 0.018f, 0.008f), new Vector3(0.084f, 0.002f, 0.036f), paper, 0.001f);
            foreach (float x in new[] { -0.022f, 0.022f })
                Pin(tape, "Spule", new Vector3(x, 0.017f, 0.002f), 0.009f, 0.004f, wrWhite, default, 10);
            Write(tape, "187", new Vector3(0, 0.0205f, 0.02f), 0.16f, new Color(0.1f, 0.06f, 0.05f), 0.08f, wrHand)
                .transform.rotation = tape.rotation * Quaternion.Euler(90, 0, 0);
            Sparkle(tape, tape.position + Vector3.up * 0.08f);
        }

        // ---- Rekorder ----

        static void Recorder()
        {
            var model = Prop("portable_cassette_player", house, W(-3.62f, 0.55f, 10.32f), -90, 0.34f);
            var deck = new GameObject("Rekorder");
            deck.transform.SetParent(house, true);
            deck.transform.position = BoundsOf(model).center;
            Aim(deck, new Vector3(0.36f, 0.24f, 0.4f));
            var tape = deck.AddComponent<TapeDeck>();
            tape.title = "Band „Nacht 187“";
            tape.font = wrTyped;
            tape.body = "Nacht 187.\n\nEr ist unten. Ich höre ihn auf der Treppe.\n\nIch stelle das Radio auf meine Zahl.\n\n" +
                        "Der Spiegel geht auf.\nEr folgt mir nicht hinein.\n\nOben sind die Zimmer.\nMeins ist jetzt deins.\n\n— R.";
        }

        // ---- Radio ----

        static void Radio(FirstPersonController player)
        {
            var radio = Anchor("Radio", new Vector3(-6.2f, 0.85f, 13.58f), 0);
            var wood_ = AssetLibrary.Surface("Waldruh_Radioholz", "walnut_veneer", 0.7f, "#8a5a3a", 0.8f, 0.4f);
            var cloth = AssetLibrary.Surface("Waldruh_Radiostoff", "wool_boucle", 0.25f, "#6e5c40", 0.1f, 1.4f);
            var glass = Mat("Waldruh_Skala", "#a88a4c", 0.5f, emission: new Color(0.14f, 0.1f, 0.04f));
            Part(radio, "Gehaeuse", new Vector3(0, 0.215f, 0), new Vector3(0.8f, 0.43f, 0.26f), wood_, 0.05f);
            Part(radio, "Stoff", new Vector3(-0.19f, 0.13f, -0.132f), new Vector3(0.32f, 0.18f, 0.008f), cloth, 0.004f);
            for (int i = 0; i < 6; i++)
                Part(radio, "Strebe", new Vector3(-0.33f + i * 0.056f, 0.13f, -0.14f), new Vector3(0.012f, 0.19f, 0.008f), wrBrass, 0.003f);
            Part(radio, "Skalenrahmen", new Vector3(0, 0.315f, -0.131f), new Vector3(0.7f, 0.14f, 0.01f), wrBrass, 0.008f);
            Part(radio, "Skala", new Vector3(0, 0.315f, -0.137f), new Vector3(0.66f, 0.105f, 0.006f), glass, 0.003f);
            var ink = new Color(0.14f, 0.08f, 0.04f);
            foreach (int f in new[] { 85, 90, 95, 100, 105, 108 })
                Write(radio, f.ToString(), new Vector3(-0.29f + (f - 85) / 23f * 0.58f, 0.345f, -0.142f), 0.24f, ink, 0.08f);
            for (int f = 85; f <= 108; f++)
                Part(radio, "Strich", new Vector3(-0.29f + (f - 85) / 23f * 0.58f, 0.29f, -0.141f),
                    new Vector3(0.0025f, f % 5 == 0 ? 0.03f : 0.016f, 0.001f), black, 0.0004f);
            var needle = Part(radio, "Zeiger", new Vector3(0, 0.313f, -0.146f), new Vector3(0.01f, 0.11f, 0.003f),
                Mat("Waldruh_Zeiger", "#c0140c", 0.3f, emission: new Color(0.7f, 0.02f, 0.01f)), 0.001f);

            // Anzeige, Knopf und Lämpchen
            Part(radio, "Anzeige", new Vector3(0.05f, 0.14f, -0.132f), new Vector3(0.16f, 0.08f, 0.008f), black, 0.006f);
            var readout = Write(radio, "96,3", new Vector3(0.05f, 0.15f, -0.138f), 0.44f, new Color(1f, 0.72f, 0.34f), 0.16f, wrTyped);
            Write(radio, "MHz", new Vector3(0.05f, 0.115f, -0.138f), 0.18f, new Color(0.8f, 0.6f, 0.34f), 0.1f);
            var knob = Child(radio, "Knopf", new Vector3(0.245f, 0.13f, -0.13f));
            Pin(knob, "Rad", Vector3.zero, 0.072f, 0.035f, black, new Vector3(-90, 0, 0), 28);
            Pin(knob, "Kappe", new Vector3(0, 0, -0.035f), 0.05f, 0.012f, wrBrass, new Vector3(-90, 0, 0), 24);
            Part(knob, "Marke", new Vector3(0, 0.035f, -0.049f), new Vector3(0.008f, 0.04f, 0.003f), black, 0.001f);
            var off = Mat("Waldruh_RadioAus", "#3a1008", emission: new Color(0.6f, 0.08f, 0.03f));
            var on = Mat("Waldruh_RadioAn", "#0c4a1a", emission: new Color(0.15f, 2.4f, 0.5f));
            var lamp = Part(radio, "Laempchen", new Vector3(0.35f, 0.21f, -0.134f), Vector3.one * 0.028f, off, 0.014f);
            Glow(radio, radio.TransformPoint(new Vector3(0, 0.33f, -0.22f)), "#ffc070", 0.18f, 0.9f);

            var view = radio.gameObject.AddComponent<RadioPuzzle>();
            SetUp(view, player, Child(radio, "Blick", new Vector3(0, 0.25f, -0.82f)), 42, "Radio bedienen");
            view.conditions = new[] { "hausStrom" };
            view.locked = "Das Radio bleibt stumm. Kein Strom.";
            view.flag = "spiegelOffen";
            view.needle = needle.transform;
            view.needleFrom = new Vector3(-0.29f, 0.313f, -0.146f);
            view.needleTo = new Vector3(0.29f, 0.313f, -0.146f);
            view.knob = knob;
            view.readout = readout;
            view.lamp = lamp.GetComponent<Renderer>();
            view.lampOff = off;
            view.lampOn = on;
            Box3(radio.gameObject, new Vector3(0, 0.215f, -0.01f), new Vector3(0.82f, 0.45f, 0.28f));
            Hit(radio, view, "skala", new Vector3(0, 0.315f, -0.155f), new Vector3(0.68f, 0.12f, 0.02f));
            Hit(radio, view, "knopf", new Vector3(0.245f, 0.13f, -0.17f), new Vector3(0.16f, 0.16f, 0.04f));

            // Das Kabel läuft an der Sockelleiste entlang bis zum Spiegel: so sieht man, was zusammengehört.
            var path = new[]
            {
                W(-6.62f, 0.95f, 13.72f), W(-7.14f, 0.9f, 13.83f), W(-7.14f, 0.17f, 13.83f), W(-8.84f, 0.17f, 13.83f),
                W(-8.85f, 0.17f, 12.06f), W(-8.85f, 2.34f, 12.02f), W(-8.85f, 2.42f, 11.5f)
            };
            Shape("Kabel", house, Vector3.zero, MeshFactory.Tube(path, 0.012f), black);
            Box("Gehaeuse", house, W(-8.85f, 2.42f, 11.3f), new Vector3(0.07f, 0.11f, 0.4f), wrIron, false, 0.02f);
            var red = When("Spiegellicht rot", "spiegelOffen", true);
            Box("Lampe", red, W(-8.81f, 2.42f, 11.3f), Vector3.one * 0.05f, off, false, 0.025f);
            var green = When("Spiegellicht gruen", "spiegelOffen");
            Box("Lampe", green, W(-8.81f, 2.42f, 11.3f), Vector3.one * 0.05f, on, false, 0.025f);
            Glow(green, W(-8.6f, 2.35f, 11.3f), "#40ff80", 0.7f, 2f);

            Note("zettel_radio", new Vector3(-5.5f, 1.34f, 13.885f), new Vector3(0, 0, -5), "Zettel lesen", "Über dem Radio",
                "Der Spiegel hört auf das Radio.\n\nStell es auf meine Zahl.\n\nSie steht hinter meinem Gesicht.\n\nR.", wrHand);
        }

        // ---- Rikes Foto ----

        static void Photo(FirstPersonController player)
        {
            var frame = Anchor("Rikes Foto", new Vector3(-3.12f, 1.55f, 8.6f), 90);
            foreach (float y in new[] { -0.22f, 0.22f })
                Part(frame, "Leiste", new Vector3(0, y, -0.004f), new Vector3(0.66f, 0.05f, 0.035f), wrGold, 0.012f);
            foreach (float x in new[] { -0.305f, 0.305f })
                Part(frame, "Leiste", new Vector3(x, 0, -0.004f), new Vector3(0.05f, 0.4f, 0.035f), wrGold, 0.012f);

            var card = Child(frame, "Karte", new Vector3(0, 0, -0.014f));
            var front = Quad("Bild", card, card.TransformPoint(new Vector3(0, 0, -0.004f)), new Vector2(0.56f, 0.39f),
                Print("kand_mutter_1"), card.rotation);
            front.GetComponent<Renderer>().receiveShadows = true;
            Part(card, "Pappe", Vector3.zero, new Vector3(0.562f, 0.392f, 0.006f), cardboard, 0.002f);
            Write(card, "87,4", new Vector3(0, 0.02f, 0.005f), 1.1f, new Color(0.08f, 0.06f, 0.18f), 0.4f, wrHand, true);
            Write(card, "R. vor dem Haus", new Vector3(0, -0.11f, 0.005f), 0.4f, new Color(0.08f, 0.06f, 0.18f), 0.4f, wrHand, true);

            var view = frame.gameObject.AddComponent<FlipPuzzle>();
            SetUp(view, player, Child(frame, "Blick", new Vector3(0, 0, -0.98f)), 38, "Foto ansehen");
            view.id = "foto_rike";
            view.card = card;
            view.lift = new Vector3(0, 0, -0.24f);
            view.front = "Eine junge Frau vor diesem Haus. Sie lacht noch.";
            view.back = "Auf der Rückseite, mit Kuli: „87,4“.";
            Box3(frame.gameObject, new Vector3(0, 0, -0.01f), new Vector3(0.66f, 0.49f, 0.06f));
            Hit(card, view, "karte", new Vector3(0, 0, -0.01f), new Vector3(0.57f, 0.4f, 0.02f));
        }

        // ---- Tastenschloss vor der Regie ----

        static void Keypad(FirstPersonController player)
        {
            var pad = Anchor("Tastenschloss", new Vector3(5.868f, Upper + 1.3f, 4.1f), 90);
            Part(pad, "Gehaeuse", new Vector3(0, 0, 0), new Vector3(0.26f, 0.44f, 0.04f), wrIron, 0.015f);
            Part(pad, "Anzeige", new Vector3(-0.015f, 0.155f, -0.022f), new Vector3(0.19f, 0.075f, 0.006f), black, 0.004f);
            var display = Write(pad, "---", new Vector3(-0.015f, 0.155f, -0.027f), 0.5f, new Color(0.4f, 1f, 0.55f), 0.19f, wrTyped);
            var red = Mat("Waldruh_SchlossRot", "#4a0c08", emission: new Color(1.8f, 0.12f, 0.08f));
            var green = Mat("Waldruh_SchlossGruen", "#0c4a1a", emission: new Color(0.15f, 2.4f, 0.5f));
            var lamp = Part(pad, "Lampe", new Vector3(0.104f, 0.155f, -0.022f), Vector3.one * 0.018f, red, 0.009f);

            var view = pad.gameObject.AddComponent<KeypadPuzzle>();
            SetUp(view, player, Child(pad, "Blick", new Vector3(0, 0.095f, -0.76f)), 46, "Zahlenschloss bedienen");
            view.flag = "regieOffen";
            view.solution = "187";
            view.display = display;
            view.lamp = lamp.GetComponent<Renderer>();
            view.lampRed = red;
            view.lampGreen = green;

            var keys = new[] { "1", "2", "3", "4", "5", "6", "7", "8", "9", "C", "0" };
            for (int i = 0; i < keys.Length; i++)
            {
                var at = new Vector3((i % 3 - 1) * 0.07f, 0.065f - i / 3 * 0.068f, -0.026f);
                Part(pad, "Taste " + keys[i], at, new Vector3(0.056f, 0.052f, 0.016f), keys[i] == "C" ? mugRed : wrEnamel, 0.008f);
                Write(pad, keys[i], at + new Vector3(0, 0, -0.011f), 0.34f, new Color(0.08f, 0.07f, 0.06f), 0.05f);
                Hit(pad, view, keys[i], at, new Vector3(0.062f, 0.06f, 0.024f));
            }
            Box3(pad.gameObject, Vector3.zero, new Vector3(0.28f, 0.46f, 0.07f));

            var sheet = Part(pad, "Zettel", new Vector3(0, 0.32f, 0.012f), new Vector3(0.38f, 0.13f, 0.004f), paper, 0.001f);
            sheet.transform.rotation = pad.rotation * Quaternion.Euler(0, 0, -3);
            var line = Write(pad, "Reihenfolge wie die Plätze", new Vector3(0, 0.32f, 0.007f), 0.23f, new Color(0.12f, 0.07f, 0.05f), 0.36f, wrHand);
            Glow(pad, pad.TransformPoint(new Vector3(0, 0.25f, -0.3f)), "#ffd8a0", 0.35f, 1.1f);
            line.transform.rotation = sheet.transform.rotation;
        }
    }
}
