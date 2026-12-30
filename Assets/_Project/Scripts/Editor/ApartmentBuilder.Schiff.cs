using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Nachtschicht.EditorTools
{
    /// <summary>
    /// Ende 2: Die Überfahrt (Drehbuch in STORY.md). Ein Frachter auf offener See, weit neben allem anderen.
    /// Die Bausteine vom Haus und vom Turm werden weiterverwendet ("house" und "siteOrigin" zeigen hierher).
    /// Weg: nachgebaute Kabine (Tasse, Fenster, Code) → Deck mit Wachen (Handrad, Luke) → Laderaum (drei
    /// Schlösser) → Maschinenraum (vier Ventile) → Brücke (Funk) → Rettungsboot → Schluss.
    /// Laderaum und Maschinenraum liegen tief unter dem Wasser, dorthin führt nur die Aktion "warp".
    /// </summary>
    public static partial class ApartmentBuilder
    {
        static readonly Vector3 ShipOrigin = new Vector3(3200, 0, 0);

        static Material deckSteel, hull, shipSteel, shipWhite, holdFloor, shipRed;
        static Material[] containerPaint;

        const float Below = -40f, SeaLevel = -6f;

        static void BuildShip(FirstPersonController player)
        {
            siteOrigin = ShipOrigin;
            house = Group("Frachter");
            deckSteel = AssetLibrary.Surface("Schiff_Deck", "concrete_floor_worn_001", 3f, "#9a7668", 0.6f, 1.2f);
            hull = AssetLibrary.Surface("Schiff_Rumpf", "painted_concrete", 3f, "#3a2b2a", 0.3f, 1.4f);
            shipSteel = AssetLibrary.Surface("Schiff_Stahl", "rusty_painted_metal", 1.6f, "#62686c", 0.45f, 0.9f);
            shipWhite = AssetLibrary.Surface("Schiff_Weiss", "painted_concrete", 2.6f, "#aeb4b6", 0.35f, 0.8f);
            holdFloor = AssetLibrary.Surface("Schiff_Boden", "metal_grate_rusty", 1.4f, "#5c544c", 0.4f, 1.2f);
            shipRed = Mat("Schiff_Lampe_Rot", "#40100c", emission: new Color(5f, 0.3f, 0.15f));
            containerPaint = new[] { "#9a4438", "#3a6486", "#66784e", "#a8762e" }
                .Select((tint, i) => AssetLibrary.Surface("Schiff_Container" + i, "container_side", 2.6f, tint, 0.35f, 1.3f))
                .ToArray();

            ShipCabin(player);
            ShipDeck(player);
            ShipBridge(player);
            ShipHold(player);
            ShipEngine(player);
            ShipBoat();
            ShipWeather(player);

            var warp = Object.FindAnyObjectByType<Warp>();
            warp.places = warp.places.Concat(new[]
            {
                new Warp.Place { name = "schiff", position = W(0, 0.03f, 2.7f), yaw = 180 },
                new Warp.Place { name = "laderaum", position = W(0, Below + 0.03f, 1.4f), yaw = 0 },
                new Warp.Place { name = "maschine", position = W(30, Below + 0.03f, 1.4f), yaw = 0 },
                new Warp.Place { name = "bruecke", position = W(0, 6.03f, -8.6f), yaw = 0 },
                new Warp.Place { name = "boot", position = W(-45, -4.66f, 19.6f), yaw = -90 }
            }).ToArray();

            siteOrigin = WaldruhOrigin;
        }

        // ================= Bausteine =================

        /// <summary>Frachtcontainer, 6 m lang; "alongX" legt die Länge quer zum Schiff.</summary>
        static Transform Container(float x, float z, bool alongX, int paint, string number, int stack = 1)
        {
            var group = Group("Container " + number, house);
            var size = alongX ? new Vector3(6.06f, 2.6f, 2.44f) : new Vector3(2.44f, 2.6f, 6.06f);
            for (int level = 0; level < stack; level++)
            {
                float y = level * 2.62f;
                Box("Kasten", group, W(x, y + 1.3f, z), size, containerPaint[(paint + level) % containerPaint.Length], true, 0.03f);
                foreach (float sx in new[] { -1f, 1f })
                foreach (float sz in new[] { -1f, 1f })
                    Box("Pfosten", group, W(x + sx * (size.x * 0.5f - 0.05f), y + 1.3f, z + sz * (size.z * 0.5f - 0.05f)),
                        new Vector3(0.13f, 2.62f, 0.13f), shipSteel, false, 0.02f);
                if (level > 0) continue;
                foreach (float side in new[] { -1f, 1f })
                {
                    var face = alongX ? W(x, 1.85f, z + side * 1.235f) : W(x + side * 1.235f, 1.85f, z);
                    var into = alongX ? new Vector3(0, 0, -side) : new Vector3(-side, 0, 0);
                    Label(group, number, face, Quaternion.LookRotation(into), 3.2f, new Color(0.92f, 0.9f, 0.82f), 2.4f);
                }
            }
            return group;
        }

        /// <summary>Spind zum Verstecken; "yaw" zeigt, wohin die Tür schaut.</summary>
        static void ShipLocker(FirstPersonController player, Vector3 at, float yaw)
        {
            var locker = Anchor("Schiffsspind", at, yaw);
            Part(locker, "Korpus", new Vector3(0, 1.02f, 0), new Vector3(0.82f, 2.04f, 0.66f), shipSteel, 0.02f);
            for (int i = 0; i < 4; i++)
                Part(locker, "Schlitz", new Vector3(0, 1.72f - i * 0.05f, 0.333f), new Vector3(0.42f, 0.014f, 0.008f), black, 0.003f);
            Part(locker, "Griff", new Vector3(0.28f, 1.05f, 0.345f), new Vector3(0.03f, 0.16f, 0.03f), wrIron, 0.01f);
            Part(locker, "Fuge", new Vector3(0, 1.02f, 0.332f), new Vector3(0.008f, 1.94f, 0.004f), black, 0.001f);
            Box3(locker.gameObject, new Vector3(0, 1.02f, 0), new Vector3(0.82f, 2.04f, 0.66f));
            var facing = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
            Hide(player, locker.GetComponent<BoxCollider>(), "Im Spind verstecken",
                locker.position + Vector3.up * 1.6f + facing * 0.36f, yaw);
        }

        /// <summary>Eine Wache mit Runde (Punkte relativ zum Schiff) und Lampe.</summary>
        static void ShipGuard(FirstPersonController player, string name, Figur who, string start, string stop,
            params Vector3[] route)
        {
            var group = Group(name, house);
            var holder = Character(group, who, W(route[0].x, route[0].y, route[0].z), 0);
            var model = holder.GetChild(0);
            var guard = group.gameObject.AddComponent<Guard>();
            guard.player = player;
            guard.figure = holder;
            guard.model = model.gameObject;
            guard.hips = model.GetComponentsInChildren<Transform>().First(t => t.name == "Bip01");
            guard.idle = Motion("m_idle_neutral_01");
            guard.walk = Motion("m_walk_neutral");
            guard.route = route.Select(p => W(p.x, p.y, p.z)).ToArray();
            guard.startFlag = start;
            guard.stopFlag = stop;
            var lamp = SpotLight("Wachlampe", holder, holder.position + new Vector3(0.16f, 1.35f, 0.28f), new Vector3(9, 0, 0),
                "#ffecc4", 80f, 14f, 58, true);
            lamp.transform.SetParent(holder, true);
            guard.lamp = lamp;
            guard.beam = Shaft("Schiff_Lampenkegel", 0.03f);
            Box("Lampengehaeuse", holder, holder.position + new Vector3(0.16f, 1.35f, 0.22f), new Vector3(0.07f, 0.07f, 0.11f),
                wrIron, false, 0.02f);
        }

        /// <summary>Material für sichtbare Lichtkegel: Licht addiert sich, es deckt nichts zu.</summary>
        static Material Shaft(string name, float strength)
        {
            var shaft = Mat(name, "#ffffff", unlit: true, transparent: true);
            shaft.shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            shaft.SetColor("_BaseColor", new Color(1f, 0.93f, 0.75f, strength));
            shaft.SetFloat("_Cull", (float)CullMode.Off);
            shaft.SetFloat("_DstBlend", (float)BlendMode.One);
            shaft.SetFloat("_DstBlendAlpha", (float)BlendMode.One);
            return shaft;
        }

        /// <summary>Eine Wolldecke, die zwischen zwei Händen durchhängt, in Falten.</summary>
        static Mesh BlanketMesh(float width, float height)
        {
            const int cols = 14, rows = 10;
            var points = new Vector3[(cols + 1) * (rows + 1)];
            var uv = new Vector2[points.Length];
            var triangles = new int[cols * rows * 12];
            for (int y = 0, i = 0; y <= rows; y++)
                for (int x = 0; x <= cols; x++, i++)
                {
                    float u = (float)x / cols, v = (float)y / rows;
                    float sag = Mathf.Sin(u * Mathf.PI) * 0.1f * (1 - v);
                    float spread = 1f + v * 0.18f; // unten breiter
                    points[i] = new Vector3((u - 0.5f) * width * spread,
                        -v * height - sag + Mathf.Sin(u * 17f) * 0.015f * v,
                        Mathf.Sin(u * 13f + v * 2f) * 0.035f * (0.3f + v) + sag * 0.3f);
                    uv[i] = new Vector2(u * 2f, v * 2f);
                }
            for (int y = 0, t = 0; y < rows; y++)
                for (int x = 0; x < cols; x++, t += 12)
                {
                    // Die Rückseite hat eigene Eckpunkte, sonst heben sich die Normalen auf.
                    int a = y * (cols + 1) + x, b = a + cols + 1, o = points.Length;
                    var quad = new[] { a, a + 1, b, a + 1, b + 1, b, o + a, o + b, o + a + 1, o + a + 1, o + b, o + b + 1 };
                    for (int k = 0; k < 12; k++) triangles[t + k] = quad[k];
                }
            var mesh = new Mesh
            {
                name = "Wolldecke", vertices = points.Concat(points).ToArray(), uv = uv.Concat(uv).ToArray(), triangles = triangles
            };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Tastenschloss; die Vorderseite zeigt nach -Z des Ankers.</summary>
        static void ShipKeypad(FirstPersonController player, string name, Vector3 at, float yaw, string flag, string solution,
            string prompt)
        {
            var pad = Anchor(name, at, yaw);
            Part(pad, "Gehaeuse", Vector3.zero, new Vector3(0.26f, 0.44f, 0.04f), wrIron, 0.015f);
            Part(pad, "Anzeige", new Vector3(-0.015f, 0.155f, -0.022f), new Vector3(0.19f, 0.075f, 0.006f), black, 0.004f);
            var display = Write(pad, "---", new Vector3(-0.015f, 0.155f, -0.027f), 0.5f, new Color(0.4f, 1f, 0.55f), 0.19f, wrTyped);
            var red = Mat("Waldruh_SchlossRot", "#4a0c08", emission: new Color(1.8f, 0.12f, 0.08f));
            var green = Mat("Waldruh_SchlossGruen", "#0c4a1a", emission: new Color(0.15f, 2.4f, 0.5f));
            var lamp = Part(pad, "Lampe", new Vector3(0.104f, 0.155f, -0.022f), Vector3.one * 0.018f, red, 0.009f);
            var view = pad.gameObject.AddComponent<KeypadPuzzle>();
            SetUp(view, player, Child(pad, "Blick", new Vector3(0, 0.04f, -0.7f)), 46, prompt);
            view.flag = flag;
            view.solution = solution;
            view.display = display;
            view.lamp = lamp.GetComponent<Renderer>();
            view.lampRed = red;
            view.lampGreen = green;
            var keys = new[] { "1", "2", "3", "4", "5", "6", "7", "8", "9", "C", "0" };
            for (int i = 0; i < keys.Length; i++)
            {
                var key = new Vector3((i % 3 - 1) * 0.07f, 0.065f - i / 3 * 0.068f, -0.026f);
                Part(pad, "Taste " + keys[i], key, new Vector3(0.056f, 0.052f, 0.016f), keys[i] == "C" ? mugRed : wrEnamel, 0.008f);
                Write(pad, keys[i], key + new Vector3(0, 0, -0.011f), 0.34f, new Color(0.08f, 0.07f, 0.06f), 0.05f);
                Hit(pad, view, keys[i], key, new Vector3(0.062f, 0.06f, 0.024f));
            }
            Box3(pad.gameObject, Vector3.zero, new Vector3(0.28f, 0.46f, 0.07f));
            Glow(pad, pad.TransformPoint(new Vector3(0, 0.3f, -0.3f)), "#ffd8a0", 0.5f, 1.4f);
        }

        /// <summary>Stelle zum Anklicken, die verschwindet, sobald ihr Flag gesetzt ist.</summary>
        static UseSpot ShipSpot(string name, Vector3 at, Vector3 size, string id, string prompt)
        {
            var target = new GameObject(name);
            target.transform.SetParent(When(name, id, true), true);
            target.transform.position = W(at.x, at.y, at.z);
            return Spot(target, size, id, prompt, id);
        }

        // ================= Die Kabine =================

        static void ShipCabin(FirstPersonController player)
        {
            // Innen wie zu Hause, außen ein Container.
            Slab("Kabinenboden", -1.7f, 1.7f, 0, 0.02f, 0, 5.4f, floor);
            Slab("Kabinendecke", -1.9f, 1.9f, 2.7f, 2.82f, -0.2f, 5.6f, ceiling);
            Slab("Kabinendach", -1.95f, 1.95f, 2.82f, 3.0f, -0.25f, 5.65f, containerPaint[0]);
            WallRun(true, 0, -1.7f, 1.7f, 0, 2.7f, wall);
            WallRun(false, -1.7f, 0, 5.4f, 0, 2.7f, wall);
            WallRun(false, 1.7f, 0, 5.4f, 0, 2.7f, wall);
            WallRun(true, 5.4f, -1.7f, 1.7f, 0, 2.7f, wall, 0.8f, 1.1f);
            Slab("Aussenhaut West", -1.92f, -1.82f, 0, 2.82f, -0.25f, 5.65f, containerPaint[0], false);
            Slab("Aussenhaut Ost", 1.82f, 1.92f, 0, 2.82f, -0.25f, 5.65f, containerPaint[0], false);
            Slab("Aussenhaut Sued", -1.92f, 1.92f, 0, 2.82f, -0.25f, -0.15f, containerPaint[0], false);
            Slab("Aussenhaut Nord", -1.92f, 0.2f, 0, 2.82f, 5.52f, 5.62f, containerPaint[0], false);
            Slab("Aussenhaut Nord rechts", 1.4f, 1.92f, 0, 2.82f, 5.52f, 5.62f, containerPaint[0], false);
            Label(house, "704", W(-0.9f, 1.9f, 5.63f), Quaternion.Euler(0, 180, 0), 3.4f, new Color(0.95f, 0.9f, 0.75f), 1.6f);

            var door = Door("Kabinentuer", true, 5.4f, 0.8f, 1.1f, 0, -112, "schiffTuer",
                "Die Tür zum Flur. Sie bewegt sich keinen Millimeter. Verriegelt, von außen.", plain: true);
            door.transform.Find("Angel/Blatt").GetComponent<Renderer>().sharedMaterial = shipSteel;

            // Schreibtisch wie zu Hause
            Slab("Tischplatte", -0.95f, 0.95f, 0.72f, 0.76f, 0.12f, 0.92f, wood);
            foreach (float x in new[] { -0.89f, 0.89f })
                Slab("Tischbein", x - 0.03f, x + 0.03f, 0, 0.72f, 0.49f, 0.55f, dark, false);
            Box("Monitor", house, W(0, 1.06f, 0.28f), new Vector3(0.72f, 0.42f, 0.04f), black, false, 0.01f);
            Box("Monitorfuss", house, W(0, 0.81f, 0.27f), new Vector3(0.08f, 0.1f, 0.05f), black, false, 0.01f);
            var screen = Mat("Schiff_Schirm", "#10202c", emission: new Color(0.1f, 0.22f, 0.34f));
            var glass = Box("Schirm", house, W(0, 1.06f, 0.305f), new Vector3(0.68f, 0.38f, 0.006f), screen, false, 0.001f);
            Label(house, "1 NEUE NACHRICHT\n00:00", W(0, 1.07f, 0.312f), Quaternion.Euler(0, 180, 0), 0.5f,
                new Color(0.8f, 0.92f, 1f), 0.6f);
            Aim(glass, new Vector3(0.7f, 0.42f, 0.06f));
            var mail = glass.AddComponent<Document>();
            mail.id = "schiff_mail";
            mail.prompt = "Mail lesen";
            mail.title = "Neue Nachricht";
            mail.font = wrTyped;
            mail.body = "Von:  M. Kessler\n\n\nGute erste Schicht.\n\nAlles eingestuft, nichts gespeichert. So soll es sein.\n\nBleib sitzen, bis du abgeholt wirst.";
            Box("Tastatur", house, W(-0.05f, 0.772f, 0.66f), new Vector3(0.42f, 0.022f, 0.15f), dark, false, 0.006f);
            Glow(house, W(0, 1.05f, 0.6f), "#7aa0e0", 0.8f, 2.4f);
            Prop("desk_lamp_arm_01", house, W(-0.68f, 0.76f, 0.4f), 40, 0.55f);
            Glow(house, W(-0.55f, 1.25f, 0.65f), "#ffb066", 1.3f, 3.6f);
            Glow(house, W(0.2f, 2.3f, 3.4f), "#ffd2a0", 0.6f, 3.6f);
            Solid(house, Prop("painted_wooden_chair_01", house, W(0.1f, 0, 1.5f), 180, 1.1f));
            Solid(house, Prop("vintage_day_bed", house, W(1.12f, 0, 2.9f), -90, 1.9f));
            Box("Teppich", house, W(-0.1f, 0.028f, 2.4f), new Vector3(1.6f, 0.008f, 1.6f), rug, false, 0.003f);
            Quad("Plakat", house, W(1.58f, 1.65f, 1.4f), new Vector2(0.9f, 0.6f), Print("fassade_foto"), Quaternion.Euler(0, 90, 0));

            // Tasse neben dem Untersetzer
            Box("Untersetzer", house, W(0.62f, 0.764f, 0.62f), new Vector3(0.11f, 0.006f, 0.11f), cardboard, false, 0.002f);
            var mug = Mug(house, W(0.42f, 0.76f, 0.7f), 130);
            var look = new GameObject("Tasse ansehen");
            look.transform.SetParent(house, true);
            look.transform.position = mug.transform.position + Vector3.up * 0.06f;
            Aim(look, new Vector3(0.14f, 0.16f, 0.14f));
            Inspect(look.transform, "schiff_tasse", "Tasse ansehen",
                "Neben dem Untersetzer. Genau so habe ich sie in Waldruh abgestellt.");
            var slip = new GameObject("Untersetzer anheben");
            slip.transform.SetParent(When("Frachtzettel", "schiffTasse"), true);
            slip.transform.position = W(0.62f, 0.79f, 0.62f);
            Aim(slip, new Vector3(0.14f, 0.08f, 0.14f));
            var paperDoc = slip.AddComponent<Document>();
            paperDoc.id = "schiff_frachtzettel";
            paperDoc.prompt = "Untersetzer anheben";
            paperDoc.title = "Unter dem Untersetzer";
            paperDoc.font = wrTyped;
            paperDoc.body = "FRACHTZETTEL\n\n\nLos 704   ·   Platz 4\n\nKabine nach Vorlage\n\nZustellung: 04:00";

            // Das Fenster an der Westwand: Bild, Sprossen und immer derselbe Regen
            var whole = When("Kabinenfenster", "schiffFenster", true);
            var night = Mat("Schiff_Fensterbild", "#1a2a44", 0.4f, emission: new Color(0.03f, 0.05f, 0.1f));
            Box("Scheibe", whole, W(-1.585f, 1.45f, 2.7f), new Vector3(0.012f, 1.0f, 1.3f), night, false, 0.002f);
            var drops = Group("Tropfen", whole);
            drops.position = W(-1.575f, 1.45f, 2.7f);
            var drop = Mat("Schiff_Tropfen", "#b8c8e0", unlit: true);
            var random = new System.Random(4);
            for (int i = 0; i < 34; i++)
                Box("Tropfen", drops, W(-1.575f, 1.45f + (float)random.NextDouble() * 0.75f - 0.25f, 2.1f + (float)random.NextDouble() * 1.2f),
                    new Vector3(0.002f, 0.05f, 0.004f), drop, false, 0.001f);
            var fall = drops.gameObject.AddComponent<FallLoop>();
            fall.height = 0.45f;
            // Die Mittelsprosse geht mit der Scheibe zu Bruch, dahinter hängt das Schloss.
            Box("Sprosse", whole, W(-1.57f, 1.45f, 2.7f), new Vector3(0.04f, 1.04f, 0.04f), trim, false, 0.008f);
            foreach (var (z, y, w, h) in new[] { (2.05f, 1.45f, 0.06f, 1.08f), (3.35f, 1.45f, 0.06f, 1.08f),
                         (2.7f, 1.97f, 1.36f, 0.06f), (2.7f, 0.93f, 1.36f, 0.06f) })
                Box("Sprosse", house, W(-1.57f, y, z), new Vector3(0.04f, h, w), trim, false, 0.008f);
            var pane = new GameObject("Fenster einschlagen");
            pane.transform.SetParent(whole, true);
            pane.transform.position = W(-1.54f, 1.45f, 2.7f);
            var smash = Spot(pane, new Vector3(0.06f, 1.0f, 1.3f), "schiffFenster", "Fenster einschlagen", "schiffFenster");
            smash.conditions = new[] { "schiffTasse" };
            smash.locked = "Regen. Ganz normal.";
            smash.sound = "glass";

            // Dahinter: Wellblech und das Schloss
            var broken = When("Fenster kaputt", "schiffFenster");
            var tin = AssetLibrary.Surface("Schiff_Blech", "corrugated_iron_02", 0.9f, "#6a6e70", 0.45f, 1.4f);
            Box("Wellblech", house, W(-1.595f, 1.45f, 2.7f), new Vector3(0.006f, 1.0f, 1.3f), tin, false, 0.001f);
            for (int i = 0; i < 16; i++)
            {
                var shard = Box("Scherbe", broken, W(-1.45f + (i % 4) * 0.11f, 0.028f, 2.15f + i * 0.072f),
                    new Vector3(0.05f + i % 3 * 0.02f, 0.004f, 0.03f + i % 2 * 0.03f), night, false, 0.001f);
                shard.transform.rotation = Quaternion.Euler(0, i * 71, 0);
            }
            Label(broken, "KABINE NACH VORLAGE", W(-1.585f, 1.86f, 2.7f), Quaternion.Euler(0, -90, 0), 0.6f,
                new Color(0.9f, 0.85f, 0.7f), 1.2f);
            ShipKeypad(player, "Kabinenschloss", new Vector3(-1.565f, 1.35f, 2.7f), -90, "schiffTuer", "704", "Schloss bedienen");
            // Erst bedienbar, wenn die Scheibe weg ist.
            var padObject = house.Find("Kabinenschloss");
            padObject.SetParent(broken, true);
        }

        // ================= Das Deck =================

        static void ShipDeck(FirstPersonController player)
        {
            Slab("Deck", -11.4f, 11.4f, -0.4f, 0, -14, 70, deckSteel);
            foreach (float side in new[] { -1f, 1f })
                Slab("Bordwand", side * 11.4f - 0.15f, side * 11.4f + 0.15f, SeaLevel - 1.5f, -0.4f, -14, 70, hull, false);
            Slab("Heck", -11.5f, 11.5f, SeaLevel - 1.5f, -0.4f, -14.3f, -14, hull, false);
            // Spitzer Bug
            foreach (float side in new[] { -1f, 1f })
            {
                var bow = Box("Bug", house, W(side * 5.7f, -3.0f, 76f), new Vector3(0.3f, 6.6f, 16.7f), hull, false, 0.05f);
                bow.transform.rotation = Quaternion.Euler(0, -side * 43f, 0);
            }
            Slab("Vorschiff", -5.5f, 5.5f, -0.5f, -0.02f, 70, 76, deckSteel, false);

            // Reling ringsum, dahinter das Wasser
            foreach (var (a, b) in new[] { (new Vector3(-11.1f, 0, -4), new Vector3(-11.1f, 0, 69.6f)),
                         (new Vector3(11.1f, 0, -4), new Vector3(11.1f, 0, 69.6f)), (new Vector3(-11.1f, 0, 69.6f), new Vector3(11.1f, 0, 69.6f)) })
            {
                Rail(W(a.x, a.y, a.z), W(b.x, b.y, b.z));
                Wall(W(a.x, 0, a.z), W(b.x, 0, b.z), 3f);
            }
            foreach (float side in new[] { -1f, 1f })
                Wall(W(side * 7f, 0, -4.3f), W(side * 11.2f, 0, -4.3f), 3f);
            foreach (float z in new[] { 8f, 30f, 52f })
                Prop("lifebuoy", house, W(-11.02f, 0.55f, z), 90, 0.75f);

            // Ladung in Reihen; die Lücken sind die Wege.
            Container(-6.5f, 11, true, 1, "118", 2);
            Container(4.5f, 11, true, 3, "356");
            Container(-2f, 19, true, 2, "212");
            Container(8f, 19, true, 0, "530", 2);
            Container(-8f, 27, true, 3, "402", 2);
            Container(2f, 27, true, 1, "298");
            Container(-3f, 33, false, 0, "117");
            Container(4.5f, 33, false, 2, "644", 2);
            Container(-7.95f, 41, true, 1, "481", 2);
            Container(6f, 41, true, 3, "209");
            Container(-3f, 49, true, 2, "377");
            Container(7f, 49, true, 0, "185", 2);
            Container(-8f, 57, true, 3, "512");
            Container(3f, 57, true, 1, "066", 2);

            var rolling = Container(-1.9f, 41, true, 0, "333");
            // Der Kasten wandert als Ganzes: die Teile hängen an einem Griff in seiner Mitte.
            var carrier = Group("Rutschende Ladung", house);
            carrier.position = W(-1.9f, 0, 41);
            rolling.SetParent(carrier, true);
            var cargo = carrier.gameObject.AddComponent<RollingCargo>();
            cargo.player = player.transform;
            cargo.offset = new Vector3(1.9f, 0, 0);

            // Verstecke
            ShipLocker(player, new Vector3(-10.7f, 0, 16.4f), 90);
            ShipLocker(player, new Vector3(2.9f, 0, 25.4f), 180);
            ShipLocker(player, new Vector3(10.7f, 0, 39f), -90);
            ShipLocker(player, new Vector3(-10.7f, 0, 47f), 90);
            ShipLocker(player, new Vector3(1.2f, 0, 55.4f), 180);

            // Deckslampen
            foreach (var at in new[] { new Vector3(-10.6f, 0, 6), new Vector3(10.6f, 0, 23), new Vector3(-10.6f, 0, 37),
                         new Vector3(10.6f, 0, 54), new Vector3(-10.6f, 0, 66) })
            {
                Rod("Lampenmast", house, W(at.x, 0, at.z), 0.06f, 3.6f, shipSteel, 8);
                Box("Leuchte", house, W(at.x, 3.65f, at.z), new Vector3(0.3f, 0.16f, 0.3f),
                    Mat("Schiff_Leuchte", "#dfe8ff", emission: new Color(2.4f, 2.8f, 3.4f)), false, 0.05f);
                Glow(house, W(at.x * 0.9f, 3.3f, at.z), "#b8c8ee", 16f, 16f);
            }
            // Warme Lichtinseln in den Gassen: dazwischen kann man im Dunkeln bleiben.
            var bulb = Mat("Schiff_Arbeitslicht", "#ffd9a0", emission: new Color(3.4f, 2.2f, 1f));
            foreach (var at in new[] { new Vector3(1.4f, 2.5f, 5.9f), new Vector3(-4f, 2.9f, 15f), new Vector3(6f, 2.9f, 23f),
                         new Vector3(-4f, 2.9f, 30.5f), new Vector3(1f, 2.9f, 37f), new Vector3(-4.5f, 2.9f, 45f),
                         new Vector3(3f, 2.9f, 53f), new Vector3(-3f, 2.9f, 61f) })
            {
                Box("Arbeitslicht", house, W(at.x, at.y, at.z), new Vector3(0.14f, 0.2f, 0.14f), bulb, false, 0.05f);
                Glow(house, W(at.x, at.y - 0.2f, at.z), "#ffab5c", 10f, 10f);
            }
            foreach (float x in new[] { -10.9f, 10.9f })
                Box("Positionslicht", house, W(x, 1.3f, 69.4f), Vector3.one * 0.18f,
                    x < 0 ? shipRed : Mat("Schiff_Lampe_Gruen", "#0c401c", emission: new Color(0.2f, 4f, 0.8f)), false, 0.08f);

            // Was herumliegt
            foreach (var (model, at, yaw, size) in new[]
                     {
                         ("Barrel_01", new Vector3(9.8f, 0, 6f), 10f, 1f), ("Barrel_01", new Vector3(9f, 0, 6.3f), 60f, 1f),
                         ("wooden_crate_02", new Vector3(-9.6f, 0, 33f), 20f, 0.9f), ("old_military_crate", new Vector3(10f, 0, 27.5f), -15f, 1f),
                         ("wooden_crate_02", new Vector3(-10f, 0, 61f), 40f, 0.9f), ("Barrel_01", new Vector3(10.2f, 0, 68f), 0f, 1f)
                     })
                Solid(house, Prop(model, house, W(at.x, at.y, at.z), yaw, size));

            // Die Ladeluke
            Box("Lukenrand", house, W(-6f, 0.14f, 63.5f), new Vector3(2.4f, 0.28f, 2.4f), shipSteel, true, 0.05f);
            Box("Deckel", house, W(-6f, 0.34f, 63.5f), new Vector3(2.0f, 0.12f, 2.0f), hull, false, 0.04f);
            Rod("Spindel", house, W(-6f, 0.4f, 63.5f), 0.05f, 0.34f, wrIron, 10);
            Label(house, "LADERAUM", W(-6f, 0.405f, 62.7f), Quaternion.Euler(90, 0, 0), 2.6f, new Color(0.9f, 0.82f, 0.5f), 1.8f);
            Glow(house, W(-6f, 2.2f, 63.5f), "#ffc27a", 2.2f, 5f);
            var hatch = ShipSpot("Luke", new Vector3(-6f, 0.55f, 63.5f), new Vector3(2.2f, 0.6f, 2.2f), "schiffLuke", "Luke öffnen");
            hatch.items = new[] { "handrad" };
            hatch.missing = "Die Ladeluke. Das Handrad fehlt, jemand hat es abgeschraubt.";
            hatch.sound = "door_open";

            // Wachkabine mit dem Handrad
            Slab("Kabinendach Wache", 4.8f, 10.8f, 2.7f, 2.9f, 61.6f, 67.2f, shipWhite);
            WallRun(true, 61.8f, 5f, 10.6f, 0, 2.7f, shipWhite);
            WallRun(true, 67f, 5f, 10.6f, 0, 2.7f, shipWhite);
            WallRun(false, 10.6f, 61.8f, 67f, 0, 2.7f, shipWhite);
            WallRun(false, 5f, 61.8f, 67f, 0, 2.7f, shipWhite, 63.4f, 1.3f);
            Sign(house, "WACHE", W(4.86f, 2.45f, 63.4f), Vector3.left, 2.2f, new Color(0.1f, 0.1f, 0.12f));
            Glow(house, W(7.8f, 2.4f, 64.4f), "#ffd8a0", 2.6f, 5.5f);
            float top = Table(W(8.6f, 0, 66.3f), 180, 1.7f);
            var wheel = Anchor("Gegenstand handrad", new Vector3(8.6f, top, 66.2f), 15);
            HandwheelModel(wheel);
            Sparkle(wheel, wheel.position + Vector3.up * 0.14f);
            Take(wheel.gameObject, "handrad", "Nehmen", "", "Ein Handrad. Das gehört auf die Luke.", new Vector3(0.45f, 0.16f, 0.45f));
            Solid(house, Prop("metal_stool_01", house, W(8.2f, 0, 65.4f), 0, 0.6f));
            Solid(house, Prop("steel_frame_shelves_01", house, W(10.2f, 0, 63.6f), -90, 2.1f));
            Prop("korean_fire_extinguisher_01", house, W(5.4f, 0, 66.6f), 0, 0.6f);
            Note("schiff_wachbuch", new Vector3(7.2f, 1.5f, 66.88f), new Vector3(0, 0, -3), "Zettel lesen", "Wache Deck",
                "Runden ohne Pause.\n\nDas Handrad bleibt hier drin. Keiner geht nach unten, bevor der Käufer da ist.\n\n704 schläft noch.", wrHand);

            ShipGuard(player, "Wache vorn", Figur.Verfolger, "schiffTuer", "schiffUnten",
                new Vector3(-9, 0, 15), new Vector3(3, 0, 15), new Vector3(3, 0, 23), new Vector3(-9, 0, 23));
            ShipGuard(player, "Wache Mitte", Figur.Aussendienst, "schiffTuer", "schiffUnten",
                new Vector3(-9, 0, 45), new Vector3(10, 0, 45), new Vector3(10, 0, 35), new Vector3(7.2f, 0, 35),
                new Vector3(10, 0, 35), new Vector3(10, 0, 45));
            ShipGuard(player, "Wache achtern", Figur.Verfolger, "schiffTuer", "schiffUnten",
                new Vector3(-10, 0, 53), new Vector3(9, 0, 53), new Vector3(9, 0, 60), new Vector3(1.5f, 0, 60),
                new Vector3(9, 0, 60), new Vector3(9, 0, 53));

            Zone(player.transform, "Schiff Deck", "schiffDeck", "schiffTuer", W(0, 1, 9f), new Vector3(22, 3, 6));
        }

        static void HandwheelModel(Transform t)
        {
            var paint = Mat("Item_Handrad", "#b03a28", 0.45f, metallic: 0.3f);
            var ring = Enumerable.Range(0, 25)
                .Select(i => t.TransformPoint(new Vector3(Mathf.Cos(i * Mathf.PI / 12) * 0.17f, 0.035f, Mathf.Sin(i * Mathf.PI / 12) * 0.17f)))
                .ToArray();
            Shape("Kranz", t, Vector3.zero, MeshFactory.Tube(ring, 0.022f), paint);
            for (int i = 0; i < 4; i++)
                Shape("Speiche", t, Vector3.zero, MeshFactory.Tube(new[]
                {
                    t.TransformPoint(new Vector3(0, 0.035f, 0)),
                    t.TransformPoint(new Vector3(Mathf.Cos(i * Mathf.PI / 2) * 0.17f, 0.035f, Mathf.Sin(i * Mathf.PI / 2) * 0.17f))
                }, 0.012f), paint);
            Part(t, "Nabe", new Vector3(0, 0.035f, 0), new Vector3(0.07f, 0.06f, 0.07f), wrIron, 0.02f);
        }

        // ================= Aufbau und Brücke =================

        static void ShipBridge(FirstPersonController player)
        {
            Slab("Aufbau", -7, 7, 0, 5.9f, -13.5f, -4.2f, shipWhite);
            var lit = Mat("Schiff_Bullauge", "#ffd690", emission: new Color(2.2f, 1.6f, 0.8f));
            foreach (float y in new[] { 2.1f, 4.3f })
                for (int i = -2; i <= 2; i++)
                    if (i != 0)
                        Box("Bullauge", house, W(i * 2.4f, y, -4.18f), new Vector3(0.55f, 0.55f, 0.03f), lit, false, 0.25f);
            Box("Tuer zur Bruecke", house, W(0, 1.1f, -4.17f), new Vector3(1.15f, 2.2f, 0.05f), shipSteel, false, 0.02f);
            Sign(house, "BRÜCKE", W(0, 2.5f, -4.16f), Vector3.forward, 2.2f, new Color(0.1f, 0.1f, 0.12f));
            Glow(house, W(0, 2.8f, -3.2f), "#ffd8a0", 3f, 5.5f);
            var up = new GameObject("Tuer zur Bruecke ansehen");
            up.transform.SetParent(house, true);
            up.transform.position = W(0, 1.1f, -4.05f);
            Aim(up, new Vector3(1.2f, 2.1f, 0.15f));
            Inspect(up.transform, "schiff_brueckentuer", "Tür ansehen", "Verriegelt. Oben brennt Licht, dort sitzt jemand.");

            // Die Brücke oben
            Slab("Brueckenboden", -4.2f, 4.2f, 5.9f, 6f, -10.4f, -4.2f, holdFloor);
            Slab("Brueckendach", -4.5f, 4.5f, 8.7f, 8.9f, -10.7f, -3.8f, shipWhite);
            WallRun(true, -10.3f, -4.2f, 4.2f, 6, 2.7f, shipWhite);
            WallRun(false, -4.2f, -10.3f, -4.3f, 6, 2.7f, shipWhite);
            WallRun(false, 4.2f, -10.3f, -4.3f, 6, 2.7f, shipWhite, -8f, 1.2f);
            Slab("Bruestung", -4.2f, 4.2f, 6, 7.0f, -4.4f, -4.2f, shipWhite);
            Slab("Fenstersturz", -4.2f, 4.2f, 8.2f, 8.7f, -4.4f, -4.2f, shipWhite);
            var glass = Mat("Turm_Scheibe", "#9fb4c8", 0.95f, transparent: true);
            glass.SetColor("_BaseColor", new Color(0.62f, 0.72f, 0.82f, 0.1f));
            var pane = Box("Fensterfront", house, W(0, 7.6f, -4.3f), new Vector3(8.4f, 1.2f, 0.02f), glass, true, 0.004f);
            pane.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            foreach (float x in new[] { -4.1f, -2f, 0, 2f, 4.1f })
                Slab("Fensterholm", x - 0.04f, x + 0.04f, 7.0f, 8.2f, -4.34f, -4.26f, shipSteel, false);

            // Pult mit Funkgerät
            Slab("Pult", -3f, 3f, 6, 6.95f, -5.2f, -4.45f, shipSteel);
            Prop("seadogs_compass", house, W(1.8f, 6.95f, -4.85f), 20, 0.45f);
            Prop("classic_laptop", house, W(-2.1f, 6.95f, -4.85f), 170, 0.45f);
            foreach (float x in new[] { -1.1f, 1.1f })
            {
                Box("Radarschirm", house, W(x, 6.98f, -4.85f), new Vector3(0.45f, 0.04f, 0.45f),
                    Mat("Schiff_Radar", "#0a2a16", emission: new Color(0.05f, 0.6f, 0.2f)), false, 0.18f);
                Glow(house, W(x, 7.3f, -5.1f), "#40c070", 0.5f, 1.8f);
            }
            var radio = Anchor("Seefunk", new Vector3(0, 7.14f, -5.0f), 0);
            Part(radio, "Gehaeuse", Vector3.zero, new Vector3(0.78f, 0.38f, 0.22f), wrIron, 0.02f);
            Part(radio, "Skala", new Vector3(0, 0.06f, -0.112f), new Vector3(0.66f, 0.1f, 0.006f), paper, 0.002f);
            var needle = Child(radio, "Zeiger", new Vector3(-0.3f, 0.06f, -0.12f));
            Part(needle, "Strich", Vector3.zero, new Vector3(0.006f, 0.1f, 0.004f), mugRed, 0.001f);
            var knob = Child(radio, "Drehknopf", new Vector3(0.22f, -0.09f, -0.13f));
            Part(knob, "Knopf", Vector3.zero, new Vector3(0.1f, 0.1f, 0.05f), shipSteel, 0.045f);
            Part(knob, "Marke", new Vector3(0, 0.032f, -0.028f), new Vector3(0.012f, 0.032f, 0.004f), paper, 0.001f);
            Part(radio, "Anzeige", new Vector3(-0.17f, -0.09f, -0.112f), new Vector3(0.24f, 0.08f, 0.006f), black, 0.002f);
            var readout = Write(radio, "", new Vector3(-0.17f, -0.09f, -0.118f), 0.55f, new Color(0.4f, 1f, 0.55f), 0.22f, wrTyped);
            var off = Mat("Waldruh_SchlossRot", "#4a0c08", emission: new Color(1.8f, 0.12f, 0.08f));
            var on = Mat("Waldruh_SchlossGruen", "#0c4a1a", emission: new Color(0.15f, 2.4f, 0.5f));
            var light = Part(radio, "Lampe", new Vector3(0.34f, -0.09f, -0.115f), Vector3.one * 0.025f, off, 0.012f);
            var tuner = radio.gameObject.AddComponent<RadioPuzzle>();
            SetUp(tuner, player, Child(radio, "Blick", new Vector3(0, 0.03f, -0.85f)), 46, "Funkgerät bedienen");
            tuner.flag = "funkRaus";
            tuner.signal = "seefunk";
            tuner.low = 150f;
            tuner.high = 164f;
            tuner.target = 156.8f;
            tuner.start = 161.2f;
            tuner.needle = needle;
            tuner.needleFrom = new Vector3(-0.3f, 0.06f, -0.12f);
            tuner.needleTo = new Vector3(0.3f, 0.06f, -0.12f);
            tuner.knob = knob;
            tuner.readout = readout;
            tuner.lamp = light.GetComponent<Renderer>();
            tuner.lampOff = off;
            tuner.lampOn = on;
            Hit(radio, tuner, "skala", new Vector3(0, 0.06f, -0.12f), new Vector3(0.7f, 0.12f, 0.03f));
            Hit(radio, tuner, "knopf", new Vector3(0.22f, -0.09f, -0.14f), new Vector3(0.13f, 0.13f, 0.06f));
            Box3(radio.gameObject, Vector3.zero, new Vector3(0.8f, 0.4f, 0.26f));
            Glow(radio, radio.TransformPoint(new Vector3(0, 0.35f, -0.45f)), "#ffd8a0", 0.6f, 1.8f);

            Note("schiff_funkplan", new Vector3(-4.09f, 7.5f, -6.6f), new Vector3(0, -90, 3), "Aushang lesen", "Notruf auf See",
                "Notruf und Anruf:\n\nKanal 16   =   156,8 MHz\n\nStandort nennen. Ruhig sprechen.", wrTyped);
            Note("schiff_logbuch", new Vector3(2.6f, 6.956f, -4.85f), new Vector3(90, 0, -12), "Logbuch lesen", "Logbuch",
                "23:40   Ladung vollzählig.\n\n02:10   704 in Kabine gebracht.\n\n04:00   Empfänger wartet im Boot. Übergabe auf See.\n\n\nKein Funk, bis er da ist.", wrHand);
            Solid(house, Prop("metal_stool_01", house, W(-0.2f, 6, -6.2f), 0, 0.65f));
            Glow(house, W(0, 8.4f, -7.5f), "#c8d4ff", 3f, 7f);

            Sign(house, "RETTUNGSBOOT", W(4.08f, 8.45f, -8f), Vector3.left, 1.8f, new Color(0.8f, 0.2f, 0.12f));
            var out_ = ShipSpot("Sprung", new Vector3(4.25f, 7.1f, -8f), new Vector3(0.15f, 2.1f, 1.15f), "schiffSprung",
                "Ins Wasser springen");
            out_.conditions = new[] { "funkRaus" };
            out_.locked = "Unter mir das schwarze Wasser. Noch weiß niemand, dass ich hier bin.";
            Box("Klappe", house, W(4.32f, 7.1f, -8f), new Vector3(0.04f, 2.2f, 1.2f), shipSteel, false, 0.01f);
            Wall(W(4.4f, 0, -8.7f), W(4.4f, 0, -7.3f), 9f);
        }

        // ================= Der Laderaum =================

        static void ShipHold(FirstPersonController player)
        {
            float y = Below;
            Slab("Laderaumboden", -7, 7, y - 0.3f, y, 0, 34, holdFloor);
            Slab("Laderaumdecke", -7.3f, 7.3f, y + 4.2f, y + 4.4f, -0.3f, 34.3f, hull);
            WallRun(true, 0, -7, 7, y, 4.2f, hull);
            WallRun(true, 34, -7, 7, y, 4.2f, hull);
            WallRun(false, -7, 0, 34, y, 4.2f, hull);
            WallRun(false, 7, 0, 34, y, 4.2f, hull);
            for (float z = 3; z < 34; z += 5)
            {
                Slab("Traeger", -7, 7, y + 3.95f, y + 4.2f, z - 0.12f, z + 0.12f, shipSteel, false);
                Box("Haengelampe", house, W(0, y + 3.7f, z), new Vector3(0.22f, 0.3f, 0.22f),
                    Mat("Schiff_Gitterlampe", "#ffd9a0", emission: new Color(3f, 2f, 0.9f)), false, 0.08f);
                Glow(house, W(0, y + 3.3f, z), "#ffbf78", 11f, 11f);
            }
            Slab("Leiter Fuss", -0.6f, 0.6f, y, y + 0.02f, 0.1f, 0.6f, shipSteel, false);
            foreach (float x in new[] { -0.35f, 0.35f })
                Rod("Leiterholm", house, W(x, y, 0.18f), 0.03f, 4.2f, wrIron, 8);
            for (float h = 0.3f; h < 4.2f; h += 0.32f)
                Box("Sprosse", house, W(0, y + h, 0.18f), new Vector3(0.7f, 0.03f, 0.03f), wrIron, false, 0.008f);

            Cell(player, -1, 9, "A", "schiffA", "212", Figur.Brandt, 0);
            Cell(player, 1, 9, "D", null, null, Figur.Demir, 1);
            Cell(player, -1, 18, "E", null, null, Figur.Demir, 2);
            Cell(player, 1, 18, "B", "schiffB", "356", Figur.Demir, 3);
            Cell(player, -1, 27, "C", "schiffC", "481", Figur.Mieterin, 1);
            Cell(player, 1, 27, "F", null, null, Figur.Demir, 0);

            ShipLocker(player, new Vector3(-6.5f, y, 13.5f), 90);
            ShipLocker(player, new Vector3(6.5f, y, 13.5f), -90);
            ShipLocker(player, new Vector3(-6.5f, y, 22.5f), 90);
            ShipLocker(player, new Vector3(6.5f, y, 22.5f), -90);
            foreach (var (model, x, z, yaw) in new[] { ("Barrel_01", 5.9f, 32.6f, 0f), ("Barrel_01", 5.1f, 33f, 40f),
                         ("wooden_crate_02", -5.6f, 32.8f, 12f), ("trashbag", -6.2f, 2f, 0f), ("cardboard_box_01", 6f, 3f, 30f) })
                Solid(house, Prop(model, house, W(x, y, z), yaw, 0.9f));

            // Ladeliste am Eingang, der Katalog liegt ganz hinten
            float top = Table(W(2.6f, y, 2.2f), 180, 1.6f);
            Note("schiff_ladeliste", new Vector3(2.6f, top + 0.006f, 2.2f), new Vector3(90, 0, 14), "Ladeliste lesen", "Ladeliste",
                "Box A    privat\n„Strandfoto. Lacht viel, war allein dort.“\n\nBox B    unbedenklich\n„Rechnung. Handwerker, zahlt pünktlich.“\n\nBox C    privat\n„Geburtstag. Papierkrone, kaum Besuch.“\n\n\nSchlösser: die Losnummern.\n\nEingestuft von: Platz 4", wrTyped);
            Glow(house, W(2.6f, y + 2.2f, 2.6f), "#ffe0b0", 1.2f, 3.5f);
            float back = Table(W(-2.4f, y, 32.9f), 0, 1.6f);
            Note("schiff_katalog", new Vector3(-2.4f, back + 0.006f, 32.9f), new Vector3(90, 0, -9), "Ausdruck lesen", "Katalog, Ausdruck",
                "Los 117   Angler, 61. Steht früh auf.\n\nLos 212   Urlaub am Meer, 34. Lacht viel. Allein gereist.\n\nLos 298   Kellnerin, 29. Spätschicht.\n\nLos 356   Handwerker, 47. Zahlt pünktlich. Lebt allein.\n\nLos 402   Student, 23. Selten zu Hause.\n\nLos 481   Wird 40. Keine Gäste.\n\nLos 530   Rentnerin, 68. Offenes Fenster.", wrTyped);
            Glow(house, W(-2.4f, y + 2.2f, 32.4f), "#ffe0b0", 1.2f, 3.5f);

            var exit = ShipSpot("Maschinentuer", new Vector3(1.8f, y + 1.1f, 33.8f), new Vector3(1.2f, 2.1f, 0.15f), "schiffMaschine",
                "Zum Maschinenraum");
            exit.conditions = new[] { "schiffBefreit" };
            exit.locked = "Erst die Boxen. Ich lasse sie nicht hier.";
            exit.sound = "door_open";
            Box("Schott", house, W(1.8f, y + 1.1f, 33.88f), new Vector3(1.2f, 2.2f, 0.06f), shipSteel, false, 0.03f);
            Sign(house, "MASCHINE", W(1.8f, y + 2.5f, 33.86f), Vector3.back, 2.2f, new Color(0.9f, 0.82f, 0.5f));
            Glow(house, W(1.8f, y + 2.7f, 32.8f), "#ff9060", 1.6f, 4f);

            ShipGuard(player, "Wache Laderaum", Figur.Aussendienst, "schiffUnten", "inMaschine",
                new Vector3(0, y, 30), new Vector3(2.6f, y, 22), new Vector3(0, y, 13), new Vector3(-2.6f, y, 7),
                new Vector3(0, y, 13), new Vector3(2.6f, y, 22));
        }

        /// <summary>
        /// Eine Box mit Gitterfront im Laderaum: "side" -1 an der West-, 1 an der Ostwand. Mit Flag sitzt
        /// jemand darin und ein Schloss hängt davor.
        /// </summary>
        static void Cell(FirstPersonController player, int side, float z, string letter, string flag, string code, Figur who, int paint)
        {
            float y = Below, front = side * 4.4f, back = side * 6.9f;
            float x0 = Mathf.Min(front, back), x1 = Mathf.Max(front, back);
            var skin = containerPaint[paint];
            Slab("Boxdach", x0, x1, y + 2.6f, y + 2.72f, z - 3f, z + 3f, skin);
            foreach (float end in new[] { -3f, 3f })
                Slab("Boxwand", x0, x1, y, y + 2.6f, z + end - 0.05f, z + end + 0.05f, skin);
            Slab("Boxruecken", back - 0.05f, back + 0.05f, y, y + 2.6f, z - 3f, z + 3f, skin, false);

            // Gitter mit Tür in der Mitte
            for (float along = -2.94f; along < 3f; along += 0.14f)
            {
                if (Mathf.Abs(along) < 0.62f) continue;
                Rod("Stab", house, W(front, y, z + along), 0.018f, 2.6f, wrIron, 6);
            }
            foreach (float end in new[] { -1.81f, 1.81f })
                Box3Wall(new Vector3(front, y + 1.3f, z + end), new Vector3(0.08f, 2.6f, 2.38f));
            var hinge = Group("Gittertuer " + letter, house);
            hinge.position = W(front, y, z - 0.62f);
            for (float along = 0.06f; along < 1.24f; along += 0.14f)
                Rod("Stab", hinge, W(front, y + 0.04f, z - 0.62f + along), 0.018f, 2.2f, shipSteel, 6);
            foreach (float h in new[] { 0.1f, 1.15f, 2.22f })
                Box("Querholm", hinge, W(front, y + h, z), new Vector3(0.05f, 0.05f, 1.24f), shipSteel, false, 0.01f);
            var block = new GameObject("Gittersperre").AddComponent<BoxCollider>();
            block.transform.SetParent(flag == null ? house : When("Gitter " + letter + " zu", flag, true), true);
            block.transform.position = W(front, y + 1.15f, z);
            block.size = new Vector3(0.08f, 2.3f, 1.3f);
            Box("Oberholm", house, W(front, y + 2.45f, z), new Vector3(0.07f, 0.12f, 6f), shipSteel, false, 0.01f);
            Label(house, "BOX " + letter, W(front - side * 0.06f, y + 2.45f, z - 1.6f), Quaternion.Euler(0, side * 90, 0), 2.4f,
                new Color(0.95f, 0.9f, 0.75f), 1.6f);

            float mid = side * 5.7f;
            if (flag == null)
            {
                // Leer: Decken und ein Eimer, jemand war schon hier.
                Box("Decke", house, W(mid, y + 0.04f, z - 1.4f), new Vector3(1.1f, 0.08f, 1.6f), wool, false, 0.04f);
                Prop("wooden_bucket_01", house, W(side * 6.4f, y, z + 2.3f), 0, 0.45f);
                return;
            }

            var slide = hinge.gameObject.AddComponent<SlideOnFlag>();
            slide.flag = flag;
            slide.turn = new Vector3(0, side < 0 ? 100 : -100, 0);
            ShipKeypad(player, "Schloss " + letter, new Vector3(front - side * 0.1f, y + 1.25f, z + 1.05f), side * 90, flag, code,
                "Schloss öffnen");
            Prop("wooden_crate_02", house, W(mid + side * 0.25f, y, z), 0, 0.62f);
            var seated = When("Sitzt " + letter, flag, true);
            Character(seated, who, W(mid, y, z), side < 0 ? 90 : -90, sitting: true, headRoll: 16);
            var standing = When("Steht " + letter, flag);
            Breathe(Character(standing, who, W(side * 4.95f, y, z - 0.9f), side < 0 ? 90 : -90), -6,
                who == Figur.Demir ? "m_idle_neutral_01" : "f_idle_neutral_01");
            Glow(house, W(mid, y + 2.3f, z), "#a8c0ff", 1.3f, 3.4f);
        }

        static void Box3Wall(Vector3 local, Vector3 size)
        {
            var block = new GameObject("Gitterwand").AddComponent<BoxCollider>();
            block.transform.SetParent(house, true);
            block.transform.position = W(local.x, local.y, local.z);
            block.size = size;
        }

        // ================= Der Maschinenraum =================

        static void ShipEngine(FirstPersonController player)
        {
            float y = Below;
            Slab("Maschinenboden", 22, 38, y - 0.3f, y, 0, 22, holdFloor);
            Slab("Maschinendecke", 21.7f, 38.3f, y + 4.6f, y + 4.8f, -0.3f, 22.3f, hull);
            WallRun(true, 0, 22, 38, y, 4.6f, hull);
            WallRun(true, 22, 22, 38, y, 4.6f, hull);
            WallRun(false, 22, 0, 22, y, 4.6f, hull);
            WallRun(false, 38, 0, 22, y, 4.6f, hull);

            // Der Hauptmotor
            var block = AssetLibrary.Surface("Schiff_Motor", "rusty_painted_metal", 1.2f, "#3c5a4a", 0.5f, 1f);
            Slab("Motorsockel", 27.4f, 32.6f, y, y + 0.5f, 6.4f, 15.6f, shipSteel);
            Slab("Motorblock", 27.9f, 32.1f, y + 0.5f, y + 2.5f, 6.8f, 15.2f, block);
            for (int i = 0; i < 6; i++)
            {
                float z = 7.5f + i * 1.38f;
                Box("Zylinderkopf", house, W(30, y + 2.85f, z), new Vector3(2.4f, 0.7f, 1.0f), block, false, 0.16f);
                Rod("Stutzen", house, W(30, y + 3.15f, z), 0.16f, 0.7f, wrIron, 10);
            }
            Box("Sammelrohr", house, W(30, y + 3.95f, 11f), new Vector3(0.45f, 0.45f, 8.4f), shipSteel, false, 0.2f);
            foreach (var (x, c) in new[] { (22.4f, "#c8a022"), (22.7f, "#d8d8d8"), (37.6f, "#202024"), (37.3f, "#2a62c0") })
                Shape("Leitung", house, Vector3.zero, MeshFactory.Tube(new[] { W(x, y + 3.4f, 0.4f), W(x, y + 3.4f, 21.6f) }, 0.09f),
                    Mat("Schiff_Rohr" + c.Substring(1), c, 0.45f, metallic: 0.3f));
            foreach (float z in new[] { 3f, 11f, 19f })
            {
                Glow(house, W(25, y + 3.9f, z), "#ffb060", 8f, 10f);
                Glow(house, W(35, y + 3.9f, z), "#ffb060", 8f, 10f);
                foreach (float x in new[] { 25f, 35f })
                    Box("Leuchte", house, W(x, y + 4.5f, z), new Vector3(0.5f, 0.1f, 0.2f),
                        Mat("Schiff_Leuchte", "#dfe8ff", emission: new Color(2.4f, 2.8f, 3.4f)), false, 0.03f);
            }
            Glow(house, W(30, y + 1.2f, 5.4f), "#ff4020", 1.4f, 4f);

            ShipLocker(player, new Vector3(22.6f, y, 11.5f), 90);
            ShipLocker(player, new Vector3(37.4f, y, 13.5f), -90);
            foreach (var (model, x, z) in new[] { ("Barrel_01", 23f, 2.6f), ("Barrel_01", 36.8f, 3f), ("wooden_crate_02", 36.6f, 16f),
                         ("metal_tool_chest", 23f, 20.8f) })
                Solid(house, Prop(model, house, W(x, y, z), 20, 1f));

            // Vier Ventile; die Folge ergibt sich aus dem Schaltbild.
            var set = Group("Ventile", house).gameObject.AddComponent<ValveSet>();
            set.valves = new[]
            {
                ShipValve(set, new Vector3(22.12f, y + 1.3f, 17.5f), 90, "BRENNSTOFF", "#c8a022"),
                ShipValve(set, new Vector3(37.88f, y + 1.3f, 7f), -90, "ANLASSLUFT", "#d8d8d8"),
                ShipValve(set, new Vector3(22.12f, y + 1.3f, 6f), 90, "SCHMIERÖL", "#303034"),
                ShipValve(set, new Vector3(37.88f, y + 1.3f, 19f), -90, "KÜHLWASSER", "#2a62c0")
            };
            set.order = new[] { 0, 1, 2, 3 };
            Note("schiff_schaltbild", new Vector3(27.6f, y + 1.55f, 0.12f), new Vector3(0, 180, -3), "Schaltbild lesen", "Maschine stoppen",
                "Brennstoff vor allem anderen.\n\nKühlwasser immer zuletzt.\n\nDie Anlassluft nie direkt vor dem Wasser.\n\n\nFalsche Folge: Druckschlag, alles von vorn.", wrTyped);
            Glow(house, W(27.6f, y + 2.4f, 1f), "#ffd8a0", 1.2f, 3f);

            for (int i = 0; i < 9; i++)
                Box("Stufe", house, W(36f, y + 0.2f + i * 0.34f, 20.1f + i * 0.21f), new Vector3(1.3f, 0.06f, 0.28f), shipSteel, false, 0.01f);
            foreach (float x in new[] { 35.32f, 36.68f })
                Shape("Handlauf", house, Vector3.zero,
                    MeshFactory.Tube(new[] { W(x, y + 1.1f, 19.95f), W(x, y + 3.9f, 21.8f) }, 0.03f), wrIron);
            Sign(house, "BRÜCKE", W(36f, y + 2.5f, 19.9f), Vector3.back, 2.2f, new Color(0.9f, 0.82f, 0.5f));
            Glow(house, W(36f, y + 3.4f, 20f), "#ff9060", 3f, 5f);
            var stair = ShipSpot("Treppe zur Bruecke", new Vector3(36f, y + 1.1f, 20.5f), new Vector3(1.3f, 2f, 0.9f), "schiffBruecke",
                "Zur Brücke hinauf");
            stair.conditions = new[] { "maschineAus" };
            stair.locked = "Solange die Maschine läuft, sitzt oben jemand. Ich käme nicht weit.";

            ShipGuard(player, "Wache Maschine", Figur.Verfolger, "inMaschine", "maschineAus",
                new Vector3(35, y, 19), new Vector3(25, y, 19), new Vector3(25, y, 4), new Vector3(35, y, 4));
        }

        static Valve ShipValve(ValveSet set, Vector3 at, float yaw, string label, string color)
        {
            var valve = Anchor("Ventil " + label, at, yaw);
            var paint = Mat("Schiff_Rohr" + color.Substring(1), color, 0.45f, metallic: 0.3f);
            Part(valve, "Flansch", Vector3.zero, new Vector3(0.3f, 0.3f, 0.16f), shipSteel, 0.06f);
            Part(valve, "Rohr", new Vector3(0, 1.0f, -0.02f), new Vector3(0.12f, 1.85f, 0.12f), paint, 0.05f);
            var wheel = Child(valve, "Rad", new Vector3(0, 0, 0.14f));
            var ring = Enumerable.Range(0, 25)
                .Select(i => wheel.TransformPoint(new Vector3(Mathf.Cos(i * Mathf.PI / 12) * 0.24f, Mathf.Sin(i * Mathf.PI / 12) * 0.24f, 0)))
                .ToArray();
            Shape("Kranz", wheel, Vector3.zero, MeshFactory.Tube(ring, 0.028f), paint);
            foreach (float turn in new[] { 0f, 90f })
            {
                var spoke = Part(wheel, "Speiche", Vector3.zero, new Vector3(0.46f, 0.03f, 0.03f), paint, 0.01f);
                spoke.transform.localRotation = Quaternion.Euler(0, 0, turn + 45);
            }
            Part(valve, "Schild", new Vector3(0, -0.4f, 0), new Vector3(0.52f, 0.11f, 0.02f), paper, 0.004f);
            Write(valve, label, new Vector3(0, -0.4f, 0.014f), 0.55f, new Color(0.08f, 0.07f, 0.06f), 0.5f, wrTyped)
                .transform.localRotation = Quaternion.Euler(0, 180, 0);
            Box3(valve.gameObject, new Vector3(0, 0, 0.1f), new Vector3(0.56f, 0.56f, 0.24f));
            var part = valve.gameObject.AddComponent<Valve>();
            part.set = set;
            part.wheel = wheel;
            Glow(valve, valve.TransformPoint(new Vector3(0, 0.45f, 0.6f)), "#ffd8a0", 0.7f, 1.8f);
            return part;
        }

        // ================= Rettungsboot und Leuchtturm =================

        static Transform Skiff(string name, Vector3 at)
        {
            var boat = Group(name, house);
            boat.position = W(at.x, at.y, at.z);
            var paint = Mat("Schiff_Boot", "#b8521e", 0.45f);
            Box("Boden", boat, boat.position + new Vector3(0, -0.08f, 0), new Vector3(4.4f, 0.14f, 1.9f), paint, false, 0.05f);
            foreach (float side in new[] { -1f, 1f })
            {
                Box("Seite", boat, boat.position + new Vector3(0, 0.2f, side * 1.02f), new Vector3(4.3f, 0.55f, 0.14f), paint, false, 0.06f);
                Box("Dollbord", boat, boat.position + new Vector3(0, 0.49f, side * 1.02f), new Vector3(4.4f, 0.07f, 0.2f), wood, false, 0.02f);
                Box("Bank", boat, boat.position + new Vector3(side * 1.3f, 0.24f, 0), new Vector3(0.34f, 0.07f, 1.9f), wood, false, 0.02f);
                var end = Box("Ende", boat, boat.position + new Vector3(side * 2.32f, 0.2f, 0), new Vector3(0.14f, 0.55f, 1.9f), paint, false, 0.06f);
                end.transform.rotation = Quaternion.Euler(0, 0, -side * 14);
            }
            return boat;
        }

        static void ShipBoat()
        {
            // Mein Boot: der Boden steht still, nur die Hülle schaukelt.
            var mine = Skiff("Rettungsboot", new Vector3(-45, -4.7f, 20));
            var bob = mine.gameObject.AddComponent<Bob>();
            bob.tilt = new Vector3(2.2f, 0, 1.4f);
            Slab("Bootsboden", -47.2f, -42.8f, -4.9f, -4.7f, 19.1f, 20.9f, wood, false);
            var stand = new GameObject("Standflaeche").AddComponent<BoxCollider>();
            stand.transform.SetParent(house, true);
            stand.transform.position = W(-45, -4.8f, 20);
            stand.size = new Vector3(4.2f, 0.2f, 1.8f);
            foreach (var (a, b) in new[] { (new Vector3(-47.1f, 0, 19.1f), new Vector3(-42.9f, 0, 19.1f)),
                         (new Vector3(-47.1f, 0, 20.9f), new Vector3(-42.9f, 0, 20.9f)),
                         (new Vector3(-47.1f, 0, 19.1f), new Vector3(-47.1f, 0, 20.9f)),
                         (new Vector3(-42.9f, 0, 19.1f), new Vector3(-42.9f, 0, 20.9f)) })
                Wall(W(a.x, -4.9f, a.z), W(b.x, -4.9f, b.z), 2f);
            Prop("lifebuoy", house, W(-43.4f, -4.45f, 20.75f), 0, 0.6f);
            Glow(house, W(-44.5f, -3.4f, 20), "#c8d4ff", 0.8f, 4f);

            // Das andere Boot kommt aus der Richtung des Leuchtturms.
            var other = Skiff("Anderes Boot", new Vector3(-64.6f, -4.7f, 18.4f));
            var man = Character(other, Figur.Verfolger, other.position + new Vector3(1.4f, 0, 0.3f), 90);
            // Er hält die Decke vor sich. Ohne Atmen, das würde die Arme wieder sinken lassen.
            Transform Bone(string name) => man.GetComponentsInChildren<Transform>().First(t => t.name == name);
            foreach (var side in new[] { "L", "R" })
            {
                Bone($"Bip01 {side} UpperArm").Rotate(man.right, -30, Space.World);
                Bone($"Bip01 {side} Forearm").Rotate(man.right, -65, Space.World);
            }
            Vector3 left = Bone("Bip01 L Hand").position, right = Bone("Bip01 R Hand").position;
            Shape("Wolldecke", man, (left + right) * 0.5f + man.forward * 0.04f + Vector3.up * 0.04f,
                BlanketMesh(Vector3.Distance(left, right) + 0.08f, 0.55f), Mat("Schiff_Decke", "#7c7f86", 0.02f), man.rotation);
            Prop("Lantern_01", other, other.position + new Vector3(-1.3f, 0.28f, 0), 0, 0.4f);
            Glow(other, other.position + new Vector3(-0.2f, 1.9f, 0), "#ffc27a", 3f, 7f);
            var row = other.gameObject.AddComponent<SlideOnFlag>();
            row.flag = "bootKommt";
            row.offset = new Vector3(14.6f, 0, 0);
            row.seconds = 16;

            // Der Leuchtturm
            var stone = AssetLibrary.Surface("Schiff_Turm", "painted_concrete", 3f, "#b8bcc0", 0.3f, 1f);
            Rod("Riff", house, W(-105, SeaLevel - 2, 32), 5f, 3.5f, hull, 12);
            Rod("Leuchtturm", house, W(-105, SeaLevel, 32), 1.6f, 15f, stone, 16);
            Rod("Binde", house, W(-105, SeaLevel + 8, 32), 1.66f, 2.4f, containerPaint[0], 16);
            Box("Laterne", house, W(-105, SeaLevel + 16, 32), new Vector3(2.2f, 1.6f, 2.2f),
                Mat("Schiff_Feuer", "#fff0c0", emission: new Color(9f, 7.5f, 4f)), false, 0.6f);
            var lantern = Group("Lichtstrahl", house);
            lantern.position = W(-105, SeaLevel + 16, 32);
            var beam = Shaft("Schiff_Strahl", 0.16f);
            var cone = Guard.ConeMesh(34f, 2.6f);
            foreach (float side in new[] { -90f, 90f })
                Shape("Strahl", lantern, lantern.position, cone, beam, Quaternion.Euler(0, side, 0))
                    .GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            lantern.gameObject.AddComponent<Spin>().degreesPerSecond = 36f;
        }

        // ================= Wetter und See =================

        static void ShipWeather(FirstPersonController player)
        {
            var sea = new GameObject("See", typeof(MeshFilter), typeof(MeshRenderer));
            sea.transform.SetParent(house, true);
            sea.transform.position = W(-20, SeaLevel, 30);
            var water = Mat("Schiff_Wasser", "#12262e", 0.82f);
            var normal = AssetLibrary.Surface("Schiff_Wellen", "concrete_floor_worn_001", 1f);
            water.SetTexture("_BumpMap", normal.GetTexture("_BumpMap"));
            water.SetFloat("_BumpScale", 0.8f);
            water.EnableKeyword("_NORMALMAP");
            sea.GetComponent<MeshRenderer>().sharedMaterial = water;
            sea.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            sea.AddComponent<Sea>();

            var weather = Group("Schiff Wetter", house);
            var moon = new GameObject("Mond Schiff").AddComponent<Light>();
            moon.transform.SetParent(weather, true);
            moon.type = LightType.Directional;
            moon.transform.rotation = Quaternion.Euler(34, 140, 0);
            moon.color = UIFactory.Hex("#8aa4c8");
            moon.intensity = 0.85f;
            moon.shadows = LightShadows.Soft;

            var streak = Mat("Schiff_Regen", "#ffffff", unlit: true, transparent: true);
            streak.shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            streak.SetColor("_BaseColor", new Color(0.7f, 0.78f, 0.9f, 0.3f));
            streak.SetTexture("_BaseMap", Flake());
            var go = new GameObject("Sturmregen");
            go.transform.SetParent(weather, true);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = 0.9f;
            main.startSpeed = 0;
            main.startSize = 0.012f;
            main.maxParticles = 3000;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.prewarm = true;
            var emission = ps.emission;
            emission.rateOverTime = 2200;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(24, 1, 24);
            var velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(3.5f, 5f);
            velocity.y = new ParticleSystem.MinMaxCurve(-11f, -9f);
            velocity.z = new ParticleSystem.MinMaxCurve(-0.6f, 0.6f);
            var collision = ps.collision;
            collision.enabled = true;
            collision.type = ParticleSystemCollisionType.World;
            collision.lifetimeLoss = 1f;
            collision.quality = ParticleSystemCollisionQuality.Medium;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = streak;
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.velocityScale = 0.03f;
            renderer.lengthScale = 1f;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            var follow = go.AddComponent<Follow>();
            follow.target = player.transform;
            follow.offset = new Vector3(-3, 7f, 0);
            var shelter = weather.gameObject.AddComponent<Shelter>();
            shelter.target = player.transform;
            shelter.rain = ps;
            go.transform.position = W(-3, 7f, 2);

            siteMood.zones = siteMood.zones.Concat(new[]
            {
                new HouseMood.Zone
                {
                    minX = 2800, maxX = 3900, sky = new Color(0.19f, 0.25f, 0.36f), equator = new Color(0.13f, 0.17f, 0.25f),
                    ground = new Color(0.08f, 0.09f, 0.12f), fog = UIFactory.Hex("#101a26"), fogDensity = 0.014f, extra = weather.gameObject
                }
            }).ToArray();
            weather.gameObject.SetActive(false);
        }
    }
}
