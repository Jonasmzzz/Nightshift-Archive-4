using System.Linq;
using TMPro;
using UnityEngine;

namespace Nachtschicht.EditorTools
{
    /// <summary>
    /// Haus Waldruh, das Ziel der Fahrt (Drehbuch in STORY.md). Erdgeschoss y = 0, Keller y = -3, Obergeschoss
    /// y = 3,2. Alle Maße relativ zu WaldruhOrigin. Ausstattung in .WaldruhDeko.cs, Rätsel in .WaldruhRaetsel.cs.
    /// Weg: Tor (Bolzenschneider) → Standuhr 03:58 → Keller → drei Sicherungen → Band → Radio 87,4 →
    /// Spiegeltür → Zahlenschloss 187 → Regie mit Auktion → drei Ausgänge.
    /// </summary>
    public static partial class ApartmentBuilder
    {
        static readonly Vector3 WaldruhOrigin = new Vector3(800, 0, 0);
        const float Upper = 3.2f, Cellar = -3f;

        static Transform house;
        static readonly System.Collections.Generic.List<BoxCollider> roomBeds = new System.Collections.Generic.List<BoxCollider>();
        static BoxCollider dayBed;
        static Material wrWood, wrStone, wrCellarFloor, wrCellarWall, wrTiles, wrGround, wrPlank;

        static Vector3 W(float x, float y, float z) => WaldruhOrigin + new Vector3(x, y, z);

        static GameObject Slab(string name, float x0, float x1, float y0, float y1, float z0, float z1, Material m,
            bool collider = true) =>
            Block(name, house, WaldruhOrigin.x + x0, WaldruhOrigin.x + x1, y0, y1, z0, z1, m, collider);

        /// <summary>
        /// Wand entlang X (alongX, bei z = at) oder entlang Z (bei x = at) mit Öffnungen als Paaren
        /// (Mitte, Breite). Über jeder Öffnung bleibt ab 2,2 m ein Sturz.
        /// </summary>
        static void WallRun(bool alongX, float at, float from, float to, float y, float height, Material m,
            params float[] openings)
        {
            void Piece(float a, float b, float y0, float y1)
            {
                if (b - a < 0.01f) return;
                if (alongX) Slab("Wand", a, b, y0, y1, at - 0.1f, at + 0.1f, m);
                else Slab("Wand", at - 0.1f, at + 0.1f, y0, y1, a, b, m);
            }

            float start = from;
            var sorted = Enumerable.Range(0, openings.Length / 2)
                .Select(i => new Vector2(openings[i * 2], openings[i * 2 + 1])).OrderBy(o => o.x);
            foreach (var o in sorted)
            {
                Piece(start, o.x - o.y * 0.5f, y, y + height);
                Piece(o.x - o.y * 0.5f, o.x + o.y * 0.5f, y + 2.2f, y + height);
                start = o.x + o.y * 0.5f;
            }
            Piece(start, to, y, y + height);
        }

        /// <summary>Unsichtbare Rampe mit sichtbaren Stufen, von "a" nach "b" (Mitte der Oberkante).</summary>
        static void Ramp(Vector3 a, Vector3 b, float width, Material m)
        {
            var run = b - a;
            var rotation = Quaternion.LookRotation(run);
            var ramp = new GameObject("Rampe").AddComponent<BoxCollider>();
            ramp.transform.SetParent(house, true);
            ramp.transform.SetPositionAndRotation((a + b) * 0.5f - rotation * Vector3.up * 0.1f, rotation);
            ramp.size = new Vector3(width, 0.2f, run.magnitude);

            int steps = Mathf.CeilToInt(Mathf.Abs(run.y) / 0.19f);
            float depth = new Vector2(run.x, run.z).magnitude / steps;
            var flat = new Vector3(run.x, 0, run.z).normalized;
            for (int i = 0; i < steps; i++)
            {
                var at = a + run * ((i + 0.5f) / steps);
                var step = Box("Stufe", house, at - Vector3.up * 0.05f, new Vector3(width, 0.08f, depth + 0.03f), m, false, 0.008f);
                step.transform.rotation = Quaternion.LookRotation(flat);
            }
        }

        /// <summary>Kassettentür mit Messingknauf; "plain" für eine glatte Fläche (Spiegel).</summary>
        static FlagDoor Door(string name, bool alongX, float at, float center, float width, float y, float angle,
            string flag, string locked = "", string item = "", bool free = false, bool consume = false,
            string prompt = "Öffnen", bool plain = false)
        {
            var group = Group(name, house);
            var hinge = Group("Angel", group);
            hinge.position = alongX ? W(center - width * 0.5f, y, at) : W(at, y, center - width * 0.5f);
            var along = alongX ? Vector3.right : Vector3.forward;
            var normal = alongX ? Vector3.forward : Vector3.right;
            var mid = alongX ? W(center, y + 1.1f, at) : W(at, y + 1.1f, center);

            Vector3 Size(float wide, float high, float thick) =>
                alongX ? new Vector3(wide, high, thick) : new Vector3(thick, high, wide);

            var slab = Box("Blatt", hinge, mid, Size(width - 0.02f, 2.17f, 0.06f), wrDado, true, 0.008f);
            if (!plain)
                foreach (float side in new[] { -1f, 1f })
                {
                    var face = mid + normal * side * 0.033f;
                    foreach (var (up, high) in new[] { (0.45f, 0.95f), (-0.56f, 0.72f) })
                    {
                        Box("Fuellung", hinge, face + Vector3.up * up, Size(width - 0.26f, high, 0.012f), wrTrim, false, 0.006f);
                        Box("Spiegel", hinge, face + Vector3.up * up + normal * side * 0.008f, Size(width - 0.38f, high - 0.12f, 0.012f),
                            wrDado, false, 0.005f);
                    }
                    var grip = mid + along * (width * 0.36f) + normal * side * 0.055f - Vector3.up * 0.07f;
                    Box("Rosette", hinge, grip - normal * side * 0.02f, Size(0.05f, 0.14f, 0.008f), wrBrass, false, 0.004f);
                    Box("Knauf", hinge, grip + normal * side * 0.012f, Vector3.one * 0.055f, wrBrass, false, 0.027f);
                }
            var swing = hinge.gameObject.AddComponent<DoorSwing>();
            swing.openAngle = angle;
            swing.blocker = slab.GetComponent<Collider>();

            var door = group.gameObject.AddComponent<FlagDoor>();
            door.swings = new[] { swing };
            door.openFlag = flag;
            door.locked = locked;
            door.item = item;
            door.free = free;
            door.consume = consume;
            door.prompt = prompt;
            return door;
        }

        static UseSpot Spot(GameObject target, Vector3 size, string id, string prompt, params string[] sets)
        {
            Aim(target, size);
            var spot = target.AddComponent<UseSpot>();
            spot.id = id;
            spot.prompt = prompt;
            spot.sets = sets;
            return spot;
        }

        /// <summary>Gruppe, die erst mit dem Flag erscheint (oder mit "hide" dann verschwindet).</summary>
        static Transform When(string name, string flag, bool hide = false)
        {
            var holder = Group(name + " Schalter", house);
            var target = Group(name, holder);
            var switcher = holder.gameObject.AddComponent<FlagObject>();
            switcher.flag = flag;
            switcher.target = target.gameObject;
            switcher.hide = hide;
            return target;
        }

        static Light Glow(Transform parent, Vector3 at, string hex, float intensity, float range, bool shadows = false) =>
            PointLight("Licht", parent, at, hex, intensity, range, shadows);

        static void Zone(Transform player, string name, string flag, string requires, Vector3 center, Vector3 size)
        {
            var zone = Group(name, house).gameObject.AddComponent<PlayerZone>();
            zone.player = player;
            zone.flag = flag;
            zone.requires = requires;
            zone.stays = true;
            zone.areas = new[] { new Bounds(center, size) };
        }

        // ================= Aufbau =================

        /// <summary>Baut Haus und Grundstück und liefert die Stelle, an der die Fahrt endet.</summary>
        static Transform BuildWaldruh(FirstPersonController player)
        {
            house = Group("Haus Waldruh");
            glintMesh = null;
            wrWood = AssetLibrary.Surface("Waldruh_Dielen", "wood_floor_worn", 2.2f, "#8d7a68", 0.7f, 1f);
            wrStone = AssetLibrary.Surface("Waldruh_Stein", "stone_brick_wall_001", 2.4f, "#6d6a66", 0.2f, 1.2f);
            wrCellarFloor = AssetLibrary.Surface("Waldruh_Kellerboden", "concrete_floor_worn_001", 3f, "#66625c", 0.5f, 1f);
            wrCellarWall = AssetLibrary.Surface("Waldruh_Kellerwand", "cracked_concrete_wall", 3f, "#6a665f", 0.25f, 1.2f);
            wrTiles = AssetLibrary.Surface("Waldruh_Fliesen", "dirty_tiles", 1.6f, "#b4b6b0", 0.7f, 1f);
            wrGround = AssetLibrary.Surface("Waldruh_Erde", "forest_ground_04", 3f, "#3f433a", 0.1f, 1.2f);
            wrPlank = AssetLibrary.Surface("Waldruh_Bretter", "weathered_planks", 1.4f, "#6e5f50", 0.2f, 1f);
            HouseMaterials();
            wrPower = When("Strom", "hausStrom");
            wrDark = When("Ohne Strom", "hausStrom", true);

            BuildGrounds();
            BuildFacade();
            BuildGroundFloor();
            BuildCellar();
            BuildSecretStair();
            BuildUpperFloor();
            BuildControlRoom();

            Zone(player.transform, "Im Haus", "imHaus", "", W(0, 1f, 2.2f), new Vector3(5.4f, 2f, 4f));
            Zone(player.transform, "In der Regie", "inRegie", "regieOffen", W(7.5f, Upper + 1f, 4.5f), new Vector3(2.4f, 2f, 8.4f));

            var lamp = SpotLight("Taschenlampe", player.playerCamera.transform, player.playerCamera.transform.position
                + new Vector3(0.18f, -0.14f, 0.1f), Vector3.zero, "#ffeccf", 5.5f, 16f, 58, true);
            lamp.enabled = false;
            player.gameObject.AddComponent<Flashlight>().beam = lamp;

            BuildPuzzles(player);
            BuildHidingAndSaving(player, roomBeds.ToArray(), dayBed);
            BuildCleaner(player, lamp);

            var mood = house.gameObject.AddComponent<HouseMood>();
            mood.player = player.transform;
            mood.sky = new Color(0.085f, 0.075f, 0.085f);
            mood.equator = new Color(0.07f, 0.055f, 0.05f);
            mood.ground = new Color(0.035f, 0.028f, 0.022f);
            mood.fog = UIFactory.Hex("#0b0908");
            mood.fogDensity = 0.028f;

            var spawn = Group("Ankunft Waldruh", house);
            spawn.SetPositionAndRotation(W(0.4f, 0.03f, -13.4f), Quaternion.identity);
            return spawn;
        }

        // ---- Grundstück ----

        static void BuildGrounds()
        {
            // Boden rund ums Haus (unter dem Haus liegt der Keller).
            Slab("Erde", -20, 20, -0.2f, 0, -20, -0.1f, wrGround);
            Slab("Erde", -20, 20, -0.2f, 0, 14.1f, 24, wrGround);
            Slab("Erde", -20, -10.7f, -0.2f, 0, -0.1f, 14.1f, wrGround);
            Slab("Erde", 9.1f, 20, -0.2f, 0, -0.1f, 14.1f, wrGround);
            var pavers = AssetLibrary.Surface("Waldruh_Pflaster", "worn_patterned_pavers", 1.8f, "#77736c", 0.55f, 1f);
            Slab("Weg", -0.85f, 0.85f, 0, 0.012f, -6.9f, -0.3f, pavers, false);
            Slab("Weg", -1.4f, 1.4f, 0, 0.012f, -16.5f, -7.1f, pavers, false);

            // Unsichtbare Grenzen
            foreach (var (center, size) in new[]
                     {
                         (W(0, 2, -17), new Vector3(30, 4, 0.4f)), (W(0, 2, 21), new Vector3(30, 4, 0.4f)),
                         (W(-14, 2, 2), new Vector3(0.4f, 4, 40)), (W(14, 2, 2), new Vector3(0.4f, 4, 40))
                     })
            {
                var edge = new GameObject("Grenze").AddComponent<BoxCollider>();
                edge.transform.SetParent(house, true);
                edge.transform.position = center;
                edge.size = size;
            }

            // Gatter mit Kette, links und rechts ein Zaun
            WallFence(-14f, -1.45f);
            WallFence(1.45f, 14f);
            var gate = Group("Gatter", house);
            var door = gate.gameObject.AddComponent<FlagDoor>();
            var swings = new System.Collections.Generic.List<DoorSwing>();
            foreach (float side in new[] { -1f, 1f })
            {
                var hinge = Group("Fluegel", gate);
                hinge.position = W(side * 1.45f, 0, -7);
                for (int i = 0; i < 9; i++)
                {
                    float x = side * (1.38f - i * 0.165f);
                    Box("Stab", hinge, W(x, 0.75f, -7), new Vector3(0.035f, 1.5f, 0.035f), outIron, false, 0.01f);
                    Box("Spitze", hinge, W(x, 1.54f, -7), new Vector3(0.055f, 0.09f, 0.055f), outIron, false, 0.027f);
                }
                foreach (float y in new[] { 0.25f, 1.25f })
                    Box("Riegel", hinge, W(side * 0.72f, y, -7), new Vector3(1.44f, 0.06f, 0.05f), outIron, false, 0.01f);
                var block = Box("Sperre", hinge, W(side * 0.73f, 0.9f, -7), new Vector3(1.43f, 1.8f, 0.08f), outIron, true);
                block.GetComponent<MeshRenderer>().enabled = false;
                var swing = hinge.gameObject.AddComponent<DoorSwing>();
                swing.openAngle = side * 95f; // beide Flügel weg vom Ankommenden
                swing.blocker = block.GetComponent<Collider>();
                swings.Add(swing);
                // Gemauerte Pfosten mit je einem Windlicht
                Slab("Torpfosten", side * 1.72f - 0.22f, side * 1.72f + 0.22f, 0, 1.75f, -7.22f, -6.78f, wrStone);
                Slab("Kappe", side * 1.72f - 0.27f, side * 1.72f + 0.27f, 1.75f, 1.83f, -7.27f, -6.73f, wrStone, false);
                CandleAt(new Vector3(side * 1.72f, 1.83f, -7), 0.13f, 0.9f, true, 3.5f);
            }
            door.swings = swings.ToArray();
            door.openFlag = "torOffen";
            door.item = "bolzenschneider";
            door.consume = true;
            door.prompt = "Tor";
            door.locked = "Eine neue Kette. Mit bloßen Händen komme ich da nicht durch.";
            var chain = When("Kette", "torOffen", true);
            for (int i = -3; i <= 3; i++)
                Box("Glied", chain, W(i * 0.035f, 1.0f - Mathf.Abs(i) * -0.008f, -7.07f),
                    i % 2 == 0 ? new Vector3(0.05f, 0.028f, 0.012f) : new Vector3(0.05f, 0.012f, 0.028f), chrome, false, 0.006f);
            Box("Schloss", chain, W(0.02f, 0.91f, -7.09f), new Vector3(0.07f, 0.09f, 0.035f), wrBrass, false, 0.012f);

            BuildOwnCarAtGate();

            // Der Wagen hinter dem Haus taucht erst auf, wenn alles zufällt.
            var van = When("Lieferwagen", "abriegelung");
            var white = Mat("Waldruh_Wagen", "#9ba3a0", 0.55f);
            Box("Kasten", van, W(-0.4f, 1.25f, 18.2f), new Vector3(3.2f, 1.7f, 1.9f), white, true, 0.12f);
            Box("Haus", van, W(1.75f, 0.95f, 18.2f), new Vector3(1.1f, 1.1f, 1.85f), white, true, 0.25f);
            foreach (float x in new[] { -1.5f, 1.6f })
            foreach (float z in new[] { 17.25f, 19.15f })
                Box("Rad", van, W(x, 0.34f, z), new Vector3(0.66f, 0.66f, 0.22f), black, false, 0.3f);
            foreach (float z in new[] { 17.6f, 18.8f })
                Box("Ruecklicht", van, W(-2.02f, 0.85f, z), new Vector3(0.04f, 0.14f, 0.22f),
                    Mat("Waldruh_Ruecklicht", "#ff2a1c", emission: new Color(3f, 0.2f, 0.15f)), false, 0.02f);
            var side_ = new GameObject("Einstieg");
            side_.transform.SetParent(van, true);
            side_.transform.position = W(1.4f, 1.1f, 17.2f);
            Spot(side_, new Vector3(1.2f, 1.6f, 0.2f), "lieferwagen", "Einsteigen", "ausgang_sendeturm");
            Glow(van, W(-2.4f, 1.0f, 18.2f), "#ff3020", 1.2f, 4f);

            // Wald aus gezackten Fichten
            var bark = Mat("Fahrt_Stamm", "#1d1713", 0.05f);
            var leaves = Mat("Waldruh_Nadeln", "#11221a", 0.02f);
            var spruces = new[] { SpruceMesh(5), SpruceMesh(19), SpruceMesh(42) };
            var random = new System.Random(71);
            int planted = 0;
            while (planted < 240)
            {
                float x = -27f + (float)random.NextDouble() * 54f, z = -28f + (float)random.NextDouble() * 58f;
                bool clear = x > -14.4f && x < 14.4f && z > -17.4f && z < 21.4f;
                bool beside = (x < -12f || x > 11.5f) && z > -17f && z < 21f;
                if (clear && !beside) continue;
                planted++;
                float size = 1.3f + (float)random.NextDouble() * 1.8f;
                Rod("Stamm", house, W(x, 0, z), 0.09f * size, 0.9f * size, bark, 7);
                var crown = Shape("Krone", house, W(x, 0, z), spruces[planted % spruces.Length], leaves,
                    Quaternion.Euler(0, (float)random.NextDouble() * 360f, 0));
                crown.transform.localScale = Vector3.one * size;
            }
            Prop("dead_tree_trunk", house, W(-5.2f, 0, -9.3f), 24, 3f);
            Prop("tree_stump_01", house, W(5.6f, -0.08f, -8.8f), 40, 1.2f);
            Prop("tree_stump_01", house, W(-8.5f, -0.1f, -3.4f), 190, 1.1f);
            Solid(house, Prop("painted_wooden_bench", house, W(-4.4f, 0, -1.0f), 180, 1.2f));
            Prop("wooden_bucket_01", house, W(3.4f, 0, -0.65f), 30, 0.45f);
            Solid(house, Prop("Barrel_01", house, W(8.6f, 0, -0.9f), 0, 1f));

            foreach (var at in new[] { new Vector3(-8, 7, -10), new Vector3(8, 7, -10), new Vector3(0, 6, -4), new Vector3(0, 6, 19) })
                Glow(house, W(at.x, at.y, at.z), "#7f93b8", 2.2f, 16f);
        }

        static void WallFence(float x0, float x1)
        {
            var random = new System.Random((int)(x0 * 7));
            for (float x = x0 + 0.1f; x < x1; x += 0.45f)
            {
                float height = 1.2f + (float)random.NextDouble() * 0.22f;
                var picket = Box("Zaunpfahl", house, W(x, height * 0.5f, -7), new Vector3(0.09f, height, 0.035f), wrPlank, false, 0.012f);
                picket.transform.rotation = Quaternion.Euler(0, 0, (float)random.NextDouble() * 7f - 3.5f);
            }
            foreach (float y in new[] { 0.45f, 0.95f })
                Box("Zaunlatte", house, W((x0 + x1) * 0.5f, y, -6.975f), new Vector3(x1 - x0, 0.09f, 0.03f), wrPlank, false, 0.01f);
            var block = new GameObject("Zaun").AddComponent<BoxCollider>();
            block.transform.SetParent(house, true);
            block.transform.position = W((x0 + x1) * 0.5f, 1.2f, -7);
            block.size = new Vector3(x1 - x0, 2.4f, 0.2f);
        }

        /// <summary>Der eigene Wagen am Gatter: im Kofferraum Lampe und Bolzenschneider.</summary>
        static void BuildOwnCarAtGate()
        {
            var car = Group("Mein Wagen am Tor", house);
            var paint = Mat("Wagen_Lack", "#5c1418", 0.86f, metallic: 0.55f);
            var glass = Mat("Waldruh_Autoglas", "#0d141d", 0.92f);
            Box("Rumpf", car, W(2.6f, 0.62f, -11.4f), new Vector3(1.75f, 0.55f, 3.1f), paint, true, 0.18f);
            Box("Kabine", car, W(2.6f, 1.12f, -11.0f), new Vector3(1.62f, 0.5f, 1.7f), paint, true, 0.22f);
            Box("Scheiben", car, W(2.6f, 1.15f, -11.0f), new Vector3(1.65f, 0.3f, 1.55f), glass, false, 0.1f);
            foreach (float x in new[] { 1.76f, 3.44f })
            foreach (float z in new[] { -12.5f, -10.3f })
                Box("Rad", car, W(x, 0.33f, z), new Vector3(0.22f, 0.64f, 0.64f), black, false, 0.3f);
            // Offener Kofferraum
            Box("Ladeflaeche", car, W(2.6f, 0.72f, -13.25f), new Vector3(1.6f, 0.08f, 0.66f), black, true, 0.02f);
            var lid = Box("Klappe", car, W(2.6f, 1.42f, -12.98f), new Vector3(1.6f, 0.06f, 0.6f), paint, false, 0.03f);
            lid.transform.rotation = Quaternion.Euler(62, 0, 0);
            Glow(car, W(2.6f, 1.2f, -13.3f), "#ffd9a8", 0.8f, 2.4f);
            // Die Scheinwerfer brennen noch und zeigen aufs Haus.
            var glare = Mat("Waldruh_Scheinwerfer", "#fff2d0", emission: new Color(4f, 3.4f, 2.4f));
            foreach (float x in new[] { 2.05f, 3.15f })
            {
                Box("Scheinwerfer", car, W(x, 0.7f, -9.84f), new Vector3(0.24f, 0.14f, 0.03f), glare, false, 0.04f);
                SpotLight("Fernlicht", car, W(x, 0.75f, -9.75f), new Vector3(1f, -6f, 0), "#ffe6bd", 45f, 22f, 55, false);
            }

            var cutter = Group("Bolzenschneider", house);
            cutter.position = W(2.25f, 0.77f, -13.3f);
            Prop("bolt_cutters_01", cutter, cutter.position, 75, 0.6f);
            Sparkle(cutter, W(2.25f, 0.9f, -13.3f));
            Take(cutter.gameObject, "bolzenschneider", "Nehmen", "",
                "Ein Bolzenschneider. Der gehört nicht mir. Jemand hat ihn für mich hineingelegt.", new Vector3(0.6f, 0.14f, 0.26f));
            var torch = Group("Taschenlampe", house);
            torch.position = W(3.05f, 0.77f, -13.3f);
            Prop("vintage_flashlight", torch, torch.position, 20, 0.28f);
            Sparkle(torch, W(3.05f, 0.9f, -13.3f));
            Take(torch.gameObject, "taschenlampe", "Nehmen", "",
                "Eine Taschenlampe. Die Batterien sind neu.", new Vector3(0.3f, 0.16f, 0.2f));

            var handle = new GameObject("Fahrertuer");
            handle.transform.SetParent(car, true);
            handle.transform.position = W(1.7f, 0.95f, -10.9f);
            var spot = Spot(handle, new Vector3(0.12f, 0.7f, 1.1f), "eigenesAuto", "Mein Wagen", "ausgang_ueberfahrt");
            spot.conditions = new[] { "abriegelung" };
            spot.locked = "Ich bin nicht hergefahren, um gleich wieder zu verschwinden.";
            spot.items = new[] { "autoschluessel" };
            spot.consume = false;
            spot.missing = "Ohne Autoschlüssel fahre ich nirgendwohin.";
        }

        // ---- Fassade ----

        static void BuildFacade()
        {
            WallRun(true, -0.2f, -9.2f, 9.2f, 0, 6.4f, wrStone, 0, 1.3f);

            // Steildach mit Giebeln
            var tiles = Mat("Waldruh_Schindeln", "#17161a", 0.15f);
            void Slope(float fromY, float fromZ, float toY, float toZ)
            {
                float dy = toY - fromY, dz = toZ - fromZ;
                var board = Box("Dach", house, W(0, (fromY + toY) * 0.5f, (fromZ + toZ) * 0.5f),
                    new Vector3(19.2f, 0.16f, Mathf.Sqrt(dy * dy + dz * dz) + 0.1f), tiles, false, 0.02f);
                board.transform.rotation = Quaternion.Euler(-Mathf.Atan2(dy, dz) * Mathf.Rad2Deg, 0, 0);
            }
            Slope(6.35f, -0.75f, 8.3f, 4.5f);
            Slope(8.3f, 4.5f, 6.35f, 9.5f);
            for (int i = 0; i < 8; i++)
            {
                float y = 6.3f + i * 0.24f, inset = i * 0.62f;
                foreach (float x in new[] { -9.1f, 9.1f })
                    Slab("Giebel", x - 0.08f, x + 0.08f, y, y + 0.24f, -0.2f + inset, 9.1f - inset, wrPlank, false);
            }
            Slab("Schornstein", -5.4f, -4.7f, 6.4f, 8.9f, 3.2f, 3.9f, wrStone, false);
            Slab("Traufe", -9.5f, 9.5f, 6.24f, 6.36f, -0.55f, -0.28f, wrBeam, false);
            Slab("Gurt", -9.3f, 9.3f, 3.12f, 3.26f, -0.36f, -0.3f, wrBeam, false);
            foreach (float x in new[] { -9.14f, -4.3f, 4.3f, 9.14f })
                Slab("Staender", x - 0.07f, x + 0.07f, 0, 6.3f, -0.36f, -0.3f, wrBeam, false);

            // Vordach auf zwei Pfosten, darunter eine Laterne
            Slab("Vordach", -1.6f, 1.6f, 2.44f, 2.54f, -1.45f, -0.3f, wrBeam, false);
            Slab("Vordachkante", -1.6f, 1.6f, 2.54f, 2.62f, -1.45f, -1.37f, wrTrim, false);
            foreach (float x in new[] { -1.45f, 1.45f })
                Slab("Pfosten", x - 0.07f, x + 0.07f, 0, 2.44f, -1.36f, -1.22f, wrBeam);
            Rod("Kette", house, W(0.55f, 2.2f, -0.85f), 0.006f, 0.24f, wrIron, 6);
            Prop("Lantern_01", house, W(0.55f, 1.9f, -0.85f), 0, 0.32f);
            DownLight(house, new Vector3(0.55f, 1.9f, -0.85f), "#ffaa55", 2f, 5.5f, 160f);
            Slab("Schildbrett", -1.3f, 1.3f, 2.66f, 3.02f, -1.44f, -1.39f, wrDado, false);
            Label(house, "PENSION  WALDRUH", W(0, 2.84f, -1.447f), Quaternion.identity, 1.8f, new Color(0.78f, 0.7f, 0.5f), 2.5f);

            // Fenster; hinter zweien brennt Licht.
            var warm = Mat("Waldruh_WarmFenster", "#7a5326", emission: new Color(0.9f, 0.5f, 0.17f));
            foreach (var (x, y, lit) in new[]
                     {
                         (-6.8f, 1.6f, false), (-3.0f, 1.6f, false), (3.0f, 1.6f, true), (6.8f, 1.6f, false),
                         (-6.8f, 4.6f, false), (-3.0f, 4.6f, false), (0f, 4.6f, false), (3.0f, 4.6f, false), (6.8f, 4.6f, true)
                     })
            {
                WindowAt(new Vector3(x, y, -0.31f), Vector3.back, 1.05f, 1.25f, false, false);
                if (lit)
                {
                    Box("Lichtschein", house, W(x, y, -0.328f), new Vector3(1.0f, 1.2f, 0.004f), warm, false, 0.001f);
                    Glow(house, W(x, y, -0.8f), "#ffa04a", 0.7f, 3.5f);
                }
                foreach (float s in new[] { -1f, 1f })
                    Box("Laden", house, W(x + s * 0.76f, y, -0.33f), new Vector3(0.36f, 1.34f, 0.05f), wrPlank, false, 0.012f);
            }
        }

        // ---- Erdgeschoss ----

        static void BuildGroundFloor()
        {
            // Boden mit Loch für die Kellertreppe (x 1,6..3, z 8,6..12,6)
            var linoleum = AssetLibrary.Surface("Waldruh_Linoleum", "old_linoleum_flooring_01", 2f, "#7d766a", 0.6f, 1f);
            Slab("Boden", -9, 1.6f, -0.2f, 0, -0.1f, 14.1f, wrWood);
            Slab("Boden", 1.6f, 3, -0.2f, 0, -0.1f, 8.6f, wrWood);
            Slab("Boden", 1.6f, 3, -0.2f, 0, 12.6f, 14.1f, wrWood);
            Slab("Boden", 3, 9.1f, -0.2f, 0, -0.1f, 6f, linoleum);
            Slab("Boden", 3, 9.1f, -0.2f, 0, 6f, 14.1f, wrTiles);
            Slab("Decke", -9, 9, 3f, Upper - 0.02f, 0, 14, wrPlaster);
            Slab("Dielen oben", -9, 9, Upper - 0.02f, Upper, 0, 14, wrWood, false);

            WallRun(true, 0, -9.1f, 9.1f, 0, 3, wrPlaster, 0, 1.2f);
            WallRun(true, 14, -9.1f, 9.1f, 0, 3, wrPlaster, -0.7f, 1.2f);
            WallRun(false, -9, 0, 14, 0, 3, wrPlaster, 11.3f, 1.1f);
            WallRun(false, 9, 0, 14, 0, 3, wrPlaster);
            WallRun(false, -3, 0, 14, 0, 3, wrPlaster, 3, 1.4f);
            WallRun(false, 3, 0, 14, 0, 3, wrPlaster, 3, 1.3f, 7.55f, 1.0f);
            WallRun(true, 7, -3, 3, 0, 3, wrPlaster, 0, 2.4f);
            WallRun(true, 6, 3, 9, 0, 3, wrPlaster);
            // Kellerschacht
            WallRun(false, 1.6f, 8.2f, 14, 0, 3, wrPlaster);
            WallRun(true, 8.2f, 1.6f, 3, 0, 3, wrPlaster, 2.3f, 1.0f);

            Door("Haustuer", true, 0, 0, 1.2f, 0, -100, "haustuerWald", free: true);
            var back = Door("Hintertuer", true, 14, -0.7f, 1.2f, 0, -100, "abriegelung", "Von außen zugenagelt.");
            back.prompt = "Hintertür";
            // Ganz an die Wand, sonst steht sie nach dem Hochkommen im Weg.
            Door("Kellertuer", true, 8.2f, 2.3f, 1.0f, 0, 170, "kellerOffen",
                "Abgeschlossen. Daran ein Schild: „Keller“.", "kellerschluessel", consume: true);
            Architrave(true, 0, 0, 1.2f, 0);
            Architrave(true, 14, -0.7f, 1.2f, 0);
            Architrave(false, -3, 3, 1.4f, 0);
            Architrave(false, 3, 3, 1.3f, 0);
            Architrave(false, 3, 7.55f, 1.0f, 0);
            Architrave(true, 7, 0, 2.4f, 0);
            Architrave(true, 8.2f, 2.3f, 1.0f, 0);

            Reception();
            Hall();
            Dining();
            Kitchen();
            Wash();

            // Läden, die am Ende die Fenster verschließen
            var shutters = When("Fensterlaeden", "abriegelung");
            foreach (var (x, y, z, facing) in new[]
                     {
                         (-6f, 1.65f, 0.11f, 1f), (6f, 1.6f, 0.11f, 1f), (-4.1f, 1.65f, 13.89f, -1f), (6f, 1.6f, 13.89f, -1f)
                     })
            {
                for (int i = -2; i <= 2; i++)
                    Box("Laden", shutters, W(x, y + i * 0.27f, z + facing * 0.08f), new Vector3(1.5f, 0.245f, 0.035f), wrPlank, false, 0.008f);
                var cross = Box("Strebe", shutters, W(x, y, z + facing * 0.11f), new Vector3(1.7f, 0.1f, 0.025f), wrPlank, false, 0.006f);
                cross.transform.rotation = Quaternion.Euler(0, 0, 38);
            }

            // Kaltes Grundlicht, damit man auch ohne Strom Umrisse sieht.
            foreach (var at in new[] { new Vector3(0, 2.6f, 3.5f), new Vector3(-6, 2.6f, 7), new Vector3(6, 2.6f, 3), new Vector3(6, 2.6f, 10), new Vector3(-0.7f, 2.6f, 11) })
                Glow(house, W(at.x, at.y, at.z), "#5d74a8", 0.45f, 6.5f);
        }

        static void Reception()
        {
            Lining(-2.9f, 2.9f, 0.1f, 6.9f, 0, 3, wrRed, 1.05f,
                south: new[] { 0f, 1.2f }, north: new[] { 0f, 2.4f }, west: new[] { 3f, 1.4f }, east: new[] { 3f, 1.3f });
            Beams(-2.9f, 2.9f, 0.1f, 6.9f, 3, 2.25f);

            // Theke mit Kasse, Klingel, Gästebuch und Lampe
            Cupboard("Theke", new Vector3(-2.0f, 0, 5.0f), 180, 1.6f, 1.05f, 0.55f, 3);
            Prop("CashRegister_01", house, W(-2.52f, 1.05f, 5.02f), 180, 0.42f);
            var bell = MeshFactory.Lathe("klingel", new[]
            {
                new Vector2(0, 0), new Vector2(0.06f, 0), new Vector2(0.055f, 0.02f), new Vector2(0.03f, 0.045f),
                new Vector2(0.008f, 0.05f), new Vector2(0.01f, 0.065f), new Vector2(0, 0.068f)
            }, 20);
            Shape("Klingel", house, W(-2.02f, 1.05f, 4.82f), bell, wrBrass);
            TableLamp(new Vector3(-1.95f, 1.05f, 5.1f), 1.7f);
            CandleAt(new Vector3(-1.3f, 1.05f, 5.14f), 0.15f, 0.8f);

            // Schlüsselbrett: die Zimmer 4 und 5 sind leer.
            var board = Anchor("Schluesselbrett", new Vector3(-2.89f, 1.65f, 5.85f), -90);
            Part(board, "Brett", Vector3.zero, new Vector3(0.82f, 0.4f, 0.025f), wrDado, 0.01f);
            Write(board, "ZIMMER", new Vector3(0, 0.14f, -0.02f), 0.55f, new Color(0.8f, 0.72f, 0.5f), 0.6f, wrTyped);
            for (int i = 0; i < 5; i++)
            {
                float x = -0.3f + i * 0.15f;
                Part(board, "Haken", new Vector3(x, 0.02f, -0.025f), new Vector3(0.012f, 0.012f, 0.035f), wrBrass);
                Write(board, (i + 1).ToString(), new Vector3(x, 0.07f, -0.02f), 0.45f, new Color(0.85f, 0.8f, 0.66f), 0.1f);
                if (i > 2) continue;
                Part(board, "Bart", new Vector3(x, -0.02f, -0.038f), new Vector3(0.035f, 0.035f, 0.008f), wrBrass, 0.017f);
                Part(board, "Schaft", new Vector3(x, -0.08f, -0.038f), new Vector3(0.008f, 0.09f, 0.006f), wrBrass, 0.003f);
                Part(board, "Zahn", new Vector3(x + 0.012f, -0.115f, -0.038f), new Vector3(0.018f, 0.014f, 0.006f), wrBrass, 0.002f);
            }

            Solid(house, Prop("Sofa_01", house, W(-2.2f, 0, 1.2f), 90, 1.9f));
            Solid(house, Prop("ArmChair_01", house, W(2.3f, 0, 1.0f), -40, 1.1f));
            Solid(house, Prop("side_table_01", house, W(2.55f, 0, 1.9f), -90, 0.55f));
            TableLamp(new Vector3(2.55f, 0.55f, 1.9f), 1.2f);
            Rug(new Vector3(-0.1f, 0, 2.8f), 3f, 3f, wrRugRed);
            Prop("Chandelier_01", house, W(0, 2.2f, 3.5f), 0, 0.8f);
            DownLight(wrPower, new Vector3(0, 2.15f, 3.5f), "#ffc078", 3.6f, 8f, 160f);

            // Ahnenbilder über dem Sofa; bei zweien fehlt das Gesicht.
            Painting(new Vector3(-2.89f, 1.85f, 0.6f), Vector3.right, 0.36f, 0.48f, Picture("Portraet1", "portraet_1"));
            Painting(new Vector3(-2.89f, 1.85f, 1.22f), Vector3.right, 0.36f, 0.48f, Picture("Portraet2", "portraet_2"));
            Painting(new Vector3(-2.89f, 1.85f, 1.84f), Vector3.right, 0.36f, 0.48f, Picture("Portraet3", "portraet_3"));
            Painting(new Vector3(2.89f, 1.8f, 1.15f), Vector3.left, 0.86f, 0.62f, Picture("Gemaelde1", "gemaelde_1"));
            Painting(new Vector3(-2.05f, 1.8f, 6.89f), Vector3.back, 0.8f, 0.58f, Picture("Gemaelde2", "gemaelde_2"));
            Sconce(new Vector3(-1.36f, 1.95f, 6.89f), Vector3.back);
            Sconce(new Vector3(1.36f, 1.95f, 6.89f), Vector3.back);
            Sconce(new Vector3(2.89f, 1.95f, 5.8f), Vector3.left, 1f);
            WindowAt(new Vector3(-1.95f, 1.6f, 0.11f), Vector3.forward, 0.8f, 1.1f);

            // Ein hoher Leuchter neben der Uhr, damit man sie auch ohne Strom sieht.
            Rod("Leuchterfuss", house, W(1.55f, 0, 6.66f), 0.11f, 0.03f, wrBrass, 16);
            Rod("Leuchter", house, W(1.55f, 0, 6.66f), 0.016f, 1.05f, wrBrass, 10);
            CandleAt(new Vector3(1.55f, 1.05f, 6.66f), 0.16f, 1.1f, true, 3f);

            var stairs = Prop("wooden_ladder", house, W(-2.5f, 0, 6.4f), 60, 2.6f);
            var broken = new GameObject("Eingestuerzte Treppe");
            broken.transform.SetParent(house, true);
            broken.transform.position = BoundsOf(stairs).center;
            Aim(broken, new Vector3(0.8f, 1.8f, 0.8f));
            Inspect(broken.transform, "treppe_kaputt", "Ansehen",
                "Die Treppe nach oben ist herausgerissen. Trotzdem brennt oben irgendwo Strom. Es muss einen anderen Weg geben.");
        }

        static void Hall()
        {
            var arch = new[] { 0f, 2.4f };
            Face(true, 7.1f, 1, -2.9f, 2.9f, 0, 3, wrRed, 1.05f, arch);
            Face(false, -2.9f, 1, 7.1f, 13.9f, 0, 3, wrRed, 1.05f, null);
            Face(false, 2.9f, -1, 7.1f, 8.1f, 0, 3, wrRed, 1.05f, new[] { 7.55f, 1f });
            Face(true, 8.1f, -1, 1.5f, 2.9f, 0, 3, wrRed, 1.05f, new[] { 2.3f, 1f });
            Face(false, 1.5f, -1, 8.1f, 13.9f, 0, 3, wrRed, 1.05f, null);
            Face(true, 13.9f, -1, -2.9f, 1.5f, 0, 3, wrRed, 1.05f, new[] { -0.7f, 1.2f });
            Beams(-2.9f, 2.9f, 7.1f, 13.9f, 3, 2.25f);

            Rug(new Vector3(-0.35f, 0, 10.2f), 1.3f, 5.2f, wrRunner);
            Painting(new Vector3(-2.89f, 1.8f, 8.45f), Vector3.right, 0.4f, 0.54f, Picture("Portraet2", "portraet_2"));
            Painting(new Vector3(-2.89f, 1.8f, 11.6f), Vector3.right, 0.4f, 0.54f, Picture("Portraet3", "portraet_3"));
            Painting(new Vector3(1.49f, 1.8f, 10.2f), Vector3.left, 0.8f, 0.58f, Picture("Gemaelde3", "gemaelde_3"));
            Sconce(new Vector3(-2.89f, 1.95f, 9.1f), Vector3.right);
            Sconce(new Vector3(1.49f, 1.95f, 12.2f), Vector3.left);
            Pendant(new Vector3(-0.7f, 2.86f, 11.3f), 0.35f, 2f, 6f);

            var phone = Prop("korean_public_payphone_01", house, W(-2.72f, 0.9f, 10f), 90, 0.75f);
            var receiver = new GameObject("Muenztelefon");
            receiver.transform.SetParent(house, true);
            receiver.transform.position = BoundsOf(phone).center + new Vector3(0.12f, 0, 0);
            var call = Spot(receiver, new Vector3(0.3f, 0.6f, 0.45f), "telefon", "Abheben", "ausgang_kino");
            call.conditions = new[] { "abriegelung" };
            call.locked = "Kein Freizeichen. Nur ganz leise jemand, der atmet.";
            call.once = true;
            Solid(house, Prop("ClassicNightstand_01", house, W(-2.6f, 0, 12.8f), 90, 0.8f));
            Prop("mantel_clock_01", house, W(-2.6f, 0.8f, 12.8f), 90, 0.35f);
            CandleAt(new Vector3(-2.6f, 0.8f, 13.08f), 0.13f, 0.5f);
        }

        static void Dining()
        {
            Lining(-8.9f, -3.1f, 0.1f, 13.9f, 0, 3, wrGreen, 1.1f,
                west: new[] { 11.3f, 1.1f }, east: new[] { 3f, 1.4f });
            Beams(-8.9f, -3.1f, 0.1f, 13.9f, 3, 2.3f);

            foreach (float z in new[] { 4f, 7.8f })
            {
                Rug(new Vector3(-6.2f, 0, z), 3.4f, 2.6f, wrRugGreen, 90);
                Solid(house, Prop("dining_table", house, W(-6.2f, 0, z), 90, 2f));
                Solid(house, Prop("dining_chair_02", house, W(-7.2f, 0, z), 90, 1f));
                Solid(house, Prop("dining_chair_02", house, W(-5.2f, 0, z), -90, 1f));
            }
            // Gedeckt, als käme gleich jemand zum Essen.
            const float top = 0.79f;
            foreach (float z in new[] { 4f, 7.8f })
            {
                Plate(new Vector3(-6.55f, top, z), 90);
                Plate(new Vector3(-5.85f, top, z), -90);
                Prop("wooden_candlestick", house, W(-6.2f, top, z - 0.35f), 0, 0.3f);
                CandleAt(new Vector3(-6.2f, top + 0.21f, z - 0.35f), 0.09f, 0.75f, false, 2.8f);
            }
            Prop("tea_set_01", house, W(-6.2f, top, 4.45f), 90, 0.85f);
            Prop("brass_goblets", house, W(-6.2f, top, 7.4f), 90, 0.45f);
            Prop("wine_bottles_01", house, W(-6.2f, top, 8.3f), 90, 0.6f);
            Pendant(new Vector3(-6.2f, 2.86f, 4.55f), 0.55f, 4.2f, 7.5f, true, 0.3f);
            Pendant(new Vector3(-6.2f, 2.86f, 8.35f), 0.55f, 4.2f, 7.5f, false, 0.3f);
            Pendant(new Vector3(-6.2f, 2.86f, 11.6f), 0.55f, 3f, 6.5f, false, 0.24f);

            Solid(house, Prop("Rockingchair_01", house, W(-8.2f, 0, 1.4f), 45, 1.1f));
            Solid(house, Prop("spinning_wheel_01", house, W(-3.55f, 0, 13.25f), -40, 1f));
            Mounted("bull_head", house, W(-8.74f, 2.2f, 5.9f), 90, 0.65f);
            Painting(new Vector3(-8.89f, 1.95f, 3.1f), Vector3.right, 0.92f, 0.66f, Picture("Gemaelde4", "gemaelde_4"));
            Painting(new Vector3(-8.89f, 1.95f, 8.7f), Vector3.right, 0.92f, 0.66f, Picture("Gemaelde1", "gemaelde_1"));
            Sconce(new Vector3(-8.89f, 1.95f, 4.5f), Vector3.right, 1.8f);
            Sconce(new Vector3(-8.89f, 1.95f, 7.4f), Vector3.right, 1.8f);

            var pedestal = Rod("Sockel", house, W(-3.45f, 0, 1.2f), 0.16f, 1f, wrMarble, 20);
            pedestal.AddComponent<BoxCollider>();
            Prop("marble_bust_01", house, W(-3.45f, 1f, 1.2f), -90, 0.55f);

            Solid(house, Prop("painted_wooden_cabinet", house, W(-3.46f, 0, 5.7f), -90, 1.2f));
            Prop("antique_ceramic_vase_01", house, W(-3.45f, 1.18f, 5.4f), 0, 0.44f);
            Prop("brass_vase_01", house, W(-3.45f, 1.18f, 6.05f), 0, 0.55f);
            Painting(new Vector3(-3.11f, 1.95f, 5.7f), Vector3.left, 0.7f, 0.5f, Picture("Gemaelde2", "gemaelde_2"));

            WindowAt(new Vector3(-6f, 1.65f, 0.11f), Vector3.forward);
            WindowAt(new Vector3(-4.1f, 1.65f, 13.89f), Vector3.back, 1.1f, 1.2f);

            // Anrichte fürs Radio
            Cupboard("Anrichte", new Vector3(-6.2f, 0, 13.62f), 180, 1.7f, 0.85f, 0.5f, 3);
            CandleAt(new Vector3(-5.5f, 0.85f, 13.55f), 0.16f, 0.9f);

            // Tischchen mit dem Rekorder
            Solid(house, Prop("side_table_01", house, W(-3.62f, 0, 10.35f), -90, 0.55f));
            CandleAt(new Vector3(-3.55f, 0.55f, 10.6f), 0.11f, 0.6f);

            // Brett mit Kerze neben Rikes Foto
            Slab("Bord", -3.34f, -3.1f, 1.02f, 1.06f, 8.15f, 9.05f, wrTrim, false);
            CandleAt(new Vector3(-3.22f, 1.06f, 8.24f), 0.12f, 0.7f);
            Prop("antique_ceramic_vase_01", house, W(-3.22f, 1.06f, 8.93f), 0, 0.24f);

            // Der Spiegel ist die Tür zur Geheimtreppe.
            var mirror = Door("Spiegeltuer", false, -9, 11.3f, 1.1f, 0, 95, "spiegelOffen",
                "Ein alter Spiegel, so hoch wie ich. Die Luft davor ist kalt.", plain: true);
            mirror.prompt = "Spiegel ansehen";
            var hinge = mirror.transform.Find("Angel");
            Box("Spiegelglas", hinge, W(-8.962f, 1.12f, 11.3f), new Vector3(0.012f, 1.9f, 0.86f),
                Mat("Waldruh_Spiegel", "#8d99a6", 0.97f, metallic: 1f), false, 0.002f);
            foreach (float z in new[] { 10.83f, 11.77f })
                Box("Spiegelrahmen", hinge, W(-8.95f, 1.12f, z), new Vector3(0.05f, 2.04f, 0.09f), wrGold, false, 0.02f);
            foreach (float y in new[] { 0.14f, 2.1f })
                Box("Spiegelrahmen", hinge, W(-8.95f, y, 11.3f), new Vector3(0.05f, 0.1f, 1.04f), wrGold, false, 0.02f);
            Box("Krone", hinge, W(-8.95f, 2.19f, 11.3f), new Vector3(0.05f, 0.14f, 0.34f), wrGold, false, 0.06f);
        }

        static void Kitchen()
        {
            Lining(3.1f, 8.9f, 0.1f, 5.9f, 0, 3, wrOchre, 1.5f, west: new[] { 3f, 1.3f }, panel: wrTiles);
            Beams(3.1f, 8.9f, 0.1f, 5.9f, 3, 1.95f);
            Slab("Schild", 2.875f, 2.895f, 2.33f, 2.57f, 2.55f, 3.45f, wrDado, false);
            Label(house, "KÜCHE", W(2.868f, 2.45f, 3f), Quaternion.Euler(0, 90, 0), 1f, new Color(0.8f, 0.72f, 0.52f), 0.8f);

            // Arbeitsplatte mit Becken
            Cupboard("Arbeitsplatte", new Vector3(6.0f, 0, 5.6f), 180, 3.6f, 0.9f, 0.6f, 5);
            Slab("Becken", 4.75f, 5.35f, 0.89f, 0.905f, 5.42f, 5.8f, wrIron, false);
            Rod("Hahn", house, W(5.05f, 0.9f, 5.82f), 0.016f, 0.24f, wrBrass, 10);
            Slab("Auslauf", 5.035f, 5.065f, 1.11f, 1.14f, 5.62f, 5.82f, wrBrass, false);
            Prop("wooden_cutting_board", house, W(5.85f, 0.9f, 5.55f), 8, 0.45f);
            Prop("wooden_bowl_01", house, W(6.5f, 0.9f, 5.6f), 0, 0.31f);
            Prop("jug_01", house, W(7.0f, 0.9f, 5.62f), 200, 0.28f);
            Prop("russian_food_cans_01", house, W(7.45f, 0.9f, 5.66f), 180, 0.16f);
            Prop("wine_bottles_01", house, W(4.45f, 0.9f, 5.72f), 180, 0.55f);

            // Töpfe und Pfannen an der Stange
            Slab("Stange", 4.3f, 7.7f, 1.86f, 1.88f, 5.79f, 5.81f, wrIron, false);
            foreach (var (x, size) in new[] { (4.7f, 0.45f), (5.6f, 0.36f), (7.0f, 0.42f) })
            {
                var pan = Prop("brass_pan_01", house, W(x, 1.4f, 5.8f), 0, size);
                pan.transform.rotation = Quaternion.Euler(90, 0, 0) * pan.transform.rotation;
                pan.transform.position += W(x, 1.85f - size * 0.5f, 5.79f) - BoundsOf(pan).center;
            }
            Slab("Bord", 3.5f, 4.9f, 1.55f, 1.58f, 0.1f, 0.36f, wrTrim, false);
            Slab("Bord", 3.5f, 4.9f, 1.95f, 1.98f, 0.1f, 0.36f, wrTrim, false);
            Prop("pot_enamel_01", house, W(3.8f, 1.58f, 0.24f), 0, 0.26f);
            Prop("jug_01", house, W(4.5f, 1.58f, 0.24f), 30, 0.24f);
            Prop("russian_food_cans_01", house, W(3.75f, 1.98f, 0.22f), 0, 0.16f);
            Prop("russian_food_cans_01", house, W(3.95f, 1.98f, 0.24f), 20, 0.16f);
            Prop("wicker_basket_01", house, W(4.55f, 1.98f, 0.24f), 0, 0.38f);

            Solid(house, Prop("electric_stove", house, W(8.5f, 0, 5.05f), -90, 0.9f));
            Prop("brass_pot_01", house, W(8.5f, 0.86f, 5.0f), 30, 0.3f);
            Solid(house, Prop("vintage_cabinet_01", house, W(8.5f, 0, 1.2f), -90, 2f));

            Solid(house, Prop("round_wooden_table_01", house, W(5.9f, 0, 2.9f), 0, 1.08f));
            Solid(house, Prop("dining_chair_02", house, W(5.9f, 0, 3.9f), 180, 1f));
            Plate(new Vector3(5.7f, 0.775f, 3.1f), 20);
            CandleAt(new Vector3(6.15f, 0.775f, 2.95f), 0.13f, 0.95f, true, 3f);
            Pendant(new Vector3(5.9f, 2.86f, 2.9f), 0.6f, 4f, 7f, true);
            Sconce(new Vector3(8.89f, 1.95f, 3.2f), Vector3.left, 1.8f);
            WindowAt(new Vector3(6f, 1.6f, 0.11f), Vector3.forward, 1.3f, 1.1f);
        }

        static void Wash()
        {
            var peeling = AssetLibrary.Surface("Waldruh_Abblaetternd", "peeling_painted_wall", 2.4f, "#c4cec6", 0.2f, 1f);
            Lining(3.1f, 8.9f, 6.1f, 13.9f, 0, 3, peeling, 1.9f, west: new[] { 7.55f, 1f }, panel: wrTiles);
            Beams(3.1f, 8.9f, 6.1f, 13.9f, 3, 2.6f);
            Slab("Schild", 2.875f, 2.895f, 2.33f, 2.57f, 7.1f, 8f, wrDado, false);
            Label(house, "WÄSCHE", W(2.868f, 2.45f, 7.55f), Quaternion.Euler(0, 90, 0), 1f, new Color(0.8f, 0.72f, 0.52f), 0.8f);

            foreach (float z in new[] { 8.5f, 10.5f, 12.5f })
                Solid(house, Prop("worn_metal_rack", house, W(8.55f, 0, z), -90, 1.9f));
            Prop("wicker_basket_01", house, W(8.5f, 1.0f, 8.5f), 80, 0.45f);
            Prop("pot_enamel_01", house, W(8.5f, 1.0f, 10.5f), 70, 0.3f);
            Prop("jug_01", house, W(8.5f, 1.0f, 12.5f), 120, 0.3f);

            // Die Wanne: außen Emaille, innen steht dunkles Wasser.
            Box("Wannenboden", house, W(4.3f, 0.18f, 13.15f), new Vector3(1.72f, 0.12f, 0.96f), wrEnamel, true, 0.05f);
            foreach (float z in new[] { 12.69f, 13.63f })
                Box("Wanne", house, W(4.3f, 0.35f, z), new Vector3(1.8f, 0.44f, 0.09f), wrEnamel, true, 0.045f);
            foreach (float x in new[] { 3.445f, 5.155f })
                Box("Wanne", house, W(x, 0.35f, 13.16f), new Vector3(0.09f, 0.44f, 0.96f), wrEnamel, true, 0.045f);
            foreach (float x in new[] { 3.52f, 5.08f })
            foreach (float z in new[] { 12.75f, 13.55f })
                Box("Fuss", house, W(x, 0.07f, z), new Vector3(0.11f, 0.13f, 0.11f), wrBrass, false, 0.05f);
            Slab("Wasser", 3.48f, 5.12f, 0.38f, 0.385f, 12.73f, 13.59f, Mat("Waldruh_Wasser", "#0b0d0c", 0.97f, metallic: 0.3f), false);
            Rod("Hahn", house, W(3.62f, 0.56f, 13.78f), 0.018f, 0.3f, wrBrass, 10);

            // Waschbecken mit kleinem Spiegel
            Rod("Standfuss", house, W(3.34f, 0, 10.1f), 0.08f, 0.78f, wrWhite, 16);
            var basin = MeshFactory.Lathe("waschbecken", new[]
            {
                new Vector2(0, 0), new Vector2(0.14f, 0.02f), new Vector2(0.23f, 0.12f), new Vector2(0.24f, 0.14f),
                new Vector2(0.2f, 0.14f), new Vector2(0.12f, 0.05f), new Vector2(0, 0.04f)
            }, 24);
            Shape("Becken", house, W(3.36f, 0.76f, 10.1f), basin, wrWhite);
            Mounted("ornate_mirror_01", house, W(3.13f, 1.55f, 10.1f), 90, 0.74f);

            // Wäscheleinen mit Laken: man sieht nicht, wer dahinter steht.
            var sheet = MeshFactory.Curtain(0.95f, 1.6f, 4, 0.04f, 3);
            foreach (float z in new[] { 7.1f, 12.9f })
            {
                Slab("Leine", 6.0f, 8.3f, 2.12f, 2.13f, z - 0.005f, z + 0.005f, wrIron, false);
                foreach (float x in new[] { 6.55f, 7.65f })
                    Shape("Laken", house, W(x, 0.52f, z), sheet, wrLinen);
            }
            Prop("wooden_bucket_01", house, W(3.7f, 0, 9.2f), 0, 0.45f);
            Prop("wicker_basket_01", house, W(7.7f, 0, 6.45f), 15, 0.6f);
            Pendant(new Vector3(5.8f, 2.86f, 9.8f), 0.5f, 6.5f, 8.5f, true);
            Sconce(new Vector3(8.89f, 2.1f, 6.8f), Vector3.left, 1.6f);
            Pendant(new Vector3(5.4f, 2.86f, 7.4f), 0.5f, 4.2f, 6.5f);
            CandleAt(new Vector3(4.3f, 0.56f, 12.69f), 0.1f, 0.7f, true, 2.6f);
            WindowAt(new Vector3(6f, 1.75f, 13.89f), Vector3.back, 1.0f, 0.8f, false);
        }

        // ---- Keller ----

        static void BuildCellar()
        {
            const float h = 2.8f;
            Slab("Kellerboden", -9.1f, 3.1f, Cellar - 0.2f, Cellar, -0.1f, 14.1f, wrCellarFloor);
            WallRun(false, -9, 0, 14, Cellar, h, wrCellarWall);
            WallRun(false, 3, 0, 14, Cellar, h, wrCellarWall);
            WallRun(true, 0, -9, 3, Cellar, h, wrCellarWall);
            WallRun(true, 14, -9, 3, Cellar, h, wrCellarWall);
            // Trennwand zur Treppe, unten offen
            WallRun(false, 1.6f, 0, 12.6f, Cellar, h, wrCellarWall);
            WallRun(true, 8.3f, 1.6f, 3, Cellar, h, wrCellarWall);
            Ramp(W(2.3f, 0, 8.6f), W(2.3f, Cellar, 12.6f), 1.3f, wrPlank);
            Slab("Podest", 1.7f, 2.9f, Cellar - 0.01f, Cellar, 12.6f, 13.9f, wrCellarFloor, false);

            // Unten Ziegel, oben roher Beton; Balken und zwei Stützen tragen das Haus.
            float low = Cellar + 2.05f;
            Cover(false, -8.9f, 1, 0.1f, 13.9f, Cellar, Cellar, low, 0.012f, wrBrick, null);
            Cover(false, 1.5f, -1, 0.1f, 12.6f, Cellar, Cellar, low, 0.012f, wrBrick, null);
            Cover(true, 0.1f, 1, -8.9f, 1.5f, Cellar, Cellar, low, 0.012f, wrBrick, null);
            Cover(true, 13.9f, -1, -8.9f, 2.9f, Cellar, Cellar, low, 0.012f, wrBrick, null);
            Beams(-8.9f, 1.5f, 0.1f, 13.9f, -0.2f, 2.3f);
            foreach (float z in new[] { 4.5f, 8.8f })
            {
                Slab("Stuetze", -3.6f, -3.42f, Cellar, -0.2f, z - 0.09f, z + 0.09f, wrBeam);
                Slab("Unterzug", -3.6f, -3.42f, -0.38f, -0.2f, z - 0.9f, z + 0.9f, wrBeam, false);
            }

            Solid(house, Prop("portable_generator", house, W(-7.8f, Cellar, 9.4f), 70, 1f));

            var crate = Prop("old_military_crate", house, W(0.4f, Cellar, 1.4f), 15, 0.9f);
            Solid(house, crate);
            CandleAt(new Vector3(-0.35f, Cellar, 1.9f), 0.2f, 0.9f, true, 3f);

            foreach (var (id, at, yaw, size) in new[]
                     {
                         ("Barrel_01", new Vector3(-8.2f, Cellar, 1.2f), 0f, 1f), ("Barrel_01", new Vector3(-7.3f, Cellar, 0.9f), 40f, 1f),
                         ("wine_barrel_01", new Vector3(-8.42f, Cellar, 2.4f), 90f, 0.95f),
                         ("wine_barrel_01", new Vector3(-8.42f, Cellar, 3.35f), 90f, 0.95f),
                         ("steel_frame_shelves_01", new Vector3(-4f, Cellar, 0.5f), 0f, 1.9f),
                         ("steel_frame_shelves_01", new Vector3(-2.5f, Cellar, 0.5f), 0f, 1.9f),
                         ("worn_metal_rack", new Vector3(1.12f, Cellar, 2.9f), -90f, 1.9f),
                         ("worn_metal_rack", new Vector3(1.12f, Cellar, 4.1f), -90f, 1.9f),
                         ("metal_tool_chest", new Vector3(-5f, Cellar, 13.4f), 180f, 1.1f),
                         ("old_tyre", new Vector3(-1f, Cellar, 13.2f), 20f, 0.7f), ("cardboard_box_01", new Vector3(0.6f, Cellar, 6f), 25f, 0.6f),
                         ("cardboard_box_01", new Vector3(-6.5f, Cellar, 4f), -35f, 0.7f)
                     })
                Solid(house, Prop(id, house, W(at.x, at.y, at.z), yaw, size));
            Prop("wine_bottles_01", house, W(-8.42f, Cellar + 0.83f, 2.4f), 90, 0.5f);
            Prop("russian_food_cans_01", house, W(1.1f, Cellar + 1.0f, 2.8f), -90, 0.3f);
            Prop("jug_01", house, W(1.1f, Cellar + 1.0f, 4.2f), -60, 0.3f);

            // Werkbank an der Nordwand
            Cupboard("Werkbank", new Vector3(-2.0f, Cellar, 13.55f), 180, 1.7f, 0.85f, 0.6f, 3);
            Prop("pipe_wrench", house, W(-2.5f, Cellar + 0.86f, 13.4f), 40, 0.4f);
            Prop("hatchet", house, W(-1.4f, Cellar + 0.86f, 13.45f), -20, 0.35f);
            CandleAt(new Vector3(-1.85f, Cellar + 0.85f, 13.65f), 0.18f, 1f, true, 3.2f);
            Mounted("modular_industrial_pipes_01", house, W(-6.6f, Cellar + 1.6f, 13.72f), 180, 1.9f);
            CandleAt(new Vector3(-8.55f, Cellar, 6.1f), 0.22f, 0.9f, true, 3f);

            foreach (var at in new[] { new Vector3(-6.2f, -0.2f, 3f), new Vector3(-5f, -0.2f, 7.4f), new Vector3(-1.4f, -0.2f, 11.6f) })
            {
                Rod("Kabel", house, W(at.x, at.y - 0.55f, at.z), 0.006f, 0.55f, wrIron, 6);
                Rod("Fassung", house, W(at.x, at.y - 0.62f, at.z), 0.028f, 0.08f, wrIron, 10);
                Box("Birne", wrPower, W(at.x, at.y - 0.67f, at.z), Vector3.one * 0.075f, wrBulb, false, 0.037f);
                if (at.z > 5f && at.z < 9f) DownLight(wrPower, new Vector3(at.x, at.y - 0.72f, at.z), "#ffbe70", 6f, 9f, 164f);
                else Glow(wrPower, W(at.x, at.y - 0.72f, at.z), "#ffbe70", 4.5f, 8f);
            }
            foreach (var at in new[] { new Vector3(-6, -0.5f, 3), new Vector3(-3, -0.5f, 10.5f), new Vector3(2.3f, -0.4f, 13.2f) })
                Glow(house, W(at.x, at.y, at.z), "#66646c", 0.4f, 6f);
        }

        // ---- Geheimtreppe hinter dem Spiegel ----

        static void BuildSecretStair()
        {
            Slab("Boden", -10.7f, -9f, -0.2f, 0, 1.9f, 12.1f, wrCellarFloor);
            Slab("Wand", -10.8f, -10.6f, 0, 6.2f, 1.8f, 12.2f, wrPlank);
            Slab("Wand", -10.6f, -9.1f, 0, 6.2f, 1.8f, 2f, wrPlank);
            Slab("Wand", -10.6f, -9.1f, 0, 6.2f, 12f, 12.2f, wrPlank);
            Slab("Decke", -10.6f, -9.1f, 6.2f, 6.4f, 2f, 12f, wrPlank);
            Ramp(W(-9.85f, 0, 10.6f), W(-9.85f, Upper, 4.5f), 1.4f, wrPlank);
            Slab("Podest oben", -10.6f, -9f, Upper - 0.2f, Upper, 2f, 4.5f, wrPlank);
            Slab("Sims", -9.1f, -9f, Upper - 0.2f, Upper, 4.5f, 9f, wrPlank);
            Glow(house, W(-9.9f, 2.2f, 10.8f), "#c04a30", 0.7f, 4f);
            Glow(house, W(-9.9f, Upper + 2f, 3f), "#c08a50", 0.7f, 4f);

            // Kerzen auf den Stufen, Striche an der Wand, Fotos
            CandleAt(new Vector3(-10.42f, 0, 10.9f), 0.12f, 0.8f, true, 2.8f);
            CandleAt(new Vector3(-10.42f, Upper * 0.36f, 8.4f), 0.1f, 0.6f);
            CandleAt(new Vector3(-10.42f, Upper * 0.7f, 6.35f), 0.14f, 0.6f);
            CandleAt(new Vector3(-10.4f, Upper, 2.3f), 0.18f, 0.8f, true, 2.8f);
            var chalk = new Color(0.78f, 0.76f, 0.7f);
            for (int row = 0; row < 4; row++)
                Label(house, "IIII  IIII  IIII  IIII", W(-10.592f, 1.9f - row * 0.16f, 9.6f - row * 0.04f),
                    Quaternion.Euler(0, -90, row % 2 == 0 ? 1.5f : -1f), 1.1f, chalk, 1.6f);
            var photos = new[] { "foto_tuer", "cam_fenster", "schlafclip_3" };
            for (int i = 0; i < photos.Length; i++)
                Quad("Foto", house, W(-10.588f, 2.5f + i * 0.45f, 7.9f - i * 0.95f), new Vector2(0.42f, 0.28f), Print(photos[i]),
                    Quaternion.Euler(0, -90, i % 2 == 0 ? 7 : -9));

            Note("zettel_gang", new Vector3(-10.588f, 1.5f, 10.8f), new Vector3(0, -90, 3), "Zettel lesen", "An der Wand",
                "Er kommt nie in den Spiegelgang.\n\nIch frage mich, wer ihm das verboten hat.\n\nR.", wrHand);
        }

        // ---- Obergeschoss: die fünf Zimmer ----

        static void BuildUpperFloor()
        {
            WallRun(false, -9, 0, 9, Upper, 3, wrPlaster, 3.25f, 1.4f);
            WallRun(false, 9, 0, 9, Upper, 3, wrPlaster);
            WallRun(true, 0, -9, 9, Upper, 3, wrPlaster);
            WallRun(true, 9, -9, 9, Upper, 3, wrPlaster);
            WallRun(true, 2, -9, 6, Upper, 3, wrPlaster);
            WallRun(true, 4.5f, -9, 6, Upper, 3, wrPlaster, -7.5f, 1f, -4.5f, 1f, -1.5f, 1f, 1.5f, 1f, 4.5f, 1f);
            foreach (float x in new[] { -6f, -3f, 0f, 3f })
                WallRun(false, x, 4.5f, 9, Upper, 3, wrPlaster);
            WallRun(false, 6, 0, 9, Upper, 3, wrPlaster, 3.25f, 1.0f);
            Slab("Decke oben", -9.1f, 9.1f, 6.2f, 6.3f, -0.1f, 9.1f, wrPlaster);

            // Flur
            var doors = new[] { -7.5f, 1f, -4.5f, 1f, -1.5f, 1f, 1.5f, 1f, 4.5f, 1f };
            Lining(-8.9f, 5.9f, 2.1f, 4.4f, Upper, 6.2f, wrRed, 1f,
                north: doors, west: new[] { 3.25f, 1.4f }, east: new[] { 3.25f, 1f });
            for (float x = -7.4f; x < 5.5f; x += 2.45f)
                Slab("Balken", x - 0.08f, x + 0.08f, 6.06f, 6.2f, 2.1f, 4.4f, wrBeam, false);
            foreach (float x in new[] { -5.9f, -1.3f, 3.3f })
                Rug(new Vector3(x, Upper, 3.25f), 1.15f, 4.6f, wrRunner, 90);
            foreach (float x in new[] { -7.5f, -4.5f, -1.5f, 1.5f, 4.5f }) Architrave(true, 4.5f, x, 1f, Upper);
            Architrave(false, 6, 3.25f, 1f, Upper);
            foreach (float x in new[] { -6f, -3f, 0f, 3f })
                Sconce(new Vector3(x, Upper + 1.85f, 4.39f), Vector3.back, 1.2f);
            var south = new[] { "portraet_2", "gemaelde_3", "portraet_1", "gemaelde_4" };
            for (int i = 0; i < south.Length; i++)
            {
                bool wide = south[i].StartsWith("gemaelde");
                Painting(new Vector3(-6f + i * 3f, Upper + 1.85f, 2.11f), Vector3.forward, wide ? 0.82f : 0.42f, wide ? 0.58f : 0.56f,
                    Picture("Flur_" + south[i], south[i]));
            }
            Solid(house, Prop("side_table_01", house, W(0, Upper, 2.38f), 0, 0.55f));
            Prop("brass_vase_01", house, W(-0.16f, Upper + 0.55f, 2.36f), 0, 0.45f);
            CandleAt(new Vector3(0.16f, Upper + 0.55f, 2.4f), 0.13f, 0.7f);
            CandleAt(new Vector3(-8.6f, Upper, 2.4f), 0.2f, 0.7f);
            CandleAt(new Vector3(5.6f, Upper, 4.15f), 0.2f, 0.6f);

            // Zimmer 1 bis 3: Plätze in vertauschter Reihenfolge, je eine Ziffer an der Wand
            var rooms = new[]
            {
                (x: -7.5f, seat: "PLATZ 2", digit: "8", flag: "tuer_2", paper: wrFlower),
                (x: -4.5f, seat: "PLATZ 3", digit: "7", flag: "tuer_3", paper: wrGreen),
                (x: -1.5f, seat: "PLATZ 1", digit: "1", flag: "tuer_1", paper: wrOchre)
            };
            roomBeds.Clear();
            foreach (var room in rooms)
            {
                Door("Zimmer " + room.seat, true, 4.5f, room.x, 1f, Upper, -95, room.flag, free: true);
                DoorPlate(room.seat, room.x, new Color(0.14f, 0.1f, 0.06f));
                Lining(room.x - 1.4f, room.x + 1.4f, 4.6f, 8.9f, Upper, 6.2f, room.paper, 0.9f, south: new[] { room.x, 1f });
                Sign(house, room.digit, W(room.x + 0.4f, Upper + 1.75f, 8.875f), Vector3.back, 7f, new Color(0.55f, 0.04f, 0.03f));
                roomBeds.Add(Solid(house, Prop("GothicBed_01", house, W(room.x - 0.6f, Upper, 7.6f), 180, 2.1f)));
                Solid(house, Prop("GothicCommode_01", house, W(room.x + 1.0f, Upper, 5.6f), -90, 1.1f));
                Prop("standing_picture_frame_01", house, W(room.x + 1.05f, Upper + 1.11f, 5.25f), -100, 0.26f);
                CandleAt(new Vector3(room.x + 1.05f, Upper + 1.11f, 5.95f), 0.13f, 0.7f);
                Solid(house, Prop("painted_wooden_nightstand", house, W(room.x + 0.55f, Upper, 8.55f), 180, 0.62f));
                Rug(new Vector3(room.x + 0.25f, Upper, 6.2f), 1.5f, 1.9f, wrRugRed);
                Painting(new Vector3(room.x + 1.39f, Upper + 1.75f, 7.4f), Vector3.left, 0.56f, 0.42f,
                    Picture("Zimmer_Bild", "gemaelde_2"));
                Pendant(new Vector3(room.x + 0.2f, 6.2f, 6.6f), 0.45f, 1.7f, 4.5f, false, 0.2f);
                Glow(house, W(room.x, Upper + 2.3f, 6.8f), "#5d74a8", 0.3f, 4f);
            }

            RoomFour();
            RoomFive();

            foreach (float x in new[] { -7f, -2f, 3f })
                Glow(house, W(x, Upper + 2.5f, 3.25f), "#5d74a8", 0.35f, 5.5f);
        }

        /// <summary>Messingschild über einer Zimmertür.</summary>
        static void DoorPlate(string text, float x, Color ink)
        {
            Slab("Tuerschild", x - 0.27f, x + 0.27f, Upper + 2.34f, Upper + 2.52f, 4.368f, 4.39f, wrBrass, false);
            Sign(house, text, W(x, Upper + 2.43f, 4.362f), Vector3.back, 0.85f, ink);
        }

        /// <summary>Zimmer 4 sieht aus wie das eigene Zimmer zu Hause.</summary>
        static void RoomFour()
        {
            Door("Zimmer 4", true, 4.5f, 1.5f, 1f, Upper, -95, "tuer_4", free: true);
            DoorPlate("PLATZ 4", 1.5f, new Color(0.14f, 0.1f, 0.06f));
            Face(true, 4.6f, 1, 0.1f, 2.9f, Upper, 6.2f, wall, 0, new[] { 1.5f, 1f });
            Face(true, 8.9f, -1, 0.1f, 2.9f, Upper, 6.2f, wall, 0, null);
            Face(false, 0.1f, 1, 4.6f, 8.9f, Upper, 6.2f, wall, 0, null);
            Face(false, 2.9f, -1, 4.6f, 8.9f, Upper, 6.2f, wall, 0, null);
            Slab("Laminat", 0.1f, 2.9f, Upper, Upper + 0.004f, 4.6f, 8.9f, floor, false);
            Box("Teppich", house, W(1.5f, Upper + 0.008f, 6.9f), new Vector3(1.7f, 0.008f, 1.2f), rug, false, 0.003f);

            Slab("Tischplatte", 0.6f, 2.4f, Upper + 0.72f, Upper + 0.76f, 7.9f, 8.7f, wood);
            foreach (float x in new[] { 0.66f, 2.34f })
                Slab("Tischbein", x - 0.03f, x + 0.03f, Upper, Upper + 0.72f, 8.27f, 8.33f, dark, false);
            Box("Monitor", house, W(1.5f, Upper + 1.06f, 8.55f), new Vector3(0.72f, 0.42f, 0.04f), black, false, 0.01f);
            Box("Monitorfuss", house, W(1.5f, Upper + 0.81f, 8.56f), new Vector3(0.08f, 0.1f, 0.05f), black, false, 0.01f);
            Quad("Schirm", house, W(1.5f, Upper + 1.06f, 8.528f), new Vector2(0.68f, 0.38f), Print("cam_platz4"));
            Box("Tastatur", house, W(1.45f, Upper + 0.772f, 8.15f), new Vector3(0.42f, 0.022f, 0.15f), dark, false, 0.006f);
            Glow(house, W(1.5f, Upper + 1.05f, 8.25f), "#7aa0e0", 0.8f, 2.4f);
            Prop("desk_lamp_arm_01", house, W(0.85f, Upper + 0.76f, 8.4f), 140, 0.55f);
            Glow(house, W(0.95f, Upper + 1.2f, 8.2f), "#ffb066", 0.9f, 3f);
            Solid(house, Prop("painted_wooden_chair_01", house, W(1.5f, Upper, 7.25f), 0, 1.1f));
            dayBed = Solid(house, Prop("vintage_day_bed", house, W(0.65f, Upper, 6.4f), 90, 1.9f));
            Quad("Plakat", house, W(2.88f, Upper + 1.65f, 6.6f), new Vector2(0.9f, 0.6f), Print("fassade_foto"), Quaternion.Euler(0, 90, 0));

            // Fotos von dir an der Wand, mit rotem Faden verbunden
            var spots = new[]
            {
                new Vector3(0.115f, Upper + 1.75f, 7.55f), new Vector3(0.115f, Upper + 2.15f, 8.15f),
                new Vector3(0.115f, Upper + 1.55f, 8.45f), new Vector3(0.115f, Upper + 2.25f, 7.0f)
            };
            var shots = new[] { "cam_platz4", "foto_tuer", "cam_fenster", "schlafclip_8" };
            var thread = Mat("Waldruh_Faden", "#8a1410", 0.2f);
            for (int i = 0; i < spots.Length; i++)
            {
                Quad("Foto", house, W(spots[i].x, spots[i].y, spots[i].z), new Vector2(0.36f, 0.25f), Print(shots[i]),
                    Quaternion.Euler(0, -90, i % 2 == 0 ? 6 : -8));
                var a = W(0.13f, spots[i].y + 0.1f, spots[i].z);
                var next = spots[(i + 1) % spots.Length];
                var b = W(0.13f, next.y + 0.1f, next.z);
                Shape("Faden", house, Vector3.zero, MeshFactory.Tube(new[] { a, b }, 0.0025f), thread);
            }

            Box("Untersetzer", house, W(2.05f, Upper + 0.764f, 8.1f), new Vector3(0.11f, 0.006f, 0.11f), cardboard, false, 0.002f);
            var mugThere = When("Tasse auf dem Untersetzer", "tasseVerschoben", true);
            var mug = Rod("Tasse", mugThere, W(2.05f, Upper + 0.767f, 8.1f), 0.042f, 0.1f, mugRed);
            var lift = new GameObject("Griff");
            lift.transform.SetParent(mugThere, true);
            lift.transform.position = mug.transform.position + Vector3.up * 0.06f;
            var cup = Spot(lift, new Vector3(0.14f, 0.16f, 0.14f), "tasse", "Tasse anheben", "tasseVerschoben");
            cup.thought = "Darunter liegt ein kleiner Schlüssel. Ich stelle die Tasse daneben ab.";
            var mugMoved = When("Tasse daneben", "tasseVerschoben");
            Rod("Tasse", mugMoved, W(1.82f, Upper + 0.76f, 8.04f), 0.042f, 0.1f, mugRed);
            KeyItem("zimmerschluessel", new Vector3(2.05f, Upper + 0.774f, 8.1f),
                "Ein kleiner Schlüssel. Auf dem Anhänger eine 5.", "tasseVerschoben");
        }

        /// <summary>Zimmer 5: wer ausgesucht wird, sitzt wirklich hier.</summary>
        static void RoomFive()
        {
            var five = Door("Zimmer 5", true, 4.5f, 4.5f, 1f, Upper, -95, "tuer_5",
                "Abgeschlossen. An der Tür hängt eine 5.", "zimmerschluessel");
            five.prompt = "Zimmer 5";
            DoorPlate("PLATZ 5", 4.5f, new Color(0.5f, 0.05f, 0.03f));
            Note("zettel_fuenf", new Vector3(4.5f, Upper + 1.5f, 4.444f), new Vector3(0, 0, -4), "Zettel lesen", "An der Tür",
                "Den Schlüssel zur 5 hat immer der Gast aus Zimmer 4.\n\nEr stellt seine Tasse darauf.", wrTyped,
                five.transform.Find("Angel"));

            var damp = AssetLibrary.Surface("Waldruh_Kahl", "painted_concrete", 2.4f, "#6a6660", 0.2f, 1f);
            Lining(3.1f, 5.9f, 4.6f, 8.9f, Upper, 6.2f, damp, 0, south: new[] { 4.5f, 1f });

            // Plastikfolie auf dem Boden, ein Abfluss, ein Stuhl mit Riemen, eine Kamera
            var foil = Mat("Waldruh_Folie", "#9fb0b8", 0.92f, transparent: true);
            foil.SetColor("_BaseColor", new Color(0.62f, 0.69f, 0.72f, 0.24f));
            Quad("Folie", house, W(4.5f, Upper + 0.006f, 7.3f), new Vector2(2.1f, 2.4f), foil, Quaternion.Euler(90, 0, 0));
            Rod("Abfluss", house, W(3.7f, Upper, 6.2f), 0.09f, 0.008f, wrIron, 16);
            Prop("painted_wooden_chair_01", house, W(4.5f, Upper, 7.6f), 180, 1.1f);
            foreach (var (y, z, w) in new[] { (0.46f, 7.42f, 0.5f), (0.98f, 7.74f, 0.46f) })
                Box("Riemen", house, W(4.5f, Upper + y, z), new Vector3(w, 0.05f, 0.04f), leather, false, 0.01f);
            foreach (float x in new[] { 3.62f, 4.0f })
            {
                var leg = Box("Bein", house, W(x, Upper + 0.62f, 5.35f), new Vector3(0.02f, 1.25f, 0.02f), wrIron, false, 0.006f);
                leg.transform.rotation = Quaternion.Euler(0, 0, x < 3.8f ? -9 : 9);
            }
            Box("Kamera", house, W(3.81f, Upper + 1.32f, 5.35f), new Vector3(0.12f, 0.12f, 0.2f), black, false, 0.02f).transform.rotation =
                Quaternion.Euler(8, 17, 0);
            Box("Rotlicht", house, W(3.79f, Upper + 1.39f, 5.44f), Vector3.one * 0.022f,
                Mat("Waldruh_Aufnahme", "#ff2018", emission: new Color(5f, 0.2f, 0.1f)), false, 0.01f);
            var lamp = SpotLight("Verhoerlicht", house, W(4.5f, 6.1f, 7.1f), new Vector3(82, 0, 0), "#e8f0ff", 7f, 5f, 52, true);
            lamp.transform.SetParent(house, true);
            Rod("Kabel", house, W(4.5f, 5.75f, 7.1f), 0.006f, 0.45f, wrIron, 6);
            Shape("Schirm", house, W(4.5f, 5.66f, 7.1f), ShadeMesh(0.16f, 0.12f), wrIron);
            Glow(house, W(4.5f, Upper + 2.2f, 8.4f), "#ff5040", 0.5f, 3f);

            var people = When("Platz 5", "fuenfBefreit", true);
            foreach (var (flag, who) in new[] { ("platz5_neu", Figur.Brandt), ("platz5_mutter", Figur.Mieterin), ("platz5_tobi", Figur.Verfolger) })
            {
                var target = Group(flag, people);
                var appear = people.gameObject.AddComponent<FlagObject>();
                appear.flag = flag;
                appear.target = target.gameObject;
                // Ohne "Breathe": Die Atembewegung würde die Sitzhaltung überschreiben.
                Character(target, who, W(4.5f, Upper, 7.55f), 180, sitting: true, headRoll: 18);
            }
            var bonds = new GameObject("Riemen");
            bonds.transform.SetParent(house, true);
            bonds.transform.position = W(4.5f, Upper + 0.7f, 7.4f);
            var free = Spot(bonds, new Vector3(0.6f, 0.8f, 0.4f), "losbinden", "Losbinden", "fuenfBefreit");
            free.conditions = new[] { "auktionEntschieden" };
            free.locked = "Ein leerer Stuhl mit Riemen. Noch sitzt hier niemand.";
        }

        // ---- Regie ----

        static void BuildControlRoom()
        {
            Door("Regietuer", false, 6, 3.25f, 1f, Upper, 95, "regieOffen", "Kein Schlüsselloch. Daneben ein Zahlenschloss.");

            var foam = Mat("Waldruh_Daemmung", "#1a1a1e", 0.05f);
            Lining(6.1f, 8.9f, 0.1f, 8.9f, Upper, 6.2f, wrBeam, 0, west: new[] { 3.25f, 1f });
            var random = new System.Random(12);
            foreach (var (x, from, to) in new[] { (6.12f, 4.4f, 8.6f), (8.885f, 0.4f, 2.0f), (8.885f, 7.0f, 8.6f) })
            for (float z = from; z < to; z += 0.42f)
            for (float y = 0.35f; y < 2.6f; y += 0.42f)
                Box("Daemmung", house, W(x, Upper + y, z + 0.2f), new Vector3(0.03f + (float)random.NextDouble() * 0.03f, 0.38f, 0.38f),
                    foam, false, 0.01f);

            // Mischpult mit Reglern und Lämpchen
            Slab("Pultkorpus", 8.15f, 8.88f, Upper, Upper + 0.74f, 2.4f, 6.6f, wrIron);
            var deck = Box("Pultplatte", house, W(8.45f, Upper + 0.8f, 4.5f), new Vector3(0.62f, 0.05f, 4.2f), dark, false, 0.008f);
            deck.transform.rotation = Quaternion.Euler(0, 0, 13);
            var colors = new[]
            {
                Mat("Waldruh_LampeRot", "#ff3020", emission: new Color(3f, 0.3f, 0.2f)),
                Mat("Waldruh_LampeGruen", "#30ff60", emission: new Color(0.3f, 2.6f, 0.7f)),
                Mat("Waldruh_LampeGelb", "#ffb020", emission: new Color(2.8f, 1.6f, 0.2f)), black, black
            };
            for (float z = 2.6f; z < 6.5f; z += 0.14f)
            {
                var button = Box("Taste", house, deck.transform.TransformPoint(new Vector3(0.13f, 0.034f, z - 4.5f)),
                    new Vector3(0.035f, 0.016f, 0.05f), colors[random.Next(colors.Length)], false, 0.006f);
                button.transform.rotation = deck.transform.rotation;
                var slider = Box("Regler", house, deck.transform.TransformPoint(new Vector3(-0.1f + (float)random.NextDouble() * 0.11f, 0.038f, z - 4.5f)),
                    new Vector3(0.05f, 0.022f, 0.028f), chrome, false, 0.008f);
                slider.transform.rotation = deck.transform.rotation;
                var groove = Box("Schlitz", house, deck.transform.TransformPoint(new Vector3(-0.045f, 0.027f, z - 4.5f)),
                    new Vector3(0.2f, 0.004f, 0.008f), black, false, 0.001f);
                groove.transform.rotation = deck.transform.rotation;
            }
            Solid(house, Prop("painted_wooden_chair_01", house, W(7.55f, Upper, 5.2f), 90, 1.1f));

            var pictures = new[] { "cam_platz4", "cam_fenster", "foto_tuer", "schlafclip_3", "schlafclip_8", "cam_platz4" };
            for (int i = 0; i < pictures.Length; i++)
            {
                var at = new Vector3(8.84f, Upper + 1.32f + i / 3 * 0.62f, 3.3f + i % 3 * 1.2f);
                Box("Gehaeuse", house, W(at.x + 0.03f, at.y, at.z), new Vector3(0.05f, 0.58f, 1.1f), black, false, 0.02f);
                Quad("Bild", house, W(at.x, at.y, at.z), new Vector2(1f, 0.5f), Print(pictures[i]), Quaternion.Euler(0, 90, 0));
                Box("Standby", house, W(at.x, at.y - 0.27f, at.z + 0.48f), Vector3.one * 0.014f, colors[i % 3], false, 0.006f);
            }
            Glow(house, W(8f, Upper + 1.6f, 4.5f), "#7fb6a0", 1.3f, 4f);
            for (int i = 0; i < 3; i++)
                Shape("Kabel", house, Vector3.zero, MeshFactory.Tube(MeshFactory.Bezier(W(8.4f, Upper + 0.02f, 2.5f + i * 0.4f),
                    W(7.4f - i * 0.3f, Upper + 0.02f, 2.2f), W(7.8f, Upper + 0.02f, 7.6f - i), W(6.25f, Upper + 0.02f, 6.4f + i * 0.7f)), 0.012f), black);

            var sending = Mat("Waldruh_Sendung", "#3a0806", emission: new Color(2.4f, 0.15f, 0.1f));
            Box("Sendelicht", house, W(6.14f, Upper + 2.45f, 3.25f), new Vector3(0.05f, 0.18f, 0.62f), sending, false, 0.02f);
            Label(house, "SENDUNG", W(6.172f, Upper + 2.45f, 3.25f), Quaternion.Euler(0, -90, 0), 0.9f, new Color(1f, 0.92f, 0.86f), 0.6f);
            Glow(house, W(6.6f, Upper + 2.4f, 3.25f), "#ff3020", 1f, 3.5f);

            // Die Auktion: drei Bilder an der Nordwand
            Slab("Anzeige", 6.9f, 8.1f, Upper + 2.14f, Upper + 2.56f, 8.86f, 8.9f, black, false);
            var clock = Label(house, "--:--", W(7.5f, Upper + 2.35f, 8.85f), Quaternion.identity, 3f, new Color(1f, 0.25f, 0.2f), 1.4f);
            clock.gameObject.AddComponent<AuctionClock>().label = clock;
            foreach (var (x, photo, name, flag) in new[]
                     {
                         (6.6f, "kand_neu_0", "JANA ROTH", "platz5_neu"), (7.5f, "kand_mutter_0", "KARIN WINTER", "platz5_mutter"),
                         (8.4f, "kand_tobi_0", "TOBI", "platz5_tobi")
                     })
            {
                Box("Rahmen", house, W(x, Upper + 1.5f, 8.885f), new Vector3(0.84f, 0.58f, 0.02f), wrIron, false, 0.008f);
                var card = Quad("Kandidat " + name, house, W(x, Upper + 1.5f, 8.87f), new Vector2(0.78f, 0.52f), Print(photo));
                Label(house, name, W(x, Upper + 1.13f, 8.86f), Quaternion.identity, 0.7f, new Color(0.9f, 0.88f, 0.8f), 0.8f);
                var choose = Spot(card, new Vector3(0.78f, 0.52f, 0.08f), "waehlen_" + flag, "Aussuchen",
                    "auktionEntschieden", "platz5", flag);
                choose.conditions = new[] { "hausAuktion", "!auktionEntschieden" };
                choose.locked = "Entschieden ist entschieden.";
                var spot = SpotLight("Strahler", house, W(x, Upper + 2.75f, 8.35f), new Vector3(68, 0, 0), "#fff0dc", 2.2f, 2.6f, 50, false);
                spot.transform.SetParent(house, true);
            }

            // Hauptschalter: grauer Kasten, roter Griff
            Slab("Schaltkasten", 7.3f, 7.7f, Upper + 0.94f, Upper + 1.46f, 0.1f, 0.17f, wrIron, false);
            Slab("Warnstreifen", 7.3f, 7.7f, Upper + 1.4f, Upper + 1.44f, 0.17f, 0.172f, colors[2], false);
            var lever = Box("Hauptschalter", house, W(7.5f, Upper + 1.2f, 0.23f), new Vector3(0.09f, 0.28f, 0.06f), mugRed, false, 0.028f);
            lever.transform.rotation = Quaternion.Euler(-24, 0, 0);
            Label(house, "ALLES AUS", W(7.5f, Upper + 1.54f, 0.13f), Quaternion.Euler(0, 180, 0), 0.6f, new Color(0.9f, 0.88f, 0.8f), 0.6f);
            var off = Spot(lever, new Vector3(0.28f, 0.38f, 0.12f), "hauptschalter", "Niemanden wählen",
                "auktionEntschieden", "auktionAbgelehnt", "platz5", "platz5_neu");
            off.conditions = new[] { "hausAuktion", "!auktionEntschieden" };
            off.locked = "Der Schalter klemmt.";
        }
    }
}
