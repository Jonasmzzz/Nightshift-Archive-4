using System.Linq;
using TMPro;
using UnityEngine;

namespace Nachtschicht.EditorTools
{
    /// <summary>
    /// Haus Waldruh, das Ziel der Fahrt (Drehbuch in STORY.md). Erster grober Stand: Grundriss und Rätsel.
    /// Erdgeschoss y = 0, Keller y = -3, Obergeschoss y = 3,2. Alle Maße relativ zu WaldruhOrigin.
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
        static Material wrPaper, wrWood, wrPanel, wrStone, wrCellarFloor, wrCellarWall, wrTiles, wrGround, wrPlank;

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

        static FlagDoor Door(string name, bool alongX, float at, float center, float width, float y, float angle,
            Material m, string flag, string locked = "", string item = "", bool free = false, bool consume = false,
            string prompt = "Öffnen")
        {
            var group = Group(name, house);
            var hinge = Group("Angel", group);
            hinge.position = alongX ? W(center - width * 0.5f, y, at) : W(at, y, center - width * 0.5f);
            var size = alongX ? new Vector3(width - 0.02f, 2.17f, 0.06f) : new Vector3(0.06f, 2.17f, width - 0.02f);
            var mid = alongX ? W(center, y + 1.1f, at) : W(at, y + 1.1f, center);
            var slab = Box("Blatt", hinge, mid, size, m, true, 0.008f);
            foreach (float side in new[] { -1f, 1f })
            {
                var out_ = alongX ? new Vector3(width * 0.34f, -0.05f, side * 0.05f) : new Vector3(side * 0.05f, -0.05f, width * 0.34f);
                Box("Klinke", hinge, mid + out_, alongX ? new Vector3(0.12f, 0.025f, 0.035f) : new Vector3(0.035f, 0.025f, 0.12f),
                    chrome, false, 0.008f);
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

        static void Item(string item, Vector3 at, Vector3 size, Material m, string thought, string requires = "")
        {
            var box = Box("Gegenstand " + item, house, at, size, m, false, Mathf.Min(size.x, size.y, size.z) * 0.35f);
            Take(box, item, "Nehmen", requires, thought, Vector3.Max(size, Vector3.one * 0.12f));
        }

        static DialLock Lock(string id, string flag, string solution, string dead, params string[] conditions)
        {
            var go = new GameObject("Schloss " + id);
            go.transform.SetParent(house, true);
            var lockWith = go.AddComponent<DialLock>();
            lockWith.id = id;
            lockWith.flag = flag;
            lockWith.solution = solution;
            lockWith.dead = dead;
            lockWith.conditions = conditions;
            lockWith.dials = new Dial[0];
            return lockWith;
        }

        static void Wheel(DialLock owner, Vector3 center, Vector3 facing, string[] values, int start)
        {
            var knob = Box("Rad", owner.transform, center, new Vector3(0.095f, 0.11f, 0.03f), black, true, 0.01f);
            knob.transform.rotation = Quaternion.LookRotation(facing);
            var label = Label(knob.transform, values[start], center + facing * 0.018f, Quaternion.LookRotation(-facing),
                0.62f, new Color(1f, 0.86f, 0.6f), 0.095f);
            var dial = knob.AddComponent<Dial>();
            dial.owner = owner;
            dial.values = values;
            dial.index = start;
            dial.label = label;
            owner.dials = owner.dials.Append(dial).ToArray();
        }

        static string[] Numbers(int from, int to) => Enumerable.Range(from, to - from + 1).Select(i => i.ToString()).ToArray();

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
            wrPaper = AssetLibrary.Surface("Waldruh_Tapete", "decrepit_wallpaper", 2.6f, "#9a907e", 0.3f, 1f);
            wrWood = AssetLibrary.Surface("Waldruh_Dielen", "wood_floor_worn", 2.2f, "#8d7a68", 0.7f, 1f);
            wrPanel = AssetLibrary.Surface("Waldruh_Holz", "dark_paneled_wood", 1.6f, "#7a6656", 0.6f, 1f);
            wrStone = AssetLibrary.Surface("Waldruh_Stein", "stone_brick_wall_001", 2.4f, "#6d6a66", 0.2f, 1.2f);
            wrCellarFloor = AssetLibrary.Surface("Waldruh_Kellerboden", "concrete_floor_worn_001", 3f, "#66625c", 0.5f, 1f);
            wrCellarWall = AssetLibrary.Surface("Waldruh_Kellerwand", "cracked_concrete_wall", 3f, "#6a665f", 0.25f, 1.2f);
            wrTiles = AssetLibrary.Surface("Waldruh_Fliesen", "dirty_tiles", 2f, "#8f918c", 0.7f, 1f);
            wrGround = AssetLibrary.Surface("Waldruh_Erde", "forest_ground_04", 3f, "#3f433a", 0.1f, 1.2f);
            wrPlank = AssetLibrary.Surface("Waldruh_Bretter", "weathered_planks", 1.4f, "#6e5f50", 0.2f, 1f);

            BuildGrounds();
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

            BuildHidingAndSaving(player, roomBeds.ToArray(), dayBed);
            BuildCleaner(player, lamp);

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
                    Box("Stab", hinge, W(side * (1.38f - i * 0.165f), 0.75f, -7), new Vector3(0.035f, 1.5f, 0.035f), outIron, false, 0.01f);
                foreach (float y in new[] { 0.25f, 1.25f })
                    Box("Riegel", hinge, W(side * 0.72f, y, -7), new Vector3(1.44f, 0.06f, 0.05f), outIron, false, 0.01f);
                var block = Box("Sperre", hinge, W(side * 0.73f, 0.9f, -7), new Vector3(1.43f, 1.8f, 0.08f), outIron, true);
                block.GetComponent<MeshRenderer>().enabled = false;
                var swing = hinge.gameObject.AddComponent<DoorSwing>();
                swing.openAngle = side * 95f; // beide Flügel weg vom Ankommenden
                swing.blocker = block.GetComponent<Collider>();
                swings.Add(swing);
            }
            door.swings = swings.ToArray();
            door.openFlag = "torOffen";
            door.item = "bolzenschneider";
            door.consume = true;
            door.prompt = "Tor";
            door.locked = "Eine neue Kette. Mit bloßen Händen komme ich da nicht durch.";
            var chain = When("Kette", "torOffen", true);
            Box("Kette", chain, W(0, 1.0f, -7.07f), new Vector3(0.22f, 0.07f, 0.05f), chrome, false, 0.02f);
            Box("Schloss", chain, W(0.02f, 0.91f, -7.09f), new Vector3(0.07f, 0.09f, 0.035f), metal, false, 0.012f);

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

            // Wald
            var bark = Mat("Fahrt_Stamm", "#1d1713", 0.05f);
            var leaves = Mat("Fahrt_Laub", "#0d1a14", 0.02f);
            var cone = MeshFactory.Lathe("fahrtbaum", new[]
            {
                new Vector2(0, 0), new Vector2(1f, 0.05f), new Vector2(0.55f, 0.9f), new Vector2(0.72f, 0.95f),
                new Vector2(0.3f, 1.8f), new Vector2(0.42f, 1.85f), new Vector2(0, 2.7f)
            }, 9);
            var random = new System.Random(71);
            int planted = 0;
            while (planted < 220)
            {
                float x = -26f + (float)random.NextDouble() * 52f, z = -28f + (float)random.NextDouble() * 58f;
                bool clear = x > -14.4f && x < 14.4f && z > -17.4f && z < 21.4f;
                bool beside = (x < -12f || x > 11.5f) && z > -17f && z < 21f;
                if (clear && !beside) continue;
                planted++;
                float size = 1.1f + (float)random.NextDouble() * 1.5f;
                Rod("Stamm", house, W(x, 0, z), 0.12f * size, 1.4f * size, bark, 7);
                var crown = Shape("Krone", house, W(x, size, z), cone, leaves,
                    Quaternion.Euler(0, (float)random.NextDouble() * 360f, 0));
                crown.transform.localScale = Vector3.one * size * 1.25f;
            }

            foreach (var at in new[] { new Vector3(-8, 7, -10), new Vector3(8, 7, -10), new Vector3(0, 6, -4), new Vector3(0, 6, 19) })
                Glow(house, W(at.x, at.y, at.z), "#7f93b8", 2.2f, 16f);
        }

        static void WallFence(float x0, float x1)
        {
            for (float x = x0 + 0.1f; x < x1; x += 0.9f)
                Box("Zaunpfahl", house, W(x, 0.65f, -7), new Vector3(0.1f, 1.3f, 0.1f), wrPlank, false, 0.02f);
            foreach (float y in new[] { 0.45f, 1.05f })
                Box("Zaunlatte", house, W((x0 + x1) * 0.5f, y, -7), new Vector3(x1 - x0, 0.09f, 0.04f), wrPlank, false, 0.01f);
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
            Take(cutter.gameObject, "bolzenschneider", "Nehmen", "",
                "Ein Bolzenschneider. Der gehört nicht mir. Jemand hat ihn für mich hineingelegt.", new Vector3(0.6f, 0.14f, 0.26f));
            var torch = Group("Taschenlampe", house);
            torch.position = W(3.05f, 0.77f, -13.3f);
            Prop("vintage_flashlight", torch, torch.position, 20, 0.28f);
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

        // ---- Erdgeschoss ----

        static void BuildGroundFloor()
        {
            // Boden mit Loch für die Kellertreppe (x 1,6..3, z 8,6..12,6)
            Slab("Boden", -9, 1.6f, -0.2f, 0, -0.1f, 14.1f, wrWood);
            Slab("Boden", 1.6f, 3, -0.2f, 0, -0.1f, 8.6f, wrWood);
            Slab("Boden", 1.6f, 3, -0.2f, 0, 12.6f, 14.1f, wrWood);
            Slab("Boden", 3, 9.1f, -0.2f, 0, -0.1f, 14.1f, wrTiles);
            Slab("Decke", -9, 9, 3f, Upper - 0.02f, 0, 14, wrPanel);
            Slab("Dielen oben", -9, 9, Upper - 0.02f, Upper, 0, 14, wrWood, false);

            WallRun(true, 0, -9.1f, 9.1f, 0, 3, wrPaper, 0, 1.2f);
            WallRun(true, 14, -9.1f, 9.1f, 0, 3, wrPaper, -0.7f, 1.2f);
            WallRun(false, -9, 0, 14, 0, 3, wrPaper, 11.3f, 1.1f);
            WallRun(false, 9, 0, 14, 0, 3, wrPaper);
            WallRun(false, -3, 0, 14, 0, 3, wrPaper, 3, 1.4f);
            WallRun(false, 3, 0, 14, 0, 3, wrPaper, 3, 1.3f, 7.55f, 1.0f);
            WallRun(true, 7, -3, 3, 0, 3, wrPaper, 0, 2.4f);
            WallRun(true, 6, 3, 9, 0, 3, wrPaper);
            // Kellerschacht
            WallRun(false, 1.6f, 8.2f, 14, 0, 3, wrPanel);
            WallRun(true, 8.2f, 1.6f, 3, 0, 3, wrPanel, 2.3f, 1.0f);

            // Außenhaut zur Straße, mit Schild
            WallRun(true, -0.2f, -9.2f, 9.2f, 0, 6.4f, wrStone, 0, 1.3f);
            Slab("Dach", -9.4f, 9.4f, 6.3f, 6.7f, -0.4f, 9.3f, wrPlank, false);
            Sign(house, "PENSION  WALDRUH", W(0, 2.75f, -0.32f), Vector3.back, 2.2f, new Color(0.7f, 0.66f, 0.55f));
            Glow(house, W(0, 2.5f, -0.9f), "#ffb870", 1.1f, 5f);

            Door("Haustuer", true, 0, 0, 1.2f, 0, -100, wrPanel, "haustuerWald", free: true);
            var back = Door("Hintertuer", true, 14, -0.7f, 1.2f, 0, -100, wrPlank, "abriegelung",
                "Von außen zugenagelt.");
            back.prompt = "Hintertür";
            // Ganz an die Wand, sonst steht sie nach dem Hochkommen im Weg.
            Door("Kellertuer", true, 8.2f, 2.3f, 1.0f, 0, 170, wrPanel, "kellerOffen",
                "Abgeschlossen. Daran ein Schild: „Keller“.", "kellerschluessel");

            Reception();
            KitchenAndWash();
            Hall();
            Dining();

            // Fenster und die Läden, die sie am Ende verschließen
            var shutters = When("Fensterlaeden", "abriegelung");
            var night = Mat("Waldruh_Nachtfenster", "#1c2a44", emission: new Color(0.05f, 0.09f, 0.18f));
            foreach (var (x, z, facing) in new[] { (-6f, 0.11f, 1f), (6f, 0.11f, 1f), (-6f, 13.89f, -1f), (6f, 13.89f, -1f) })
            {
                Box("Fenster", house, W(x, 1.6f, z), new Vector3(1.4f, 1.1f, 0.02f), night, false, 0.004f);
                Box("Kreuz", house, W(x, 1.6f, z + facing * 0.015f), new Vector3(0.06f, 1.1f, 0.01f), wrPanel, false, 0.004f);
                Box("Laden", shutters, W(x, 1.6f, z + facing * 0.05f), new Vector3(1.55f, 1.25f, 0.05f), wrPlank, false, 0.01f);
            }

            foreach (var at in new[] { new Vector3(0, 2.6f, 3.5f), new Vector3(-6, 2.6f, 7), new Vector3(6, 2.6f, 3), new Vector3(6, 2.6f, 10), new Vector3(-0.7f, 2.6f, 11) })
                Glow(house, W(at.x, at.y, at.z), "#5d74a8", 0.7f, 6.5f);

            var power = When("Strom", "hausStrom");
            var bulb = Mat("Waldruh_Birne", "#fff0d0", emission: new Color(3f, 2f, 1f));
            foreach (var (at, shadows) in new[]
                     {
                         (new Vector3(0, 2.05f, 3.5f), true), (new Vector3(-6, 2.05f, 6), false), (new Vector3(-6, 2.7f, 10.5f), true),
                         (new Vector3(6, 2.7f, 3), false), (new Vector3(-0.7f, 2.7f, 11), false),
                         (new Vector3(-5, -0.5f, 7), true), (new Vector3(-4, Upper + 2.6f, 3.25f), false),
                         (new Vector3(3.5f, Upper + 2.6f, 3.25f), false), (new Vector3(1.5f, Upper + 1.6f, 7.8f), true),
                         (new Vector3(7.5f, Upper + 2.6f, 4.5f), false)
                     })
            {
                Box("Birne", power, W(at.x, at.y + 0.12f, at.z), new Vector3(0.09f, 0.12f, 0.09f), bulb, false, 0.04f);
                Glow(power, W(at.x, at.y, at.z), "#ffc078", 4f, 8f, shadows);
            }
        }

        static void Reception()
        {
            Slab("Theke", -2.8f, -1.2f, 0, 1.05f, 4.7f, 5.3f, wrPanel);
            Prop("CashRegister_01", house, W(-2.4f, 1.05f, 5f), 180, 0.45f);
            var book = Box("Gaestebuch", house, W(-1.6f, 1.075f, 4.95f), new Vector3(0.34f, 0.05f, 0.26f), leather, false, 0.008f);
            Aim(book, new Vector3(0.36f, 0.09f, 0.28f));
            Inspect(book.transform, "gaestebuch", "Gästebuch lesen",
                "Die letzten Einträge sind alle von Nachtgästen. Kein Name kommt zweimal.",
                "Vorne eingeklebt: „Unsere Gäste bleiben bis 03:58.“");

            var clock = Prop("vintage_grandfather_clock_01", house, W(2.3f, 0, 6.65f), 180, 2.2f);
            Solid(house, clock);
            var hands = Lock("standuhr", "uhrGestellt", "3:5:8", "");
            float front = BoundsOf(clock).min.z - WaldruhOrigin.z - 0.02f;
            Wheel(hands, W(2.14f, 1.25f, front), Vector3.back, Numbers(1, 12), 0);
            Wheel(hands, W(2.32f, 1.25f, front), Vector3.back, Numbers(0, 5), 0);
            Wheel(hands, W(2.43f, 1.25f, front), Vector3.back, Numbers(0, 9), 0);
            Label(house, ":", W(2.23f, 1.25f, front - 0.02f), Quaternion.identity, 0.62f, new Color(1f, 0.86f, 0.6f), 0.05f);
            Item("kellerschluessel", W(2.3f, 0.06f, front - 0.12f), new Vector3(0.14f, 0.03f, 0.05f), chrome,
                "Ein Schlüssel. Am Ring ein Zettel: „Keller“.", "uhrGestellt");

            Solid(house, Prop("Sofa_01", house, W(-2.2f, 0, 1.2f), 90, 1.9f));
            Solid(house, Prop("ArmChair_01", house, W(2.3f, 0, 1.0f), -40, 1.1f));
            Prop("Chandelier_01", house, W(0, 2.2f, 3.5f), 0, 0.8f);
            var stairs = Prop("wooden_ladder", house, W(-2.5f, 0, 6.4f), 60, 2.6f);
            var broken = new GameObject("Eingestuerzte Treppe");
            broken.transform.SetParent(house, true);
            broken.transform.position = BoundsOf(stairs).center;
            Aim(broken, new Vector3(0.8f, 1.8f, 0.8f));
            Inspect(broken.transform, "treppe_kaputt", "Ansehen",
                "Die Treppe nach oben ist herausgerissen. Trotzdem brennt oben irgendwo Strom. Es muss einen anderen Weg geben.");
        }

        static void KitchenAndWash()
        {
            Solid(house, Prop("vintage_cabinet_01", house, W(8.5f, 0, 1.2f), -90, 2f));
            Slab("Tisch", 5.2f, 6.6f, 0.74f, 0.8f, 2.4f, 3.4f, wrPanel);
            foreach (float x in new[] { 5.3f, 6.5f })
            foreach (float z in new[] { 2.5f, 3.3f })
                Slab("Bein", x - 0.04f, x + 0.04f, 0, 0.74f, z - 0.04f, z + 0.04f, wrPanel, false);
            Solid(house, Prop("dining_chair_02", house, W(5.9f, 0, 4f), 180, 1f));
            Slab("Herd", 7.8f, 8.85f, 0, 0.9f, 4.6f, 5.7f, metal);
            Item("sicherung1", W(5.6f, 0.83f, 2.8f), new Vector3(0.05f, 0.05f, 0.11f), mugRed, "Eine Sicherung. Eine von dreien.");
            Label(house, "KÜCHE", W(2.88f, 2.45f, 3f), Quaternion.Euler(0, 90, 0), 1f, new Color(0.7f, 0.66f, 0.55f), 0.8f);

            foreach (float z in new[] { 8.5f, 10.5f, 12.5f })
                Solid(house, Prop("steel_frame_shelves_01", house, W(8.5f, 0, z), -90, 1.9f));
            Slab("Wanne", 3.4f, 5.2f, 0, 0.55f, 12.6f, 13.7f, wrTiles);
            Prop("wooden_bucket_01", house, W(3.7f, 0, 9.2f), 0, 0.45f);
            Item("sicherung2", W(4.3f, 0.58f, 12.75f), new Vector3(0.05f, 0.05f, 0.11f), mugRed, "Noch eine Sicherung. Sie lag im Waschbecken.");
            Label(house, "WÄSCHE", W(2.88f, 2.45f, 7.55f), Quaternion.Euler(0, 90, 0), 1f, new Color(0.7f, 0.66f, 0.55f), 0.8f);
        }

        static void Hall()
        {
            var phone = Prop("korean_public_payphone_01", house, W(-2.75f, 0.9f, 10f), 90, 0.75f);
            var receiver = new GameObject("Muenztelefon");
            receiver.transform.SetParent(house, true);
            receiver.transform.position = BoundsOf(phone).center + new Vector3(0.12f, 0, 0);
            var call = Spot(receiver, new Vector3(0.3f, 0.6f, 0.45f), "telefon", "Abheben", "ausgang_kino");
            call.conditions = new[] { "abriegelung" };
            call.locked = "Kein Freizeichen. Nur ganz leise jemand, der atmet.";
            call.once = true;
            Solid(house, Prop("ClassicNightstand_01", house, W(-2.6f, 0, 12.8f), 90, 0.8f));
            Prop("mantel_clock_01", house, W(-2.6f, 0.8f, 12.8f), 90, 0.35f);
        }

        static void Dining()
        {
            foreach (var at in new[] { new Vector3(-6.2f, 0, 4f), new Vector3(-6.2f, 0, 7.8f) })
            {
                Solid(house, Prop("dining_table", house, W(at.x, 0, at.z), 90, 2f));
                Solid(house, Prop("dining_chair_02", house, W(at.x - 1.0f, 0, at.z), 90, 1f));
                Solid(house, Prop("dining_chair_02", house, W(at.x + 1.0f, 0, at.z), -90, 1f));
            }
            Solid(house, Prop("Rockingchair_01", house, W(-8.2f, 0, 1.4f), 45, 1.1f));
            Prop("lantern_chandelier_01", house, W(-6, 2.2f, 6), 0, 0.8f);

            // Anrichte mit Radio an der Nordwand
            Slab("Anrichte", -6.9f, -5.1f, 0, 0.85f, 13.35f, 13.9f, wrPanel);
            var set = BoundsOf(Prop("vintage_radio_transceiver", house, W(-6f, 0.85f, 13.62f), 180, 0.55f));
            float face = set.min.z - WaldruhOrigin.z - 0.02f, mid = Mathf.Max(0.95f, set.center.y);
            var radio = Lock("radio", "spiegelOffen", "87:4", "Das Radio bleibt stumm. Kein Strom.", "hausStrom");
            Wheel(radio, W(-6.08f, mid, face), Vector3.back, Numbers(85, 99), 7);
            Wheel(radio, W(-5.92f, mid, face), Vector3.back, Numbers(0, 9), 1);
            Label(house, ",", W(-6f, mid - 0.025f, face - 0.02f), Quaternion.identity, 0.62f, new Color(1f, 0.86f, 0.6f), 0.04f);
            Label(house, "MHz", W(-5.76f, mid, face - 0.01f), Quaternion.identity, 0.34f, new Color(0.75f, 0.72f, 0.62f), 0.2f);

            // Kassettenrekorder
            Slab("Beistelltisch", -4f, -3.3f, 0.6f, 0.66f, 10f, 10.7f, wrPanel);
            Slab("Fuss", -3.7f, -3.6f, 0, 0.6f, 10.3f, 10.4f, wrPanel, false);
            var player = Prop("portable_cassette_player", house, W(-3.65f, 0.66f, 10.35f), -90, 0.34f);
            var deck = new GameObject("Rekorder");
            deck.transform.SetParent(house, true);
            deck.transform.position = BoundsOf(player).center;
            var tape = Spot(deck, new Vector3(0.36f, 0.24f, 0.4f), "rekorder", "Kassette einlegen", "bandGehoert");
            tape.conditions = new[] { "hausStrom" };
            tape.locked = "Ohne Strom läuft hier nichts.";
            tape.items = new[] { "kassette" };
            tape.missing = "Ein Rekorder ohne Kassette.";

            // Rikes Foto an der Ostwand
            Box("Rahmen", house, W(-3.13f, 1.6f, 8.6f), new Vector3(0.04f, 0.46f, 0.62f), wrPanel, false, 0.01f);
            var photo = Quad("Rikes Foto", house, W(-3.16f, 1.6f, 8.6f), new Vector2(0.54f, 0.38f), Print("kand_mutter_1"),
                Quaternion.Euler(0, 90, 0));
            Aim(photo, new Vector3(0.56f, 0.4f, 0.08f));
            Inspect(photo.transform, "foto_rike", "Foto ansehen",
                "Eine junge Frau vor diesem Haus. Sie lacht noch.",
                "Ich drehe den Rahmen um. Auf der Rückseite, mit Kuli: „87,4“.");

            // Der Spiegel ist die Tür zur Geheimtreppe.
            var mirror = Door("Spiegeltuer", false, -9, 11.3f, 1.1f, 0, 95, wrPanel, "spiegelOffen",
                "Ein alter Spiegel, so hoch wie ich. Die Luft davor ist kalt.");
            mirror.prompt = "Spiegel ansehen";
            var hinge = mirror.transform.Find("Angel");
            Box("Spiegelglas", hinge, W(-8.955f, 1.12f, 11.3f), new Vector3(0.012f, 1.9f, 0.86f),
                Mat("Waldruh_Spiegel", "#8d99a6", 0.97f, metallic: 1f), false, 0.002f);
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
            Ramp(W(2.3f, 0, 8.6f), W(2.3f, Cellar, 12.6f), 1.3f, wrPanel);
            Slab("Podest", 1.7f, 2.9f, Cellar - 0.01f, Cellar, 12.6f, 13.9f, wrCellarFloor, false);

            var box = Mounted("utility_box_02", house, W(-8.82f, Cellar + 1.4f, 7f), 90, 0.75f);
            var fuses = new GameObject("Sicherungskasten");
            fuses.transform.SetParent(house, true);
            fuses.transform.position = BoundsOf(box).center + new Vector3(0.1f, 0, 0);
            var insert = Spot(fuses, new Vector3(0.3f, 0.7f, 0.6f), "sicherungskasten", "Sicherungen einsetzen", "hausStrom");
            insert.items = new[] { "sicherung1", "sicherung2", "sicherung3" };
            insert.missing = "Drei Fassungen sind leer. Irgendwo im Haus müssen die Sicherungen liegen.";
            insert.sound = "switch";
            Label(house, "STROM", W(-8.88f, Cellar + 2.1f, 7f), Quaternion.Euler(0, -90, 0), 1f, new Color(0.8f, 0.7f, 0.4f), 0.8f);

            Solid(house, Prop("portable_generator", house, W(-7.8f, Cellar, 9.4f), 70, 1f));
            Item("sicherung3", W(-7.2f, Cellar + 0.04f, 9.9f), new Vector3(0.05f, 0.05f, 0.11f), mugRed,
                "Die dritte Sicherung lag neben dem Notstromer. Jemand hat sie herausgedreht.");

            var crate = Prop("old_military_crate", house, W(0.4f, Cellar, 1.4f), 15, 0.9f);
            Solid(house, crate);
            Item("kassette", W(0.4f, BoundsOf(crate).max.y + 0.02f, 1.4f), new Vector3(0.11f, 0.025f, 0.07f), black,
                "Eine Kassette. Mit Edding darauf: „Nacht 187“.");

            foreach (var (id, at, yaw, size) in new[]
                     {
                         ("Barrel_01", new Vector3(-8.2f, Cellar, 1.2f), 0f, 1f), ("Barrel_01", new Vector3(-7.3f, Cellar, 0.9f), 40f, 1f),
                         ("steel_frame_shelves_01", new Vector3(-4f, Cellar, 0.5f), 0f, 1.9f),
                         ("steel_frame_shelves_01", new Vector3(-2.5f, Cellar, 0.5f), 0f, 1.9f),
                         ("metal_tool_chest", new Vector3(-5f, Cellar, 13.4f), 180f, 1.1f),
                         ("old_tyre", new Vector3(-1f, Cellar, 13.2f), 20f, 0.7f), ("cardboard_box_01", new Vector3(0.6f, Cellar, 6f), 25f, 0.6f),
                         ("cardboard_box_01", new Vector3(-6.5f, Cellar, 4f), -35f, 0.7f)
                     })
                Solid(house, Prop(id, house, W(at.x, at.y, at.z), yaw, size));

            foreach (var at in new[] { new Vector3(-6, -0.5f, 3), new Vector3(-3, -0.5f, 10.5f), new Vector3(2.3f, -0.4f, 13.2f) })
                Glow(house, W(at.x, at.y, at.z), "#4c6288", 0.4f, 6f);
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

            var note = Box("Zettel im Gang", house, W(-10.585f, 1.5f, 10.8f), new Vector3(0.008f, 0.22f, 0.17f), paper, false, 0.001f);
            Aim(note, new Vector3(0.06f, 0.26f, 0.2f));
            Inspect(note.transform, "zettel_gang", "Zettel lesen",
                "„Er kommt nie in den Spiegelgang. Ich frage mich, wer ihm das verboten hat. R.“");
        }

        // ---- Obergeschoss: die fünf Zimmer ----

        static void BuildUpperFloor()
        {
            WallRun(false, -9, 0, 9, Upper, 3, wrPaper, 3.25f, 1.4f);
            WallRun(false, 9, 0, 9, Upper, 3, wrPaper);
            WallRun(true, 0, -9, 9, Upper, 3, wrPaper);
            WallRun(true, 9, -9, 9, Upper, 3, wrPaper);
            WallRun(true, 2, -9, 6, Upper, 3, wrPanel);
            WallRun(true, 4.5f, -9, 6, Upper, 3, wrPaper, -7.5f, 1f, -4.5f, 1f, -1.5f, 1f, 1.5f, 1f, 4.5f, 1f);
            foreach (float x in new[] { -6f, -3f, 0f, 3f })
                WallRun(false, x, 4.5f, 9, Upper, 3, wrPaper);
            WallRun(false, 6, 0, 9, Upper, 3, wrPanel, 3.25f, 1.0f);
            Slab("Decke oben", -9.1f, 9.1f, 6.2f, 6.3f, -0.1f, 9.1f, wrPanel);

            // Zimmer 1 bis 3: Plätze in vertauschter Reihenfolge, je eine Ziffer an der Wand
            var rooms = new[] { (x: -7.5f, seat: "PLATZ 2", digit: "8", flag: "tuer_2"), (x: -4.5f, seat: "PLATZ 3", digit: "7", flag: "tuer_3"), (x: -1.5f, seat: "PLATZ 1", digit: "1", flag: "tuer_1") };
            roomBeds.Clear();
            foreach (var room in rooms)
            {
                Door("Zimmer " + room.seat, true, 4.5f, room.x, 1f, Upper, -95, wrPanel, room.flag, free: true);
                Sign(house, room.seat, W(room.x, Upper + 2.35f, 4.38f), Vector3.back, 0.9f, new Color(0.75f, 0.72f, 0.64f));
                Sign(house, room.digit, W(room.x + 0.4f, Upper + 1.7f, 8.88f), Vector3.back, 7f, new Color(0.62f, 0.07f, 0.05f));
                roomBeds.Add(Solid(house, Prop("GothicBed_01", house, W(room.x - 0.6f, Upper, 7.6f), 180, 2.1f)));
                Solid(house, Prop("GothicCommode_01", house, W(room.x + 1.0f, Upper, 5.6f), -90, 1.1f));
                Glow(house, W(room.x, Upper + 2.3f, 6.8f), "#5d74a8", 0.4f, 4f);
            }

            // Zimmer 4: deins
            Door("Zimmer 4", true, 4.5f, 1.5f, 1f, Upper, -95, wrPanel, "tuer_4", free: true);
            Sign(house, "PLATZ 4", W(1.5f, Upper + 2.35f, 4.38f), Vector3.back, 0.9f, new Color(0.75f, 0.72f, 0.64f));
            Slab("Tischplatte", 0.6f, 2.4f, Upper + 0.72f, Upper + 0.76f, 7.9f, 8.7f, wood);
            foreach (float x in new[] { 0.66f, 2.34f })
                Slab("Tischbein", x - 0.03f, x + 0.03f, Upper, Upper + 0.72f, 8.27f, 8.33f, dark, false);
            Box("Monitor", house, W(1.5f, Upper + 1.06f, 8.55f), new Vector3(0.72f, 0.42f, 0.04f), black, false, 0.01f);
            Quad("Schirm", house, W(1.5f, Upper + 1.06f, 8.528f), new Vector2(0.68f, 0.38f), Print("cam_platz4"));
            Prop("desk_lamp_arm_01", house, W(0.85f, Upper + 0.76f, 8.4f), 140, 0.55f);
            Glow(house, W(0.95f, Upper + 1.2f, 8.2f), "#ffb066", 0.9f, 3f);
            Solid(house, Prop("painted_wooden_chair_01", house, W(1.5f, Upper, 7.25f), 0, 1.1f));
            dayBed = Solid(house, Prop("vintage_day_bed", house, W(0.65f, Upper, 6.4f), 90, 1.9f));
            Quad("Plakat", house, W(2.88f, Upper + 1.65f, 6.6f), new Vector2(0.9f, 0.6f), Print("fassade_foto"), Quaternion.Euler(0, 90, 0));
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
            Item("zimmerschluessel", W(2.05f, Upper + 0.775f, 8.1f), new Vector3(0.08f, 0.012f, 0.03f), chrome,
                "Ein kleiner Schlüssel. Auf dem Anhänger eine 5.", "tasseVerschoben");

            // Zimmer 5: wer ausgesucht wird, sitzt wirklich hier.
            var five = Door("Zimmer 5", true, 4.5f, 4.5f, 1f, Upper, -95, wrPanel, "tuer_5",
                "Abgeschlossen. An der Tür hängt eine 5.", "zimmerschluessel");
            five.prompt = "Zimmer 5";
            Sign(house, "PLATZ 5", W(4.5f, Upper + 2.35f, 4.38f), Vector3.back, 0.9f, new Color(0.75f, 0.2f, 0.16f));
            Prop("painted_wooden_chair_01", house, W(4.5f, Upper, 7.6f), 180, 1.1f);
            Glow(house, W(4.5f, Upper + 2.4f, 7.2f), "#ff5040", 0.8f, 3.5f);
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

            foreach (float x in new[] { -7f, -2f, 3f })
                Glow(house, W(x, Upper + 2.5f, 3.25f), "#5d74a8", 0.45f, 5.5f);
        }

        // ---- Regie ----

        static void BuildControlRoom()
        {
            Door("Regietuer", false, 6, 3.25f, 1f, Upper, 95, wrPanel, "regieOffen",
                "Kein Schlüsselloch. Daneben ein Zahlenschloss.");

            var code = Lock("zahlenschloss", "regieOffen", "1:8:7", "");
            float wall = 5.87f;
            Wheel(code, W(wall, Upper + 1.3f, 4.22f), Vector3.left, Numbers(0, 9), 0);
            Wheel(code, W(wall, Upper + 1.3f, 4.1f), Vector3.left, Numbers(0, 9), 0);
            Wheel(code, W(wall, Upper + 1.3f, 3.98f), Vector3.left, Numbers(0, 9), 0);
            Sign(house, "Reihenfolge wie die Plätze", W(5.885f, Upper + 1.55f, 4.1f), Vector3.left, 0.4f, new Color(0.8f, 0.75f, 0.6f));

            Slab("Pult", 8.1f, 8.9f, Upper + 0.72f, Upper + 0.78f, 2.4f, 6.6f, metal);
            foreach (float z in new[] { 2.5f, 6.5f })
                Slab("Fuss", 8.2f, 8.8f, Upper, Upper + 0.72f, z - 0.04f, z + 0.04f, metal, false);
            var pictures = new[] { "cam_platz4", "cam_fenster", "foto_tuer", "schlafclip_3", "schlafclip_8", "cam_platz4" };
            for (int i = 0; i < pictures.Length; i++)
                Quad("Bild", house, W(8.88f, Upper + 1.25f + i / 3 * 0.55f, 3.3f + i % 3 * 1.2f), new Vector2(1f, 0.5f),
                    Print(pictures[i]), Quaternion.Euler(0, 90, 0));
            Glow(house, W(8f, Upper + 1.6f, 4.5f), "#7fb6a0", 1.1f, 4f);

            // Die Auktion: drei Bilder an der Nordwand
            var clock = Label(house, "--:--", W(7.5f, Upper + 2.35f, 8.85f), Quaternion.identity, 3f, new Color(1f, 0.25f, 0.2f), 1.4f);
            clock.gameObject.AddComponent<AuctionClock>().label = clock;
            foreach (var (x, photo, name, flag) in new[]
                     {
                         (6.6f, "kand_neu_0", "JANA ROTH", "platz5_neu"), (7.5f, "kand_mutter_0", "KARIN WINTER", "platz5_mutter"),
                         (8.4f, "kand_tobi_0", "TOBI", "platz5_tobi")
                     })
            {
                var card = Quad("Kandidat " + name, house, W(x, Upper + 1.5f, 8.88f), new Vector2(0.78f, 0.52f), Print(photo));
                Label(house, name, W(x, Upper + 1.13f, 8.87f), Quaternion.identity, 0.7f, new Color(0.9f, 0.88f, 0.8f), 0.8f);
                var choose = Spot(card, new Vector3(0.78f, 0.52f, 0.08f), "waehlen_" + flag, "Aussuchen",
                    "auktionEntschieden", "platz5", flag);
                choose.conditions = new[] { "hausAuktion", "!auktionEntschieden" };
                choose.locked = "Entschieden ist entschieden.";
            }
            var lever = Box("Hauptschalter", house, W(7.5f, Upper + 1.2f, 0.14f), new Vector3(0.24f, 0.34f, 0.07f), mugRed, false, 0.02f);
            Label(house, "ALLES AUS", W(7.5f, Upper + 1.48f, 0.13f), Quaternion.Euler(0, 180, 0), 0.6f, new Color(0.9f, 0.88f, 0.8f), 0.6f);
            var off = Spot(lever, new Vector3(0.28f, 0.38f, 0.12f), "hauptschalter", "Niemanden wählen",
                "auktionEntschieden", "auktionAbgelehnt", "platz5", "platz5_neu");
            off.conditions = new[] { "hausAuktion", "!auktionEntschieden" };
            off.locked = "Der Schalter klemmt.";
        }
    }
}
